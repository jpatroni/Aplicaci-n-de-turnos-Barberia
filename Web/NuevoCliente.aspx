<%@ Page Title="Nuevo cliente" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="NuevoCliente.aspx.cs" Inherits="Aplicación_de_turnos_Barberia.NuevoCliente" UnobtrusiveValidationMode="None" %>

<asp:Content ID="ContenidoHead" ContentPlaceHolderID="head" runat="server">
    <link href="<%= ResolveUrl("~/Content/reservarTurno.css") %>" rel="stylesheet" />
    <link href="<%= ResolveUrl("~/Content/nuevo-cliente.css") %>" rel="stylesheet" />
</asp:Content>

<asp:Content ID="ContenidoPrincipal" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <main class="reservar-pagina nuevo-cliente-pagina">
        <asp:Panel runat="server" CssClass="reservar-formulario nuevo-cliente-formulario" DefaultButton="btnGuardarCliente">
            <h1>Nuevo cliente</h1>
            <p class="reservar-descripcion">Completá sus datos y creá su cuenta de cliente. Después vas a poder darle un turno.</p>

            <div class="nuevo-cliente-campos">
                <div class="reservar-campo">
                    <asp:Label runat="server" AssociatedControlID="txtNombre" Text="Nombre" />
                    <asp:TextBox ID="txtNombre" runat="server" CssClass="form-control" MaxLength="100" autocomplete="given-name" />
                    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtNombre" ValidationGroup="NuevaFicha"
                        ErrorMessage="Ingresá el nombre." CssClass="reservar-error" Display="Dynamic" />
                </div>
                <div class="reservar-campo">
                    <asp:Label runat="server" AssociatedControlID="txtApellido" Text="Apellido" />
                    <asp:TextBox ID="txtApellido" runat="server" CssClass="form-control" MaxLength="100" autocomplete="family-name" />
                    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtApellido" ValidationGroup="NuevaFicha"
                        ErrorMessage="Ingresá el apellido." CssClass="reservar-error" Display="Dynamic" />
                </div>
                <div class="reservar-campo">
                    <asp:Label runat="server" AssociatedControlID="txtTelefono" Text="Teléfono" />
                    <asp:TextBox ID="txtTelefono" runat="server" CssClass="form-control" MaxLength="30" TextMode="Phone" autocomplete="tel" />
                    <small class="reservar-ayuda">Número de contacto, con código de área.</small>
                    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtTelefono" ValidationGroup="NuevaFicha"
                        ErrorMessage="Ingresá el teléfono." CssClass="reservar-error" Display="Dynamic" />
                </div>
                <div class="reservar-campo">
                    <asp:Label runat="server" AssociatedControlID="txtEmail" Text="Correo electrónico" />
                    <asp:TextBox ID="txtEmail" runat="server" CssClass="form-control" MaxLength="254" TextMode="Email" autocomplete="email" />
                    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtEmail" ValidationGroup="NuevaFicha"
                        ErrorMessage="Ingresá el correo electrónico." CssClass="reservar-error" Display="Dynamic" />
                </div>
                <div class="reservar-campo">
                    <asp:Label runat="server" AssociatedControlID="txtPassword" Text="Contraseña del cliente" />
                    <asp:TextBox ID="txtPassword" runat="server" CssClass="form-control" MaxLength="128"
                        TextMode="Password" autocomplete="new-password" />
                    <small class="reservar-ayuda">Entre 8 y 128 caracteres. Acordala con el cliente para que pueda ingresar.</small>
                    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtPassword" ValidationGroup="NuevaFicha"
                        ErrorMessage="Ingresá una contraseña para la cuenta." CssClass="reservar-error" Display="Dynamic" />
                </div>
                <div class="reservar-campo">
                    <asp:Label runat="server" AssociatedControlID="txtConfirmarPassword" Text="Confirmar contraseña" />
                    <asp:TextBox ID="txtConfirmarPassword" runat="server" CssClass="form-control" MaxLength="128"
                        TextMode="Password" autocomplete="new-password" />
                    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtConfirmarPassword" ValidationGroup="NuevaFicha"
                        ErrorMessage="Repetí la contraseña." CssClass="reservar-error" Display="Dynamic" />
                    <asp:CompareValidator runat="server" ControlToValidate="txtConfirmarPassword" ControlToCompare="txtPassword"
                        ValidationGroup="NuevaFicha" ErrorMessage="Las contraseñas no coinciden." CssClass="reservar-error" Display="Dynamic" />
                </div>
            </div>

            <p class="nuevo-cliente-aclaracion">El cliente podrá iniciar sesión con su correo y esta contraseña.
                Tu sesión de Recepción seguirá abierta.</p>
            <asp:Label ID="lblMensaje" runat="server" CssClass="reservar-mensaje reservar-error" role="alert" />
            <div class="reservar-botones">
                <asp:Button ID="btnGuardarCliente" runat="server" Text="Crear cuenta y dar turno" CssClass="btn btn-confirmar"
                    ValidationGroup="NuevaFicha" OnClick="btnGuardarCliente_Click" />
                <asp:HyperLink runat="server" NavigateUrl="~/Recepcion.aspx" Text="Volver a Recepción" CssClass="btn btn-volver" />
            </div>
        </asp:Panel>
    </main>
</asp:Content>
