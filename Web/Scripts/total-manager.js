document.addEventListener("DOMContentLoaded", function () {
    const mensaje = document.getElementById("lblMensaje");
    if (mensaje && mensaje.textContent.trim()) {
        mensaje.setAttribute("tabindex", "-1");
        mensaje.focus();
    }
});

document.addEventListener("click", async function (evento) {
    const boton = evento.target.closest("[data-enlace]");
    if (!boton) return;
    const enlace = new URL(boton.dataset.enlace, window.location.origin);
    if (enlace.origin !== window.location.origin) return;
    const estado = document.getElementById("estadoCopia");
    try {
        await navigator.clipboard.writeText(enlace.href);
        estado.textContent = "Enlace copiado. Ya podés compartirlo con el local.";
    } catch (_) {
        estado.textContent = "Copiá este enlace: " + enlace.href;
    }
});
