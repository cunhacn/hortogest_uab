# HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
# Copyright (c) Carlos Cunha 2026
# HortoGest - Gestão de Empresas (API + interface) em http://localhost:5090 (operador de demonstração: HORTOGEST_OPS_DEMO_USER / HORTOGEST_OPS_DEMO_PASSWORD do .env)
# Ligação ao MySQL: -Server "Server=…;User Id=…;Password=…" ou -MySqlHost/-Port/-User/-Password (omissão: MYSQL_USER/MYSQL_PWD do ficheiro .env).
param(
    [string]$Server   = "",
    [string]$MySqlHost = "localhost",
    [int]   $Port     = 3306,
    [string]$User     = "",
    [string]$Password = "",
    [switch]$NoBuild,
    [string]$Catalog  = "hortogest_catalog",
    [int]   $HttpPort = 5090
)
$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "_db.ps1")
$root = $script:Root
if (-not $NoBuild) {
    Push-Location (Join-Path $root "src\tenants\web")
    try {
        if (-not (Test-Path node_modules)) { & npm ci; if ($LASTEXITCODE) { throw "npm ci falhou" } }
        & npm run build; if ($LASTEXITCODE) { throw "build da interface falhou" }
    }
    finally { Pop-Location }
}
$cs = Get-ServerCs $Server $MySqlHost $Port $User $Password
Set-DbEnvironment $cs $Catalog
$env:ASPNETCORE_ENVIRONMENT = "Development"
if ($env:HORTOGEST_OPS_DEMO_USER) { $env:HortoGest__Ops__DemoUsername = $env:HORTOGEST_OPS_DEMO_USER }
if ($env:HORTOGEST_OPS_DEMO_PASSWORD) { $env:HortoGest__Ops__DemoPassword = $env:HORTOGEST_OPS_DEMO_PASSWORD }
Write-Host "Gestão de Empresas em http://localhost:$HttpPort  (Ctrl+C para parar)" -ForegroundColor Green
& dotnet run --project (Join-Path $root "src\tenants\HortoGest.Tenants.Api") --no-launch-profile --urls "http://localhost:$HttpPort"
