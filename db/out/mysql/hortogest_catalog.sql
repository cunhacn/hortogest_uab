/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
-- HortoGest — base de catálogo multi-empresa
-- Motor: MySQL 8.0.16+ (referência: 8.4 LTS). Gerado por db/generate.py a partir de db/model — não editar à mão.
-- Nomes físicos e tipos: db/dialects.py (igual a HortoGest.Infrastructure.Persistence.PhysicalNaming).

CREATE TABLE cat_catalog_key_sequence (
    cks_name VARCHAR(128) NOT NULL  COMMENT 'Nome lógico da tabela (esquema.tabela) cuja chave inteira é gerada.',
    cks_next_value BIGINT NOT NULL  COMMENT 'Próximo valor ainda não reservado.',
    CONSTRAINT pk_catalog_key_sequence PRIMARY KEY (cks_name)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Tabela de chaves — Tabela de chaves do catálogo (padrão Key Table/HiLo): próximo valor das chaves inteiras das tabelas do catálogo e do Identity (ADR-041).';

CREATE TABLE cat_platform_operator (
    plo_usr_id CHAR(36) NOT NULL  COMMENT 'Utilizador global.',
    plo_role VARCHAR(10) DEFAULT 'OPERATOR' NOT NULL  COMMENT 'Papel: OWNER (tudo), OPERATOR (criar/suspender empresas), SUPPORT (só consulta).',
    plo_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    plo_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    plo_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    plo_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    plo_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    plo_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_platform_operator PRIMARY KEY (plo_usr_id),
    CONSTRAINT ck_plo_role CHECK (plo_role IN ('OWNER','OPERATOR','SUPPORT'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Operadores da plataforma — Utilizadores globais com acesso à aplicação de Gestão de Empresas (fornecedor do HortoGest).';

CREATE TABLE cat_tenant (
    tnt_id INT NOT NULL  COMMENT 'Identificador.',
    tnt_code VARCHAR(30) NOT NULL  COMMENT 'Código da empresa (minúsculas, usado no login das apps móveis e no cabeçalho X-Tenant).',
    tnt_name VARCHAR(120) NOT NULL  COMMENT 'Nome comercial apresentado no ecrã de entrada.',
    tnt_legal_name VARCHAR(200)  COMMENT 'Denominação social.',
    tnt_nif VARCHAR(20)  COMMENT 'Número de identificação fiscal (AGT).',
    tnt_country_code CHAR(2) DEFAULT 'AO' NOT NULL  COMMENT 'País (ISO 3166-1 alfa-2).',
    tnt_subdomain VARCHAR(63)  COMMENT 'Subdomínio (ex.: hortomar → hortomar.hortogest.ao); nulo = só por seletor/código.',
    tnt_db_name VARCHAR(63) NOT NULL  COMMENT 'Nome da base de dados da empresa.',
    tnt_db_server_version VARCHAR(20)  COMMENT 'Versão do servidor MySQL da base (opcional; omissão: a da configuração).',
    tnt_connection_ref VARCHAR(100)  COMMENT 'Nome de uma connection string guardada no cofre/configuração (ex.: servidor dedicado); nulo = modelo ConnectionStrings:TenantTemplate. As credenciais nunca ficam no catálogo.',
    tnt_time_zone VARCHAR(40) DEFAULT 'Africa/Luanda' NOT NULL  COMMENT 'Fuso horário IANA da empresa.',
    tnt_locale VARCHAR(10) DEFAULT 'pt-AO' NOT NULL  COMMENT 'Idioma/região por omissão (BCP 47).',
    tnt_provisioned_at DATETIME(6)  COMMENT 'Fim do aprovisionamento da base de dados.',
    tnt_provision_error VARCHAR(500)  COMMENT 'Erro do último aprovisionamento falhado (a empresa fica FAILED até novo aprovisionamento).',
    tnt_archived_at DATETIME(6)  COMMENT 'Data/hora em que a empresa foi arquivada.',
    tnt_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    tnt_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    tnt_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    tnt_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    tnt_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_tenant PRIMARY KEY (tnt_id),
    CONSTRAINT uq_tenant_code UNIQUE (tnt_code),
    CONSTRAINT uq_tenant_nif UNIQUE (tnt_nif),
    CONSTRAINT uq_tenant_subdomain UNIQUE (tnt_subdomain),
    CONSTRAINT uq_tenant_db_name UNIQUE (tnt_db_name),
    CONSTRAINT ck_tnt_code CHECK (REGEXP_LIKE(tnt_code, '^[a-z][a-z0-9-]{1,29}$', 'c')),
    CONSTRAINT ck_tnt_subdomain CHECK (REGEXP_LIKE(tnt_subdomain, '^[a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?$', 'c')),
    CONSTRAINT ck_tnt_db_name CHECK (REGEXP_LIKE(tnt_db_name, '^[a-z_][a-z0-9_]{0,62}$', 'c'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Empresas (tenants) — Empresa cliente do HortoGest. Toda a informação de negócio (utilizadores locais, embarcações, sócios, vendas, despesas) pertence a uma empresa e vive na base de dados indicada em DB_NAME.';

CREATE TABLE cat_tenant_event (
    tne_id BIGINT NOT NULL  COMMENT 'Identificador.',
    tne_tnt_id INT  COMMENT 'Empresa (nulo = operação global).',
    tne_occurred_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC).',
    tne_usr_id CHAR(36)  COMMENT 'Utilizador que fez a operação.',
    tne_action VARCHAR(40) NOT NULL  COMMENT 'Operação (CREATE, PROVISIONED, SUSPEND, RESUME, LOGO, ADD_ADMIN, MIGRATE, ...).',
    tne_details JSON  COMMENT 'Detalhes.',
    CONSTRAINT pk_tenant_event PRIMARY KEY (tne_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Registo de operações do catálogo — Auditoria das operações sobre empresas (criação, suspensão, logótipo, administradores, migrações, logins recusados).';

CREATE TABLE cat_tenant_membership (
    tnm_id INT NOT NULL  COMMENT 'Identificador.',
    tnm_tnt_id INT NOT NULL  COMMENT 'Empresa.',
    tnm_usr_id CHAR(36) NOT NULL  COMMENT 'Utilizador global (Id do ASP.NET Core Identity = plt.APP_USER.USR_ID na base da empresa).',
    tnm_status VARCHAR(10) DEFAULT 'ACTIVE' NOT NULL  COMMENT 'Estado do acesso.',
    tnm_is_tenant_admin TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Administrador da empresa (gere utilizadores e configuração nessa empresa).',
    tnm_last_access_at DATETIME(6)  COMMENT 'Último login nesta empresa.',
    tnm_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    tnm_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    tnm_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    tnm_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    tnm_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_tenant_membership PRIMARY KEY (tnm_id),
    CONSTRAINT uq_tenant_membership_tnt_id_usr_id UNIQUE (tnm_tnt_id, tnm_usr_id),
    CONSTRAINT ck_tnm_status CHECK (tnm_status IN ('ACTIVE','SUSPENDED'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Utilizadores da empresa — Associação de um utilizador global (identity.AspNetUsers) a uma empresa. Os papéis e o âmbito por embarcação ficam na base da empresa (plt.USER_ROLE); aqui só se decide se a pessoa pode entrar nessa empresa.';

CREATE TABLE cat_tenant_migration (
    tmg_id INT NOT NULL  COMMENT 'Identificador.',
    tmg_tnt_id INT NOT NULL  COMMENT 'Empresa.',
    tmg_name VARCHAR(120) NOT NULL  COMMENT 'Nome do ficheiro de migração.',
    tmg_applied_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data de aplicação.',
    CONSTRAINT pk_tenant_migration PRIMARY KEY (tmg_id),
    CONSTRAINT uq_tenant_migration_tnt_id_name UNIQUE (tmg_tnt_id, tmg_name)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Migrações aplicadas — Scripts de db/migrations aplicados à base de cada empresa (as migrações são executadas empresa a empresa).';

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
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Imagem da empresa — Logótipo e cor principal da empresa (UC-CAT-04).';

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
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Suspensão da empresa — Suspensão e reativação de uma empresa (UC-CAT-05); está suspensa enquanto houver uma suspensão sem data de reativação.';

ALTER TABLE cat_tenant_event ADD CONSTRAINT fk_tenant_event_tnt_id FOREIGN KEY (tne_tnt_id) REFERENCES cat_tenant (tnt_id);

ALTER TABLE cat_tenant_membership ADD CONSTRAINT fk_tenant_membership_tnt_id FOREIGN KEY (tnm_tnt_id) REFERENCES cat_tenant (tnt_id);

ALTER TABLE cat_tenant_migration ADD CONSTRAINT fk_tenant_migration_tnt_id FOREIGN KEY (tmg_tnt_id) REFERENCES cat_tenant (tnt_id);

ALTER TABLE cat_company_branding ADD CONSTRAINT fk_company_branding_tnt_id FOREIGN KEY (tbr_tnt_id) REFERENCES cat_tenant (tnt_id);

ALTER TABLE cat_company_suspension ADD CONSTRAINT fk_company_suspension_tnt_id FOREIGN KEY (tsu_tnt_id) REFERENCES cat_tenant (tnt_id);

CREATE INDEX ix_tne_tnt_id ON cat_tenant_event (tne_tnt_id);

CREATE INDEX ix_tnm_tnt_id ON cat_tenant_membership (tnm_tnt_id);

CREATE INDEX ix_tnm_usr ON cat_tenant_membership (tnm_usr_id);

CREATE INDEX ix_tmg_tnt_id ON cat_tenant_migration (tmg_tnt_id);

CREATE INDEX ix_tbr_tnt_id ON cat_company_branding (tbr_tnt_id);

CREATE INDEX ix_tsu_tnt_id ON cat_company_suspension (tsu_tnt_id);

CREATE VIEW cat_vw_tenant_status AS
SELECT t.tnt_id,
       CASE WHEN t.tnt_archived_at IS NOT NULL THEN 'ARCHIVED'
            WHEN EXISTS (SELECT 1 FROM cat_company_suspension s WHERE s.tsu_tnt_id = t.tnt_id AND s.tsu_reactivated_at IS NULL) THEN 'SUSPENDED'
            WHEN t.tnt_provisioned_at IS NOT NULL THEN 'ACTIVE'
            WHEN t.tnt_provision_error IS NOT NULL THEN 'FAILED'
            ELSE 'PROVISIONING' END AS status,
       (SELECT s.tsu_reason FROM cat_company_suspension s WHERE s.tsu_tnt_id = t.tnt_id AND s.tsu_reactivated_at IS NULL ORDER BY s.tsu_suspended_at DESC LIMIT 1) AS status_reason,
       (SELECT m.tmg_name FROM cat_tenant_migration m WHERE m.tmg_tnt_id = t.tnt_id ORDER BY m.tmg_name DESC LIMIT 1) AS last_migration
  FROM cat_tenant t;
