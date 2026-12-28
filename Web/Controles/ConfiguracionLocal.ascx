<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="ConfiguracionLocal.ascx.cs" Inherits="Aplicación_de_turnos_Barberia.Controles.ConfiguracionLocal" %>
<section class="local-configuracion" aria-labelledby="tituloConfiguracionLocal">
    <header class="local-configuracion-cabecera"><h1 id="tituloConfiguracionLocal">Datos de tu barbería</h1><p>Así te van a encontrar tus clientes.</p></header>
    <asp:HiddenField ID="hfTokenLocal" runat="server" />
    <asp:Label ID="lblMensajeLocal" runat="server" CssClass="local-mensaje" role="status" />
    <fieldset><legend>Nombre y contacto</legend>
        <div class="local-campo"><asp:Label runat="server" AssociatedControlID="txtNombreLocal" Text="Nombre de la barbería" /><asp:TextBox ID="txtNombreLocal" runat="server" MaxLength="100" autocomplete="organization" /><small>Se muestra en el inicio, en tus reservas y en los recordatorios.</small></div>
        <div class="local-campo"><asp:Label runat="server" AssociatedControlID="ddlPaisTelefono" Text="País del teléfono de contacto" /><asp:DropDownList ID="ddlPaisTelefono" runat="server" /></div>
        <div class="local-campo"><asp:Label runat="server" AssociatedControlID="txtTelefonoLocal" Text="Teléfono de contacto" /><asp:TextBox ID="txtTelefonoLocal" runat="server" TextMode="Phone" MaxLength="40" autocomplete="tel-national" placeholder="Código de área y número" /><small>Para Argentina, sin el 0 inicial ni el 15. Dejalo vacío si no querés publicarlo.</small></div>
        <div class="local-campo"><asp:Label runat="server" AssociatedControlID="ddlPaisWhatsAppLocal" Text="País del WhatsApp" /><asp:DropDownList ID="ddlPaisWhatsAppLocal" runat="server" /></div>
        <div class="local-campo"><asp:Label runat="server" AssociatedControlID="txtWhatsAppLocal" Text="WhatsApp de la barbería" /><asp:TextBox ID="txtWhatsAppLocal" runat="server" TextMode="Phone" MaxLength="40" autocomplete="off" placeholder="Código de área y número" /><small>El botón WhatsApp de tu página abrirá una conversación con este número.</small></div>
        <div class="local-campo"><asp:Label runat="server" AssociatedControlID="txtInstagramLocal" Text="Instagram" /><asp:TextBox ID="txtInstagramLocal" runat="server" MaxLength="120" autocomplete="off" placeholder="@tu_barberia" /><small>Podés pegar el usuario o el enlace a tu perfil.</small></div>
    </fieldset>
    <fieldset><legend>Días y horarios de atención</legend>
        <p>Estos horarios se muestran a tus clientes y determinan los turnos disponibles.</p>
        <asp:CheckBoxList ID="chkDiasLocal" runat="server" CssClass="local-dias" RepeatLayout="Flow" />
        <div class="local-horas"><div class="local-campo"><asp:Label runat="server" AssociatedControlID="txtAperturaLocal" Text="Apertura" /><asp:TextBox ID="txtAperturaLocal" runat="server" TextMode="Time" step="1800" /></div>
        <div class="local-campo"><asp:Label runat="server" AssociatedControlID="txtCierreLocal" Text="Cierre" /><asp:TextBox ID="txtCierreLocal" runat="server" TextMode="Time" step="1800" /></div></div>
        <small>El mismo horario se aplica a los días elegidos. Los turnos ya confirmados se conservan si cambiás tu horario.</small>
    </fieldset>
    <asp:Button ID="btnGuardarLocal" runat="server" Text="Guardar cambios" CssClass="btn btn-dorado" OnClick="btnGuardarLocal_Click" />
</section>
