"use strict";
// Verificación de lectura del sitio publicado. No crea cuentas, turnos ni envíos.
const assert = require("node:assert/strict");
const fs = require("node:fs");
const origen = "https://barberup.online";
const controles = [];

async function leer(ruta, metodo = "GET") {
    assert.ok(["GET", "HEAD"].includes(metodo));
    return fetch(origen + ruta, { method: metodo, signal: AbortSignal.timeout(30000) });
}

function verificar(condicion, nombre) {
    assert.ok(condicion, nombre);
    controles.push(nombre);
}

(async () => {
    const inicio = await leer("/b/barberup");
    verificar(inicio.status === 200, "La página pública vuelve a responder 200");
    const html = await inicio.text();
    verificar(html.includes("data-instalar-app") && html.includes('id="ayudaInstalarApp"'), "La página publicada incluye el botón y las instrucciones");
    verificar(html.includes("/Aplicacion.ashx?local=barberup"), "El manifiesto corresponde al local compartido");
    verificar(html.includes('sizes="180x180"') && html.includes("apple-mobile-web-app-capable"), "La página incluye los metadatos para iPhone");

    const respuesta = await leer("/Aplicacion.ashx?local=barberup");
    verificar(respuesta.status === 200 && /^application\/manifest\+json/.test(respuesta.headers.get("content-type")), "El manifiesto público responde con el tipo correcto");
    const manifiesto = await respuesta.json();
    verificar(manifiesto.id === "/b/barberup" && manifiesto.start_url === "/b/barberup" && manifiesto.display === "standalone", "El acceso instalado abre directamente la barbería");
    verificar(/no-store/.test(respuesta.headers.get("cache-control")), "El manifiesto se consulta sin almacenar una versión privada");

    await Promise.all([
        ["/Imagenes/app-180.png", 180], ["/Imagenes/app-192.png", 192], ["/Imagenes/logo-barberia.png", 512]
    ].map(async ([ruta, tamano]) => {
        const respuestaIcono = await leer(ruta);
        const bytes = Buffer.from(await respuestaIcono.arrayBuffer());
        verificar(respuestaIcono.status === 200 && bytes.length > 24
            && bytes.subarray(1, 4).toString("ascii") === "PNG"
            && bytes.readUInt32BE(16) === tamano && bytes.readUInt32BE(20) === tamano,
            "Ícono publicado correcto: " + tamano + "x" + tamano);
    }));

    await Promise.all([
        ["/Scripts/instalar-app.js", "beforeinstallprompt"], ["/Content/instalar-app.css", ".instalar-dialogo"]
    ].map(async ([ruta, texto]) => {
        const respuestaArchivo = await leer(ruta);
        verificar(respuestaArchivo.status === 200 && (await respuestaArchivo.text()).includes(texto), "Recurso publicado: " + ruta);
    }));

    for (const ruta of ["/b/barberup/servicios", "/b/barberup/ingresar", "/b/barberup/reservar"]) {
        const pagina = await leer(ruta);
        verificar(pagina.status === 200 && !(await pagina.text()).includes("Server Error in"), "Navegación pública disponible: " + ruta);
    }
    verificar((await leer("/Aplicacion.ashx?local=no-existe-instalar-app")).status === 404, "Un manifiesto de un local inexistente se rechaza");
    const head = await leer("/Aplicacion.ashx?local=barberup", "HEAD");
    verificar(head.status === 200 && (await head.text()) === "", "HEAD devuelve solo los encabezados del manifiesto");
    verificar((await leer("/ProcesarAvisos.ashx")).status === 405, "El procesador de avisos sigue rechazando GET sin ejecutar envíos");

    const resultado = { fechaUtc: new Date().toISOString(), origen, comprobaciones: controles.length, controles, escrituras: 0 };
    if (process.argv[2]) fs.writeFileSync(process.argv[2], JSON.stringify(resultado, null, 2));
    console.log(JSON.stringify(resultado, null, 2));
})().catch(error => { console.error(error.message); process.exitCode = 1; });
