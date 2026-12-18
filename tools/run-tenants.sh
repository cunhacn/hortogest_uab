#!/usr/bin/env bash
# HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
# Copyright (c) Carlos Cunha 2026
# Arranca a Gestão de Empresas (API + interface em wwwroot) em http://localhost:5090 contra o catálogo $CATALOG.
# Primeiro operador em produção: dotnet run --project src/tenants/HortoGest.Tenants.Api -- --create-operator <utilizador> <email> <palavra-passe>
cd "$(dirname "$0")/.." && source tools/env.sh
source tools/_db_env.sh   # SERVER_CS (servidor MySQL), como em db/create_db.sh
export ASPNETCORE_ENVIRONMENT=${ASPNETCORE_ENVIRONMENT:-Development}
# operador de demonstração: utilizador e palavra-passe do .env
if [ -n "${HORTOGEST_OPS_DEMO_USER:-}" ]; then export HortoGest__Ops__DemoUsername="$HORTOGEST_OPS_DEMO_USER"; fi
if [ -n "${HORTOGEST_OPS_DEMO_PASSWORD:-}" ]; then export HortoGest__Ops__DemoPassword="$HORTOGEST_OPS_DEMO_PASSWORD"; fi
exec dotnet run --project src/tenants/HortoGest.Tenants.Api --no-build --no-launch-profile --urls http://localhost:5090
