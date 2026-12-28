<%@ Page Title="Administración" Language="C#" MasterPageFile="~/Site.Master" Inherits="Aplicación_de_turnos_Barberia.Seguridad.PaginaAdministracion" %>
<asp:Content ID="Contenido" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <div class="container gestion-inicio">
        <h1>Tu barbería, en orden.</h1>
        <p class="text-muted">Administrá el equipo, los servicios y los clientes desde un mismo lugar.</p>
        <div class="gestion-opciones">
            <a class="gestion-opcion" href="ConfiguracionBarberia.aspx"><svg class="icono" aria-hidden="true"><use href="#icon-inicio" /></svg><strong>Mi barbería</strong><span>Nombre, contacto, Instagram y horarios de atención.</span></a>
            <a class="gestion-opcion" href="Recepcion.aspx"><svg class="icono" aria-hidden="true"><use href="#icon-usuario" /></svg><strong>Clientes</strong><span>Consultá las fichas y gestioná la atención.</span></a>
            <a class="gestion-opcion" href="GestionBarberos.aspx"><svg class="icono" aria-hidden="true"><use href="#icon-tijera" /></svg><strong>Barberos</strong><span>Administrá los profesionales de tu equipo.</span></a>
            <a class="gestion-opcion" href="GestionServicios.aspx"><svg class="icono" aria-hidden="true"><use href="#icon-navaja" /></svg><strong>Servicios</strong><span>Actualizá el catálogo, los precios y la duración estimada.</span></a>
        </div>
    </div>
</asp:Content>
