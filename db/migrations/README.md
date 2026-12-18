# Migrações de esquema (MySQL)

A v5.0 é a base: o esquema completo é `db/out/mysql/hortogest_schema.sql` (gerado de `db/model`). Cada alteração posterior
ao esquema das empresas é um ficheiro `AAAA-MM-DD_descricao.sql` nesta pasta, com as instruções MySQL separadas por
`-- @@`. A aplicação de Gestão de Empresas aplica-as empresa a empresa e regista-as em `cat_tenant_migration`.

## Catálogo

As alterações ao esquema do catálogo (`cat_*`) ficam em `catalog/`, com o mesmo formato. Aplicam-se **antes** das migrações
das empresas (a Gestão de Empresas lê o catálogo para escolher as empresas):

```
dotnet run --project src/backend/HortoGest.DbTool -- migrate-catalog --cs "<ligação>" --db <catálogo>
```

Cada migração aplicada fica registada como evento global `CATALOG_MIGRATE` em `cat_tenant_event`; um catálogo criado com o
esquema atual (`create-catalog`) regista-as como já aplicadas.

## v5.1 — CRUD/AD (`2026-12-15_crudad.sql`)

Gerada por `tools/v5_1/crudad_migration.py` a partir dos esquemas v5.0 e v5.1. Ordem: vistas antigas removidas; tabelas
novas (factos: partida, presenças, fim e cancelamento da pesca, certificação, anulação e impressões do documento, crédito do
comprador, fecho e reconciliação do lote, desconto de vales, validação AGT da fatura do fornecedor, credenciais, aprovação
de dispositivos, cópias de segurança, alertas de indicadores); colunas novas na mesma posição do esquema novo; **cópia dos
dados** do estado gravado para os factos; remoção das colunas, tabelas (`FISHING_STATUS_CHANGE`, `STOCK_MOVEMENT`) e
restrições antigas; vistas novas. Verificada aplicando-a a uma base v5.0 com a demonstração: colunas, restrições, índices
e vistas iguais aos de uma base v5.1 criada de raiz.

