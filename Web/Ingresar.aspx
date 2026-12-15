<%@ Page Title="Ingresar" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Ingresar.aspx.cs" Inherits="Aplicación_de_turnos_Barberia.Ingresar" %>
<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="<%= ResolveUrl("~/Content/login.css") %>?v=<%= System.IO.File.GetLastWriteTimeUtc(Server.MapPath("~/Content/login.css")).Ticks %>" rel="stylesheet" />
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <div class="login-pagina">
        <div class="login-distribucion">
            <aside class="login-presentacion">
                <img class="login-marca" src="<%= ResolveUrl("~/Imagenes/barberup-marca.jpg") %>" width="340" height="340" alt="BarberUP" />
                <h2>Tu estilo merece<br />su propio momento.</h2>
                <p>Elegí tu servicio, encontrá a tu barbero y hacete un lugar en la agenda.</p>
                <span class="login-presentacion-detalle"><svg class="icono" aria-hidden="true"><use href="#icon-tijera" /></svg> El oficio de siempre. A tu ritmo.</span>
            </aside>
            <asp:Panel runat="server" CssClass="login-formulario" DefaultButton="btnIngresar">
                <span class="login-icono"><svg class="icono" aria-hidden="true"><use href="#icon-usuario" /></svg></span>
                <h1>Qué bueno verte.</h1>
                <p class="login-descripcion">Ingresá para reservar y consultar tus turnos.</p>
                <div class="mb-4">
                    <asp:Label ID="lblEmail" runat="server" Text="Correo electrónico" AssociatedControlID="txtEmail" CssClass="form-label" />
                    <asp:TextBox ID="txtEmail" runat="server" TextMode="Email" CssClass="form-control" autocomplete="username" placeholder="tu@email.com" />
                </div>
                <div class="mb-3">
                    <asp:Label ID="lblPassword" runat="server" Text="Contraseña" AssociatedControlID="txtPassword" CssClass="form-label" />
                    <div class="login-clave"><asp:TextBox ID="txtPassword" runat="server" TextMode="Password" CssClass="form-control" autocomplete="current-password" placeholder="Tu contraseña" /><button type="button" data-ver-clave aria-controls="<%= txtPassword.ClientID %>" aria-pressed="false">Mostrar</button></div>
                    <small class="form-text">Usá la contraseña que elegiste al registrarte.</small>
                </div>
                <asp:Label ID="lblErrorIngreso" runat="server" CssClass="login-error" role="alert" />
                <asp:Button ID="btnIngresar" runat="server" Text="Ingresar" CssClass="btn btn-dorado login-ingresar" OnClick="btnIngresar_Click" />
                <p class="login-registro"><a href="<%= Server.HtmlEncode(Aplicación_de_turnos_Barberia.Seguridad.NavegacionBarberia.Url(this, "Recuperacion")) %>">Olvidé mi contraseña</a></p>
                <p class="login-registro">¿Es tu primera visita? Abrí el enlace de registro que te compartió tu barbería.</p>
                <asp:Button ID="btnCancelar" runat="server" Text="Volver al inicio" OnClick="btnVolver_Click" CssClass="login-volver" CausesValidation="false" />
                <asp:Button ID="btnAtras" runat="server" Text="Atrás" OnClick="btnVolver_Click" CausesValidation="false" Visible="false" />
            </asp:Panel>
        </div>
    </div>
</asp:Content>
