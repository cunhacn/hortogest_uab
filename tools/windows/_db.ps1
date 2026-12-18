# HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
# Copyright (c) Carlos Cunha 2026
# HortoGest - funções comuns dos scripts de Windows: ligação ao servidor MySQL e HortoGest.DbTool.
$script:Root = Resolve-Path (Join-Path $PSScriptRoot "..\..")

# Credenciais: ficheiro .env na raiz do projeto (copie .env.example); as variáveis já definidas no ambiente prevalecem.
$dotenv = Join-Path $script:Root ".env"
if (Test-Path $dotenv) {
    foreach ($line in Get-Content $dotenv) {
        if ($line -match '^\s*([A-Za-z_][A-Za-z0-9_]*)\s*=\s*(.*)$' -and -not [Environment]::GetEnvironmentVariable($Matches[1])) {
            [Environment]::SetEnvironmentVariable($Matches[1], $Matches[2].Trim('"'))
        }
    }
}

function Get-ServerCs([string]$Server, [string]$MySqlHost, [int]$Port, [string]$User, [string]$Password) {
    if ($Server) { return $Server }
    if ($env:SERVER_CS) { return $env:SERVER_CS }
    if (-not $User) { $User = $env:MYSQL_USER }
    if (-not $Password) { $Password = $env:MYSQL_PWD }
    if (-not $User -or -not $Password) { throw "Defina MYSQL_USER e MYSQL_PWD (ou SERVER_CS) no ficheiro .env (ver .env.example) ou use -User/-Password." }
    return "Server=$MySqlHost;Port=$Port;User Id=$User;Password=$Password"
}

function Invoke-DbTool([string[]]$ToolArgs) {
    $proj = Join-Path $script:Root "src\backend\HortoGest.DbTool"
    & dotnet build -v q --nologo $proj; if ($LASTEXITCODE) { throw "Compilação do DbTool falhou" }
    & dotnet (Join-Path $proj "bin\Debug\net10.0\HortoGest.DbTool.dll") @ToolArgs
    if ($LASTEXITCODE) { throw "DbTool falhou: $($ToolArgs[0])" }
}

# Variáveis de ambiente lidas pela API e pela Gestão de Empresas (catálogo + modelo de ligação das empresas)
function Set-DbEnvironment([string]$ServerCs, [string]$Catalog) {
    $env:HortoGest__Catalog__Database = $Catalog
    $env:ConnectionStrings__Catalog = $ServerCs
    $env:ConnectionStrings__TenantTemplate = $ServerCs
}
