# HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
# Copyright (c) Carlos Cunha 2026
# HortoGest - cria (ou recria) a base MySQL de uma empresa e regista-a no catálogo (pelo HortoGest.DbTool).
# Uso (a partir da raiz do projeto):
#   .\tools\windows\create_db.ps1                                   # MySQL local (credenciais do .env), com dados de demonstração
#   .\tools\windows\create_db.ps1 -Server "Server=db;User Id=hortogest;Password=..." -NewCatalog
# O catálogo é criado se não existir (-NewCatalog recria-o). Sem empresa no catálogo: -Tenant "".
param(
    [string]$Server   = "",
    [string]$ServerVersion = "",
    [string]$Db       = "hortogest_demo",
    [string]$Tenant   = "hortomar",
    [string]$TenantName = "Hortomar — Pescas e Comércio, Lda.",
    [string]$Subdomain = "",
    [string]$Catalog  = "hortogest_catalog",
    [switch]$NewCatalog,
    [switch]$NoDemo,
    [string]$MySqlHost = "localhost",
    [int]   $Port     = 3306,
    [string]$User     = "",
    [string]$Password = ""
)
$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "_db.ps1")

$cs = Get-ServerCs $Server $MySqlHost $Port $User $Password
$a = @("create-tenant", "--server", $cs, "--db", $Db, "--drop")
if (-not $NoDemo) { $a += "--demo" }
if ($ServerVersion) { $a += @("--server-version", $ServerVersion) }
Invoke-DbTool $a

if ($Tenant) {
    # -NewCatalog recria o catálogo; sem ele, o catálogo só é criado se ainda não existir
    $mode = if ($NewCatalog) { "--drop" } else { "--if-missing" }
    Invoke-DbTool @("create-catalog", "--cs", $cs, "--db", $Catalog, $mode)
    $r = @("register", "--catalog", $cs, "--catalog-db", $Catalog, "--db", $Db, "--code", $Tenant, "--name", $TenantName)
    if ($Subdomain) { $r += @("--subdomain", $Subdomain) }
    if ($ServerVersion) { $r += @("--server-version", $ServerVersion) }
    Invoke-DbTool $r
}
Write-Host "Concluído." -ForegroundColor Green
