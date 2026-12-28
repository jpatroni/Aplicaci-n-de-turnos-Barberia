"use strict";
const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");
const vm = require("node:vm");
const test = require("node:test");
const codigo = fs.readFileSync(path.join(__dirname, "../../Web/Scripts/instalar-app.js"), "utf8");

function entorno(opciones = {}) {
    const eventos = {};
    const memoria = opciones.memoria || new Map();
    const elementos = {};
    let solicitudes = 0;
    function elemento(id) {
        const objeto = {
            hidden: true, open: false, isConnected: true, dataset: {}, hijos: [],
            addEventListener(nombre, accion) { this[nombre] = accion; },
            appendChild(hijo) { this.hijos.push(hijo); },
            setAttribute(nombre) { this[nombre] = true; },
            removeAttribute(nombre) { this[nombre] = false; },
            focus() { documento.activeElement = this; },
            showModal() { this.open = true; },
            close() { this.open = false; if (typeof this.closeEvent === "function") this.closeEvent(); }
        };
        // En el diálogo, close es tanto método como evento: no sobrescribir el método nativo.
        if (id === "ayudaInstalarApp") objeto.addEventListener = function (nombre, accion) {
            this[nombre === "close" ? "closeEvent" : nombre] = accion;
        };
        elementos[id] = objeto;
        return objeto;
    }
    ["avisoInstalarApp", "ayudaInstalarApp", "pasosInstalarApp", "posponerInstalacion",
        "cerrarAyudaInstalar", "entendidoInstalarApp", "botonAviso", "botonPie"].forEach(elemento);
    elementos.avisoInstalarApp.dataset.local = opciones.local || "barberup";
    if (opciones.sinLocal) delete elementos.avisoInstalarApp;
    const documento = {
        activeElement: elementos.botonPie,
        getElementById(id) { return elementos[id] || null; },
        querySelectorAll() { return [elementos.botonAviso, elementos.botonPie]; },
        createElement() { return elemento("paso" + Math.random()); }
    };
    const modo = { matches: !!opciones.instalada, addEventListener() {} };
    const navegador = { userAgent: opciones.agente || "Android Chrome", standalone: !!opciones.appleStandalone,
        platform: opciones.plataforma || "", maxTouchPoints: opciones.toques || 0 };
    vm.runInNewContext(codigo, {
        document: documento,
        navigator: navegador,
        window: {
            addEventListener(nombre, accion) { eventos[nombre] = accion; },
            matchMedia(consulta) { return consulta.includes("max-width") ? { matches: !opciones.escritorio }
                : consulta.includes("standalone") ? modo : { matches: false }; }
        },
        localStorage: {
            getItem(clave) { if (opciones.sinAlmacenamiento) throw Error("Bloqueado"); return memoria.get(clave); },
            setItem(clave, valor) { if (opciones.sinAlmacenamiento) throw Error("Bloqueado"); memoria.set(clave, valor); }
        },
        Date, Promise
    });
    return {
        elementos, memoria, eventos,
        foco() { return documento.activeElement; },
        pulsar(id) { elementos[id].focus(); elementos[id].click(); },
        ofrecer(resultado = "accepted", falla = false) {
            let prevenido = false;
            eventos.beforeinstallprompt({
                preventDefault() { prevenido = true; },
                prompt() { solicitudes++; return falla ? Promise.reject(Error("No disponible")) : Promise.resolve(); },
                userChoice: Promise.resolve({ outcome: resultado })
            });
            assert.equal(prevenido, true);
        },
        solicitudes() { return solicitudes; }
    };
}

const completar = () => new Promise(resolve => setImmediate(resolve));

test("La instalación nativa exige un clic y no se repite al aceptarla", async () => {
    const app = entorno();
    app.ofrecer();
    assert.equal(app.solicitudes(), 0);
    app.pulsar("botonAviso");
    app.pulsar("botonPie");
    await completar();
    assert.equal(app.solicitudes(), 1);
    assert.equal(app.elementos.avisoInstalarApp.hidden, true);
    assert.equal(app.elementos.botonPie.hidden, true);
});

test("Rechazar la instalación permite seguir usando la web y consultar los pasos", async () => {
    const app = entorno();
    app.ofrecer("dismissed");
    app.pulsar("botonAviso");
    await completar();
    assert.equal(app.elementos.botonPie.hidden, false);
    app.pulsar("botonPie");
    assert.equal(app.solicitudes(), 1);
    assert.equal(app.elementos.ayudaInstalarApp.open, true);
});

test("iPhone e iPad muestran instrucciones de Safari sin simular una instalación", () => {
    for (const opciones of [{ agente: "iPhone Safari" }, { agente: "Macintosh Safari", plataforma: "MacIntel", toques: 5 }]) {
        const app = entorno(opciones);
        app.pulsar("botonPie");
        assert.match(app.elementos.pasosInstalarApp.hijos[0].textContent, /Safari/);
        assert.equal(app.elementos.ayudaInstalarApp.open, true);
        assert.equal(app.solicitudes(), 0);
        app.pulsar("entendidoInstalarApp");
        assert.equal(app.elementos.ayudaInstalarApp.open, false);
        assert.equal(app.foco(), app.elementos.botonPie);
    }
});

test("La opción se oculta cuando la página se abre como aplicación", () => {
    for (const opciones of [{ instalada: true }, { appleStandalone: true }]) {
        const app = entorno(opciones);
        assert.equal(app.elementos.avisoInstalarApp.hidden, true);
        assert.equal(app.elementos.botonPie.hidden, true);
    }
});

test("Cerrar la sugerencia de un local conserva la opción del pie y no afecta otro local", () => {
    const memoria = new Map();
    const primero = entorno({ memoria, local: "barberup" });
    primero.pulsar("posponerInstalacion");
    assert.equal(primero.elementos.avisoInstalarApp.hidden, true);
    assert.equal(primero.elementos.botonPie.hidden, false);
    assert.equal(entorno({ memoria, local: "barberup" }).elementos.avisoInstalarApp.hidden, true);
    assert.equal(entorno({ memoria, local: "otro-local" }).elementos.avisoInstalarApp.hidden, false);
});

test("El acceso sigue disponible si el almacenamiento está bloqueado o falla el diálogo nativo", async () => {
    const app = entorno({ sinAlmacenamiento: true });
    app.ofrecer("dismissed", true);
    app.pulsar("botonAviso");
    await completar();
    assert.equal(app.elementos.ayudaInstalarApp.open, true);
    app.pulsar("cerrarAyudaInstalar");
    app.pulsar("posponerInstalacion");
    assert.equal(app.elementos.botonPie.hidden, false);
});

test("La instalación desde el menú del navegador también oculta la sugerencia", () => {
    const app = entorno();
    app.eventos.appinstalled();
    assert.equal(app.elementos.avisoInstalarApp.hidden, true);
    assert.equal(app.elementos.botonPie.hidden, true);
});

test("Las páginas sin local no ofrecen una instalación que pierda el destino", () => {
    assert.deepEqual(Object.keys(entorno({ sinLocal: true }).eventos), []);
});
