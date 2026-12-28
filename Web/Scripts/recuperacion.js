(function () {
    'use strict';
    var campo = document.getElementById('hfToken');
    var guardar = document.querySelector('[data-guardar-clave]');
    if (!campo || !guardar) return;
    var fragmento = new URLSearchParams(window.location.hash.substring(1));
    var token = fragmento.get('token');
    if (token) campo.value = token;
    if (window.location.hash) window.history.replaceState(null, '', window.location.pathname + window.location.search);
    var valido = /^[A-Za-z0-9_-]{43}$/.test(campo.value);
    guardar.disabled = !valido;
    document.getElementById('avisoEnlace').hidden = valido;
}());
