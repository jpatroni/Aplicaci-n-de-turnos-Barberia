<%@ Page Title="Inicio" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Default.aspx.cs" Inherits="Aplicación_de_turnos_Barberia.WebForm1" %>
<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="<%= ResolveUrl("~/Content/inicio.css") %>?v=<%= System.IO.File.GetLastWriteTimeUtc(Server.MapPath("~/Content/inicio.css")).Ticks %>" rel="stylesheet" />
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <div class="container inicio-pagina">
        <header class="inicio-bienvenida">
            <div><h1><%= NombreBarberia %></h1><p><%: Saludo %> Elegí tu próximo turno.</p></div>
            <span class="inicio-horario"><svg class="icono" aria-hidden="true"><use href="#icon-reloj" /></svg> <%= Server.HtmlEncode(BarberiaActual.Horario.Descripcion) %></span>
        </header>
        <asp:Label ID="lblAvisoInicio" runat="server" CssClass="inicio-aviso" role="status" />

            <section class="inicio-reserva" aria-labelledby="tituloReservaInicio">
                <div class="inicio-reserva-texto">
                    <h2 id="tituloReservaInicio">Un buen corte.<br />Un momento para vos.</h2>
                    <p>Tu servicio, tu barbero y un horario que te quede bien.</p>
                    <a class="btn btn-dorado inicio-accion" href="<%= ((Aplicación_de_turnos_Barberia.Site)Master).DestinoReserva %>">
                        <svg class="icono" aria-hidden="true"><use href="#icon-calendario" /></svg>
                        Reservar turno
                        <svg class="icono inicio-flecha" aria-hidden="true"><use href="#icon-flecha" /></svg>
                    </a>
                </div>
                <img class="inicio-emblema" src="<%= ResolveUrl("~/Imagenes/barberup-intro-poster.jpg") %>" alt="Emblema de BarberUP" width="250" height="250" />
            </section>

        <section class="inicio-seccion inicio-servicios-seccion" aria-labelledby="tituloServiciosInicio">
            <div class="inicio-seccion-cabecera"><div><h2 id="tituloServiciosInicio">Nuestros servicios</h2><p>Encontrá el cuidado que va con vos.</p></div><a class="inicio-enlace" href="<%= ((Aplicación_de_turnos_Barberia.Site)Master).DestinoServicios %>">Ver todos <svg class="icono" aria-hidden="true"><use href="#icon-flecha" /></svg></a></div>
            <div class="inicio-servicios">
                <asp:Repeater ID="rptInicioServicios" runat="server" OnItemCommand="rptInicioServicios_ItemCommand">
                    <ItemTemplate>
                        <article class="inicio-servicio">
                            <div class="inicio-servicio-imagen"><img src='<%# ObtenerImagenServicio(Eval("Nombre")) %>' alt="" width="160" height="190" loading="lazy" /><span class="inicio-servicio-icono"><svg class="icono" aria-hidden="true"><use href='<%# ObtenerIconoServicio(Eval("Nombre")) %>' /></svg></span></div>
                            <div class="inicio-servicio-contenido"><h3><%#: Eval("Nombre") %></h3><p class="inicio-servicio-duracion">Duración estimada: <%#: Eval("DuracionMinutos") %> min</p><p class="inicio-servicio-precio"><%#: FormatearPrecio(Eval("Precio")) %></p><asp:Button runat="server" Text="Elegir servicio" CssClass="inicio-elegir-servicio" CausesValidation="false" CommandName="Reservar" CommandArgument='<%# Eval("Id") %>' /></div>
                        </article>
                    </ItemTemplate>
                </asp:Repeater>
            </div>
            <asp:Panel ID="pnlSinServiciosInicio" runat="server" Visible="false" CssClass="inicio-vacio"><p>Los servicios estarán disponibles pronto. Consultá con Recepción para tu próxima visita.</p></asp:Panel>
        </section>

        <section class="inicio-seccion" id="equipo" aria-labelledby="tituloEquipoInicio">
            <div class="inicio-seccion-cabecera"><div><h2 id="tituloEquipoInicio">Elegí tu barbero</h2><p>Conocé a quienes cuidan tu estilo.</p></div><span class="inicio-equipo-nota"><svg class="icono" aria-hidden="true"><use href="#icon-tijera" /></svg> El oficio está en los detalles</span></div>
            <div class="inicio-barberos">
                <asp:Repeater ID="rptBarberos" runat="server">
                    <ItemTemplate>
                        <article class="inicio-barbero">
                            <img src='<%# ObtenerFotoLocal(Eval("FotoUrl")) %>' data-fallback='<%# ResolveUrl("~/Imagenes/Barberos/sin-foto.png") %>' onerror="this.onerror=null;this.src=this.dataset.fallback;" alt='<%#: "Foto de " + Eval("Nombre") + " " + Eval("Apellido") %>' loading="lazy" width="92" height="92" />
                            <h3><%#: Eval("Nombre") %> <%#: Eval("Apellido") %></h3>
                            <p><%#: Eval("Especialidad") %></p>
                            <a class="inicio-barbero-enlace" href='<%# UrlReservaBarbero(Eval("Id")) %>'>Ver horarios <svg class="icono" aria-hidden="true"><use href="#icon-flecha" /></svg></a>
                        </article>
                    </ItemTemplate>
                </asp:Repeater>
            </div>
            <asp:Panel ID="pnlSinBarberosInicio" runat="server" Visible="false" CssClass="inicio-vacio"><p>Estamos preparando la agenda del equipo. Volvé a consultar en unos instantes.</p></asp:Panel>
        </section>

            <aside class="inicio-proxima" aria-labelledby="tituloProximaVisita">
                <div class="inicio-proxima-titulo"><svg class="icono" aria-hidden="true"><use href="#icon-calendario" /></svg><h2 id="tituloProximaVisita">Tu próxima visita</h2></div>
                <asp:Panel ID="pnlProximoTurno" runat="server" Visible="false">
                    <span class="inicio-confirmado">Confirmado</span>
                    <h3><asp:Literal ID="litProximoServicio" runat="server" Mode="Encode" /></h3>
                    <p class="inicio-proxima-fecha"><asp:Literal ID="litProximaFecha" runat="server" Mode="Encode" /></p>
                    <p class="inicio-proxima-hora"><asp:Literal ID="litProximaHora" runat="server" Mode="Encode" /> <span>hs</span></p>
                    <p class="inicio-proxima-barbero">Con <asp:Literal ID="litProximoBarbero" runat="server" Mode="Encode" /></p>
                    <a class="inicio-enlace" href="<%= ((Aplicación_de_turnos_Barberia.Site)Master).DestinoCuenta + "#mis-turnos" %>">Ver mis turnos <svg class="icono" aria-hidden="true"><use href="#icon-flecha" /></svg></a>
                </asp:Panel>
                <asp:Panel ID="pnlSinTurno" runat="server" CssClass="inicio-sin-turno">
                    <p class="inicio-proxima-vacio-titulo">Hacete un lugar en la agenda.</p>
                    <p>Desde tu cuenta podés consultar tus reservas y el historial de tus visitas.</p>
                    <a class="inicio-enlace" href="<%= UrlCuenta %>">Ir a mi cuenta <svg class="icono" aria-hidden="true"><use href="#icon-flecha" /></svg></a>
                </asp:Panel>
            </aside>

        <% if (!string.IsNullOrEmpty(BarberiaActual.Telefono) || !string.IsNullOrEmpty(BarberiaActual.WhatsApp)) { %>
        <section class="inicio-ayuda"><svg class="icono" aria-hidden="true"><use href="#icon-telefono" /></svg><div><h2>¿Necesitás cambiar tu turno?</h2><p>Contactate con <%= NombreBarberia %> para cancelaciones y reprogramaciones.</p></div><% if (!string.IsNullOrEmpty(BarberiaActual.Telefono)) { %><a href="<%= "tel:+" + Server.HtmlEncode(BarberiaActual.Telefono) %>">+<%= Server.HtmlEncode(BarberiaActual.Telefono) %></a><% } else { %><a href="<%= "https://wa.me/" + Server.HtmlEncode(BarberiaActual.WhatsApp) %>" target="_blank" rel="noopener noreferrer">Escribir por WhatsApp</a><% } %></section>
        <% } %>
    </div>
</asp:Content>
