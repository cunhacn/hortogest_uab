#!/usr/bin/env bash
# HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
# Copyright (c) Carlos Cunha 2026
# Regista (ou atualiza) uma empresa ativa no catálogo apontando para uma base já criada (marca as migrações como aplicadas).
# Uso: CATALOG=hortogest_catalog [SERVER_CS=…] ./register_tenant.sh <código> "<nome>" <base> [subdomínio] [NIF]
set -euo pipefail
source "$(dirname "$0")/_dbtool.sh"
CATALOG=${CATALOG:-hortogest_catalog}
CODE=$1; NAME=$2; DBN=$3; SUB=${4:-}; NIF=${5:-}
ARGS=(register --catalog "$(server_cs)" --catalog-db "$CATALOG" --db "$DBN" --code "$CODE" --name "$NAME")
[ -n "$SUB" ] && ARGS+=(--subdomain "$SUB")
[ -n "$NIF" ] && ARGS+=(--nif "$NIF")
[ -n "${SERVER_VERSION:-}" ] && ARGS+=(--server-version "$SERVER_VERSION")
dbtool "${ARGS[@]}"
