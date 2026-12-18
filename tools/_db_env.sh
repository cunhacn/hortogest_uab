# HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
# Copyright (c) Carlos Cunha 2026
# Configuração das bases para a API e a Gestão de Empresas: o mesmo servidor MySQL (SERVER_CS) dos scripts de db/.
source "$(dirname "${BASH_SOURCE[0]}")/../db/_dbtool.sh"
export HortoGest__Catalog__Database="${CATALOG:-hortogest_catalog}"
export ConnectionStrings__Catalog="$(server_cs)"
export ConnectionStrings__TenantTemplate="$(server_cs)"
