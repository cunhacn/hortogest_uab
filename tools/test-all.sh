#!/usr/bin/env bash
# HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
# Copyright (c) Carlos Cunha 2026
# Executa todas as baterias de testes do HortoGest v5.0 (MySQL 8.4; HORTOGEST_TEST_CS = servidor MySQL dos testes).
set -euo pipefail
cd "$(dirname "$0")/.." && source tools/env.sh
export HORTOGEST_TEST_CS=${HORTOGEST_TEST_CS:-"Server=$MYSQL_HOST;User Id=$MYSQL_USER;Password=$MYSQL_PWD"}
echo "== .NET: domínio + integração e regras (MySQL)"; (cd src/backend && dotnet test HortoGest.slnx 2>&1 | grep -E "Passed!|Failed!")
echo "== Gestão de Empresas: integração (.NET)";     (cd src/tenants && dotnet test HortoGest.Tenants.slnx 2>&1 | grep -E "Passed!|Failed!")
echo "== web: tipos + unitários";                  (cd src/web && npx tsc --noEmit -p . && npx vitest run 2>&1 | grep -E "Tests ")
echo "== tablet: tipos + unitários";               (cd src/mobile && npm run -s typecheck && npx vitest run test/core.test.ts 2>&1 | grep -E "Tests ")
echo "== tablet: contrato com a API real";         tools/mobile-contract.sh 2>&1 | grep -E "Tests "
echo "== POS: tipos + unitários";                  (cd src/pos && npm run -s typecheck && npx vitest run test/pos.test.ts 2>&1 | grep -E "Tests ")
echo "== POS: contrato com a API real";            tools/pos-contract.sh 2>&1 | grep -E "Tests "
echo "== domínio partilhado (TypeScript)";         (cd src/domain-ts && npm test 2>&1 | grep -E "^# (pass|fail)")
echo "== web: E2E (Playwright)";                   tools/e2e.sh 2>&1 | tail -2
echo "== Gestão de Empresas: E2E (Playwright)";    tools/tenants-e2e.sh 2>&1 | tail -2
