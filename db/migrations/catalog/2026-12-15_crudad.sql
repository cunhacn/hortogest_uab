-- HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
-- Copyright (c) Carlos Cunha 2026
-- v5.1 — reorganização CRUD/AD (ADR-052, ADR-053): imagem e suspensão das empresas, cópia dos dados, colunas de estado retiradas
-- e vistas de estado derivado. Gerado por tools/v5_1/crudad_migration.py. Instruções separadas pelas linhas de separação do TenantProvisioner.

CREATE TABLE cat_company_branding (
    tbr_id INT NOT NULL  COMMENT 'Identificador.',
    tbr_tnt_id INT NOT NULL  COMMENT 'Empresa.',
    tbr_primary_color CHAR(7)  COMMENT 'Cor principal (#RRGGBB).',
    tbr_logo LONGBLOB  COMMENT 'Logótipo.',
    tbr_logo_mime VARCHAR(40)  COMMENT 'Tipo MIME do logótipo.',
    tbr_logo_updated_at DATETIME(6)  COMMENT 'Última alteração do logótipo.',
    tbr_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    tbr_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    tbr_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    tbr_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    tbr_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_company_branding PRIMARY KEY (tbr_id),
    CONSTRAINT uq_company_branding_tnt_id UNIQUE (tbr_tnt_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Imagem da empresa — Logótipo e cor principal da empresa (UC-CAT-04).'
-- @@
CREATE TABLE cat_company_suspension (
    tsu_id INT NOT NULL  COMMENT 'Identificador.',
    tsu_tnt_id INT NOT NULL  COMMENT 'Empresa.',
    tsu_reason VARCHAR(300) NOT NULL  COMMENT 'Motivo.',
    tsu_suspended_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Início.',
    tsu_suspended_by CHAR(36)  COMMENT 'Operador.',
    tsu_reactivated_at DATETIME(6)  COMMENT 'Reativação.',
    tsu_reactivated_by CHAR(36)  COMMENT 'Operador da reativação.',
    tsu_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    tsu_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    tsu_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    tsu_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    tsu_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_company_suspension PRIMARY KEY (tsu_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Suspensão da empresa — Suspensão e reativação de uma empresa (UC-CAT-05); está suspensa enquanto houver uma suspensão sem data de reativação.'
-- @@
ALTER TABLE cat_company_branding ADD CONSTRAINT fk_company_branding_tnt_id FOREIGN KEY (tbr_tnt_id) REFERENCES cat_tenant (tnt_id)
-- @@
ALTER TABLE cat_company_suspension ADD CONSTRAINT fk_company_suspension_tnt_id FOREIGN KEY (tsu_tnt_id) REFERENCES cat_tenant (tnt_id)
-- @@
CREATE INDEX ix_tbr_tnt_id ON cat_company_branding (tbr_tnt_id)
-- @@
CREATE INDEX ix_tsu_tnt_id ON cat_company_suspension (tsu_tnt_id)
-- @@
ALTER TABLE cat_tenant ADD COLUMN tnt_provision_error VARCHAR(500)  COMMENT 'Erro do último aprovisionamento falhado (a empresa fica FAILED até novo aprovisionamento).' AFTER tnt_provisioned_at
-- @@
ALTER TABLE cat_tenant ADD COLUMN tnt_archived_at DATETIME(6)  COMMENT 'Data/hora em que a empresa foi arquivada.' AFTER tnt_provision_error
-- @@
INSERT INTO cat_company_branding (tbr_id, tbr_tnt_id, tbr_primary_color, tbr_logo, tbr_logo_mime, tbr_logo_updated_at, tbr_created_at, tbr_row_version)
SELECT tnt_id, tnt_id, tnt_primary_color, tnt_logo, tnt_logo_mime, tnt_logo_updated_at, UTC_TIMESTAMP(6), 1
  FROM cat_tenant WHERE tnt_primary_color IS NOT NULL OR tnt_logo IS NOT NULL
-- @@
INSERT INTO cat_company_suspension (tsu_id, tsu_tnt_id, tsu_reason, tsu_suspended_at, tsu_suspended_by, tsu_created_at, tsu_row_version)
SELECT tnt_id, tnt_id, COALESCE(tnt_status_reason, 'Suspensa (v5.0)'), COALESCE(tnt_updated_at, tnt_created_at), tnt_updated_by, UTC_TIMESTAMP(6), 1
  FROM cat_tenant WHERE tnt_status = 'SUSPENDED'
-- @@
UPDATE cat_tenant SET tnt_archived_at = COALESCE(tnt_updated_at, tnt_created_at) WHERE tnt_status = 'ARCHIVED'
-- @@
UPDATE cat_tenant SET tnt_provision_error = COALESCE(tnt_status_reason, 'Falhou') WHERE tnt_status = 'FAILED'
-- @@
UPDATE cat_tenant SET tnt_provisioned_at = NULL WHERE tnt_status IN ('FAILED','PROVISIONING')
-- @@
ALTER TABLE cat_tenant DROP CHECK ck_tnt_status
-- @@
ALTER TABLE cat_tenant DROP CHECK ck_tnt_primary_color
-- @@
ALTER TABLE cat_tenant DROP CHECK ck_tnt_logo_mime
-- @@
ALTER TABLE cat_tenant DROP COLUMN tnt_status, DROP COLUMN tnt_status_reason, DROP COLUMN tnt_primary_color, DROP COLUMN tnt_logo, DROP COLUMN tnt_logo_mime, DROP COLUMN tnt_logo_updated_at
-- @@
INSERT INTO cat_catalog_key_sequence (cks_name, cks_next_value)
SELECT 'cat.company_branding', (SELECT COALESCE(MAX(tbr_id), 0) + 1 FROM cat_company_branding)
ON DUPLICATE KEY UPDATE cks_next_value = GREATEST(cks_next_value, (SELECT COALESCE(MAX(tbr_id), 0) + 1 FROM cat_company_branding))
-- @@
INSERT INTO cat_catalog_key_sequence (cks_name, cks_next_value)
SELECT 'cat.company_suspension', (SELECT COALESCE(MAX(tsu_id), 0) + 1 FROM cat_company_suspension)
ON DUPLICATE KEY UPDATE cks_next_value = GREATEST(cks_next_value, (SELECT COALESCE(MAX(tsu_id), 0) + 1 FROM cat_company_suspension))
-- @@
CREATE VIEW cat_vw_tenant_status AS
SELECT t.tnt_id,
       CASE WHEN t.tnt_archived_at IS NOT NULL THEN 'ARCHIVED'
            WHEN EXISTS (SELECT 1 FROM cat_company_suspension s WHERE s.tsu_tnt_id = t.tnt_id AND s.tsu_reactivated_at IS NULL) THEN 'SUSPENDED'
            WHEN t.tnt_provisioned_at IS NOT NULL THEN 'ACTIVE'
            WHEN t.tnt_provision_error IS NOT NULL THEN 'FAILED'
            ELSE 'PROVISIONING' END AS status,
       (SELECT s.tsu_reason FROM cat_company_suspension s WHERE s.tsu_tnt_id = t.tnt_id AND s.tsu_reactivated_at IS NULL ORDER BY s.tsu_suspended_at DESC LIMIT 1) AS status_reason,
       (SELECT m.tmg_name FROM cat_tenant_migration m WHERE m.tmg_tnt_id = t.tnt_id ORDER BY m.tmg_name DESC LIMIT 1) AS last_migration
  FROM cat_tenant t
