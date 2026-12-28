"use strict";
const assert = require("node:assert/strict");
const origen = new URL(process.argv[2] || "http://localhost:62222/");
if (origen.protocol !== "http:" || !["localhost", "127.0.0.1", "[::1]"].includes(origen.hostname))
    throw Error("Esta comprobación solo admite un servidor HTTP local.");
const local = process.argv[3] || "barberup";
if (!/^[a-z0-9]+(?:-[a-z0-9]+)*$/.test(local)) throw Error("Enlace de local inválido.");

async function consultar(ruta, opciones = {}) {
    return fetch(new URL(ruta, origen), { ...opciones, signal: AbortSignal.timeout(45000) });
}

(async () => {
    const respuesta = await consultar("Aplicacion.ashx?local=" + local);
    assert.equal(respuesta.status, 200, "El manifiesto es público y no requiere iniciar sesión");
    assert.match(respuesta.headers.get("content-type"), /^application\/manifest\+json/);
    assert.match(respuesta.headers.get("cache-control"), /no-store/);
    const manifiesto = await respuesta.json();
    const inicio = new URL("b/" + local, origen).pathname;
    assert.equal(manifiesto.id, inicio);
    assert.equal(manifiesto.start_url, inicio, "El ícono abre el local compartido");
    assert.equal(manifiesto.scope, origen.pathname);
    assert.equal(manifiesto.display, "standalone");
    assert.equal(manifiesto.prefer_related_applications, false);
    assert.ok(manifiesto.name.includes("BarberUP"));
    assert.ok(manifiesto.icons.some(icono => icono.sizes === "192x192"));
    assert.ok(manifiesto.icons.some(icono => icono.sizes === "512x512"));
    for (const icono of [...manifiesto.icons, { src: "Imagenes/app-180.png", sizes: "180x180" }]) {
        const imagen = await consultar(icono.src);
        assert.equal(imagen.status, 200, "Ícono publicado: " + icono.src);
        const bytes = Buffer.from(await imagen.arrayBuffer());
        assert.equal(bytes.subarray(1, 4).toString("ascii"), "PNG");
        assert.equal(bytes.readUInt32BE(16) + "x" + bytes.readUInt32BE(20), icono.sizes);
    }

    const pagina = await consultar(inicio);
    assert.equal(pagina.status, 200, "La página pública sigue cargando");
    const html = await pagina.text();
    assert.ok(/<link[^>]*rel="manifest"[^>]*href="[^"]*Aplicacion\.ashx\?local=/.test(html)
        || /<link[^>]*href="[^"]*Aplicacion\.ashx\?local=[^"]*"[^>]*rel="manifest"/.test(html),
        "La página enlaza el manifiesto generado, sin expresiones ASP.NET literales");
    assert.match(html, /id="avisoInstalarApp"/);
    assert.match(html, /data-instalar-app/);
    assert.match(html, /type="button"[^>]*data-instalar-app/);
    assert.match(html, /<dialog[^>]*id="ayudaInstalarApp"/);
    assert.match(html, /Scripts\/instalar-app\.js/);
    assert.ok(!html.includes("Server Error"), "La MasterPage se procesa sin errores de ASP.NET");

    const ingreso = await consultar("Ingresar.aspx");
    assert.equal(ingreso.status, 200);
    assert.ok(!(await ingreso.text()).includes('rel="manifest"'), "Un acceso sin local no instala otro destino");
    for (const consulta of ["", "?local=no-existe-instalar-app", "?local=..%2Fbarberup", "?local=%27%3BDROP"]) {
        assert.equal((await consultar("Aplicacion.ashx" + consulta)).status, 404, "Local inválido rechazado: " + consulta);
    }
    const escritura = await consultar("Aplicacion.ashx?local=" + local, { method: "POST", body: "{}" });
    assert.equal(escritura.status, 405);
    assert.match(escritura.headers.get("allow"), /GET, HEAD/);
    const cabecera = await consultar("Aplicacion.ashx?local=" + local, { method: "HEAD" });
    assert.equal(cabecera.status, 200);
    assert.equal(await cabecera.text(), "");
    console.log("HTTP correcto: manifiesto por local, íconos 180/192/512, página real, entrada sin local, errores y métodos.");
})().catch(error => { console.error(error); process.exitCode = 1; });
