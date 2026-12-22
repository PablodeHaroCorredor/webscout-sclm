param(
    [switch]$SoloLocal
)

$ErrorActionPreference = 'Stop'
$raiz = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$compose = Join-Path $raiz 'docker-compose.demo.yml'
$configuracion = Join-Path $raiz '.env.demo'

if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    throw 'Docker Desktop no está instalado o no está en PATH.'
}

& docker info --format '{{.ServerVersion}}' | Out-Null
if ($LASTEXITCODE -ne 0) {
    throw 'Docker Desktop no está en ejecución.'
}

if (-not (Test-Path -LiteralPath $configuracion)) {
    $generador = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    try {
        $bytesBase = New-Object byte[] 24
        $bytesDemo = New-Object byte[] 24
        $bytesCifrado = New-Object byte[] 32
        $generador.GetBytes($bytesBase)
        $generador.GetBytes($bytesDemo)
        $generador.GetBytes($bytesCifrado)
    }
    finally {
        $generador.Dispose()
    }
    $passwordBase = [BitConverter]::ToString($bytesBase).Replace('-', '').ToLowerInvariant()
    $passwordDemo = [BitConverter]::ToString($bytesDemo).Replace('-', '').ToLowerInvariant()
    $claveCifrado = [Convert]::ToBase64String($bytesCifrado)
    $lineas = @(
        'ASPNETCORE_ENVIRONMENT=Demo'
        'ASPNETCORE_URLS=http://+:8080'
        "DEMO_DB_PASSWORD=$passwordBase"
        "ConnectionStrings__DefaultConnection=Host=postgres;Port=5432;Database=webscout_demo;Username=scout_demo;Password=$passwordBase"
        "Demo__Password=$passwordDemo"
        "Seguridad__ClaveCifradoDatosSensibles=$claveCifrado"
        'Smtp__Host=mailpit'
        'Smtp__Puerto=1025'
        'Smtp__HabilitarSsl=false'
    )
    [System.IO.File]::WriteAllLines($configuracion, $lineas, [System.Text.UTF8Encoding]::new($false))
    Write-Host 'Configuración privada de la demo creada.'
}

$argumentos = @('compose', '--project-directory', $raiz, '--env-file', $configuracion, '-f', $compose)
& docker @argumentos up --build -d proxy
if ($LASTEXITCODE -ne 0) {
    throw 'No se pudieron iniciar los servicios de la demo.'
}

$listo = $false
for ($intento = 0; $intento -lt 90; $intento++) {
    try {
        $respuesta = Invoke-WebRequest -Uri 'http://127.0.0.1:5188/login' -UseBasicParsing -TimeoutSec 5
        if ($respuesta.StatusCode -eq 200 -and $respuesta.Content.Contains('Lestonnac')) {
            $listo = $true
            break
        }
    }
    catch {
    }
    Start-Sleep -Seconds 2
}

if (-not $listo) {
    & docker @argumentos logs --no-color --tail 60 web
    throw 'La web de demostración no respondió con el grupo piloto.'
}

Write-Host 'Demo local lista en http://127.0.0.1:5188/login'
if ($SoloLocal) {
    return
}

& docker @argumentos --profile tunnel up -d tunnel
if ($LASTEXITCODE -ne 0) {
    throw 'La web está lista, pero el túnel no pudo iniciarse.'
}

$enlace = $null
for ($intento = 0; $intento -lt 45; $intento++) {
    $lineas = & docker @argumentos logs --no-color tunnel 2>&1
    $coincidencias = [regex]::Matches(($lineas -join [Environment]::NewLine), 'https://[a-z0-9-]+[.]trycloudflare[.]com')
    if ($coincidencias.Count -gt 0) {
        $enlace = $coincidencias[$coincidencias.Count - 1].Value
        break
    }
    Start-Sleep -Seconds 2
}

if (-not $enlace) {
    & docker @argumentos logs --no-color --tail 60 tunnel
    throw 'El túnel no comunicó su enlace HTTPS.'
}

Write-Host ''
Write-Host "Enlace para compartir: $enlace/login"
Write-Host 'Al detener la demo, el enlace dejará de funcionar.'
