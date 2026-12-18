#!/usr/bin/env bash
# HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
# Copyright (c) Carlos Cunha 2026
# E2E do backoffice: recria hortogest_e2e com dados de demonstração, arranca a API e corre o Playwright.
set -euo pipefail
cd "$(dirname "$0")/.." && source tools/env.sh
# palavra-passe gerada para esta execução (os testes leem a mesma variável)
export HORTOGEST_DEMO_PASSWORD="${HORTOGEST_DEMO_PASSWORD:-Hg$(head -c 12 /dev/urandom | od -An -tx1 | tr -d ' \n')!9X}"
export DB=hortogest_e2e
export CATALOG=hortogest_e2e_catalog
DEMO=1 NEW_CATALOG=1 db/create_db.sh >/dev/null
# segunda empresa (vazia) para o seletor e a troca de empresa
TENANT=pescangola TENANT_NAME="Pescangola, S.A." DB=${DB}_pescangola db/create_db.sh >/dev/null
mkdir -p src/web/e2e/.results && rm -f src/web/e2e/.results/totp-keys.json
(cd src/web && npx vite build >/dev/null)
fuser -k 5080/tcp 2>/dev/null || true
tools/run-api.sh > /tmp/hortogest-e2e-api.log 2>&1 &
API=$!
trap 'kill $API 2>/dev/null || true' EXIT
for _ in $(seq 60); do curl -sf http://localhost:5080/health >/dev/null && break; sleep 1; done
cd src/web && PW_CHROMIUM=${PW_CHROMIUM:-/opt/pw-browsers/chromium} npx playwright test "$@"
