$ErrorActionPreference = 'Stop'
$raiz = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$compose = Join-Path $raiz 'docker-compose.demo.yml'
$configuracion = Join-Path $raiz '.env.demo'

if (-not (Test-Path -LiteralPath $configuracion)) {
    Write-Host 'No existe una demo configurada en esta carpeta.'
    return
}

& docker compose --project-directory $raiz --env-file $configuracion -f $compose --profile tunnel down
if ($LASTEXITCODE -ne 0) {
    throw 'No se pudieron detener todos los servicios de la demo.'
}

Write-Host 'Demo detenida. La base y los archivos sintéticos siguen guardados para el próximo arranque.'
