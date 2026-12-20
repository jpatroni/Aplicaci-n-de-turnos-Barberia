<%@ Page Title="Avisos de tus turnos" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="AvisosTurnos.aspx.cs" Inherits="Aplicación_de_turnos_Barberia.AvisosTurnos" %>
<asp:Content ID="ContenidoHead" ContentPlaceHolderID="head" runat="server">
    <link href="<%= ResolveUrl("~/Content/reservarTurno.css") %>" rel="stylesheet" />
    <link href="<%= ResolveUrl("~/Content/avisos-turnos.css") %>" rel="stylesheet" />
</asp:Content>
<asp:Content ID="ContenidoPrincipal" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <main class="reservar-pagina avisos-pagina">
        <asp:Panel ID="pnlPreferencias" runat="server" CssClass="reservar-formulario avisos-formulario" DefaultButton="btnGuardarAvisos">
            <p class="avisos-local">Mi cuenta · <%= NombreBarberia %></p>
            <h1>Avisos de tus turnos</h1>
            <p class="reservar-descripcion">Elegí si autorizás los recordatorios por WhatsApp de esta barbería. Podés retirar tu autorización cuando quieras.</p>
            <asp:HiddenField ID="hfTokenAvisos" runat="server" />
            <asp:Label ID="lblMensajeAvisos" runat="server" CssClass="reservar-mensaje" role="status" />
            <p class="avisos-estado"><asp:Label ID="lblEstadoAvisos" runat="server" /></p>
            <div class="reservar-campo">
                <asp:Label runat="server" AssociatedControlID="txtWhatsApp" Text="Tu número de WhatsApp" />
                <asp:TextBox ID="txtWhatsApp" runat="server" CssClass="form-control" TextMode="Phone" MaxLength="40" autocomplete="tel" aria-describedby="ayudaWhatsApp" />
                <small id="ayudaWhatsApp" class="reservar-ayuda">Incluí el código de país. Por ejemplo: +54 11 0000 0000. Usá el número donde querés recibir los avisos.</small>
            </div>
            <div class="avisos-permiso">
                <asp:CheckBox ID="chkPermitirWhatsApp" runat="server" />
            </div>
            <p class="reservar-ayuda">Este permiso es opcional y se limita a los recordatorios de tus turnos. No modifica tu correo ni tus reservas.</p>
            <div class="reservar-botones">
                <asp:Button ID="btnGuardarAvisos" runat="server" Text="Guardar preferencias" CssClass="btn btn-confirmar" OnClick="btnGuardarAvisos_Click" />
                <a class="avisos-volver" href="<%= Server.HtmlEncode(UrlMiCuenta) %>">Volver a mi cuenta</a>
            </div>
        </asp:Panel>
    </main>
</asp:Content>
