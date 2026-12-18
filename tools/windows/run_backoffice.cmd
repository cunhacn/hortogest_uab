@echo off
REM HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
REM Copyright (c) Carlos Cunha 2026
rem HortoGest - arranque em Windows. Variaveis: SERVER_CS, CATALOG, MYSQL_HOST/MYSQL_PORT/MYSQL_USER/MYSQL_PWD
rem Uso: tools\windows\run_backoffice.cmd [nobuild]   (as mesmas variaveis usadas em create_db.cmd)
setlocal
chcp 65001 >nul
if "%CATALOG%"=="" set CATALOG=hortogest_catalog
if "%MYSQL_HOST%"=="" set MYSQL_HOST=localhost
if "%MYSQL_PORT%"=="" set MYSQL_PORT=3306
set EXTRA=
if /i "%1"=="nobuild" set EXTRA=-NoBuild
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0run_backoffice.ps1" -Server "%SERVER_CS%" -Catalog "%CATALOG%" -MySqlHost "%MYSQL_HOST%" -Port %MYSQL_PORT% -User "%MYSQL_USER%" -Password "%MYSQL_PWD%" %EXTRA%
exit /b %errorlevel%
