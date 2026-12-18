#!/usr/bin/env bash
# HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
# Copyright (c) Carlos Cunha 2026
# Arranca a API (com o backoffice web em wwwroot) contra o catálogo $CATALOG (por omissão hortogest_catalog) em http://localhost:5080
cd "$(dirname "$0")/.." && source tools/env.sh
source tools/_db_env.sh   # SERVER_CS (servidor MySQL), como em db/create_db.sh
if [ -n "${DEFAULT_TENANT:-}" ]; then export HortoGest__Tenancy__DefaultTenant="$DEFAULT_TENANT"; fi
export ASPNETCORE_ENVIRONMENT=Development
# utilizadores de demonstração: palavra-passe do .env (HORTOGEST_DEMO_PASSWORD)
if [ -n "${HORTOGEST_DEMO_PASSWORD:-}" ]; then export HortoGest__DemoPassword="$HORTOGEST_DEMO_PASSWORD"; fi
exec dotnet run --project src/backend/HortoGest.Api --no-build --no-launch-profile --urls http://localhost:5080
