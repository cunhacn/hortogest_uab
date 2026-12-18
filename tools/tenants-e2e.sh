#!/usr/bin/env bash
# HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
# Copyright (c) Carlos Cunha 2026
# E2E da Gestão de Empresas: recria o catálogo hortogest_ops_e2e, arranca a API de gestão (porta 5090) e corre o Playwright.
set -euo pipefail
cd "$(dirname "$0")/.." && source tools/env.sh
# palavra-passe gerada para esta execução (os testes leem a mesma variável)
export HORTOGEST_OPS_DEMO_PASSWORD="${HORTOGEST_OPS_DEMO_PASSWORD:-Hg$(head -c 12 /dev/urandom | od -An -tx1 | tr -d ' \n')!9X}"
export HORTOGEST_OPS_DEMO_USER="${HORTOGEST_OPS_DEMO_USER:-operador}"
export CATALOG=hortogest_ops_e2e
db/create_catalog.sh >/dev/null
# apaga bases de empresas criadas em execuções anteriores
for d in $(mysql -N -h "$MYSQL_HOST" -u "$MYSQL_USER" -e "SELECT schema_name FROM information_schema.schemata WHERE schema_name LIKE 'hortogest_t_namibe%'"); do
  mysql -h "$MYSQL_HOST" -u "$MYSQL_USER" -e "DROP DATABASE \`$d\`"; done
(cd src/tenants/web && npx vite build >/dev/null)
fuser -k 5090/tcp 2>/dev/null || true
dotnet build src/tenants/HortoGest.Tenants.Api -v q >/dev/null
tools/run-tenants.sh > /tmp/hortogest-tenants-e2e.log 2>&1 &
API=$!
trap 'kill $API 2>/dev/null || true' EXIT
for _ in $(seq 60); do curl -sf http://localhost:5090/health >/dev/null && break; sleep 1; done
cd src/tenants/web && PW_CHROMIUM=${PW_CHROMIUM:-/opt/pw-browsers/chromium} npx playwright test "$@"
