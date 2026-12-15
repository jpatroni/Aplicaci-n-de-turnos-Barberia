const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const codigo = fs.readFileSync(path.join(__dirname, '../../Web/Scripts/recuperacion.js'), 'utf8');
const token = 'A'.repeat(43);
function abrir(hash, valor = '') {
    const campo = { value: valor }, guardar = { disabled: false }, aviso = { hidden: true };
    let reemplazo;
    vm.runInNewContext(codigo, {
        URLSearchParams,
        document: { getElementById: id => id === 'hfToken' ? campo : aviso, querySelector: () => guardar },
        window: { location: { hash, pathname: '/RestablecerContrasena.aspx', search: '?solicitud=referencia' },
            history: { replaceState: (_, __, url) => { reemplazo = url; } } }
    });
    return { campo, guardar, aviso, reemplazo };
}
const completo = abrir('#token=' + token);
assert.equal(completo.campo.value, token);
assert.equal(completo.reemplazo, '/RestablecerContrasena.aspx?solicitud=referencia');
assert.equal(completo.guardar.disabled, false);
assert.equal(completo.aviso.hidden, true);
const incompleto = abrir('#token=invalido');
assert.equal(incompleto.guardar.disabled, true);
assert.equal(incompleto.aviso.hidden, false);
assert.ok(!incompleto.reemplazo.includes('token'));
const corregirConfirmacion = abrir('', token);
assert.equal(corregirConfirmacion.guardar.disabled, false);
assert.equal(corregirConfirmacion.campo.value, token);
console.log('Correcto: fragmento eliminado de la URL, enlace inválido bloqueado y corrección del formulario conservada.');
