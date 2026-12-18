# HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
# Copyright (c) Carlos Cunha 2026
# Ambiente de desenvolvimento (Linux/macOS): .NET, MySQL local e ferramentas globais do npm.
# Credenciais: ficheiro .env na raiz (copie .env.example); nunca no código nem no git.
if [ -d /opt/dotnet ] && [ -z "${DOTNET_ROOT:-}" ]; then export DOTNET_ROOT=/opt/dotnet; fi
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
export PATH="$PATH:$HOME/.dotnet/tools:$HOME/.npm-global/bin"
unset NO_PROXY no_proxy npm_config_noproxy
_HG_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
# .env: uma variável por linha (NOME=valor, sem aspas obrigatórias); as variáveis já definidas no ambiente prevalecem
if [ -f "$_HG_ROOT/.env" ]; then
  while IFS= read -r _l || [ -n "$_l" ]; do
    _l="${_l%$'\r'}"
    case "$_l" in ''|\#*) continue ;; esac
    _k="${_l%%=*}"; _v="${_l#*=}"; _v="${_v%\"}"; _v="${_v#\"}"
    if [ -z "${!_k:-}" ]; then export "$_k=$_v"; fi
  done < "$_HG_ROOT/.env"
  unset _l _k _v
fi
export MYSQL_HOST=${MYSQL_HOST:-localhost} MYSQL_PORT=${MYSQL_PORT:-3306}
if [ -z "${SERVER_CS:-}" ] && { [ -z "${MYSQL_USER:-}" ] || [ -z "${MYSQL_PWD:-}" ]; }; then
  echo "Aviso: defina MYSQL_USER e MYSQL_PWD (ou SERVER_CS) no ficheiro .env (ver .env.example)." >&2
fi
