<%@ Page Title="Mi cuenta" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="MiCuenta.aspx.cs" Inherits="Aplicación_de_turnos_Barberia.MiCuenta" %>
<asp:Content ID="ContenidoHead" ContentPlaceHolderID="head" runat="server">
    <link href="<%= ResolveUrl("~/Content/mi-cuenta.css") %>?v=<%= System.IO.File.GetLastWriteTimeUtc(Server.MapPath("~/Content/mi-cuenta.css")).Ticks %>" rel="stylesheet" />
</asp:Content>
<asp:Content ID="ContenidoPrincipal" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <div class="cuenta-pagina">
        <div class="cuenta-contenido">
            <asp:Label ID="lblError" runat="server" CssClass="cuenta-error" role="alert" />
            <asp:Label ID="lblConfirmacion" runat="server" CssClass="cuenta-confirmacion" role="status" />
            <asp:Panel ID="pnlCuenta" runat="server" Visible="false">
                <header class="cuenta-bienvenida">
                    <div>
                        <p class="cuenta-contexto">Mi cuenta · <%= NombreBarberia %></p>
                        <h1>Hola, <asp:Label ID="lblNombre" runat="server" /></h1>
                        <p>Consultá tus próximos turnos, revisá tu historial o elegí un servicio para tu próxima visita.</p>
                    </div>
                    <dl class="cuenta-resumen">
                        <div><dt>Próximos turnos</dt><dd><asp:Label ID="lblActivos" runat="server" /></dd></div>
                        <div><dt>Visitas realizadas</dt><dd><asp:Label ID="lblVisitas" runat="server" /></dd></div>
                    </dl>
                </header>

                <p class="cuenta-aviso"><a class="cuenta-enlace" href="<%= Server.HtmlEncode(Aplicación_de_turnos_Barberia.Seguridad.NavegacionBarberia.Url(this, "Avisos")) %>">Configurar avisos de mis turnos</a></p>

                <section class="cuenta-seccion" id="mis-turnos" aria-labelledby="tituloMisTurnos">
                    <div class="cuenta-titulo-seccion">
                        <div><h2 id="tituloMisTurnos">Mis turnos</h2><p>Tus reservas y el historial, en un mismo lugar.</p></div>
                        <div class="cuenta-pestanas" role="group" aria-label="Vista de turnos">
                            <asp:Button ID="btnProximos" runat="server" Text="Próximos" CommandArgument="Proximos"
                                CausesValidation="false" CssClass="cuenta-pestana activa" OnClick="btnCambiarVista_Click" />
                            <asp:Button ID="btnHistorial" runat="server" Text="Historial" CommandArgument="Historial"
                                CausesValidation="false" CssClass="cuenta-pestana" OnClick="btnCambiarVista_Click" />
                        </div>
                    </div>
                    <p class="cuenta-aviso">Para reprogramar o cancelar un turno, comunicate con <%= NombreBarberia %>.
                        <% if (!string.IsNullOrEmpty(BarberiaActual.Telefono)) { %><a href="<%= "tel:+" + Server.HtmlEncode(BarberiaActual.Telefono) %>">+<%= Server.HtmlEncode(BarberiaActual.Telefono) %></a><% } %>
                        <% if (!string.IsNullOrEmpty(BarberiaActual.WhatsApp)) { %><a href="<%= "https://wa.me/" + Server.HtmlEncode(BarberiaActual.WhatsApp) %>" target="_blank" rel="noopener noreferrer">Escribir por WhatsApp</a><% } %>
                    </p>

                    <asp:Panel ID="pnlProximos" runat="server">
                        <div class="cuenta-turnos">
                            <asp:Repeater ID="rptProximos" runat="server">
                                <ItemTemplate>
                                    <article class="cuenta-turno">
                                        <div class="cuenta-turno-cabecera">
                                            <span class="cuenta-estado"><%#: Eval("Estado") %></span>
                                            <span class="cuenta-referencia">Turno #<%#: Eval("Id") %></span>
                                        </div>
                                        <h3><%#: Eval("Servicio") %></h3>
                                        <p class="cuenta-fecha"><%#: Eval("Fecha") %></p>
                                        <p class="cuenta-hora"><%#: Eval("Hora") %> hs</p>
                                        <p>Duración estimada: <%#: Eval("Duracion") %> minutos</p>
                                        <div class="cuenta-barbero">
                                            <asp:Image runat="server" CssClass="cuenta-barbero-foto" Width="56px" Height="56px"
                                                ImageUrl='<%# Eval("FotoBarbero") %>' AlternateText='<%# "Foto de " + Eval("Barbero") %>' />
                                            <div><span>Tu barbero</span><strong><%#: Eval("Barbero") %></strong></div>
                                        </div>
                                    </article>
                                </ItemTemplate>
                            </asp:Repeater>
                        </div>
                        <asp:Panel ID="pnlSinProximos" runat="server" CssClass="cuenta-vacio">
                            <h3>Tu próxima visita empieza acá</h3>
                            <p>Todavía no tenés turnos próximos. Elegí un servicio y encontrá tu horario.</p>
                            <a href="#servicios-disponibles" class="cuenta-boton cuenta-boton-dorado">Elegir servicio</a>
                        </asp:Panel>
                    </asp:Panel>

                    <asp:Panel ID="pnlHistorial" runat="server" Visible="false">
                        <asp:Panel ID="pnlSinHistorial" runat="server" CssClass="cuenta-vacio">
                            <h3>Tu historial todavía está vacío</h3><p>Acá vas a encontrar tus turnos pasados y cancelados.</p>
                        </asp:Panel>
                        <asp:Panel ID="pnlTablaHistorial" runat="server" CssClass="cuenta-tabla-contenedor">
                            <table class="cuenta-tabla">
                                <caption>Turnos pasados y cancelados</caption>
                                <thead><tr><th scope="col">Fecha y hora</th><th scope="col">Servicio</th><th scope="col">Barbero</th><th scope="col">Estado</th><th scope="col">Otra visita</th></tr></thead>
                                <tbody>
                                    <asp:Repeater ID="rptHistorial" runat="server" OnItemCommand="rptServicios_ItemCommand">
                                        <ItemTemplate>
                                            <tr>
                                                <td><%#: Eval("Fecha") %><br /><strong><%#: Eval("Hora") %> hs</strong></td>
                                                <td><%#: Eval("Servicio") %></td>
                                                <td><%#: Eval("Barbero") %></td>
                                                <td><span class="<%#: Eval("EstadoClase") %>"><%#: Eval("Estado") %></span></td>
                                                <td>
                                                    <asp:Button runat="server" Text="Volver a reservar" CssClass="cuenta-repetir" CommandName="Reservar"
                                                        CausesValidation="false" CommandArgument='<%# Eval("ServicioId") %>' Visible='<%# Eval("ServicioActivo") %>' />
                                                    <span runat="server" visible='<%# !(bool)Eval("ServicioActivo") %>'>Servicio no disponible</span>
                                                </td>
                                            </tr>
                                        </ItemTemplate>
                                    </asp:Repeater>
                                </tbody>
                            </table>
                        </asp:Panel>
                    </asp:Panel>
                </section>

                <section class="cuenta-seccion cuenta-servicios-seccion" id="servicios-disponibles" aria-labelledby="tituloServiciosCuenta">
                    <div class="cuenta-titulo-seccion">
                        <div><h2 id="tituloServiciosCuenta">Elegí tu próxima visita</h2><p>Servicios disponibles. Reservá con el barbero y el horario que prefieras.</p></div>
                        <a href="<%= ((Aplicación_de_turnos_Barberia.Site)Master).DestinoServicios %>" class="cuenta-enlace">Ver catálogo</a>
                    </div>
                    <div class="cuenta-servicios">
                        <asp:Repeater ID="rptServicios" runat="server" OnItemCommand="rptServicios_ItemCommand">
                            <ItemTemplate>
                                <article class="cuenta-servicio">
                                    <p class="cuenta-duracion">Duración estimada: <%#: Eval("DuracionMinutos") %> minutos</p>
                                    <h3><%#: Eval("Nombre") %></h3>
                                    <p class="cuenta-precio"><%#: Eval("Precio") %></p>
                                    <asp:Button runat="server" Text="Elegir servicio" CssClass="cuenta-boton cuenta-boton-dorado"
                                        CausesValidation="false" CommandName="Reservar" CommandArgument='<%# Eval("Id") %>' />
                                </article>
                            </ItemTemplate>
                        </asp:Repeater>
                    </div>
                    <asp:Panel ID="pnlSinServicios" runat="server" CssClass="cuenta-vacio">
                        <p>No hay servicios disponibles para reservar en este momento. Consultá con Recepción.</p>
                    </asp:Panel>
                </section>
            </asp:Panel>
        </div>
    </div>
</asp:Content>
