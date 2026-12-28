using System;
using System.Data;
using System.Data.SqlClient;
using Datos.Infraestructura;
using Dominio;

namespace Datos
{
    // Solo la herramienta local del operador inicializa el primer acceso global.
    // No se invoca desde el arranque de la web ni desde un endpoint público.
    public sealed class InicializacionTotalManager
    {
        public int CrearPrimero(string email, string passwordHash)
        {
            if (!ReglasRegistro.EsEmailValido(email) || !ReglasAltaBarberia.EsHashValido(passwordHash))
                throw new ArgumentException("El correo o la contraseña preparada no son válidos.");
            using (var conexion = ConexionDatos.CrearConexion())
            {
                conexion.Open();
                using (var tx = conexion.BeginTransaction(IsolationLevel.Serializable))
                {
                    const string sql = @"DECLARE @bloqueo INT;
                        EXEC @bloqueo=sys.sp_getapplock @Resource=N'BarberUP_PrimerTotalManager',
                            @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=5000;
                        IF @bloqueo<0 THROW 51000,'No se pudo iniciar la configuración.',1;
                        IF EXISTS(SELECT 1 FROM dbo.Usuarios WITH(UPDLOCK,HOLDLOCK) WHERE Perfil=4)
                            THROW 51001,'TotalManager ya está configurado.',1;
                        IF EXISTS(SELECT 1 FROM dbo.Usuarios WITH(UPDLOCK,HOLDLOCK) WHERE EmailAcceso=@Email)
                            THROW 51002,'Ese correo ya tiene una cuenta. No se cambió su perfil.',1;
                        INSERT dbo.Usuarios(BarberiaId,EmailAcceso,Perfil,ClienteId,PasswordHash)
                            OUTPUT INSERTED.Id VALUES(NULL,@Email,4,NULL,@Hash);";
                    using (var comando = new SqlCommand(sql, conexion, tx))
                    {
                        comando.Parameters.Add("@Email", SqlDbType.NVarChar, 254).Value = email;
                        comando.Parameters.Add("@Hash", SqlDbType.NVarChar, 255).Value = passwordHash;
                        int id = (int)comando.ExecuteScalar();
                        tx.Commit();
                        return id;
                    }
                }
            }
        }
    }
}
