[CmdletBinding()]
param([int]$PuertoHttps = 44391)

$ErrorActionPreference = 'Stop'
$raiz = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$transformador = 'C:/Program Files/Microsoft Visual Studio/18/Community/MSBuild/Microsoft/VisualStudio/v18.0/Web/Microsoft.Web.XmlTransform.dll'
$iisExe = Join-Path $env:ProgramFiles 'IIS Express/iisexpress.exe'
$plantilla = Join-Path $env:ProgramFiles 'IIS Express/config/templates/PersonalWebServer/applicationhost.config'
foreach ($archivo in @($transformador, $iisExe, $plantilla)) {
    if (-not (Test-Path -LiteralPath $archivo)) { throw 'Se requieren Visual Studio 18 con herramientas web e IIS Express.' }
}
if ($PuertoHttps -lt 44300 -or $PuertoHttps -gt 44399) { throw 'Usá un puerto HTTPS de desarrollo de IIS Express (44300–44399).' }

$carpeta = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) ('BarberUP/Revisiones/publicacion-'+[Guid]::NewGuid().ToString('N'))
$sitio = Join-Path $carpeta 'sitio'
[void][IO.Directory]::CreateDirectory($sitio)
$pruebas = [Collections.Generic.List[string]]::new()
$proceso = $null
$cliente = $null
function Verificar([bool]$condicion, [string]$nombre) {
    if (-not $condicion) { throw ('Falló: '+$nombre) }
    $pruebas.Add($nombre)
    Write-Output ('OK: '+$nombre)
}
function Solicitar([string]$metodo, [string]$url) {
    $solicitud = [Net.Http.HttpRequestMessage]::new([Net.Http.HttpMethod]::new($metodo), $url)
    try { return $cliente.SendAsync($solicitud).GetAwaiter().GetResult() }
    finally { $solicitud.Dispose() }
}

try {
    Add-Type -Path $transformador
    $documento = [Microsoft.Web.XmlTransform.XmlTransformableDocument]::new()
    $documento.PreserveWhitespace = $true
    $documento.Load((Join-Path $raiz 'Web/Web.config'))
    $xdt = [Microsoft.Web.XmlTransform.XmlTransformation]::new((Join-Path $raiz 'Web/Web.Release.config'))
    try { Verificar ($xdt.Apply($documento)) 'La transformación Release se aplica' }
    finally { $xdt.Dispose() }
    $documento.Save((Join-Path $sitio 'Web.config'))
    Verificar (-not $documento.configuration.'system.web'.compilation.HasAttribute('debug')) 'Release elimina debug'
    Verificar ([string]$documento.configuration.connectionStrings.add.connectionString -eq '') 'Release no publica la conexión de desarrollo'

    # Página descartable: no carga la app, no usa SQL y no envía mensajes.
    $pagina = @'
<%@ Page Language="C#" %>
<script runat="server">
protected void Page_Load(object sender, EventArgs e) {
    Session["PruebaPublicacion"] = "fixture";
    Response.Cookies.Add(new System.Web.HttpCookie("PruebaPublicacion", "fixture"));
    Response.ContentType = "text/plain";
    Response.Write("FIXTURE_HTTPS_OK");
}
</script>
'@
    [IO.File]::WriteAllText((Join-Path $sitio 'Prueba.aspx'), $pagina, [Text.UTF8Encoding]::new($true))
    $acme = Join-Path $sitio '.well-known/acme-challenge'
    [void][IO.Directory]::CreateDirectory($acme)
    [IO.File]::WriteAllText((Join-Path $acme 'prueba-renovacion'), 'ACME_FIXTURE_OK')
    # Simula el archivo HTTP-01 servido por el proveedor, sin handler ASP.NET.
    $configAcme = '<configuration><system.webServer><handlers><clear/><add name="ACMEFixture" path="*" verb="GET,HEAD" modules="StaticFileModule" resourceType="File" requireAccess="Read"/></handlers><staticContent><remove fileExtension="."/><mimeMap fileExtension="." mimeType="text/plain"/></staticContent></system.webServer></configuration>'
    [IO.File]::WriteAllText((Join-Path $acme 'web.config'), $configAcme)

    $listener = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 0)
    $listener.Start()
    $puertoHttp = $listener.LocalEndpoint.Port
    $listener.Stop()
    $configIis = [xml][IO.File]::ReadAllText($plantilla)
    $site = $configIis.configuration.'system.applicationHost'.sites.site
    $site.SetAttribute('name', 'PruebaSeguridadPublicacion')
    $app = $site.application
    $app.SetAttribute('applicationPool', 'Clr4IntegratedAppPool')
    $app.virtualDirectory.SetAttribute('physicalPath', $sitio)
    $enlaces = $site.SelectSingleNode('bindings')
    $enlaces.RemoveAll()
    foreach ($binding in @(@('http', $puertoHttp), @('https', $PuertoHttps))) {
        $nodo = $configIis.CreateElement('binding')
        $nodo.SetAttribute('protocol', $binding[0])
        $nodo.SetAttribute('bindingInformation', ('*:'+$binding[1]+':localhost'))
        [void]$enlaces.AppendChild($nodo)
    }
    $rutaIis = Join-Path $carpeta 'applicationhost.config'
    $configIis.Save($rutaIis)
    $proceso = Start-Process -FilePath $iisExe -ArgumentList @('/config:"'+$rutaIis+'"', '/site:PruebaSeguridadPublicacion', '/systray:false') -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $carpeta 'iis.log') -RedirectStandardError (Join-Path $carpeta 'iis-error.log')
    $handler = [Net.Http.HttpClientHandler]::new()
    $handler.AllowAutoRedirect = $false
    $handler.UseCookies = $false
    $cliente = [Net.Http.HttpClient]::new($handler)
    $cliente.Timeout = [TimeSpan]::FromSeconds(15)
    $http = 'http://localhost:'+$puertoHttp
    $https = 'https://localhost:'+$PuertoHttps
    $limite = [DateTime]::UtcNow.AddSeconds(30)
    do {
        try { $respuesta = Solicitar 'GET' ($http+'/Prueba.aspx?origen=prueba'); break }
        catch { if ([DateTime]::UtcNow -ge $limite -or $proceso.HasExited) { throw }; Start-Sleep -Milliseconds 200 }
    } while ($true)
    Verificar ([int]$respuesta.StatusCode -eq 301 -and $respuesta.Headers.Location.AbsoluteUri -eq 'https://barberup.online/Prueba.aspx?origen=prueba') 'HTTP redirige conservando ruta y consulta al dominio fijo'
    $respuesta.Dispose()
    $respuesta = Solicitar 'HEAD' ($http+'/Prueba.aspx')
    Verificar ([int]$respuesta.StatusCode -eq 301) 'HEAD también exige HTTPS'
    $respuesta.Dispose()
    $respuesta = Solicitar 'POST' ($http+'/Prueba.aspx')
    Verificar ([int]$respuesta.StatusCode -eq 403) 'HTTP POST se rechaza antes de ejecutar la página'
    $respuesta.Dispose()
    $respuesta = Solicitar 'GET' ($http+'/.well-known/acme-challenge/prueba-renovacion')
    Verificar ([int]$respuesta.StatusCode -eq 200 -and $respuesta.Content.ReadAsStringAsync().GetAwaiter().GetResult().Contains('ACME_FIXTURE_OK')) 'ACME HTTP-01 puede renovar el certificado'
    $respuesta.Dispose()

    # Usa la validación TLS normal; no omite errores del certificado de localhost.
    $respuesta = Solicitar 'GET' ($https+'/Prueba.aspx')
    Verificar ([int]$respuesta.StatusCode -eq 200 -and $respuesta.Content.ReadAsStringAsync().GetAwaiter().GetResult().Contains('FIXTURE_HTTPS_OK')) 'HTTPS sirve la página sin bucles de redirección'
    $cookies = @($respuesta.Headers.GetValues('Set-Cookie'))
    foreach ($nombre in @('ASP.NET_SessionId', 'PruebaPublicacion')) {
        $cookie = @($cookies | Where-Object { $_.StartsWith($nombre+'=') })
        Verificar ($cookie.Count -eq 1 -and $cookie[0] -match '(?i);\s*secure(?:;|$)' -and $cookie[0] -match '(?i);\s*httponly(?:;|$)' -and $cookie[0] -match '(?i);\s*samesite=lax(?:;|$)') ('Cookie '+$nombre+': Secure, HttpOnly y SameSite Lax')
    }
    Verificar ($respuesta.Headers.GetValues('X-Content-Type-Options') -contains 'nosniff') 'HTTPS envía nosniff'
    Verificar ($respuesta.Headers.GetValues('X-Frame-Options') -contains 'SAMEORIGIN') 'HTTPS limita el enmarcado al mismo origen'
    Verificar (-not $respuesta.Headers.Contains('X-Powered-By')) 'HTTPS no anuncia X-Powered-By'
    $respuesta.Dispose()
    [pscustomobject]@{Controles=$pruebas.Count;Fallos=0;Pruebas=$pruebas;Alcance='IIS Express descartable, sin SQL ni mensajes'} | ConvertTo-Json -Depth 3 | Set-Content -LiteralPath (Join-Path $carpeta 'resultado.json') -Encoding utf8
    Write-Output ('Resultado privado: '+(Join-Path $carpeta 'resultado.json'))
} finally {
    if ($null -ne $cliente) { $cliente.Dispose() }
    if ($null -ne $proceso -and -not $proceso.HasExited) { Stop-Process -Id $proceso.Id; $proceso.WaitForExit() }
}
