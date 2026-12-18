#!/usr/bin/env bash
# HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
# Copyright (c) Carlos Cunha 2026
# Teste de contrato da app de bordo contra a API real (base hortogest_contract recriada).
set -euo pipefail
cd "$(dirname "$0")/.." && source tools/env.sh
# palavra-passe gerada para esta execução (os testes leem a mesma variável)
export HORTOGEST_DEMO_PASSWORD="${HORTOGEST_DEMO_PASSWORD:-Hg$(head -c 12 /dev/urandom | od -An -tx1 | tr -d ' \n')!9X}"
export DB=hortogest_contract
export CATALOG=hortogest_contract_catalog
DEMO=1 NEW_CATALOG=1 db/create_db.sh >/dev/null
fuser -k 5080/tcp 2>/dev/null || true
tools/run-api.sh > /tmp/hortogest-contract-api.log 2>&1 &
API=$!
trap 'kill $API 2>/dev/null || true' EXIT
for _ in $(seq 60); do curl -sf http://localhost:5080/health >/dev/null && break; sleep 1; done
cd src/mobile && HORTOGEST_URL=http://localhost:5080 npx vitest run test/live.test.ts
