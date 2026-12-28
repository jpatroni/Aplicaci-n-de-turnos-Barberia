[CmdletBinding()]
param([switch]$SoloSecretos, [switch]$SoloDependencias)

$ErrorActionPreference = 'Stop'
if ($SoloSecretos -and $SoloDependencias) { throw 'Elegí un solo filtro o ejecutá la revisión completa.' }
$raiz = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$basePrivada = [Environment]::GetFolderPath('LocalApplicationData')
if ([string]::IsNullOrWhiteSpace($basePrivada)) { throw 'No está disponible la carpeta privada de Windows.' }
$informes = Join-Path $basePrivada ('BarberUP/Revisiones/'+[Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($informes)
$fallos = 0

function Obtener-Gitleaks {
    $version = '8.30.1'
    $shaArchivo = 'd29144deff3a68aa93ced33dddf84b7fdc26070add4aa0f4513094c8332afc4e'
    $shaEjecutable = '17157e2ee8b76fc8b1d8bee607a250e34b8a8023c8bc81822d4b5ee4d78fcb7c'
    $carpeta = Join-Path $basePrivada ('BarberUP/Herramientas/gitleaks/'+$version)
    [void][IO.Directory]::CreateDirectory($carpeta)
    $exe = Join-Path $carpeta 'gitleaks.exe'
    if (Test-Path -LiteralPath $exe) {
        if ((Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash.ToLowerInvariant() -ne $shaEjecutable) {
            throw 'El detector guardado no coincide con el ejecutable verificado.'
        }
        return $exe
    }
    $nombre = 'gitleaks_'+$version+'_windows_x64.zip'
    $zip = Join-Path $carpeta $nombre
    Invoke-WebRequest -Uri ('https://github.com/gitleaks/gitleaks/releases/download/v'+$version+'/'+$nombre) -OutFile $zip -UseBasicParsing
    if ((Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant() -ne $shaArchivo) {
        throw 'El detector descargado no coincide con la distribución oficial verificada.'
    }
    Expand-Archive -LiteralPath $zip -DestinationPath $carpeta -Force
    if ((Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash.ToLowerInvariant() -ne $shaEjecutable) {
        throw 'El ejecutable extraído no coincide con la versión verificada.'
    }
    return $exe
}

function Revisar-Dependencias {
    foreach ($proyecto in @('Barberia.Api/Barberia.Api.csproj','Barberia.Api.Tests/Barberia.Api.Tests.csproj','Notificaciones/Notificaciones.csproj')) {
        Write-Output ('Auditando dependencias: '+$proyecto)
        & dotnet restore (Join-Path $raiz $proyecto) --force-evaluate
        if ($LASTEXITCODE -ne 0) { $script:fallos++ }
    }
}

function Revisar-Secretos {
    $exe = Obtener-Gitleaks
    $config = Join-Path $raiz '.gitleaks.toml'
    $excepciones = @(Get-Content -LiteralPath (Join-Path $raiz '.gitleaksignore') | Where-Object { $_.Trim() -and -not $_.Trim().StartsWith('#') })
    Write-Output ('Excepciones históricas clasificadas: '+$excepciones.Count+' (ver README de Seguridad).')
    # Solo el árbol de trabajo omite salidas generadas. El historial se revisa completo.
    $configLocal = Join-Path $informes 'gitleaks-arbol.toml'
    $exclusiones = @'

[[allowlists]]
description = "Salidas de compilación y metadatos locales; solo árbol de trabajo"
paths = ['''(?i)(?:^|[\\/])(?:\.git|\.vs|bin|obj|packages)[\\/]''']
'@
    [IO.File]::WriteAllText($configLocal, [IO.File]::ReadAllText($config)+$exclusiones, [Text.UTF8Encoding]::new($false))
    $modos = @(
        @{Nombre='arbol';Argumentos=@('dir',$raiz,'--config',$configLocal)},
        @{Nombre='historial';Argumentos=@('git',$raiz,'--log-opts=--all','--config',$config)}
    )
    foreach ($modo in $modos) {
        $informe = Join-Path $informes ($modo.Nombre+'.json')
        Write-Output ('Revisando secretos: '+$modo.Nombre)
        $argumentos = $modo.Argumentos + @('--gitleaks-ignore-path',(Join-Path $raiz '.gitleaksignore'),'--redact=100','--no-banner','--no-color','--log-level=error','--report-format=json','--report-path',$informe)
        & $exe @argumentos
        $codigo = $LASTEXITCODE
        if ($codigo -ne 0) { $script:fallos++ }
        if (Test-Path -LiteralPath $informe) {
            $hallazgos = @(Get-Content -LiteralPath $informe -Raw | ConvertFrom-Json)
            foreach ($hallazgo in $hallazgos) {
                # No imprimir Match, Secret, contenido de líneas ni mensajes originales.
                [pscustomobject]@{Revision=$modo.Nombre;Archivo=$hallazgo.File;Linea=$hallazgo.StartLine;Regla=$hallazgo.RuleID;Commit=$hallazgo.Commit} | ConvertTo-Json -Compress
            }
            Write-Output ('Coincidencias en '+$modo.Nombre+': '+$hallazgos.Count)
        }
        if ($codigo -gt 1) { Write-Output ('No se pudo completar el detector: código '+$codigo) }
    }
}

Push-Location -LiteralPath $raiz
try {
    if (-not $SoloSecretos) { Revisar-Dependencias }
    if (-not $SoloDependencias) { Revisar-Secretos }
} catch {
    $fallos++
    Write-Output ('La revisión no se completó ('+$_.Exception.GetType().Name+').')
} finally { Pop-Location }
Write-Output ('Informes privados: '+$informes)
if ($fallos -gt 0) { Write-Output 'REVISAR: hay alertas o comprobaciones incompletas.'; exit 1 }
Write-Output 'Revisión completada sin alertas conocidas en el alcance comprobado.'
exit 0
