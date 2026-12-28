<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="RecuperarContrasena.aspx.cs" Inherits="Aplicación_de_turnos_Barberia.RecuperarContrasena" %>
<!DOCTYPE html>
<html lang="es"><head runat="server"><meta charset="utf-8" /><meta name="viewport" content="width=device-width, initial-scale=1" /><title>Recuperá tu acceso · BarberUP</title>
<link href="<%= ResolveUrl("~/Content/recuperacion.css") %>" rel="stylesheet" /></head>
<body><main class="rec-pagina"><form id="formRecuperacion" runat="server" class="rec-tarjeta">
    <span class="rec-marca">BarberUP</span><h1>Recuperá tu acceso.</h1>
    <p>Escribí el correo que usás para ingresar. Te enviaremos un enlace para elegir una contraseña nueva.</p>
    <asp:Label runat="server" AssociatedControlID="txtEmail" Text="Correo electrónico" />
    <asp:TextBox ID="txtEmail" runat="server" TextMode="Email" MaxLength="254" autocomplete="username" />
    <asp:Label ID="lblMensaje" runat="server" CssClass="rec-mensaje" role="status" />
    <asp:Button ID="btnSolicitar" runat="server" Text="Enviar enlace" OnClick="btnSolicitar_Click" CssClass="rec-boton" />
    <a href="<%= Server.HtmlEncode(UrlIngreso) %>" class="rec-volver">Volver a ingresar</a>
</form></main></body></html>
