<%@ Page Title="Reservar Turno" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="ReservarTurno.aspx.cs" Inherits="Aplicación_de_turnos_Barberia.ReservarTurno" UnobtrusiveValidationMode="None" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="<%= ResolveUrl("~/Content/reservarTurno.css") %>?v=<%= System.IO.File.GetLastWriteTimeUtc(Server.MapPath("~/Content/reservarTurno.css")).Ticks %>" rel="stylesheet" />
    <script src="<%= ResolveUrl("~/Scripts/buscador-clientes.js") %>?v=<%= System.IO.File.GetLastWriteTimeUtc(Server.MapPath("~/Scripts/buscador-clientes.js")).Ticks %>" defer></script>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <div class="reservar-pagina">
        <asp:Panel runat="server" CssClass="reservar-formulario" DefaultButton="btnConsultarHorarios">
            <h1>Reservar turno</h1>
            <p class="reservar-descripcion">
                Seleccioná tu servicio, barbero y horario de preferencia.
            </p>

            <asp:Panel ID="pnlClienteRecepcion" runat="server" Visible="false" CssClass="reservar-campo">
                <div id="buscadorClientes" class="buscador-clientes"
                    data-url="<%= ResolveUrl("~/ReservarTurno.aspx/BuscarClientes") %>">
                <asp:Label runat="server" AssociatedControlID="txtBuscarClienteReserva" Text="Buscar cliente" />
                <asp:TextBox ID="txtBuscarClienteReserva" runat="server" CssClass="form-control"
                    ClientIDMode="Static" MaxLength="100" placeholder="Escribí nombre, apellido o teléfono"
                    autocomplete="off" role="combobox" aria-autocomplete="list"
                    aria-controls="sugerenciasClientes" aria-expanded="false" />
                <asp:HiddenField ID="hfClienteReservaId" runat="server" ClientIDMode="Static" />
                <div id="sugerenciasClientes" class="clientes-sugerencias" role="listbox" aria-label="Clientes encontrados" hidden></div>
                <asp:Button ID="btnSeleccionarClienteReserva" runat="server" ClientIDMode="Static"
                    Text="Seleccionar cliente" CausesValidation="false" CssClass="cliente-seleccion-postback"
                    OnClick="btnSeleccionarClienteReserva_Click" />
                </div>
                <asp:Label ID="lblResultadoClientes" runat="server" ClientIDMode="Static" CssClass="reservar-ayuda"
                    role="status" aria-live="polite" />
                <small class="reservar-ayuda">Reserva recibida por teléfono, WhatsApp o en el local.
                    Si el cliente no figura, creá su ficha desde Recepción.</small>
            </asp:Panel>

            <div class="reservar-campo">
                <asp:Label ID="lblServicio" runat="server"
                    AssociatedControlID="ddlServicio" Text="Servicio" />
                <asp:DropDownList ID="ddlServicio" runat="server"
                    CssClass="form-control" AutoPostBack="true"
                    OnSelectedIndexChanged="SeleccionReserva_Changed" />
                <asp:RequiredFieldValidator runat="server" ControlToValidate="ddlServicio"
                    ValidationGroup="Reserva" InitialValue="" Display="Dynamic"
                    ErrorMessage="Seleccioná un servicio." CssClass="reservar-error" />
            </div>

            <div class="reservar-campo">
                <asp:Label ID="lBarbero" runat="server"
                    AssociatedControlID="ddlBarbero" Text="Barbero" />
                <asp:DropDownList ID="ddlBarbero" runat="server"
                    CssClass="form-control" AutoPostBack="true"
                    OnSelectedIndexChanged="SeleccionReserva_Changed" />
                <asp:RequiredFieldValidator runat="server" ControlToValidate="ddlBarbero"
                    ValidationGroup="Reserva" InitialValue="" Display="Dynamic"
                    ErrorMessage="Seleccioná un barbero." CssClass="reservar-error" />
            </div>

            <div class="reservar-campo">
                <asp:Label ID="lblFecha" runat="server"
                    AssociatedControlID="txtFecha" Text="Fecha" />
                <asp:TextBox ID="txtFecha" runat="server" TextMode="Date"
                    CssClass="form-control" AutoPostBack="true"
                    OnTextChanged="SeleccionReserva_Changed" />
                <asp:RequiredFieldValidator runat="server" ControlToValidate="txtFecha"
                    ValidationGroup="Reserva" Display="Dynamic"
                    ErrorMessage="Ingresá una fecha." CssClass="reservar-error" />
                <small class="reservar-ayuda"><%= Server.HtmlEncode(BarberiaActual.Horario.Descripcion) %>. Turnos cada media hora.</small>
            </div>

            <div class="reservar-campo">
                <asp:Label ID="lblHorario" runat="server"
                    AssociatedControlID="ddlHorario" Text="Horario" />
                <asp:DropDownList ID="ddlHorario" runat="server"
                    CssClass="form-control" Enabled="false">
                    <asp:ListItem Value="">Seleccioná un horario disponible</asp:ListItem>
                </asp:DropDownList>
                <asp:RequiredFieldValidator runat="server" ControlToValidate="ddlHorario"
                    ValidationGroup="Reserva" InitialValue="" Display="Dynamic"
                    ErrorMessage="Seleccioná un horario disponible." CssClass="reservar-error" />
                <asp:Button ID="btnConsultarHorarios" runat="server"
                    Text="Ver horarios disponibles" CssClass="btn btn-volver mt-3"
                    CausesValidation="false" OnClick="btnConsultarHorarios_Click" />
            </div>

            <asp:Label ID="lblMensaje" runat="server"
                CssClass="reservar-mensaje" role="status" aria-live="polite" />

            <div class="reservar-botones">
                <asp:Button ID="btnConfirmarTurno" runat="server"
                    Text="Confirmar turno" CssClass="btn btn-confirmar"
                    Enabled="false" ValidationGroup="Reserva"
                    OnClick="btnConfirmarTurno_Click" />
                <asp:HyperLink ID="lnkVolver" runat="server" NavigateUrl="~/Servicios.aspx"
                    CssClass="btn btn-volver" Text="Volver a servicios" />
            </div>
        </asp:Panel>
    </div>
</asp:Content>
