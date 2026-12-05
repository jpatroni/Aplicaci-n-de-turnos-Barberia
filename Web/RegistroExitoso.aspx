<%@ Page Title="" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="RegistroExitoso.aspx.cs" Inherits="Aplicación_de_turnos_Barberia.RegistroExitoso" %>
<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <div class="container py-5">
        <h1>Tu cuenta está lista</h1>
        <p>Ingresá con tu correo y contraseña para ver tus turnos y reservar tu próxima visita.</p>
        <asp:HyperLink runat="server" NavigateUrl="~/Ingresar.aspx" Text="Iniciar sesión" CssClass="btn btn-dorado" />
    </div>
</asp:Content>
