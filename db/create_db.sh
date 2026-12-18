#!/usr/bin/env bash
# HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
# Copyright (c) Carlos Cunha 2026
# Cria (ou recria) a base MySQL de uma EMPRESA — esquema + dados de referência (e demonstração, DEMO=1) — e regista-a no
# catálogo multi-empresa (criado se não existir ou se NEW_CATALOG=1).
# Uso: DB=hortogest_dev TENANT=hortomar TENANT_NAME="Hortomar, Lda." CATALOG=hortogest_catalog [SERVER_CS=…] ./create_db.sh
#      (TENANT= vazio não regista no catálogo)
set -euo pipefail
source "$(dirname "$0")/_dbtool.sh"
DB=${DB:-hortogest_dev}
ARGS=(create-tenant --server "$(server_cs)" --db "$DB" --drop)
[ "${DEMO:-0}" = "1" ] && ARGS+=(--demo)
[ -n "${SERVER_VERSION:-}" ] && ARGS+=(--server-version "$SERVER_VERSION")
dbtool "${ARGS[@]}"
TENANT=${TENANT-hortomar}
if [ -n "$TENANT" ]; then
  export CATALOG=${CATALOG:-hortogest_catalog}
  # NEW_CATALOG=1 recria o catálogo; sem ele, o catálogo só é criado se ainda não existir
  MODE=--if-missing; [ "${NEW_CATALOG:-0}" = "1" ] && MODE=--drop
  CATALOG_MODE=$MODE "$(dirname "$0")/create_catalog.sh"
  "$(dirname "$0")/register_tenant.sh" "$TENANT" "${TENANT_NAME:-Hortomar — Pescas e Comércio, Lda.}" "$DB" "${SUBDOMAIN:-}" "${TENANT_NIF:-}"
fi
