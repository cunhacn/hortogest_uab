@echo off
REM HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
REM Copyright (c) Carlos Cunha 2026
rem HortoGest - cria (ou recria) a base MySQL de uma empresa e regista-a no catalogo (pelo DbTool).
rem Variaveis: SERVER_CS, DB, TENANT, TENANT_NAME, CATALOG, NEW_CATALOG=1, NO_DEMO=1, MYSQL_HOST/MYSQL_PORT/MYSQL_USER/MYSQL_PWD
rem Uso: tools\windows\create_db.cmd   (a partir da raiz do projeto)
setlocal
chcp 65001 >nul
if "%DB%"=="" set DB=hortogest_demo
if "%TENANT%"=="" set TENANT=hortomar
if "%TENANT_NAME%"=="" set TENANT_NAME=Hortomar - Pescas e Comercio, Lda.
if "%CATALOG%"=="" set CATALOG=hortogest_catalog
if "%MYSQL_HOST%"=="" set MYSQL_HOST=localhost
if "%MYSQL_PORT%"=="" set MYSQL_PORT=3306
set EXTRA=
if "%NEW_CATALOG%"=="1" set EXTRA=%EXTRA% -NewCatalog
if "%NO_DEMO%"=="1" set EXTRA=%EXTRA% -NoDemo
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0create_db.ps1" -Server "%SERVER_CS%" -Db "%DB%" -Tenant "%TENANT%" -TenantName "%TENANT_NAME%" -Catalog "%CATALOG%" -MySqlHost "%MYSQL_HOST%" -Port %MYSQL_PORT% -User "%MYSQL_USER%" -Password "%MYSQL_PWD%" %EXTRA%
exit /b %errorlevel%
