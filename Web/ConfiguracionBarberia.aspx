<%@ Page Title="Configuración de tu barbería" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="ConfiguracionBarberia.aspx.cs" Inherits="Aplicación_de_turnos_Barberia.ConfiguracionBarberia" %>
<%@ Register Src="~/Controles/ConfiguracionLocal.ascx" TagPrefix="local" TagName="Configuracion" %>
<asp:Content ID="Cabecera" ContentPlaceHolderID="head" runat="server"><link href="<%= ResolveUrl("~/Content/configuracion-local.css") %>" rel="stylesheet" /></asp:Content>
<asp:Content ID="Contenido" ContentPlaceHolderID="ContentPlaceHolder1" runat="server"><div class="container local-pagina"><a class="local-volver" href="<%= ResolveUrl("~/Administracion.aspx") %>">Volver a Administración</a><local:Configuracion ID="formularioLocal" runat="server" /></div></asp:Content>
