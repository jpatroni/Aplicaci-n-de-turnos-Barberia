(function () {
    "use strict";

    function marcarNavegacion() {
        var pagina = document.body.dataset.pagina || "default.aspx";
        document.querySelectorAll("[data-navegacion]").forEach(function (enlace) {
            if (enlace.dataset.navegacion.split(",").indexOf(pagina) !== -1) {
                enlace.classList.add("esta-activo");
                enlace.setAttribute("aria-current", "page");
            }
        });
    }

    function prepararTablas() {
        document.querySelectorAll("main table.table").forEach(function (tabla) {
            if (tabla.parentElement.classList.contains("tabla-desplazable") ||
                tabla.parentElement.classList.contains("table-responsive")) return;
            var contenedor = document.createElement("div");
            contenedor.className = "tabla-desplazable";
            contenedor.setAttribute("role", "region");
            contenedor.setAttribute("aria-label", "Tabla de " + (document.querySelector("main h1") || document.querySelector("main h2") || { textContent: "datos" }).textContent);
            contenedor.tabIndex = 0;
            tabla.parentNode.insertBefore(contenedor, tabla);
            contenedor.appendChild(tabla);
        });
    }

    function prepararContrasenas() {
        document.querySelectorAll("[data-ver-clave]").forEach(function (boton) {
            boton.addEventListener("click", function () {
                var campo = document.getElementById(boton.getAttribute("aria-controls"));
                if (!campo) return;
                var mostrar = campo.type === "password";
                campo.type = mostrar ? "text" : "password";
                boton.textContent = mostrar ? "Ocultar" : "Mostrar";
                boton.setAttribute("aria-pressed", String(mostrar));
            });
        });
    }

    function prepararBienvenida() {
        var modal = document.getElementById("bienvenidaMarca");
        var video = document.getElementById("videoBienvenida");
        var aplicacion = document.getElementById("aplicacionBarberup");
        var omitir = document.getElementById("omitirBienvenida");
        if (!modal || !video || !aplicacion || !omitir) return;
        var temporizador;
        var focoAnterior;
        var cerrando = false;
        var clave = "barberup.bienvenida.v1";

        function recordar() {
            try { sessionStorage.setItem(clave, "vista"); } catch (error) { /* El acceso a la app sigue disponible sin almacenamiento. */ }
        }

        function cerrar() {
            if (modal.hidden || cerrando) return;
            cerrando = true;
            clearTimeout(temporizador);
            recordar();
            video.pause();
            modal.classList.add("cerrando");
            window.setTimeout(function () {
                modal.hidden = true;
                modal.classList.remove("cerrando");
                aplicacion.inert = false;
                document.body.style.overflow = "";
                if (focoAnterior && focoAnterior.isConnected) focoAnterior.focus({ preventScroll: true });
                cerrando = false;
            }, 180);
        }

        function abrir(esRepeticion) {
            if (!modal.hidden) return;
            focoAnterior = esRepeticion ? document.activeElement : null;
            aplicacion.inert = true;
            document.body.style.overflow = "hidden";
            modal.hidden = false;
            omitir.focus({ preventScroll: true });
            if (!video.src) video.src = video.dataset.video;
            video.currentTime = 0;
            temporizador = window.setTimeout(cerrar, 4300);
            var reproduccion = video.play();
            if (reproduccion && reproduccion.catch) reproduccion.catch(cerrar);
        }

        video.addEventListener("ended", cerrar);
        video.addEventListener("error", cerrar);
        omitir.addEventListener("click", cerrar);
        modal.addEventListener("keydown", function (evento) {
            if (evento.key === "Escape") cerrar();
            if (evento.key === "Tab") { evento.preventDefault(); omitir.focus(); }
        });
        document.querySelectorAll(".reproducir-bienvenida").forEach(function (boton) {
            boton.addEventListener("click", function () { abrir(true); });
        });

        var vista = false;
        try { vista = sessionStorage.getItem(clave) === "vista"; } catch (error) { vista = true; }
        var reducirMovimiento = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
        var ahorrarDatos = navigator.connection && navigator.connection.saveData;
        if (!vista && !reducirMovimiento && !ahorrarDatos && document.body.dataset.intro === "true") abrir(false);
    }

    marcarNavegacion();
    prepararTablas();
    prepararContrasenas();
    prepararBienvenida();
}());
