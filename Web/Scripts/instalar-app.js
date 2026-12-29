(function () {
    "use strict";

    var aviso = document.getElementById("avisoInstalarApp");
    var dialogo = document.getElementById("ayudaInstalarApp");
    if (!aviso || !dialogo) return;

    var botones = document.querySelectorAll("[data-instalar-app]");
    var instalacionPendiente = null;
    var clavePosponer = "barberup.instalar.pospuesto." + aviso.dataset.local;
    var focoAnterior = null;
    var instalando = false;
    var instalada = false;
    var pospuestoEnPagina = false;
    var modoAplicacion = window.matchMedia("(display-mode: standalone)");
    var modoPantallaCompleta = window.matchMedia("(display-mode: fullscreen)");

    function esAplicacion() {
        return instalada || modoAplicacion.matches || modoPantallaCompleta.matches || navigator.standalone === true;
    }

    function estaPospuesto() {
        if (pospuestoEnPagina) return true;
        try { return Number(localStorage.getItem(clavePosponer) || 0) > Date.now(); }
        catch (error) { return false; }
    }

    function actualizar() {
        var ocultar = esAplicacion();
        botones.forEach(function (boton) { boton.hidden = ocultar; });
        aviso.hidden = ocultar || estaPospuesto() || !window.matchMedia("(max-width: 991px)").matches;
    }

    function mostrarAyuda() {
        var agente = navigator.userAgent || "";
        var esApple = /iPhone|iPad|iPod/i.test(agente) || (navigator.platform === "MacIntel" && navigator.maxTouchPoints > 1);
        var pasos = esApple
            ? ["Abrí este enlace en Safari.", "Tocá Compartir y elegí Agregar a pantalla de inicio.", "Si aparece Abrir como app web, dejalo activado. Tocá Agregar para guardar el ícono."]
            : /Android/i.test(agente)
                ? ["Abrí este enlace en Chrome.", "Tocá el menú de los tres puntos y elegí Agregar a pantalla principal o Instalar aplicación.", "Confirmá para guardar el ícono de tu barbería."]
                : ["Abrí este enlace en el navegador de tu celular.", "En Android, usá el menú de Chrome y elegí Agregar a pantalla principal o Instalar aplicación.", "En iPhone, abrilo en Safari y elegí Compartir → Agregar a pantalla de inicio."];
        var lista = document.getElementById("pasosInstalarApp");
        lista.textContent = "";
        pasos.forEach(function (texto) {
            var paso = document.createElement("li");
            paso.textContent = texto;
            lista.appendChild(paso);
        });
        focoAnterior = document.activeElement;
        if (typeof dialogo.showModal === "function") dialogo.showModal();
        else dialogo.setAttribute("open", "");
        document.getElementById("entendidoInstalarApp").focus();
    }

    function cerrarAyuda() {
        if (typeof dialogo.close === "function") dialogo.close();
        else dialogo.removeAttribute("open");
        if (focoAnterior && focoAnterior.isConnected) focoAnterior.focus();
    }

    window.addEventListener("beforeinstallprompt", function (evento) {
        evento.preventDefault();
        instalacionPendiente = evento;
        actualizar();
    });

    botones.forEach(function (boton) {
        boton.addEventListener("click", function () {
            if (instalando || esAplicacion()) return;
            if (!instalacionPendiente) { mostrarAyuda(); return; }
            var solicitud = instalacionPendiente;
            instalacionPendiente = null;
            instalando = true;
            // El diálogo del navegador se abre únicamente por este clic.
            try {
                var resultado = solicitud.prompt();
                Promise.resolve(resultado).then(function () { return solicitud.userChoice; })
                    .then(function (eleccion) {
                        if (eleccion && eleccion.outcome === "accepted") instalada = true;
                    })
                    .catch(mostrarAyuda)
                    .then(function () { instalando = false; actualizar(); });
            }
            catch (error) { instalando = false; mostrarAyuda(); }
        });
    });

    window.addEventListener("appinstalled", function () {
        instalada = true;
        instalacionPendiente = null;
        actualizar();
        if (dialogo.open) cerrarAyuda();
    });
    document.getElementById("posponerInstalacion").addEventListener("click", function () {
        pospuestoEnPagina = true;
        try { localStorage.setItem(clavePosponer, String(Date.now() + 7 * 24 * 60 * 60 * 1000)); }
        catch (error) { /* El botón del pie sigue disponible sin almacenamiento. */ }
        aviso.hidden = true;
    });
    document.getElementById("cerrarAyudaInstalar").addEventListener("click", cerrarAyuda);
    document.getElementById("entendidoInstalarApp").addEventListener("click", cerrarAyuda);
    dialogo.addEventListener("close", function () {
        if (focoAnterior && focoAnterior.isConnected) focoAnterior.focus();
    });
    window.addEventListener("pageshow", actualizar);
    window.addEventListener("resize", actualizar);
    if (typeof modoAplicacion.addEventListener === "function") modoAplicacion.addEventListener("change", actualizar);
    actualizar();
}());
