<%@ Page Title="TotalManager · BarberUP" Language="C#" AutoEventWireup="true" CodeBehind="TotalManager.aspx.cs" Inherits="Aplicación_de_turnos_Barberia.TotalManager" %>
<!DOCTYPE html>
<html lang="es">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>TotalManager · BarberUP</title>
    <link href="<%= ResolveUrl("~/Content/estilos.css") %>" rel="stylesheet" />
    <link href="<%= ResolveUrl("~/Content/total-manager.css") %>" rel="stylesheet" />
</head>
<body>
    <a class="saltar-contenido" href="#contenido">Ir al contenido</a>
    <form id="formTotalManager" runat="server">
        <header class="tm-cabecera"><a class="tm-marca" href="<%= ResolveUrl("~/TotalManager.aspx") %>">BarberUP <span>TotalManager</span></a>
            <asp:Button ID="btnSalir" runat="server" Text="Cerrar sesión" OnClick="btnSalir_Click" CssClass="tm-boton tm-secundario" CausesValidation="false" />
        </header>
        <main class="tm-contenido" id="contenido">
            <div class="tm-titulo"><div><h1>Tus barberías.</h1><p>Creá un local y entregá sus accesos.</p></div><a class="tm-boton tm-principal" href="#nuevo-local">Agregar barbería</a></div>
            <asp:Label ID="lblMensaje" runat="server" CssClass="tm-mensaje" role="status" />
            <p id="estadoCopia" class="tm-copia" role="status"></p>
            <div class="tm-distribucion">
                <section class="tm-locales" aria-labelledby="tituloLocales"><div class="tm-seccion"><h2 id="tituloLocales">Locales registrados</h2><asp:Label ID="lblRecuento" runat="server" /></div>
                    <asp:Panel ID="pnlVacio" runat="server" Visible="false" CssClass="tm-vacio">Todavía no creaste una barbería. Completá el formulario para comenzar.</asp:Panel>
                    <asp:Repeater ID="rptLocales" runat="server" OnItemCommand="rptLocales_ItemCommand">
                        <ItemTemplate><article class="tm-local"><div class="tm-local-cabecera"><div class="tm-local-datos"><span class='<%# (bool)Eval("Activo") ? "tm-estado tm-activo" : "tm-estado" %>'><%# (bool)Eval("Activo") ? "Activo" : "Pausado" %></span>
                            <h3><%#: Eval("Nombre") %></h3><span class="tm-ruta"><%#: "/b/" + Eval("Slug") %></span><button class="tm-copiar" type="button" data-enlace='<%# Server.HtmlEncode(UrlLocal(Eval("Slug"))) %>'>Copiar enlace</button></div>
                            <asp:Button runat="server" ID="btnEstado" CssClass="tm-boton tm-secundario" Text='<%# (bool)Eval("Activo") ? "Pausar local" : "Reactivar local" %>' CommandName='<%# (bool)Eval("Activo") ? "Pausar" : "Reactivar" %>' CommandArgument='<%# Eval("Id") %>' CausesValidation="false" />
                        </div><a class="tm-boton tm-secundario" href='<%# ResolveUrl("~/ConfigurarLocal.aspx?local=") + Eval("Id") %>'>Configurar barbería</a><details class="tm-detalle"><summary>Ver datos y cuentas del local</summary>
                            <dl class="tm-cantidades"><div><dt>Clientes</dt><dd><%#: Eval("Clientes") %></dd></div><div><dt>Barberos</dt><dd><%#: Eval("Barberos") %></dd></div><div><dt>Servicios</dt><dd><%#: Eval("Servicios") %></dd></div><div><dt>Turnos</dt><dd><%#: Eval("Turnos") %></dd></div></dl>
                            <h4>Cuentas del equipo</h4>
                            <asp:Repeater ID="rptCuentasEquipo" runat="server" DataSource='<%# Eval("Cuentas") %>' OnItemCommand="rptCuentasEquipo_ItemCommand">
                                <ItemTemplate><div class="tm-cuenta-equipo"><span><%#: NombrePerfil(Eval("Perfil")) %></span><strong><%#: Eval("Email") %></strong>
                                    <asp:Button ID="btnRestablecerCuenta" runat="server" Text="Enviar restablecimiento" CssClass="tm-boton tm-secundario" CommandName="Restablecer" CommandArgument='<%# Eval("BarberiaId") + ":" + Eval("Id") %>' Visible='<%# CorreoDisponible %>' CausesValidation="false" />
                                </div></ItemTemplate>
                            </asp:Repeater>
                            <p class="tm-sin-cuentas" <%# ((System.Collections.ICollection)Eval("Cuentas")).Count == 0 ? "" : "hidden" %>>Este local todavía no tiene cuentas de Administración o Recepción.</p>
                        </details>
                        </article></ItemTemplate>
                    </asp:Repeater>
                    <p class="tm-nota">Pausar un local bloquea sus accesos y reservas. Sus datos se conservan para reactivarlo.</p>
                    <p class="tm-nota" <%= CorreoDisponible ? "hidden" : "" %>>El envío de recuperaciones por correo está pendiente de configuración.</p>
                </section>
                <section class="tm-alta" id="nuevo-local" aria-labelledby="tituloAlta"><h2 id="tituloAlta">Nueva barbería</h2>
                    <fieldset><legend>El local</legend>
                        <asp:Label runat="server" AssociatedControlID="txtNombre" Text="Nombre de la barbería" /><asp:TextBox ID="txtNombre" runat="server" MaxLength="100" autocomplete="organization" />
                        <asp:Label runat="server" AssociatedControlID="txtSlug" Text="Enlace del local" /><div class="tm-enlace"><span>/b/</span><asp:TextBox ID="txtSlug" runat="server" MaxLength="80" autocomplete="off" autocapitalize="none" spellcheck="false" aria-describedby="ayudaEnlace" /></div>
                        <small id="ayudaEnlace">Por ejemplo, estudio-norte. Usá minúsculas, números y guiones.</small>
                    </fieldset>
                    <fieldset><legend>Administración</legend>
                        <asp:Label runat="server" AssociatedControlID="txtEmailAdmin" Text="Correo de acceso" /><asp:TextBox ID="txtEmailAdmin" runat="server" TextMode="Email" MaxLength="254" autocomplete="off" />
                        <asp:Label runat="server" AssociatedControlID="txtClaveAdmin" Text="Contraseña inicial" /><asp:TextBox ID="txtClaveAdmin" runat="server" TextMode="Password" MaxLength="128" autocomplete="new-password" aria-describedby="ayudaClave" />
                        <small id="ayudaClave">Entre 8 y 128 caracteres. Compartila con el dueño del local por un medio privado.</small>
                        <asp:Label runat="server" AssociatedControlID="txtConfirmarAdmin" Text="Repetí la contraseña" /><asp:TextBox ID="txtConfirmarAdmin" runat="server" TextMode="Password" MaxLength="128" autocomplete="new-password" />
                    </fieldset>
                    <details class="tm-recepcion"><summary>Agregar Recepción (opcional)</summary><fieldset><legend class="tm-solo-lectores">Cuenta de Recepción</legend>
                        <asp:Label runat="server" AssociatedControlID="txtEmailRecepcion" Text="Correo de Recepción" /><asp:TextBox ID="txtEmailRecepcion" runat="server" TextMode="Email" MaxLength="254" autocomplete="off" />
                        <asp:Label runat="server" AssociatedControlID="txtClaveRecepcion" Text="Contraseña inicial" /><asp:TextBox ID="txtClaveRecepcion" runat="server" TextMode="Password" MaxLength="128" autocomplete="new-password" />
                        <asp:Label runat="server" AssociatedControlID="txtConfirmarRecepcion" Text="Repetí la contraseña" /><asp:TextBox ID="txtConfirmarRecepcion" runat="server" TextMode="Password" MaxLength="128" autocomplete="new-password" />
                    </fieldset></details>
                    <asp:Button ID="btnCrear" runat="server" Text="Crear local y accesos" CssClass="tm-boton tm-principal tm-crear" OnClick="btnCrear_Click" />
                </section>
            </div>
        </main>
    </form>
    <script src="<%= ResolveUrl("~/Scripts/total-manager.js") %>" defer></script>
</body>
</html>
