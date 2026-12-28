<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="RestablecerContrasena.aspx.cs" Inherits="Aplicación_de_turnos_Barberia.RestablecerContrasena" %>
<!DOCTYPE html>
<html lang="es"><head runat="server"><meta charset="utf-8" /><meta name="viewport" content="width=device-width, initial-scale=1" /><title>Nueva contraseña · BarberUP</title>
<link href="<%= ResolveUrl("~/Content/recuperacion.css") %>" rel="stylesheet" /></head>
<body><main class="rec-pagina"><form id="formRestablecer" runat="server" class="rec-tarjeta">
    <span class="rec-marca">BarberUP</span><h1>Un nuevo comienzo.</h1><p>Elegí una contraseña de entre 8 y 128 caracteres para volver a ingresar.</p>
    <asp:HiddenField ID="hfToken" ClientIDMode="Static" runat="server" EnableViewState="false" />
    <asp:Panel ID="pnlClave" runat="server">
        <asp:Label runat="server" AssociatedControlID="txtClave" Text="Nueva contraseña" />
        <asp:TextBox ID="txtClave" runat="server" TextMode="Password" MaxLength="128" autocomplete="new-password" />
        <asp:Label runat="server" AssociatedControlID="txtConfirmar" Text="Repetí la contraseña" />
        <asp:TextBox ID="txtConfirmar" runat="server" TextMode="Password" MaxLength="128" autocomplete="new-password" />
        <asp:Button ID="btnRestablecer" runat="server" Text="Guardar nueva contraseña" OnClick="btnRestablecer_Click" CssClass="rec-boton" data-guardar-clave="" />
    </asp:Panel>
    <asp:Label ID="lblMensaje" runat="server" CssClass="rec-mensaje" role="status" />
    <p id="avisoEnlace" class="rec-mensaje" role="alert" hidden>El enlace está incompleto. Abrí el enlace completo del correo o solicitá uno nuevo.</p>
    <noscript><p>Activá JavaScript en tu navegador para usar el enlace de recuperación.</p></noscript>
    <a href="<%= ResolveUrl("~/Ingresar.aspx") %>" class="rec-volver">Volver a ingresar</a>
    <a href="<%= ResolveUrl("~/RecuperarContrasena.aspx") %>" class="rec-volver">Solicitar otro enlace</a>
</form></main><script src="<%= ResolveUrl("~/Scripts/recuperacion.js") %>" defer></script></body></html>
