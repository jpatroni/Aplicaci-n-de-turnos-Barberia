<%@ Page Title="Servicios" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Servicios.aspx.cs" Inherits="Aplicación_de_turnos_Barberia.Servicios" %>
<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="<%= ResolveUrl("~/Content/servicios.css") %>?v=<%= System.IO.File.GetLastWriteTimeUtc(Server.MapPath("~/Content/servicios.css")).Ticks %>" rel="stylesheet" />
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <div class="container servicios-pagina">
        <header class="servicios-cabecera"><div><h1>Nuestros servicios</h1><p>Un corte, un retoque o un cambio de look. Elegí tu próxima visita.</p></div><a class="btn btn-borde" href="<%= ((Aplicación_de_turnos_Barberia.Site)Master).DestinoTurnos %>">Consultar turnos</a></header>
        <div class="servicios-lista">
            <asp:Repeater ID="rptServicios" runat="server" OnItemCommand="rptServicios_ItemCommand">
                <ItemTemplate>
                    <article class="servicio-tarjeta">
                        <div class="servicio-imagen-contenedor"><asp:Image ID="imgServicio" runat="server" CssClass="servicio-foto" ImageUrl='<%# ObtenerImagenServicio(Convert.ToString(Eval("Nombre"))) %>' AlternateText='<%# Convert.ToString(Eval("Nombre")) %>' /><span class="servicio-foto-detalle"><svg class="icono" aria-hidden="true"><use href="#icon-tijera" /></svg> BarberUP</span></div>
                        <div class="servicio-contenido">
                            <span class="servicio-duracion"><svg class="icono" aria-hidden="true"><use href="#icon-reloj" /></svg> Duración estimada: <%#: Eval("DuracionMinutos") %> minutos</span>
                            <h2><%#: Eval("Nombre") %></h2>
                            <div class="servicio-pie"><p class="servicio-precio"><%#: Eval("Precio", "{0:C0}") %></p><asp:Button ID="btnElegirServicio" runat="server" Text="Elegir servicio" CssClass="btn btn-dorado" CausesValidation="false" CommandName="SeleccionarServicio" CommandArgument='<%# Eval("Id") %>' /></div>
                        </div>
                    </article>
                </ItemTemplate>
            </asp:Repeater>
        </div>
        <p class="servicios-ayuda">La duración es estimada. En la reserva vas a poder elegir barbero, día y horario disponible.</p>
    </div>
</asp:Content>
