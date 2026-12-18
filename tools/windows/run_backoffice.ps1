# HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
# Copyright (c) Carlos Cunha 2026
# HortoGest - compila o backoffice web e arranca a API em http://localhost:5080 (catálogo e empresas em MySQL)
# Uso (a partir da raiz do projeto):
#   .\tools\windows\run_backoffice.ps1                       # MySQL local
# Ligação ao MySQL: -Server "Server=…;User Id=…;Password=…" ou -MySqlHost/-Port/-User/-Password (omissão: MYSQL_USER/MYSQL_PWD do ficheiro .env).
param(
    [string]$Server   = "",
    [string]$MySqlHost = "localhost",
    [int]   $Port     = 3306,
    [string]$User     = "",
    [string]$Password = "",
    [switch]$NoBuild,
    [string]$Catalog  = "hortogest_catalog",
    [string]$DefaultTenant = "",
    [int]   $HttpPort = 5080
)
$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "_db.ps1")
$root = $script:Root

if (-not $NoBuild) {
    Push-Location (Join-Path $root "src\web")
    try {
        # instala quando falta node_modules ou quando package-lock.json mudou (novas dependências numa versão nova)
        $stamp = "node_modules\.package-lock.json"
        if (-not (Test-Path $stamp) -or (Get-Item package-lock.json).LastWriteTime -gt (Get-Item $stamp).LastWriteTime) {
            & npm ci; if ($LASTEXITCODE) { throw "npm ci falhou" }
        }
        & npm run build; if ($LASTEXITCODE) { throw "build do frontend falhou" }
    }
    finally { Pop-Location }
}

$cs = Get-ServerCs $Server $MySqlHost $Port $User $Password
Set-DbEnvironment $cs $Catalog
if ($DefaultTenant) { $env:HortoGest__Tenancy__DefaultTenant = $DefaultTenant }
$env:ASPNETCORE_ENVIRONMENT = "Development"
if ($env:HORTOGEST_DEMO_PASSWORD) { $env:HortoGest__DemoPassword = $env:HORTOGEST_DEMO_PASSWORD }
Write-Host "Backoffice em http://localhost:$HttpPort  (catálogo $Catalog; Ctrl+C para parar)" -ForegroundColor Green
& dotnet run --project (Join-Path $root "src\backend\HortoGest.Api") --no-launch-profile --urls "http://localhost:$HttpPort"
