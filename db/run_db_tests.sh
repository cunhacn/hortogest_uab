#!/usr/bin/env bash
# HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
# Copyright (c) Carlos Cunha 2026
# Bateria das regras de negócio e integridade (RulesTests, .NET) no MySQL. Resultados: db/out/db_test_results_mysql.csv
# Uso: [HORTOGEST_TEST_CS="Server=…;User Id=…;Password=…"] ./run_db_tests.sh
set -euo pipefail
cd "$(dirname "$0")/../src/backend/tests/HortoGest.Api.Tests"
dotnet test --filter "FullyQualifiedName~RulesTests" 2>&1 | grep -E "Passed!|Failed!|falharam|^- "
