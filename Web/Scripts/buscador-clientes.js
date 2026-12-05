(function () {
    "use strict";
    const contenedor = document.getElementById("buscadorClientes");
    if (!contenedor) return;

    const campo = document.getElementById("txtBuscarClienteReserva");
    const identificador = document.getElementById("hfClienteReservaId");
    const lista = document.getElementById("sugerenciasClientes");
    const mensaje = document.getElementById("lblResultadoClientes");
    let temporizador, consulta, version = 0, activo = -1, resultados = [];

    function cerrar() {
        lista.hidden = true;
        campo.setAttribute("aria-expanded", "false");
        campo.removeAttribute("aria-activedescendant");
        activo = -1;
    }

    function invalidarSeleccion() {
        identificador.value = "";
        const horario = document.querySelector('[id$="_ddlHorario"]');
        const confirmar = document.querySelector('[id$="_btnConfirmarTurno"]');
        if (horario) horario.disabled = true;
        if (confirmar) confirmar.disabled = true;
    }

    function elegir(indice) {
        const cliente = resultados[indice];
        if (!cliente) return;
        version++;
        if (consulta) consulta.abort();
        identificador.value = cliente.Id;
        campo.value = cliente.Descripcion;
        cerrar();
        document.getElementById("btnSeleccionarClienteReserva").click();
    }

    function mostrar(clientes) {
        resultados = clientes;
        lista.replaceChildren();
        activo = -1;
        clientes.forEach(function (cliente, indice) {
            const opcion = document.createElement("button");
            opcion.type = "button";
            opcion.id = "clienteSugerido" + indice;
            opcion.setAttribute("role", "option");
            opcion.setAttribute("aria-selected", "false");
            opcion.textContent = cliente.Descripcion;
            opcion.addEventListener("mousedown", function (e) { e.preventDefault(); });
            opcion.addEventListener("click", function () { elegir(indice); });
            lista.appendChild(opcion);
        });
        lista.hidden = clientes.length === 0;
        campo.setAttribute("aria-expanded", String(clientes.length > 0));
        mensaje.textContent = clientes.length
            ? "Elegí una sugerencia. Se muestran hasta 10 coincidencias."
            : "No encontramos clientes activos con esos datos.";
    }

    async function buscar(texto, numero) {
        consulta = new AbortController();
        mensaje.textContent = "Buscando clientes…";
        try {
            const respuesta = await fetch(contenedor.dataset.url, {
                method: "POST",
                credentials: "same-origin",
                headers: { "Content-Type": "application/json; charset=utf-8" },
                body: JSON.stringify({ texto: texto }),
                signal: consulta.signal
            });
            if (!respuesta.ok) throw new Error("consulta");
            const datos = await respuesta.json();
            if (numero === version && document.activeElement === campo) mostrar(datos.d);
        } catch (error) {
            if (error.name !== "AbortError" && numero === version) {
                cerrar();
                mensaje.textContent = "No pudimos buscar clientes. Volvé a escribir para reintentar.";
            }
        }
    }

    campo.addEventListener("input", function () {
        clearTimeout(temporizador);
        if (consulta) consulta.abort();
        const numero = ++version;
        invalidarSeleccion();
        cerrar();
        const texto = campo.value.trim();
        mensaje.textContent = texto ? "Buscando clientes…" : "Escribí para buscar y elegí una sugerencia.";
        if (texto) temporizador = setTimeout(function () { buscar(texto, numero); }, 200);
    });

    campo.addEventListener("keydown", function (e) {
        if (e.key === "Escape") cerrar();
        if (e.key === "Enter") {
            e.preventDefault();
            if (!lista.hidden) elegir(activo < 0 ? 0 : activo);
        }
        if (!lista.hidden && (e.key === "ArrowDown" || e.key === "ArrowUp")) {
            e.preventDefault();
            activo = (activo + (e.key === "ArrowDown" ? 1 : -1) + resultados.length) % resultados.length;
            Array.from(lista.children).forEach(function (opcion, indice) {
                opcion.setAttribute("aria-selected", String(indice === activo));
            });
            campo.setAttribute("aria-activedescendant", lista.children[activo].id);
            lista.children[activo].scrollIntoView({ block: "nearest" });
        }
    });

    document.addEventListener("click", function (e) {
        if (!contenedor.contains(e.target)) cerrar();
    });
    campo.addEventListener("blur", function () {
        setTimeout(function () {
            if (!contenedor.contains(document.activeElement)) cerrar();
        }, 100);
    });
}());
