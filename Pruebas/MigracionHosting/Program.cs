using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Datos;
using Dominio;
using Aplicación_de_turnos_Barberia.Seguridad;

internal static class Program
{
    private const string BaseHosting="db_ad2132_barberup";
    private static readonly string db="BarberUP_HostMig_Test_"+Guid.NewGuid().ToString("N").Substring(0,12);
    private static readonly string master="Server=.\\SQLEXPRESS;Database=master;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=5;";
    private static readonly string[] tablas={"Barberos","Clientes","Servicios","Turnos","Usuarios"};
    private static readonly Dictionary<string,string> columnas=new Dictionary<string,string>();
    private static readonly List<string> pruebas=new List<string>();
    private static string cadena,hash,clave;
    private static int Main()
    {
        bool creada=false,correcto=false;
        string anterior=Environment.GetEnvironmentVariable("BARBERUP_DB_CONNECTION");
        try
        {
            if(!File.Exists("BaseDeDatos/Hosting/02_Actualizar.sql") || !Regex.IsMatch(db,@"\ABarberUP_HostMig_Test_[a-f0-9]{12}\z"))throw new InvalidOperationException("Ejecutar desde la raiz del proyecto.");
            using(var c=new SqlConnection(master)){c.Open();Ejecutar(c,"CREATE DATABASE ["+db+"];");creada=true;}
            cadena=new SqlConnectionStringBuilder(master){InitialCatalog=db}.ConnectionString;
            Environment.SetEnvironmentVariable("BARBERUP_DB_CONNECTION",cadena);
            Preparar();
            Probar();
            correcto=true;Console.WriteLine("Comprobaciones="+pruebas.Count);return 0;
        }
        catch(Exception ex){Console.Error.WriteLine(ex.GetType().Name+": "+ex.Message);return 1;}
        finally
        {
            Environment.SetEnvironmentVariable("BARBERUP_DB_CONNECTION",anterior);
            bool eliminada=false;
            if(creada && Regex.IsMatch(db,@"\ABarberUP_HostMig_Test_[a-f0-9]{12}\z"))
            {
                SqlConnection.ClearAllPools();
                using(var c=new SqlConnection(master)){c.Open();Ejecutar(c,"ALTER DATABASE ["+db+"] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE ["+db+"];");eliminada=true;}
            }
            File.WriteAllText("Pruebas/MigracionHosting/resultado.json",new JavaScriptSerializer().Serialize(new{Correcto=correcto,Pruebas=pruebas,BaseTemporalEliminada=eliminada,HostingModificado=false,MensajesEnviados=0}),new UTF8Encoding(true));
            Console.WriteLine("Base temporal eliminada="+eliminada);
        }
    }
    private static void Ejecutar(SqlConnection c,string sql){using(var q=new SqlCommand(sql,c){CommandTimeout=60})q.ExecuteNonQuery();}
    private static void Sql(string sql){using(var c=new SqlConnection(cadena)){c.Open();Ejecutar(c,sql);}}
    private static object Escalar(string sql){using(var c=new SqlConnection(cadena)){c.Open();using(var q=new SqlCommand(sql,c){CommandTimeout=60})return q.ExecuteScalar();}}
    private static string Adaptar(string sql)=>sql.Replace(BaseHosting,db);
    private static string Leer(string archivo)=>File.ReadAllText("BaseDeDatos/Hosting/"+archivo);
    private static void Ok(bool v,string nombre){if(!v)throw new InvalidOperationException("Fallo: "+nombre);pruebas.Add(nombre);Console.WriteLine("OK: "+nombre);}
    private static void Rechaza(string sql,int codigo,string nombre)
    {try{Sql(sql);}catch(SqlException ex){if(ex.Number!=codigo)throw;Ok(true,nombre);return;}throw new InvalidOperationException("Se admitio: "+nombre);}
    private static Dictionary<string,string> Foto()
    {return tablas.ToDictionary(t=>t,t=>Convert.ToString(Escalar("SELECT CONVERT(NVARCHAR(MAX),(SELECT "+columnas[t]+" FROM dbo.["+t+"] ORDER BY Id FOR XML RAW,BINARY BASE64,TYPE));")));}
    private static void Preparar()
    {
        foreach(var lote in Regex.Split(Adaptar(File.ReadAllText("BaseDeDatos/05_Hosting_Esquema.sql")),@"^\s*GO\s*$",RegexOptions.Multiline|RegexOptions.IgnoreCase))
            if(!string.IsNullOrWhiteSpace(lote))Sql(lote);
        foreach(string t in tablas)
        {
            var nombres=new List<string>();
            using(var c=new SqlConnection(cadena))using(var q=new SqlCommand("SELECT name FROM sys.columns WHERE object_id=OBJECT_ID(@Tabla) ORDER BY column_id;",c))
            {q.Parameters.AddWithValue("@Tabla","dbo."+t);c.Open();using(var r=q.ExecuteReader())while(r.Read())nombres.Add("["+r.GetString(0)+"]");}
            columnas[t]=string.Join(",",nombres);
        }
        clave=Guid.NewGuid().ToString("N");hash=Contrasenas.GenerarHash(clave);
        Sql(@"INSERT dbo.Clientes(Nombre,Apellido,Telefono,Email,Activo) VALUES
            (N'Cliente',N'Activo',N'1111222233',N'cliente@example.test',1),
            (N'Cliente',N'Inactivo',N'1111222244',N'inactivo@example.test',0);
            INSERT dbo.Barberos(Nombre,Apellido,Especialidad,Descripcion,FotoUrl,Activo) VALUES(N'Barbero',N'Prueba',N'Corte',N'Descripcion anterior',N'~/Imagenes/anterior.jpg',1);
            INSERT dbo.Servicios(Nombre,Precio,DuracionMinutos,Activo) VALUES(N'Corte',12345.67,30,1),(N'Inactivo',500,30,0);
            INSERT dbo.Turnos(ClienteId,BarberoId,ServicioId,FechaHora,Estado) VALUES
            (1,1,1,'2027-01-10T12:00:00',N'Confirmado'),(2,1,2,'2020-01-01T09:00:00',N'Cancelado');");
        using(var c=new SqlConnection(cadena))using(var q=new SqlCommand(@"INSERT dbo.Usuarios(EmailAcceso,Perfil,ClienteId,PasswordHash) VALUES
            (N'cliente@example.test',1,1,@Hash),(N'admin@example.test',2,NULL,@Hash),(N'recepcion@example.test',3,NULL,@Hash);",c))
        {q.Parameters.AddWithValue("@Hash",hash);c.Open();q.ExecuteNonQuery();}
    }
    private static void Probar()
    {
        var foto=Foto();var migracion=Adaptar(Leer("02_Actualizar.sql"));
        Rechaza(Leer("01_VerificarAntes.sql"),51000,"El diagnostico rechaza una base distinta del hosting");
        Rechaza(Leer("02_Actualizar.sql"),51000,"La actualizacion rechaza una base distinta del hosting");
        Sql(Adaptar(Leer("01_VerificarAntes.sql")));
        Ok((int)Escalar("SELECT COUNT(*) FROM sys.tables WHERE schema_id=SCHEMA_ID('dbo');")==5,"El diagnostico no modifica las cinco tablas iniciales");

        string punto="        PRINT N'10_Local_RecuperacionContrasenas.sql';";
        if(!migracion.Contains(punto))throw new InvalidOperationException("No se encontro el punto de fallo de prueba.");
        Rechaza(migracion.Replace(punto,"        THROW 51999,'Fallo intermedio ficticio',1;\n"+punto),51999,"Un fallo intermedio revierte toda la migracion");
        Ok((int)Escalar("SELECT COUNT(*) FROM sys.tables WHERE schema_id=SCHEMA_ID('dbo');")==5 && Escalar("SELECT COL_LENGTH('dbo.Clientes','BarberiaId');")==DBNull.Value,"El rollback elimina columnas y tablas agregadas");
        Ok(foto.All(p=>Foto()[p.Key]==p.Value),"El rollback conserva todos los valores originales, incluidos hashes y perfiles");

        Sql("ALTER TABLE dbo.Usuarios NOCHECK CONSTRAINT CK_Usuarios_Perfil,CK_Usuarios_PerfilCliente; UPDATE dbo.Usuarios SET Perfil=9 WHERE Id=2;");
        Rechaza(Adaptar(Leer("01_VerificarAntes.sql")),51003,"No se corrigen ni reasignan automaticamente perfiles incompatibles");
        Sql("UPDATE dbo.Usuarios SET Perfil=2 WHERE Id=2; ALTER TABLE dbo.Usuarios WITH CHECK CHECK CONSTRAINT CK_Usuarios_Perfil,CK_Usuarios_PerfilCliente;");

        Sql(migracion);
        Ok(foto.All(p=>Foto()[p.Key]==p.Value),"La migracion conserva todos los campos originales de las cinco tablas");
        Ok((int)Escalar("SELECT COUNT(*) FROM dbo.Barberias WHERE Nombre=N'BarberUP' AND Slug=N'barberup' AND Activo=1;")==1,"Se crea una unica barberia inicial con enlace propio");
        foreach(string t in tablas)Ok((int)Escalar("SELECT COUNT(*) FROM dbo.["+t+"] WHERE BarberiaId<>1 OR BarberiaId IS NULL;")==0,t+" conserva sus registros en el local inicial");
        Ok((int)Escalar("SELECT COUNT(*) FROM dbo.Usuarios WHERE Perfil=4;")==0,"La migracion no promociona ni crea TotalManager");
        Ok((int)Escalar("SELECT COUNT(*) FROM dbo.Turnos WHERE AgendaActualizadaUtc IS NOT NULL;")==0,"Los turnos anteriores no reciben una fecha de creacion inventada");
        Ok((int)Escalar("SELECT COUNT(*) FROM dbo.PreferenciasWhatsAppClientes;")==0 && (int)Escalar("SELECT COUNT(*) FROM dbo.RecordatoriosTurnos;")==0 && (int)Escalar("SELECT COUNT(*) FROM dbo.RecordatoriosWhatsApp;")==0,"No se otorga consentimiento ni se encolan recordatorios antiguos");
        Ok((int)Escalar("SELECT COUNT(*) FROM dbo.CorreosRecuperacion;")==0,"No se encolan correos de recuperacion");
        var admin=new UsuarioDatos().BuscarPorEmail("admin@example.test");
        Ok(admin!=null && admin.BarberiaId==1 && admin.Perfil==PerfilUsuario.Administrador && Contrasenas.Verificar(clave,admin.PasswordHash),"La cuenta anterior conserva su clave y su perfil con la capa Datos actual");
        Ok(new BarberiaDatos().BuscarPublicaPorSlug("barberup")!=null,"El catalogo publico actual reconoce el local migrado");

        int manager=new InicializacionTotalManager().CrearPrimero("manager@example.test",hash);
        int segundo=new GestionBarberiasDatos().Crear(manager,new AltaBarberia{Nombre="Segundo local",Slug="segundo-local",EmailAdministracion="segundo@example.test",HashAdministracion=hash});
        Sql("UPDATE dbo.Barberias SET Nombre=N'Nombre actualizado' WHERE Id=1; UPDATE dbo.Usuarios SET VersionCredenciales=7 WHERE Id=2;");
        var despues=Foto();Sql(migracion);
        Ok(despues.All(p=>Foto()[p.Key]==p.Value),"Repetir la migracion no modifica datos ni hashes existentes");
        Ok((int)Escalar("SELECT COUNT(*) FROM dbo.Barberias;")==2 && (int)Escalar("SELECT COUNT(*) FROM dbo.Usuarios WHERE BarberiaId="+segundo+" AND Perfil=2;")==1,"Repetir no duplica el local inicial ni reasigna otro local");
        Ok((int)Escalar("SELECT VersionCredenciales FROM dbo.Usuarios WHERE Id=2;")==7,"Repetir no reinicia la version de credenciales");
        Ok((int)Escalar("SELECT COUNT(*) FROM dbo.Usuarios WHERE Perfil=4 AND BarberiaId IS NULL;")==1,"Repetir conserva el TotalManager creado por la herramienta autorizada");
        Rechaza("INSERT dbo.Usuarios(BarberiaId,EmailAcceso,Perfil,ClienteId,PasswordHash) VALUES("+segundo+",N'cruce@example.test',1,1,N'ficticio');",547,"SQL rechaza una cuenta con ficha de otra barberia");
        Rechaza("INSERT dbo.Turnos(BarberiaId,ClienteId,BarberoId,ServicioId,FechaHora,Estado) VALUES("+segundo+",1,1,1,'2027-01-10T14:00:00',N'Confirmado');",547,"SQL rechaza un turno con participantes de otro local");
        Rechaza("INSERT dbo.Usuarios(BarberiaId,EmailAcceso,Perfil,ClienteId,PasswordHash) VALUES(1,N'global-incorrecto@example.test',4,NULL,N'ficticio');",547,"SQL rechaza un TotalManager vinculado a una barberia");
        Sql("ALTER TABLE dbo.Turnos DROP CONSTRAINT FK_Turnos_ClienteBarberia;");
        Rechaza(Adaptar(Leer("03_VerificarDespues.sql")),51035,"La comprobacion detecta una relacion de aislamiento eliminada");
        Sql("ALTER TABLE dbo.Turnos WITH CHECK ADD CONSTRAINT FK_Turnos_ClienteBarberia FOREIGN KEY(BarberiaId,ClienteId) REFERENCES dbo.Clientes(BarberiaId,Id);");
        Sql(Adaptar(Leer("03_VerificarDespues.sql")));
        Ok((int)Escalar("SELECT COUNT(*) FROM dbo.BarberUPMigraciones;")==1,"Se registra una sola version aplicada");
    }
}
