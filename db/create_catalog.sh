#!/usr/bin/env bash
# HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
# Copyright (c) Carlos Cunha 2026
# Cria (ou recria) a base de catálogo multi-empresa (MySQL): empresas, associações, operadores e utilizadores globais (Identity).
# Uso: CATALOG=hortogest_catalog [SERVER_CS="Server=…;User Id=…;Password=…"] ./create_catalog.sh
set -euo pipefail
source "$(dirname "$0")/_dbtool.sh"
CATALOG=${CATALOG:-hortogest_catalog}
dbtool create-catalog --cs "$(server_cs)" --db "$CATALOG" "${CATALOG_MODE:---drop}"   # CATALOG_MODE=--if-missing: só se faltar
