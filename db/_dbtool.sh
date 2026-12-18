#!/usr/bin/env bash
# HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
# Copyright (c) Carlos Cunha 2026
# Funções comuns dos scripts de bases: o HortoGest.DbTool cria as bases MySQL (catálogo e empresas).
# Ligação ao servidor: SERVER_CS ou MYSQL_HOST, MYSQL_PORT, MYSQL_USER e MYSQL_PWD (ficheiro .env, ver .env.example).
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dbtool() {
  local dll="$ROOT/src/backend/HortoGest.DbTool/bin/Debug/net10.0/HortoGest.DbTool.dll"
  if [ ! -f "$dll" ] || [ -n "$(find "$ROOT/src/backend/HortoGest.DbTool" "$ROOT/src/backend/HortoGest.Infrastructure" -name '*.cs' -newer "$dll" -not -path '*/obj/*' 2>/dev/null | head -1)" ]; then
    dotnet build -v q --nologo "$ROOT/src/backend/HortoGest.DbTool" >&2
  fi
  dotnet "$dll" "$@"
}
server_cs() {
  if [ -n "${SERVER_CS:-}" ]; then echo "$SERVER_CS"; return; fi
  if [ -z "${MYSQL_USER:-}" ] || [ -z "${MYSQL_PWD:-}" ]; then
    echo "Defina SERVER_CS ou MYSQL_USER e MYSQL_PWD (ficheiro .env, ver .env.example)." >&2; return 1
  fi
  echo "Server=${MYSQL_HOST:-localhost};Port=${MYSQL_PORT:-3306};User Id=${MYSQL_USER};Password=${MYSQL_PWD}"
}
