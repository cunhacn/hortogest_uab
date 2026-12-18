-- HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
-- Copyright (c) Carlos Cunha 2026
-- v5.1 — reorganização CRUD/AD (ADR-052, ADR-053): tabelas de factos novas, cópia dos dados, colunas de estado retiradas
-- e vistas de estado derivado. Gerado por tools/v5_1/crudad_migration.py. Instruções separadas pelas linhas de separação do TenantProvisioner.

DROP VIEW IF EXISTS emd_vw_trip_economics
-- @@
DROP VIEW IF EXISTS emd_mv_daily_sales
-- @@
DROP VIEW IF EXISTS ems_vw_expense_cost
-- @@
DROP VIEW IF EXISTS fss_vw_landing_balance
-- @@
DROP VIEW IF EXISTS fss_vw_receivables_aging
-- @@
DROP VIEW IF EXISTS fss_vw_open_items
-- @@
DROP VIEW IF EXISTS fps_vw_crew_activity
-- @@
DROP VIEW IF EXISTS fps_vw_fleet_status
-- @@
CREATE TABLE plt_user_credential (
    ucr_id INT NOT NULL  COMMENT 'Identificador.',
    ucr_usr_id CHAR(36) NOT NULL  COMMENT 'Utilizador.',
    ucr_pin_hash VARCHAR(200)  COMMENT 'Hash do PIN (PBKDF2).',
    ucr_two_factor_enabled TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Segundo fator ativo.',
    ucr_changed_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Última alteração.',
    ucr_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    ucr_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    ucr_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    ucr_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    ucr_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_user_credential PRIMARY KEY (ucr_id),
    CONSTRAINT uq_user_credential_usr_id UNIQUE (ucr_usr_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Credenciais do utilizador — PIN do utilizador (bordo e supervisor do POS) e indicação do segundo fator ativo (UC-PLT-14). O segredo TOTP fica no Identity do catálogo.'
-- @@
CREATE TABLE plt_device_approval (
    dap_id INT NOT NULL  COMMENT 'Identificador.',
    dap_dev_id CHAR(36) NOT NULL  COMMENT 'Dispositivo.',
    dap_decision VARCHAR(10) NOT NULL  COMMENT 'Decisão.',
    dap_decided_by CHAR(36)  COMMENT 'Administrador.',
    dap_decided_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC).',
    dap_reason VARCHAR(300)  COMMENT 'Motivo.',
    dap_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    dap_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    dap_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    dap_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    dap_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_device_approval PRIMARY KEY (dap_id),
    CONSTRAINT ck_dap_decision CHECK (dap_decision IN ('APPROVED','BLOCKED','RETIRED'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Aprovação do dispositivo — Aprovação, bloqueio ou retirada de um tablet ou POS registado, pelo administrador (UC-PLT-03b). Vale a decisão mais recente.'
-- @@
CREATE TABLE plt_backup_record (
    bkr_id INT NOT NULL  COMMENT 'Identificador.',
    bkr_started_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Início.',
    bkr_finished_at DATETIME(6)  COMMENT 'Fim.',
    bkr_size_bytes BIGINT  COMMENT 'Tamanho.',
    bkr_location VARCHAR(300) NOT NULL  COMMENT 'Local de armazenamento.',
    bkr_result VARCHAR(10) DEFAULT 'RUNNING' NOT NULL  COMMENT 'Resultado.',
    bkr_message VARCHAR(500)  COMMENT 'Mensagem de erro.',
    bkr_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    bkr_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    bkr_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    bkr_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    bkr_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_backup_record PRIMARY KEY (bkr_id),
    CONSTRAINT ck_bkr_result CHECK (bkr_result IN ('RUNNING','OK','FAILED'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Cópia de segurança — Registo de cada cópia de segurança da base da empresa (UC-PLT-10).'
-- @@
CREATE TABLE fps_fishing_departure (
    fdp_uid CHAR(36) NOT NULL  COMMENT 'Identificador (UUID v7, pode nascer offline).',
    fdp_fis_uid CHAR(36) NOT NULL  COMMENT 'Pesca.',
    fdp_actual_departure_at DATETIME(6) NOT NULL  COMMENT 'Partida efetiva.',
    fdp_departure_por_id INT  COMMENT 'Porto de partida efetivo.',
    fdp_fuel_on_board_l DECIMAL(9,2)  COMMENT 'Gasóleo a bordo à partida, em litros.',
    fdp_engine_hours DECIMAL(10,1)  COMMENT 'Contador de horas do motor à partida.',
    fdp_master_emp_id INT  COMMENT 'Mestre que iniciou a pesca.',
    fdp_remarks VARCHAR(500)  COMMENT 'Observações à partida.',
    fdp_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    fdp_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    fdp_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    fdp_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    fdp_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    fdp_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    fdp_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_fishing_departure PRIMARY KEY (fdp_uid),
    CONSTRAINT uq_fishing_departure_fis_uid UNIQUE (fdp_fis_uid),
    CONSTRAINT ck_fdp_fuel_on_board_l CHECK (fdp_fuel_on_board_l >= 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Partida da pesca — Início da pesca a bordo ou no backoffice (UC-FPS-09): partida efetiva, porto, gasóleo e horas de motor à saída. Uma por pesca.'
-- @@
CREATE TABLE fps_departure_attendance (
    dat_uid CHAR(36) NOT NULL  COMMENT 'Identificador (UUID v7, pode nascer offline).',
    dat_fdp_uid CHAR(36) NOT NULL  COMMENT 'Partida.',
    dat_emp_id INT NOT NULL  COMMENT 'Tripulante.',
    dat_ejc_id INT NOT NULL  COMMENT 'Categoria a bordo.',
    dat_present TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Se está a bordo (1) ou faltou (0).',
    dat_last_minute TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Tripulante acrescentado à partida, fora da escala.',
    dat_absence_reason VARCHAR(200)  COMMENT 'Motivo da falta.',
    dat_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    dat_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    dat_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    dat_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    dat_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    dat_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    dat_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_departure_attendance PRIMARY KEY (dat_uid),
    CONSTRAINT uq_departure_attendance_fdp_uid_emp_id UNIQUE (dat_fdp_uid, dat_emp_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Presença à partida — Presença de cada tripulante à partida, incluindo tripulantes de última hora não escalados (FPL-011).'
-- @@
CREATE TABLE fps_fishing_completion (
    fcm_uid CHAR(36) NOT NULL  COMMENT 'Identificador (UUID v7, pode nascer offline).',
    fcm_fis_uid CHAR(36) NOT NULL  COMMENT 'Pesca.',
    fcm_actual_return_at DATETIME(6) NOT NULL  COMMENT 'Regresso efetivo.',
    fcm_landing_por_id INT NOT NULL  COMMENT 'Porto de desembarque.',
    fcm_fuel_left_l DECIMAL(9,2)  COMMENT 'Gasóleo restante, em litros.',
    fcm_miles_nm DECIMAL(10,1)  COMMENT 'Milhas náuticas percorridas.',
    fcm_engine_hours DECIMAL(10,1)  COMMENT 'Contador de horas do motor no regresso.',
    fcm_remarks VARCHAR(500)  COMMENT 'Observações.',
    fcm_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    fcm_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    fcm_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    fcm_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    fcm_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    fcm_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    fcm_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_fishing_completion PRIMARY KEY (fcm_uid),
    CONSTRAINT uq_fishing_completion_fis_uid UNIQUE (fcm_fis_uid),
    CONSTRAINT ck_fcm_fuel_left_l CHECK (fcm_fuel_left_l >= 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Fim da pesca — Finalização da pesca (UC-FPS-11): regresso efetivo, porto de desembarque, gasóleo restante, milhas e horas de motor. Origina o evento fps.fishing.completed.v1.'
-- @@
CREATE TABLE fps_fishing_cancellation (
    fcn_uid CHAR(36) NOT NULL  COMMENT 'Identificador (UUID v7, pode nascer offline).',
    fcn_fis_uid CHAR(36) NOT NULL  COMMENT 'Pesca.',
    fcn_reason_code VARCHAR(20) NOT NULL  COMMENT 'Motivo do cancelamento.',
    fcn_reason_text VARCHAR(300)  COMMENT 'Descrição do cancelamento.',
    fcn_cancelled_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) do cancelamento.',
    fcn_source VARCHAR(10) DEFAULT 'MANUAL' NOT NULL  COMMENT 'Origem: MANUAL ou SCHEDULER.',
    fcn_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    fcn_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    fcn_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    fcn_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    fcn_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    fcn_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    fcn_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_fishing_cancellation PRIMARY KEY (fcn_uid),
    CONSTRAINT uq_fishing_cancellation_fis_uid UNIQUE (fcn_fis_uid),
    CONSTRAINT ck_fcn_reason_code CHECK (fcn_reason_code IN ('WEATHER','VESSEL_UNAVAILABLE','CREW','LICENSE','MANAGEMENT','OVERDUE','OTHER')),
    CONSTRAINT ck_fcn_source CHECK (fcn_source IN ('MANUAL','SCHEDULER'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Cancelamento da pesca — Cancelamento de uma pesca planeada ou pendente (UC-FPS-12), manual ou pelo agendador (FPL-005).'
-- @@
CREATE TABLE fss_buyer_credit (
    bcr_uid CHAR(36) NOT NULL  COMMENT 'Identificador (UUID v7, pode nascer offline).',
    bcr_buy_uid CHAR(36) NOT NULL  COMMENT 'Comprador.',
    bcr_credit_limit DECIMAL(18,2) NOT NULL  COMMENT 'Limite de crédito (0 = sem crédito).',
    bcr_term_days SMALLINT NOT NULL  COMMENT 'Prazo de pagamento, em dias.',
    bcr_valid_from DATE NOT NULL  COMMENT 'Início da validade.',
    bcr_valid_to DATE  COMMENT 'Fim da validade.',
    bcr_authorized_by CHAR(36) NOT NULL  COMMENT 'Utilizador da Direção que autorizou.',
    bcr_authorized_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) da autorização.',
    bcr_reason VARCHAR(300)  COMMENT 'Justificação.',
    bcr_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    bcr_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    bcr_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    bcr_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    bcr_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    bcr_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    bcr_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_buyer_credit PRIMARY KEY (bcr_uid),
    CONSTRAINT ck_bcr_credit_limit CHECK (bcr_credit_limit >= 0),
    CONSTRAINT ck_bcr_term_days CHECK (bcr_term_days >= 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Crédito do comprador — Autorização de crédito de um comprador pela Direção (UC-FSS-09a): limite, prazo e validade. Vale a autorização mais recente em vigor.'
-- @@
CREATE TABLE fss_lot_closure (
    lcl_uid CHAR(36) NOT NULL  COMMENT 'Identificador (UUID v7, pode nascer offline).',
    lcl_lnd_uid CHAR(36) NOT NULL  COMMENT 'Lote.',
    lcl_closed_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) do fecho.',
    lcl_closed_by CHAR(36)  COMMENT 'Utilizador que fechou.',
    lcl_reopened_at DATETIME(6)  COMMENT 'Data/hora da reabertura.',
    lcl_reopen_reason VARCHAR(300)  COMMENT 'Motivo da reabertura.',
    lcl_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    lcl_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    lcl_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    lcl_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    lcl_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    lcl_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    lcl_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_lot_closure PRIMARY KEY (lcl_uid),
    CONSTRAINT ck_lcl_reopen CHECK (lcl_reopened_at IS NULL OR lcl_reopen_reason IS NOT NULL)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Fecho do lote — Fecho do lote desembarcado (UC-FSS-15); uma reabertura justificada marca o fecho como reaberto.'
-- @@
CREATE TABLE fss_lot_closure_item (
    lci_uid CHAR(36) NOT NULL  COMMENT 'Identificador (UUID v7, pode nascer offline).',
    lci_lnd_uid CHAR(36) NOT NULL  COMMENT 'Lote.',
    lci_prd_id INT NOT NULL  COMMENT 'Produto.',
    lci_item_type VARCHAR(15) NOT NULL  COMMENT 'Tipo de saída.',
    lci_boxes DECIMAL(7,1) NOT NULL  COMMENT 'Caixas (negativas só em acertos).',
    lci_weight_kg DECIMAL(10,1)  COMMENT 'Peso em kg.',
    lci_emp_id INT  COMMENT 'Tripulante (quinhão em peixe).',
    lci_fsb_uid CHAR(36)  COMMENT 'Barco de apoio.',
    lci_reason VARCHAR(200)  COMMENT 'Motivo.',
    lci_occurred_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC).',
    lci_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    lci_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    lci_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    lci_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    lci_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    lci_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    lci_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_lot_closure_item PRIMARY KEY (lci_uid),
    CONSTRAINT ck_lci_item_type CHECK (lci_item_type IN ('CREW_SHARE','SUPPORT_BOAT','LOSS','DONATION','ADJUSTMENT')),
    CONSTRAINT ck_lci_boxes CHECK (lci_boxes <> 0),
    CONSTRAINT ck_lci_refs CHECK ((lci_item_type <> 'CREW_SHARE' OR lci_emp_id IS NOT NULL) AND (lci_item_type <> 'SUPPORT_BOAT' OR lci_fsb_uid IS NOT NULL) AND (lci_item_type NOT IN ('LOSS','ADJUSTMENT') OR lci_reason IS NOT NULL) AND (lci_item_type = 'ADJUSTMENT' OR lci_boxes > 0))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Saída do lote (não venda) — Saídas do lote que não são vendas: quinhão em peixe, barcos de apoio pagos em peixe, perdas, doações e acertos (UC-FSS-15). Substitui STOCK_MOVEMENT; as vendas saem das linhas dos documentos.'
-- @@
CREATE TABLE fss_lot_reconciliation (
    lrc_uid CHAR(36) NOT NULL  COMMENT 'Identificador (UUID v7, pode nascer offline).',
    lrc_lnd_uid CHAR(36) NOT NULL  COMMENT 'Lote.',
    lrc_fis_uid CHAR(36) NOT NULL  COMMENT 'Pesca de origem.',
    lrc_estimated_kg DECIMAL(10,1)  COMMENT 'Captura estimada a bordo (porões).',
    lrc_landed_boxes DECIMAL(9,1) NOT NULL  COMMENT 'Caixas desembarcadas.',
    lrc_accounted_boxes DECIMAL(9,1) NOT NULL  COMMENT 'Caixas justificadas (vendas, quinhão, apoio, outras saídas).',
    lrc_difference_boxes DECIMAL(9,1) NOT NULL  COMMENT 'Diferença (desembarcado − justificado).',
    lrc_reconciled_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) da reconciliação.',
    lrc_reconciled_by CHAR(36)  COMMENT 'Utilizador (Financeiro).',
    lrc_remarks VARCHAR(500)  COMMENT 'Observações.',
    lrc_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    lrc_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    lrc_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    lrc_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    lrc_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_lot_reconciliation PRIMARY KEY (lrc_uid),
    CONSTRAINT uq_lot_reconciliation_lnd_uid UNIQUE (lrc_lnd_uid)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Reconciliação do lote — Reconciliação do lote com a pesca de origem (UC-FSS-10): desembarcado = vendido + quinhão + barcos de apoio + outras saídas.'
-- @@
CREATE TABLE fss_document_certification (
    dce_uid CHAR(36) NOT NULL  COMMENT 'Identificador (UUID v7, pode nascer offline).',
    dce_sdc_uid CHAR(36) NOT NULL  COMMENT 'Documento.',
    dce_ser_id INT NOT NULL  COMMENT 'Série.',
    dce_number INT NOT NULL  COMMENT 'Número sequencial na série.',
    dce_document_no VARCHAR(60) NOT NULL  COMMENT 'Número do documento (ex.: FR HGPAB12FR2026/57).',
    dce_is_contingency TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Emitido em contingência (sem rede, numeração do POS).',
    dce_previous_sdc_uid CHAR(36)  COMMENT 'Documento anterior na cadeia da série.',
    dce_chain_hash CHAR(64)  COMMENT 'Hash SHA-256 em cadeia (FSSR-004).',
    dce_jws_signature VARCHAR(1024)  COMMENT 'Assinatura JWS RS256 (FSSR-005).',
    dce_signing_key_version SMALLINT  COMMENT 'Versão da chave usada.',
    dce_qr_payload VARCHAR(1000)  COMMENT 'Conteúdo do código QR.',
    dce_signed_at DATETIME(6)  COMMENT 'Data/hora (UTC) da assinatura.',
    dce_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    dce_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    dce_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    dce_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    dce_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    dce_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    dce_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_document_certification PRIMARY KEY (dce_uid),
    CONSTRAINT uq_document_certification_sdc_uid UNIQUE (dce_sdc_uid),
    CONSTRAINT uq_document_certification_document_no UNIQUE (dce_document_no),
    CONSTRAINT uq_document_certification_ser_id_number UNIQUE (dce_ser_id, dce_number),
    CONSTRAINT ck_dce_number CHECK (dce_number > 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Certificação do documento — Numeração na série, encadeamento e assinatura de cada documento de venda (UC-FSS-06, incluído na emissão). Uma por documento; o número é dado pelo servidor ou, em contingência, pelo POS; a assinatura é sempre do servidor.'
-- @@
CREATE TABLE fss_document_cancellation (
    dca_uid CHAR(36) NOT NULL  COMMENT 'Identificador (UUID v7, pode nascer offline).',
    dca_sdc_uid CHAR(36) NOT NULL  COMMENT 'Documento anulado.',
    dca_reason VARCHAR(300) NOT NULL  COMMENT 'Motivo da anulação.',
    dca_cancelled_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) da anulação.',
    dca_cancelled_by CHAR(36)  COMMENT 'Utilizador (Financeiro ou Direção).',
    dca_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    dca_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    dca_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    dca_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    dca_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_document_cancellation PRIMARY KEY (dca_uid),
    CONSTRAINT uq_document_cancellation_sdc_uid UNIQUE (dca_sdc_uid)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Anulação do documento — Anulação de um documento de venda com motivo (UC-FSS-08b). O estado A do documento é derivado; a anulação é comunicada à AGT.'
-- @@
CREATE TABLE fss_print_record (
    prr_uid CHAR(36) NOT NULL  COMMENT 'Identificador (UUID v7, pode nascer offline).',
    prr_sdc_uid CHAR(36) NOT NULL  COMMENT 'Documento.',
    prr_printed_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC).',
    prr_printed_by CHAR(36)  COMMENT 'Utilizador.',
    prr_channel VARCHAR(10) DEFAULT 'POS' NOT NULL  COMMENT 'Canal: POS ou WEB.',
    prr_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    prr_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    prr_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    prr_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    prr_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    prr_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    prr_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_print_record PRIMARY KEY (prr_uid),
    CONSTRAINT ck_prr_channel CHECK (prr_channel IN ('POS','WEB'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Impressão do documento — Cada impressão do talão ou do PDF (UC-FSS-14); a partir da segunda é uma 2.ª via.'
-- @@
CREATE TABLE ems_payroll_advance_deduction (
    pad_id INT NOT NULL  COMMENT 'Identificador.',
    pad_pyi_id INT NOT NULL  COMMENT 'Linha do processamento.',
    pad_ead_uid CHAR(36) NOT NULL  COMMENT 'Adiantamento descontado.',
    pad_amount DECIMAL(18,2) NOT NULL  COMMENT 'Valor descontado.',
    pad_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    pad_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    pad_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    pad_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    pad_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_payroll_advance_deduction PRIMARY KEY (pad_id),
    CONSTRAINT uq_payroll_advance_deduction_ead_uid UNIQUE (pad_ead_uid),
    CONSTRAINT ck_pad_amount CHECK (pad_amount > 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Desconto de adiantamento — Desconto de um adiantamento (vale) numa linha do processamento de remunerações (parte do processamento, UC-EMS-07).'
-- @@
CREATE TABLE ems_supplier_invoice_check (
    sic_id INT NOT NULL  COMMENT 'Identificador.',
    sic_exp_uid CHAR(36) NOT NULL  COMMENT 'Despesa.',
    sic_result VARCHAR(10) NOT NULL  COMMENT 'Resultado da validação.',
    sic_validated_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) da validação.',
    sic_deductible_tax_pct DECIMAL(7,4) DEFAULT 0 NOT NULL  COMMENT 'Percentagem de IVA dedutível.',
    sic_response JSON  COMMENT 'Resposta da AGT.',
    sic_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    sic_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    sic_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    sic_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    sic_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_supplier_invoice_check PRIMARY KEY (sic_id),
    CONSTRAINT uq_supplier_invoice_check_exp_uid UNIQUE (sic_exp_uid),
    CONSTRAINT ck_sic_result CHECK (sic_result IN ('ACCEPTED','REJECTED','NOT_FOUND'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Validação da fatura do fornecedor — Validação na AGT da fatura eletrónica do fornecedor associada a uma despesa (UC-EMS-10) e percentagem de IVA dedutível.'
-- @@
CREATE TABLE emd_kpi_alert (
    kal_id INT NOT NULL  COMMENT 'Identificador.',
    kal_kpi_code VARCHAR(30) NOT NULL  COMMENT 'Indicador.',
    kal_kpt_id INT NOT NULL  COMMENT 'Meta.',
    kal_vsl_id INT  COMMENT 'Embarcação (se aplicável).',
    kal_period_start DATE NOT NULL  COMMENT 'Início do período avaliado.',
    kal_level VARCHAR(8) NOT NULL  COMMENT 'Nível.',
    kal_value DECIMAL(18,4) NOT NULL  COMMENT 'Valor do indicador.',
    kal_raised_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC).',
    kal_acknowledged_at DATETIME(6)  COMMENT 'Visto pela Direção.',
    kal_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    kal_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    kal_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    kal_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    kal_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_kpi_alert PRIMARY KEY (kal_id),
    CONSTRAINT uq_kpi_alert_kpt_id_period_start_level UNIQUE (kal_kpt_id, kal_period_start, kal_level),
    CONSTRAINT ck_kal_level CHECK (kal_level IN ('WARNING','CRITICAL'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Alerta de meta — Alerta gerado quando um indicador ultrapassa o limiar de aviso ou crítico da meta (UC-EMD-06, tarefa emd.alerts).'
-- @@
ALTER TABLE plt_user_credential ADD CONSTRAINT fk_user_credential_usr_id FOREIGN KEY (ucr_usr_id) REFERENCES plt_app_user (usr_id)
-- @@
ALTER TABLE plt_device_approval ADD CONSTRAINT fk_device_approval_dev_id FOREIGN KEY (dap_dev_id) REFERENCES plt_device (dev_id)
-- @@
ALTER TABLE fps_fishing_departure ADD CONSTRAINT fk_fishing_departure_fis_uid FOREIGN KEY (fdp_fis_uid) REFERENCES fps_fishing (fis_uid)
-- @@
ALTER TABLE fps_fishing_departure ADD CONSTRAINT fk_fishing_departure_departure_por_id FOREIGN KEY (fdp_departure_por_id) REFERENCES core_port (por_id)
-- @@
ALTER TABLE fps_fishing_departure ADD CONSTRAINT fk_fishing_departure_master_emp_id FOREIGN KEY (fdp_master_emp_id) REFERENCES fps_employee (emp_id)
-- @@
ALTER TABLE fps_fishing_departure ADD CONSTRAINT fk_fishing_departure_origin_dev_id FOREIGN KEY (fdp_origin_dev_id) REFERENCES plt_device (dev_id)
-- @@
ALTER TABLE fps_departure_attendance ADD CONSTRAINT fk_departure_attendance_fdp_uid FOREIGN KEY (dat_fdp_uid) REFERENCES fps_fishing_departure (fdp_uid)
-- @@
ALTER TABLE fps_departure_attendance ADD CONSTRAINT fk_departure_attendance_emp_id FOREIGN KEY (dat_emp_id) REFERENCES fps_employee (emp_id)
-- @@
ALTER TABLE fps_departure_attendance ADD CONSTRAINT fk_departure_attendance_ejc_id FOREIGN KEY (dat_ejc_id) REFERENCES fps_employee_job_category (ejc_id)
-- @@
ALTER TABLE fps_departure_attendance ADD CONSTRAINT fk_departure_attendance_origin_dev_id FOREIGN KEY (dat_origin_dev_id) REFERENCES plt_device (dev_id)
-- @@
ALTER TABLE fps_fishing_completion ADD CONSTRAINT fk_fishing_completion_fis_uid FOREIGN KEY (fcm_fis_uid) REFERENCES fps_fishing (fis_uid)
-- @@
ALTER TABLE fps_fishing_completion ADD CONSTRAINT fk_fishing_completion_landing_por_id FOREIGN KEY (fcm_landing_por_id) REFERENCES core_port (por_id)
-- @@
ALTER TABLE fps_fishing_completion ADD CONSTRAINT fk_fishing_completion_origin_dev_id FOREIGN KEY (fcm_origin_dev_id) REFERENCES plt_device (dev_id)
-- @@
ALTER TABLE fps_fishing_cancellation ADD CONSTRAINT fk_fishing_cancellation_fis_uid FOREIGN KEY (fcn_fis_uid) REFERENCES fps_fishing (fis_uid)
-- @@
ALTER TABLE fps_fishing_cancellation ADD CONSTRAINT fk_fishing_cancellation_origin_dev_id FOREIGN KEY (fcn_origin_dev_id) REFERENCES plt_device (dev_id)
-- @@
ALTER TABLE fss_buyer_credit ADD CONSTRAINT fk_buyer_credit_buy_uid FOREIGN KEY (bcr_buy_uid) REFERENCES fss_buyer (buy_uid)
-- @@
ALTER TABLE fss_buyer_credit ADD CONSTRAINT fk_buyer_credit_origin_dev_id FOREIGN KEY (bcr_origin_dev_id) REFERENCES plt_device (dev_id)
-- @@
ALTER TABLE fss_lot_closure ADD CONSTRAINT fk_lot_closure_lnd_uid FOREIGN KEY (lcl_lnd_uid) REFERENCES fss_landing (lnd_uid)
-- @@
ALTER TABLE fss_lot_closure ADD CONSTRAINT fk_lot_closure_origin_dev_id FOREIGN KEY (lcl_origin_dev_id) REFERENCES plt_device (dev_id)
-- @@
ALTER TABLE fss_lot_closure_item ADD CONSTRAINT fk_lot_closure_item_lnd_uid FOREIGN KEY (lci_lnd_uid) REFERENCES fss_landing (lnd_uid)
-- @@
ALTER TABLE fss_lot_closure_item ADD CONSTRAINT fk_lot_closure_item_prd_id FOREIGN KEY (lci_prd_id) REFERENCES fss_product (prd_id)
-- @@
ALTER TABLE fss_lot_closure_item ADD CONSTRAINT fk_lot_closure_item_emp_id FOREIGN KEY (lci_emp_id) REFERENCES fps_employee (emp_id)
-- @@
ALTER TABLE fss_lot_closure_item ADD CONSTRAINT fk_lot_closure_item_fsb_uid FOREIGN KEY (lci_fsb_uid) REFERENCES fps_fishing_support_boats (fsb_uid)
-- @@
ALTER TABLE fss_lot_closure_item ADD CONSTRAINT fk_lot_closure_item_origin_dev_id FOREIGN KEY (lci_origin_dev_id) REFERENCES plt_device (dev_id)
-- @@
ALTER TABLE fss_lot_reconciliation ADD CONSTRAINT fk_lot_reconciliation_lnd_uid FOREIGN KEY (lrc_lnd_uid) REFERENCES fss_landing (lnd_uid)
-- @@
ALTER TABLE fss_lot_reconciliation ADD CONSTRAINT fk_lot_reconciliation_fis_uid FOREIGN KEY (lrc_fis_uid) REFERENCES fps_fishing (fis_uid)
-- @@
ALTER TABLE fss_document_certification ADD CONSTRAINT fk_document_certification_sdc_uid FOREIGN KEY (dce_sdc_uid) REFERENCES fss_sales_document (sdc_uid)
-- @@
ALTER TABLE fss_document_certification ADD CONSTRAINT fk_document_certification_ser_id FOREIGN KEY (dce_ser_id) REFERENCES fss_invoice_series (ser_id)
-- @@
ALTER TABLE fss_document_certification ADD CONSTRAINT fk_document_certification_previous_sdc_uid FOREIGN KEY (dce_previous_sdc_uid) REFERENCES fss_sales_document (sdc_uid)
-- @@
ALTER TABLE fss_document_certification ADD CONSTRAINT fk_document_certification_origin_dev_id FOREIGN KEY (dce_origin_dev_id) REFERENCES plt_device (dev_id)
-- @@
ALTER TABLE fss_document_cancellation ADD CONSTRAINT fk_document_cancellation_sdc_uid FOREIGN KEY (dca_sdc_uid) REFERENCES fss_sales_document (sdc_uid)
-- @@
ALTER TABLE fss_print_record ADD CONSTRAINT fk_print_record_sdc_uid FOREIGN KEY (prr_sdc_uid) REFERENCES fss_sales_document (sdc_uid)
-- @@
ALTER TABLE fss_print_record ADD CONSTRAINT fk_print_record_origin_dev_id FOREIGN KEY (prr_origin_dev_id) REFERENCES plt_device (dev_id)
-- @@
ALTER TABLE ems_payroll_advance_deduction ADD CONSTRAINT fk_payroll_advance_deduction_pyi_id FOREIGN KEY (pad_pyi_id) REFERENCES ems_payroll_item (pyi_id)
-- @@
ALTER TABLE ems_payroll_advance_deduction ADD CONSTRAINT fk_payroll_advance_deduction_ead_uid FOREIGN KEY (pad_ead_uid) REFERENCES ems_employee_advance (ead_uid)
-- @@
ALTER TABLE ems_supplier_invoice_check ADD CONSTRAINT fk_supplier_invoice_check_exp_uid FOREIGN KEY (sic_exp_uid) REFERENCES ems_expense (exp_uid)
-- @@
ALTER TABLE emd_kpi_alert ADD CONSTRAINT fk_kpi_alert_kpi_code FOREIGN KEY (kal_kpi_code) REFERENCES emd_kpi_definition (kpi_code)
-- @@
ALTER TABLE emd_kpi_alert ADD CONSTRAINT fk_kpi_alert_kpt_id FOREIGN KEY (kal_kpt_id) REFERENCES emd_kpi_target (kpt_id)
-- @@
ALTER TABLE emd_kpi_alert ADD CONSTRAINT fk_kpi_alert_vsl_id FOREIGN KEY (kal_vsl_id) REFERENCES fps_vessel (vsl_id)
-- @@
CREATE INDEX ix_ucr_usr_id ON plt_user_credential (ucr_usr_id)
-- @@
CREATE INDEX ix_dap_dev_id ON plt_device_approval (dap_dev_id)
-- @@
CREATE INDEX ix_fdp_fis_uid ON fps_fishing_departure (fdp_fis_uid)
-- @@
CREATE INDEX ix_fdp_departure_por_id ON fps_fishing_departure (fdp_departure_por_id)
-- @@
CREATE INDEX ix_fdp_master_emp_id ON fps_fishing_departure (fdp_master_emp_id)
-- @@
CREATE INDEX ix_fdp_origin_dev_id ON fps_fishing_departure (fdp_origin_dev_id)
-- @@
CREATE INDEX ix_dat_fdp_uid ON fps_departure_attendance (dat_fdp_uid)
-- @@
CREATE INDEX ix_dat_emp_id ON fps_departure_attendance (dat_emp_id)
-- @@
CREATE INDEX ix_dat_ejc_id ON fps_departure_attendance (dat_ejc_id)
-- @@
CREATE INDEX ix_dat_origin_dev_id ON fps_departure_attendance (dat_origin_dev_id)
-- @@
CREATE INDEX ix_fcm_fis_uid ON fps_fishing_completion (fcm_fis_uid)
-- @@
CREATE INDEX ix_fcm_landing_por_id ON fps_fishing_completion (fcm_landing_por_id)
-- @@
CREATE INDEX ix_fcm_origin_dev_id ON fps_fishing_completion (fcm_origin_dev_id)
-- @@
CREATE INDEX ix_fcn_fis_uid ON fps_fishing_cancellation (fcn_fis_uid)
-- @@
CREATE INDEX ix_fcn_origin_dev_id ON fps_fishing_cancellation (fcn_origin_dev_id)
-- @@
CREATE INDEX ix_bcr_buy_uid ON fss_buyer_credit (bcr_buy_uid)
-- @@
CREATE INDEX ix_bcr_origin_dev_id ON fss_buyer_credit (bcr_origin_dev_id)
-- @@
CREATE INDEX ix_lcl_lnd_uid ON fss_lot_closure (lcl_lnd_uid)
-- @@
CREATE INDEX ix_lcl_origin_dev_id ON fss_lot_closure (lcl_origin_dev_id)
-- @@
CREATE INDEX ix_lci_lnd_uid ON fss_lot_closure_item (lci_lnd_uid)
-- @@
CREATE INDEX ix_lci_prd_id ON fss_lot_closure_item (lci_prd_id)
-- @@
CREATE INDEX ix_lci_emp_id ON fss_lot_closure_item (lci_emp_id)
-- @@
CREATE INDEX ix_lci_fsb_uid ON fss_lot_closure_item (lci_fsb_uid)
-- @@
CREATE INDEX ix_lci_origin_dev_id ON fss_lot_closure_item (lci_origin_dev_id)
-- @@
CREATE INDEX ix_lrc_lnd_uid ON fss_lot_reconciliation (lrc_lnd_uid)
-- @@
CREATE INDEX ix_lrc_fis_uid ON fss_lot_reconciliation (lrc_fis_uid)
-- @@
CREATE INDEX ix_dce_sdc_uid ON fss_document_certification (dce_sdc_uid)
-- @@
CREATE INDEX ix_dce_ser_id ON fss_document_certification (dce_ser_id)
-- @@
CREATE INDEX ix_dce_previous_sdc_uid ON fss_document_certification (dce_previous_sdc_uid)
-- @@
CREATE INDEX ix_dce_origin_dev_id ON fss_document_certification (dce_origin_dev_id)
-- @@
CREATE INDEX ix_dca_sdc_uid ON fss_document_cancellation (dca_sdc_uid)
-- @@
CREATE INDEX ix_prr_sdc_uid ON fss_print_record (prr_sdc_uid)
-- @@
CREATE INDEX ix_prr_origin_dev_id ON fss_print_record (prr_origin_dev_id)
-- @@
CREATE INDEX ix_pad_pyi_id ON ems_payroll_advance_deduction (pad_pyi_id)
-- @@
CREATE INDEX ix_pad_ead_uid ON ems_payroll_advance_deduction (pad_ead_uid)
-- @@
CREATE INDEX ix_sic_exp_uid ON ems_supplier_invoice_check (sic_exp_uid)
-- @@
CREATE INDEX ix_kal_kpi_code ON emd_kpi_alert (kal_kpi_code)
-- @@
CREATE INDEX ix_kal_kpt_id ON emd_kpi_alert (kal_kpt_id)
-- @@
CREATE INDEX ix_kal_vsl_id ON emd_kpi_alert (kal_vsl_id)
-- @@
ALTER TABLE plt_sync_checkpoint ADD COLUMN syc_app_version VARCHAR(20)  COMMENT 'Versão da app no último contacto.' AFTER syc_last_push_at
-- @@
ALTER TABLE plt_sync_checkpoint ADD COLUMN syc_last_sync_at DATETIME(6)  COMMENT 'Última sincronização (envio ou receção).' AFTER syc_app_version
-- @@
ALTER TABLE fps_fishing ADD COLUMN fis_red_risk_auth_by CHAR(36)  COMMENT 'Gestor de frota que autorizou a partida com risco vermelho (FPL-015).' AFTER fis_master_emp_id
-- @@
ALTER TABLE fps_fishing ADD COLUMN fis_red_risk_auth_at DATETIME(6)  COMMENT 'Data/hora (UTC) da autorização com risco vermelho.' AFTER fis_red_risk_auth_by
-- @@
ALTER TABLE fps_fishing ADD COLUMN fis_red_risk_auth_reason VARCHAR(300)  COMMENT 'Justificação da autorização com risco vermelho.' AFTER fis_red_risk_auth_at
-- @@
ALTER TABLE ems_expense ADD COLUMN exp_cancelled_at DATETIME(6)  COMMENT 'Data/hora (UTC) em que o requerente cancelou a despesa (antes de paga).' AFTER exp_submission_round
-- @@
ALTER TABLE ems_expense ADD COLUMN exp_cancel_reason VARCHAR(300)  COMMENT 'Motivo do cancelamento.' AFTER exp_cancelled_at
-- @@
ALTER TABLE ems_expense_approval ADD COLUMN eap_is_final TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'A decisão fecha o circuito de aprovação da ronda (último nível aprovado ou rejeição).' AFTER eap_comment
-- @@
INSERT INTO fps_fishing_departure (fdp_uid, fdp_fis_uid, fdp_actual_departure_at, fdp_departure_por_id, fdp_master_emp_id, fdp_is_deleted, fdp_origin_dev_id, fdp_created_at, fdp_created_by, fdp_row_version)
SELECT LOWER(CONCAT_WS('-', HEX(RANDOM_BYTES(4)), HEX(RANDOM_BYTES(2)), CONCAT('7', SUBSTR(HEX(RANDOM_BYTES(2)), 2)), HEX(RANDOM_BYTES(2)), HEX(RANDOM_BYTES(6)))), fis_uid, fis_actual_departure_at, fis_departure_por_id, fis_master_emp_id, FALSE, fis_origin_dev_id, COALESCE(fis_updated_at, fis_created_at), fis_updated_by, 1
  FROM fps_fishing WHERE fis_actual_departure_at IS NOT NULL AND fis_status IN ('IN_PROGRESS','COMPLETED')
-- @@
INSERT INTO fps_departure_attendance (dat_uid, dat_fdp_uid, dat_emp_id, dat_ejc_id, dat_present, dat_last_minute, dat_absence_reason, dat_is_deleted, dat_origin_dev_id, dat_created_at, dat_created_by, dat_row_version)
SELECT LOWER(CONCAT_WS('-', HEX(RANDOM_BYTES(4)), HEX(RANDOM_BYTES(2)), CONCAT('7', SUBSTR(HEX(RANDOM_BYTES(2)), 2)), HEX(RANDOM_BYTES(2)), HEX(RANDOM_BYTES(6)))), d.fdp_uid, c.fsc_emp_id, c.fsc_ejc_id, c.fsc_present, NOT c.fsc_is_planned, c.fsc_absence_reason, c.fsc_is_deleted, c.fsc_origin_dev_id, COALESCE(c.fsc_updated_at, c.fsc_created_at), c.fsc_updated_by, 1
  FROM fps_fishing_crew c JOIN fps_fishing_departure d ON d.fdp_fis_uid = c.fsc_fis_uid WHERE c.fsc_present IS NOT NULL
-- @@
DELETE FROM fps_fishing_crew WHERE fsc_is_planned = FALSE
-- @@
INSERT INTO fps_fishing_completion (fcm_uid, fcm_fis_uid, fcm_actual_return_at, fcm_landing_por_id, fcm_is_deleted, fcm_origin_dev_id, fcm_created_at, fcm_created_by, fcm_row_version)
SELECT LOWER(CONCAT_WS('-', HEX(RANDOM_BYTES(4)), HEX(RANDOM_BYTES(2)), CONCAT('7', SUBSTR(HEX(RANDOM_BYTES(2)), 2)), HEX(RANDOM_BYTES(2)), HEX(RANDOM_BYTES(6)))), fis_uid, fis_actual_return_at, COALESCE(fis_landing_por_id, fis_departure_por_id), FALSE, fis_origin_dev_id, COALESCE(fis_updated_at, fis_created_at), fis_updated_by, 1
  FROM fps_fishing WHERE fis_status = 'COMPLETED'
-- @@
INSERT INTO fps_fishing_cancellation (fcn_uid, fcn_fis_uid, fcn_reason_code, fcn_reason_text, fcn_cancelled_at, fcn_source, fcn_is_deleted, fcn_created_at, fcn_created_by, fcn_row_version)
SELECT LOWER(CONCAT_WS('-', HEX(RANDOM_BYTES(4)), HEX(RANDOM_BYTES(2)), CONCAT('7', SUBSTR(HEX(RANDOM_BYTES(2)), 2)), HEX(RANDOM_BYTES(2)), HEX(RANDOM_BYTES(6)))), f.fis_uid, COALESCE(f.fis_cancel_reason_code, 'OTHER'), f.fis_cancel_reason_text,
       COALESCE((SELECT max(x.fsx_changed_at) FROM fps_fishing_status_change x WHERE x.fsx_fis_uid = f.fis_uid AND x.fsx_to_status = 'CANCELLED'), f.fis_updated_at, f.fis_created_at),
       CASE WHEN EXISTS (SELECT 1 FROM fps_fishing_status_change x WHERE x.fsx_fis_uid = f.fis_uid AND x.fsx_to_status = 'CANCELLED' AND x.fsx_source = 'RULE') THEN 'SCHEDULER' ELSE 'MANUAL' END,
       FALSE, COALESCE(f.fis_updated_at, f.fis_created_at), f.fis_updated_by, 1
  FROM fps_fishing f WHERE f.fis_status = 'CANCELLED'
-- @@
UPDATE fps_fishing SET fis_red_risk_auth_reason = LEFT(SUBSTRING_INDEX(fis_remarks, 'Autorização com risco vermelho: ', -1), 300), fis_red_risk_auth_at = COALESCE(fis_updated_at, fis_created_at)
 WHERE fis_remarks LIKE '%Autorização com risco vermelho: %'
-- @@
INSERT INTO fps_vessel_status_change (vsc_id, vsc_vsl_id, vsc_from_vss_id, vsc_to_vss_id, vsc_changed_at, vsc_reason, vsc_is_deleted, vsc_created_at, vsc_row_version)
SELECT (SELECT COALESCE(MAX(vsc_id), 0) FROM fps_vessel_status_change) + ROW_NUMBER() OVER (ORDER BY v.vsl_id), v.vsl_id,
       (SELECT c.vsc_to_vss_id FROM fps_vessel_status_change c WHERE c.vsc_vsl_id = v.vsl_id ORDER BY c.vsc_changed_at DESC, c.vsc_id DESC LIMIT 1),
       v.vsl_vss_id, UTC_TIMESTAMP(6), 'Estado atual na migração v5.1', FALSE, UTC_TIMESTAMP(6), 1
  FROM fps_vessel v
 WHERE NOT EXISTS (SELECT 1 FROM fps_vessel_status_change c WHERE c.vsc_vsl_id = v.vsl_id)
    OR v.vsl_vss_id <> (SELECT c.vsc_to_vss_id FROM fps_vessel_status_change c WHERE c.vsc_vsl_id = v.vsl_id ORDER BY c.vsc_changed_at DESC, c.vsc_id DESC LIMIT 1)
-- @@
INSERT INTO fss_document_certification (dce_uid, dce_sdc_uid, dce_ser_id, dce_number, dce_document_no, dce_is_contingency, dce_previous_sdc_uid, dce_chain_hash, dce_jws_signature,
       dce_signing_key_version, dce_qr_payload, dce_signed_at, dce_is_deleted, dce_origin_dev_id, dce_created_at, dce_created_by, dce_row_version)
SELECT LOWER(CONCAT_WS('-', HEX(RANDOM_BYTES(4)), HEX(RANDOM_BYTES(2)), CONCAT('7', SUBSTR(HEX(RANDOM_BYTES(2)), 2)), HEX(RANDOM_BYTES(2)), HEX(RANDOM_BYTES(6)))), sdc_uid, sdc_ser_id, sdc_number, sdc_document_no, sdc_is_contingency, sdc_previous_sdc_uid, sdc_chain_hash, sdc_jws_signature,
       sdc_signing_key_version, sdc_qr_payload, CASE WHEN sdc_jws_signature IS NOT NULL THEN COALESCE(sdc_updated_at, sdc_created_at) END, FALSE, sdc_origin_dev_id, sdc_created_at, sdc_created_by, 1
  FROM fss_sales_document
-- @@
INSERT INTO fss_document_cancellation (dca_uid, dca_sdc_uid, dca_reason, dca_cancelled_at, dca_cancelled_by, dca_created_at, dca_created_by, dca_row_version)
SELECT LOWER(CONCAT_WS('-', HEX(RANDOM_BYTES(4)), HEX(RANDOM_BYTES(2)), CONCAT('7', SUBSTR(HEX(RANDOM_BYTES(2)), 2)), HEX(RANDOM_BYTES(2)), HEX(RANDOM_BYTES(6)))), sdc_uid, COALESCE(sdc_reason, 'Anulado (v5.0)'), COALESCE(sdc_updated_at, sdc_created_at), sdc_updated_by, COALESCE(sdc_updated_at, sdc_created_at), sdc_updated_by, 1
  FROM fss_sales_document WHERE sdc_doc_status = 'A'
-- @@
INSERT INTO fss_print_record (prr_uid, prr_sdc_uid, prr_printed_at, prr_printed_by, prr_channel, prr_is_deleted, prr_created_at, prr_row_version)
SELECT LOWER(CONCAT_WS('-', HEX(RANDOM_BYTES(4)), HEX(RANDOM_BYTES(2)), CONCAT('7', SUBSTR(HEX(RANDOM_BYTES(2)), 2)), HEX(RANDOM_BYTES(2)), HEX(RANDOM_BYTES(6)))), d.sdc_uid, COALESCE(d.sdc_updated_at, d.sdc_created_at), d.sdc_operator_usr_id, 'POS', FALSE, COALESCE(d.sdc_updated_at, d.sdc_created_at), 1
  FROM fss_sales_document d
  JOIN (SELECT 1 AS n UNION ALL SELECT 2 UNION ALL SELECT 3 UNION ALL SELECT 4 UNION ALL SELECT 5 UNION ALL SELECT 6 UNION ALL SELECT 7 UNION ALL SELECT 8 UNION ALL SELECT 9) k ON k.n <= d.sdc_print_count
-- @@
INSERT INTO fss_buyer_credit (bcr_uid, bcr_buy_uid, bcr_credit_limit, bcr_term_days, bcr_valid_from, bcr_authorized_by, bcr_authorized_at, bcr_reason, bcr_is_deleted, bcr_created_at, bcr_row_version)
SELECT LOWER(CONCAT_WS('-', HEX(RANDOM_BYTES(4)), HEX(RANDOM_BYTES(2)), CONCAT('7', SUBSTR(HEX(RANDOM_BYTES(2)), 2)), HEX(RANDOM_BYTES(2)), HEX(RANDOM_BYTES(6)))), buy_uid, buy_credit_limit, buy_credit_term_days, DATE(COALESCE(buy_credit_authorized_at, buy_created_at)), COALESCE(buy_credit_authorized_by, '00000000-0000-0000-0000-000000000000'),
       COALESCE(buy_credit_authorized_at, buy_created_at), 'Crédito em vigor na migração v5.1', FALSE, UTC_TIMESTAMP(6), 1
  FROM fss_buyer WHERE buy_credit_authorized = TRUE
-- @@
INSERT INTO fss_lot_closure (lcl_uid, lcl_lnd_uid, lcl_closed_at, lcl_closed_by, lcl_is_deleted, lcl_created_at, lcl_row_version)
SELECT LOWER(CONCAT_WS('-', HEX(RANDOM_BYTES(4)), HEX(RANDOM_BYTES(2)), CONCAT('7', SUBSTR(HEX(RANDOM_BYTES(2)), 2)), HEX(RANDOM_BYTES(2)), HEX(RANDOM_BYTES(6)))), lnd_uid, COALESCE(lnd_closed_at, lnd_updated_at, lnd_created_at), lnd_updated_by, FALSE, COALESCE(lnd_closed_at, lnd_updated_at, lnd_created_at), 1
  FROM fss_landing WHERE lnd_status IN ('CLOSED','RECONCILED')
-- @@
INSERT INTO fss_lot_reconciliation (lrc_uid, lrc_lnd_uid, lrc_fis_uid, lrc_landed_boxes, lrc_accounted_boxes, lrc_difference_boxes, lrc_reconciled_at, lrc_reconciled_by, lrc_remarks, lrc_created_at, lrc_row_version)
SELECT LOWER(CONCAT_WS('-', HEX(RANDOM_BYTES(4)), HEX(RANDOM_BYTES(2)), CONCAT('7', SUBSTR(HEX(RANDOM_BYTES(2)), 2)), HEX(RANDOM_BYTES(2)), HEX(RANDOM_BYTES(6)))), l.lnd_uid, l.lnd_fis_uid,
       COALESCE((SELECT sum(i.lni_boxes) FROM fss_landing_item i WHERE i.lni_lnd_uid = l.lnd_uid AND i.lni_is_deleted = FALSE), 0),
       COALESCE((SELECT sum(m.stm_boxes) FROM fss_stock_movement m WHERE m.stm_lnd_uid = l.lnd_uid AND m.stm_is_deleted = FALSE), 0),
       COALESCE((SELECT sum(i.lni_boxes) FROM fss_landing_item i WHERE i.lni_lnd_uid = l.lnd_uid AND i.lni_is_deleted = FALSE), 0)
         - COALESCE((SELECT sum(m.stm_boxes) FROM fss_stock_movement m WHERE m.stm_lnd_uid = l.lnd_uid AND m.stm_is_deleted = FALSE), 0),
       COALESCE(l.lnd_updated_at, l.lnd_created_at), l.lnd_updated_by, 'Reconciliado na v5.0', COALESCE(l.lnd_updated_at, l.lnd_created_at), 1
  FROM fss_landing l WHERE l.lnd_status = 'RECONCILED' AND l.lnd_fis_uid IS NOT NULL
-- @@
INSERT INTO fss_lot_closure_item (lci_uid, lci_lnd_uid, lci_prd_id, lci_item_type, lci_boxes, lci_weight_kg, lci_emp_id, lci_fsb_uid, lci_reason, lci_occurred_at, lci_is_deleted, lci_origin_dev_id, lci_created_at, lci_created_by, lci_row_version)
SELECT LOWER(CONCAT_WS('-', HEX(RANDOM_BYTES(4)), HEX(RANDOM_BYTES(2)), CONCAT('7', SUBSTR(HEX(RANDOM_BYTES(2)), 2)), HEX(RANDOM_BYTES(2)), HEX(RANDOM_BYTES(6)))), m.stm_lnd_uid, m.stm_prd_id, m.stm_movement_type, m.stm_boxes, m.stm_weight_kg, m.stm_emp_id, m.stm_fsb_uid,
       COALESCE(m.stm_reason, CASE WHEN m.stm_movement_type IN ('LOSS','DONATION','ADJUSTMENT') THEN 'Movimento v5.0' END), m.stm_occurred_at, m.stm_is_deleted, m.stm_origin_dev_id, m.stm_created_at, m.stm_created_by, 1
  FROM fss_stock_movement m WHERE m.stm_movement_type <> 'SALE' AND m.stm_sdc_uid IS NULL AND m.stm_boxes <> 0
-- @@
UPDATE ems_expense_approval a JOIN ems_expense e ON e.exp_uid = a.eap_exp_uid
   SET a.eap_is_final = TRUE
 WHERE a.eap_round = e.exp_submission_round AND (a.eap_decision = 'REJECTED' OR (e.exp_status IN ('APPROVED','PAID') AND a.eap_level = e.exp_approval_level_done))
-- @@
INSERT INTO ems_expense_approval (eap_id, eap_exp_uid, eap_round, eap_level, eap_role, eap_decision, eap_usr_id, eap_decided_at, eap_comment, eap_is_final, eap_created_at, eap_row_version)
SELECT (SELECT COALESCE(MAX(eap_id), 0) FROM ems_expense_approval) + ROW_NUMBER() OVER (ORDER BY e.exp_uid), e.exp_uid, e.exp_submission_round, GREATEST(e.exp_approval_level_done, 1), 'MIGRATION',
       CASE WHEN e.exp_status = 'REJECTED' THEN 'REJECTED' ELSE 'APPROVED' END, COALESCE(e.exp_approved_by, e.exp_submitted_by, '00000000-0000-0000-0000-000000000000'),
       COALESCE(e.exp_approved_at, e.exp_updated_at, e.exp_created_at), e.exp_rejection_reason, TRUE, UTC_TIMESTAMP(6), 1
  FROM ems_expense e
 WHERE e.exp_status IN ('APPROVED','PAID','REJECTED')
   AND NOT EXISTS (SELECT 1 FROM ems_expense_approval a WHERE a.eap_exp_uid = e.exp_uid AND a.eap_round = e.exp_submission_round AND a.eap_is_final = TRUE)
-- @@
UPDATE ems_expense SET exp_submitted_at = COALESCE(exp_submitted_at, exp_updated_at, exp_created_at) WHERE exp_status NOT IN ('DRAFT','CANCELLED') AND exp_submitted_at IS NULL
-- @@
UPDATE ems_expense SET exp_cancelled_at = COALESCE(exp_updated_at, exp_created_at), exp_cancel_reason = 'Cancelada (v5.0)' WHERE exp_status = 'CANCELLED'
-- @@
INSERT INTO ems_supplier_invoice_check (sic_id, sic_exp_uid, sic_result, sic_validated_at, sic_deductible_tax_pct, sic_created_at, sic_row_version)
SELECT (SELECT COALESCE(MAX(sic_id), 0) FROM ems_supplier_invoice_check) + ROW_NUMBER() OVER (ORDER BY exp_uid), exp_uid,
       CASE exp_agt_buyer_validation WHEN 'R' THEN 'REJECTED' WHEN 'N' THEN 'NOT_FOUND' ELSE 'ACCEPTED' END,
       COALESCE(exp_agt_validated_at, UTC_TIMESTAMP(6)), COALESCE(exp_deductible_tax_pct, 0), UTC_TIMESTAMP(6), 1
  FROM ems_expense WHERE exp_agt_buyer_validation IS NOT NULL OR exp_deductible_tax_pct IS NOT NULL
-- @@
INSERT INTO ems_payroll_advance_deduction (pad_id, pad_pyi_id, pad_ead_uid, pad_amount, pad_created_at, pad_row_version)
SELECT (SELECT COALESCE(MAX(pad_id), 0) FROM ems_payroll_advance_deduction) + ROW_NUMBER() OVER (ORDER BY ead_uid), ead_settled_pyi_id, ead_uid, ead_amount, UTC_TIMESTAMP(6), 1
  FROM ems_employee_advance WHERE ead_settled_pyi_id IS NOT NULL
-- @@
INSERT INTO plt_user_credential (ucr_id, ucr_usr_id, ucr_pin_hash, ucr_two_factor_enabled, ucr_changed_at, ucr_created_at, ucr_row_version)
SELECT (SELECT COALESCE(MAX(ucr_id), 0) FROM plt_user_credential) + ROW_NUMBER() OVER (ORDER BY usr_id), usr_id, usr_pos_pin_hash, usr_two_factor_enabled, COALESCE(usr_updated_at, usr_created_at), UTC_TIMESTAMP(6), 1
  FROM plt_app_user
-- @@
INSERT INTO plt_device_approval (dap_id, dap_dev_id, dap_decision, dap_decided_by, dap_decided_at, dap_reason, dap_created_at, dap_row_version)
SELECT (SELECT COALESCE(MAX(dap_id), 0) FROM plt_device_approval) + ROW_NUMBER() OVER (ORDER BY dev_id), dev_id, CASE dev_status WHEN 'ACTIVE' THEN 'APPROVED' ELSE dev_status END,
       dev_updated_by, COALESCE(dev_updated_at, dev_created_at), 'Estado na migração v5.1', UTC_TIMESTAMP(6), 1
  FROM plt_device WHERE dev_status IN ('ACTIVE','BLOCKED','RETIRED')
-- @@
UPDATE plt_device SET dev_is_active = FALSE WHERE dev_status = 'RETIRED'
-- @@
UPDATE plt_sync_checkpoint c JOIN plt_device d ON d.dev_id = c.syc_dev_id SET c.syc_app_version = d.dev_app_version, c.syc_last_sync_at = d.dev_last_sync_at
-- @@
ALTER TABLE plt_app_user DROP COLUMN usr_two_factor_enabled, DROP COLUMN usr_last_login_at, DROP COLUMN usr_pos_pin_hash
-- @@
ALTER TABLE plt_device DROP CHECK ck_dev_status
-- @@
ALTER TABLE plt_device DROP COLUMN dev_status, DROP COLUMN dev_app_version, DROP COLUMN dev_last_sync_at
-- @@
ALTER TABLE fps_vessel DROP FOREIGN KEY fk_vessel_vss_id
-- @@
DROP INDEX ix_vsl_vss_id ON fps_vessel
-- @@
ALTER TABLE fps_vessel DROP COLUMN vsl_vss_id
-- @@
ALTER TABLE fps_fishing DROP FOREIGN KEY fk_fishing_landing_por_id
-- @@
DROP INDEX ix_fis_landing_por_id ON fps_fishing
-- @@
ALTER TABLE fps_fishing DROP CHECK ck_fis_status
-- @@
ALTER TABLE fps_fishing DROP CHECK ck_fis_risk_level
-- @@
ALTER TABLE fps_fishing DROP CHECK ck_fis_cancel_reason_code
-- @@
ALTER TABLE fps_fishing DROP CHECK ck_fis_cancel_reason
-- @@
ALTER TABLE fps_fishing DROP CHECK ck_fis_started
-- @@
ALTER TABLE fps_fishing DROP CHECK ck_fis_completed
-- @@
ALTER TABLE fps_fishing DROP COLUMN fis_status, DROP COLUMN fis_actual_departure_at, DROP COLUMN fis_actual_return_at, DROP COLUMN fis_landing_por_id, DROP COLUMN fis_risk_level, DROP COLUMN fis_cancel_reason_code, DROP COLUMN fis_cancel_reason_text, DROP COLUMN fis_pending_reason
-- @@
ALTER TABLE fps_fishing_crew DROP COLUMN fsc_is_planned, DROP COLUMN fsc_present, DROP COLUMN fsc_boarded_at, DROP COLUMN fsc_disembarked_at, DROP COLUMN fsc_absence_reason
-- @@
ALTER TABLE fss_buyer DROP CHECK ck_buy_credit_limit
-- @@
ALTER TABLE fss_buyer DROP CHECK ck_buy_credit_term_days
-- @@
ALTER TABLE fss_buyer DROP CHECK ck_buy_status
-- @@
ALTER TABLE fss_buyer DROP CHECK ck_buy_credit_auth
-- @@
ALTER TABLE fss_buyer DROP COLUMN buy_credit_authorized, DROP COLUMN buy_credit_limit, DROP COLUMN buy_credit_term_days, DROP COLUMN buy_credit_authorized_by, DROP COLUMN buy_credit_authorized_at, DROP COLUMN buy_status
-- @@
ALTER TABLE fss_invoice_series DROP CHECK ck_ser_range
-- @@
ALTER TABLE fss_invoice_series DROP COLUMN ser_next_no
-- @@
ALTER TABLE fss_sales_document DROP FOREIGN KEY fk_sales_document_ser_id
-- @@
ALTER TABLE fss_sales_document DROP FOREIGN KEY fk_sales_document_previous_sdc_uid
-- @@
DROP INDEX ix_sdc_ser_id ON fss_sales_document
-- @@
DROP INDEX ix_sdc_previous_sdc_uid ON fss_sales_document
-- @@
DROP INDEX ix_sdc_agt_pending ON fss_sales_document
-- @@
ALTER TABLE fss_sales_document DROP INDEX uq_sales_document_document_no
-- @@
ALTER TABLE fss_sales_document DROP INDEX uq_sales_document_ser_id_number
-- @@
ALTER TABLE fss_sales_document DROP CHECK ck_sdc_number
-- @@
ALTER TABLE fss_sales_document DROP CHECK ck_sdc_doc_status
-- @@
ALTER TABLE fss_sales_document DROP CHECK ck_sdc_agt_status
-- @@
ALTER TABLE fss_sales_document DROP CHECK ck_sdc_cancel_reason
-- @@
ALTER TABLE fss_sales_document DROP COLUMN sdc_ser_id, DROP COLUMN sdc_number, DROP COLUMN sdc_document_no, DROP COLUMN sdc_doc_status, DROP COLUMN sdc_agt_status, DROP COLUMN sdc_agt_request_id, DROP COLUMN sdc_jws_signature, DROP COLUMN sdc_signing_key_version, DROP COLUMN sdc_previous_sdc_uid, DROP COLUMN sdc_chain_hash, DROP COLUMN sdc_qr_payload, DROP COLUMN sdc_is_contingency, DROP COLUMN sdc_print_count
-- @@
ALTER TABLE fss_landing DROP CHECK ck_lnd_status
-- @@
ALTER TABLE fss_landing DROP CHECK ck_lnd_reconciled
-- @@
ALTER TABLE fss_landing DROP COLUMN lnd_status, DROP COLUMN lnd_closed_at
-- @@
ALTER TABLE fss_cash_session DROP COLUMN css_expected_cash, DROP COLUMN css_difference
-- @@
ALTER TABLE ems_expense DROP FOREIGN KEY fk_expense_approved_by
-- @@
DROP INDEX ix_exp_approved_by ON ems_expense
-- @@
DROP INDEX ix_exp_status ON ems_expense
-- @@
DROP INDEX ux_exp_supplier_doc ON ems_expense
-- @@
ALTER TABLE ems_expense DROP CHECK ck_exp_status
-- @@
ALTER TABLE ems_expense DROP CHECK ck_exp_agt_buyer_validation
-- @@
ALTER TABLE ems_expense DROP CHECK ck_exp_deductible_tax_pct
-- @@
ALTER TABLE ems_expense DROP CHECK ck_exp_sod
-- @@
ALTER TABLE ems_expense DROP CHECK ck_exp_reject
-- @@
ALTER TABLE ems_expense DROP COLUMN exp_status, DROP COLUMN exp_approved_by, DROP COLUMN exp_approved_at, DROP COLUMN exp_rejection_reason, DROP COLUMN exp_agt_buyer_validation, DROP COLUMN exp_approval_level_done, DROP COLUMN exp_deductible_tax_pct, DROP COLUMN exp_agt_validated_at
-- @@
ALTER TABLE ems_employee_advance DROP FOREIGN KEY fk_employee_advance_settled_pyi_id
-- @@
DROP INDEX ix_ead_settled_pyi_id ON ems_employee_advance
-- @@
ALTER TABLE ems_employee_advance DROP COLUMN ead_settled_pyi_id
-- @@
ALTER TABLE ems_payroll_item DROP CHECK ck_pyi_net
-- @@
ALTER TABLE ems_payroll_item DROP COLUMN pyi_advances_deducted
-- @@
DROP TABLE fps_fishing_status_change
-- @@
DROP TABLE fss_stock_movement
-- @@
CREATE UNIQUE INDEX ux_exp_supplier_doc ON ems_expense ((CASE WHEN exp_supplier_doc_no IS NOT NULL AND exp_cancelled_at IS NULL AND exp_is_deleted = FALSE THEN exp_csu_id END), (CASE WHEN exp_supplier_doc_no IS NOT NULL AND exp_cancelled_at IS NULL AND exp_is_deleted = FALSE THEN exp_supplier_doc_no END))
-- @@
CREATE INDEX ix_exp_date ON ems_expense (exp_expense_date)
-- @@
INSERT INTO plt_key_sequence (ksq_name, ksq_next_value)
SELECT 'ems.payroll_advance_deduction', (SELECT COALESCE(MAX(pad_id), 0) + 1 FROM ems_payroll_advance_deduction)
ON DUPLICATE KEY UPDATE ksq_next_value = GREATEST(ksq_next_value, (SELECT COALESCE(MAX(pad_id), 0) + 1 FROM ems_payroll_advance_deduction))
-- @@
INSERT INTO plt_key_sequence (ksq_name, ksq_next_value)
SELECT 'ems.supplier_invoice_check', (SELECT COALESCE(MAX(sic_id), 0) + 1 FROM ems_supplier_invoice_check)
ON DUPLICATE KEY UPDATE ksq_next_value = GREATEST(ksq_next_value, (SELECT COALESCE(MAX(sic_id), 0) + 1 FROM ems_supplier_invoice_check))
-- @@
INSERT INTO plt_key_sequence (ksq_name, ksq_next_value)
SELECT 'plt.user_credential', (SELECT COALESCE(MAX(ucr_id), 0) + 1 FROM plt_user_credential)
ON DUPLICATE KEY UPDATE ksq_next_value = GREATEST(ksq_next_value, (SELECT COALESCE(MAX(ucr_id), 0) + 1 FROM plt_user_credential))
-- @@
INSERT INTO plt_key_sequence (ksq_name, ksq_next_value)
SELECT 'plt.device_approval', (SELECT COALESCE(MAX(dap_id), 0) + 1 FROM plt_device_approval)
ON DUPLICATE KEY UPDATE ksq_next_value = GREATEST(ksq_next_value, (SELECT COALESCE(MAX(dap_id), 0) + 1 FROM plt_device_approval))
-- @@
INSERT INTO plt_key_sequence (ksq_name, ksq_next_value)
SELECT 'ems.expense_approval', (SELECT COALESCE(MAX(eap_id), 0) + 1 FROM ems_expense_approval)
ON DUPLICATE KEY UPDATE ksq_next_value = GREATEST(ksq_next_value, (SELECT COALESCE(MAX(eap_id), 0) + 1 FROM ems_expense_approval))
-- @@
INSERT INTO plt_key_sequence (ksq_name, ksq_next_value)
SELECT 'fps.vessel_status_change', (SELECT COALESCE(MAX(vsc_id), 0) + 1 FROM fps_vessel_status_change)
ON DUPLICATE KEY UPDATE ksq_next_value = GREATEST(ksq_next_value, (SELECT COALESCE(MAX(vsc_id), 0) + 1 FROM fps_vessel_status_change))
-- @@
CREATE VIEW plt_vw_device_status AS
SELECT d.dev_id,
       CASE WHEN d.dev_is_active = FALSE THEN 'RETIRED' WHEN a.dap_decision IS NULL THEN 'PENDING' WHEN a.dap_decision = 'APPROVED' THEN 'ACTIVE' ELSE a.dap_decision END AS status,
       a.dap_decided_at AS decided_at, a.dap_decided_by AS decided_by,
       (SELECT max(c.syc_last_sync_at) FROM plt_sync_checkpoint c WHERE c.syc_dev_id = d.dev_id) AS last_sync_at,
       (SELECT c.syc_app_version FROM plt_sync_checkpoint c WHERE c.syc_dev_id = d.dev_id AND c.syc_app_version IS NOT NULL ORDER BY c.syc_last_sync_at DESC LIMIT 1) AS app_version
  FROM plt_device d
  LEFT JOIN plt_device_approval a ON a.dap_id = (SELECT x.dap_id FROM plt_device_approval x WHERE x.dap_dev_id = d.dev_id ORDER BY x.dap_decided_at DESC, x.dap_id DESC LIMIT 1)
-- @@
CREATE VIEW fps_vw_vessel_status AS
SELECT v.vsl_id, s.vss_id, s.vss_code, s.vss_name_pt, s.vss_allows_fishing, c.vsc_changed_at AS status_since
  FROM fps_vessel v
  JOIN fps_vessel_status_change c ON c.vsc_id = (SELECT c2.vsc_id FROM fps_vessel_status_change c2
                                                  WHERE c2.vsc_vsl_id = v.vsl_id AND c2.vsc_is_deleted = FALSE
                                                  ORDER BY c2.vsc_changed_at DESC, c2.vsc_id DESC LIMIT 1)
  JOIN fps_vessel_status s ON s.vss_id = c.vsc_to_vss_id
-- @@
CREATE VIEW fps_vw_fishing_status AS
SELECT f.fis_uid, f.fis_vsl_id,
       CASE WHEN c.fcn_uid IS NOT NULL THEN 'CANCELLED'
            WHEN m.fcm_uid IS NOT NULL THEN 'COMPLETED'
            WHEN d.fdp_uid IS NOT NULL THEN 'IN_PROGRESS'
            WHEN vs.vss_allows_fishing = FALSE THEN 'PENDING'
            ELSE 'PLANNED' END AS status,
       d.fdp_actual_departure_at AS actual_departure_at, m.fcm_actual_return_at AS actual_return_at, m.fcm_landing_por_id AS landing_por_id,
       c.fcn_reason_code AS cancel_reason_code, c.fcn_reason_text AS cancel_reason_text, c.fcn_cancelled_at AS cancelled_at,
       CASE WHEN c.fcn_uid IS NULL AND d.fdp_uid IS NULL AND vs.vss_allows_fishing = FALSE
            THEN CONCAT('Embarcação indisponível: ', vs.vss_name_pt) END AS pending_reason
  FROM fps_fishing f
  LEFT JOIN fps_fishing_departure d ON d.fdp_fis_uid = f.fis_uid AND d.fdp_is_deleted = FALSE
  LEFT JOIN fps_fishing_completion m ON m.fcm_fis_uid = f.fis_uid AND m.fcm_is_deleted = FALSE
  LEFT JOIN fps_fishing_cancellation c ON c.fcn_fis_uid = f.fis_uid AND c.fcn_is_deleted = FALSE
  LEFT JOIN fps_vw_vessel_status vs ON vs.vsl_id = f.fis_vsl_id
 WHERE f.fis_is_deleted = FALSE
-- @@
CREATE VIEW fps_vw_fleet_status AS
SELECT v.vsl_id, v.vsl_name, v.vsl_registration_no, s.vss_code, s.vss_name_pt, s.vss_allows_fishing,
       (SELECT min(vc.vce_valid_to) FROM fps_vessel_certificate vc JOIN fps_certificate_type ct ON ct.cet_id = vc.vce_cet_id
         WHERE vc.vce_vsl_id = v.vsl_id AND vc.vce_is_active = TRUE AND ct.cet_required_for_fishing = TRUE AND vc.vce_valid_to >= UTC_DATE()) AS next_required_doc_expiry,
       (SELECT max(e.vse_end_at) FROM fps_vessel_events e JOIN fps_vessel_maintenance_event m ON m.vme_vse_uid = e.vse_uid
         WHERE e.vse_vsl_id = v.vsl_id AND e.vse_status = 'DONE' AND m.vme_maintenance_type = 'PREVENTIVE') AS last_preventive_maintenance,
       (SELECT min(m.vme_next_due_date) FROM fps_vessel_events e JOIN fps_vessel_maintenance_event m ON m.vme_vse_uid = e.vse_uid
         WHERE e.vse_vsl_id = v.vsl_id AND m.vme_next_due_date >= UTC_DATE()) AS next_maintenance_due
  FROM fps_vessel v JOIN fps_vw_vessel_status s ON s.vsl_id = v.vsl_id
 WHERE v.vsl_is_active = TRUE
-- @@
CREATE VIEW fps_vw_crew_activity AS
SELECT e.emp_id, e.emp_full_name, CAST(DATE_FORMAT(s.actual_departure_at, '%Y-%m-01') AS DATE) AS month,
       CAST(count(DISTINCT s.fis_uid) AS SIGNED) AS trips,
       round(sum((TIMESTAMPDIFF(MICROSECOND, s.actual_departure_at, s.actual_return_at) / 1000000)) / 3600.0, 1) AS hours_at_sea,
       CAST(sum(FLOOR((TIMESTAMPDIFF(MICROSECOND, s.actual_departure_at, s.actual_return_at) / 1000000) / 86400) + 1) AS SIGNED) AS days_at_sea
  FROM fps_employee e
  JOIN fps_departure_attendance a ON a.dat_emp_id = e.emp_id AND a.dat_present = TRUE AND a.dat_is_deleted = FALSE
  JOIN fps_fishing_departure d ON d.fdp_uid = a.dat_fdp_uid
  JOIN fps_vw_fishing_status s ON s.fis_uid = d.fdp_fis_uid AND s.status = 'COMPLETED'
 GROUP BY e.emp_id, e.emp_full_name, CAST(DATE_FORMAT(s.actual_departure_at, '%Y-%m-01') AS DATE)
-- @@
CREATE VIEW fss_vw_sales_document_status AS
SELECT d.sdc_uid, d.sdc_doc_type,
       CASE WHEN a.dca_uid IS NULL THEN 'N' ELSE 'A' END AS doc_status,
       CASE WHEN a.dca_uid IS NOT NULL AND NOT EXISTS (SELECT 1 FROM fss_agt_submission_document ag JOIN fss_agt_submission s ON s.ags_uid = ag.agd_ags_uid
                                                       WHERE ag.agd_sdc_uid = d.sdc_uid AND s.ags_submitted_at >= a.dca_cancelled_at) THEN 'PENDING'
            ELSE COALESCE((SELECT CASE WHEN ag.agd_result = 'VALID' THEN 'VALID' WHEN ag.agd_result = 'INVALID' THEN 'INVALID' ELSE 'SENT' END
                             FROM fss_agt_submission_document ag WHERE ag.agd_sdc_uid = d.sdc_uid ORDER BY ag.agd_id DESC LIMIT 1), 'PENDING') END AS agt_status,
       (SELECT s.ags_request_id FROM fss_agt_submission_document ag JOIN fss_agt_submission s ON s.ags_uid = ag.agd_ags_uid
         WHERE ag.agd_sdc_uid = d.sdc_uid ORDER BY ag.agd_id DESC LIMIT 1) AS agt_request_id,
       c.dce_document_no AS document_no, c.dce_is_contingency AS is_contingency, c.dce_jws_signature IS NOT NULL AS is_signed,
       (SELECT CAST(count(*) AS SIGNED) FROM fss_print_record p WHERE p.prr_sdc_uid = d.sdc_uid AND p.prr_is_deleted = FALSE) AS print_count,
       a.dca_reason AS cancel_reason, a.dca_cancelled_at AS cancelled_at
  FROM fss_sales_document d
  LEFT JOIN fss_document_certification c ON c.dce_sdc_uid = d.sdc_uid
  LEFT JOIN fss_document_cancellation a ON a.dca_sdc_uid = d.sdc_uid
-- @@
CREATE VIEW fss_vw_landing_status AS
SELECT l.lnd_uid,
       CASE WHEN r.lrc_uid IS NOT NULL THEN 'RECONCILED' WHEN c.lcl_uid IS NOT NULL THEN 'CLOSED' ELSE 'OPEN' END AS status,
       c.lcl_closed_at AS closed_at, r.lrc_reconciled_at AS reconciled_at
  FROM fss_landing l
  LEFT JOIN fss_lot_closure c ON c.lcl_uid = (SELECT c2.lcl_uid FROM fss_lot_closure c2 WHERE c2.lcl_lnd_uid = l.lnd_uid AND c2.lcl_reopened_at IS NULL
                                               AND c2.lcl_is_deleted = FALSE ORDER BY c2.lcl_closed_at DESC LIMIT 1)
  LEFT JOIN fss_lot_reconciliation r ON r.lrc_lnd_uid = l.lnd_uid
-- @@
CREATE VIEW fss_vw_open_items AS
SELECT d.sdc_uid, d.sdc_buy_uid AS buy_uid, st.document_no AS sdc_document_no, d.sdc_document_date, d.sdc_due_date,
       d.sdc_gross_total,
       COALESCE(a.paid, 0) AS paid_amount,
       COALESCE(n.credited, 0) AS credited_amount,
       d.sdc_gross_total - COALESCE(a.paid, 0) - COALESCE(n.credited, 0) AS open_amount,
       GREATEST(DATEDIFF(UTC_DATE(), d.sdc_due_date), 0) AS days_overdue
  FROM fss_sales_document d
  JOIN fss_vw_sales_document_status st ON st.sdc_uid = d.sdc_uid AND st.doc_status = 'N'
  LEFT JOIN (SELECT pa.pal_sdc_uid, sum(pa.pal_amount) AS paid
               FROM fss_payment_allocation pa JOIN fss_payment p ON p.pay_uid = pa.pal_pay_uid
              WHERE p.pay_status <> 'REVERSED' AND pa.pal_is_deleted = FALSE
                AND (p.pay_receipt_sdc_uid IS NULL OR p.pay_receipt_sdc_uid IN (SELECT s.sdc_uid FROM fss_vw_sales_document_status s WHERE s.doc_status = 'N'))
              GROUP BY pa.pal_sdc_uid) a ON a.pal_sdc_uid = d.sdc_uid
  LEFT JOIN (SELECT n0.sdc_reference_sdc_uid, sum(n0.sdc_gross_total) AS credited
               FROM fss_sales_document n0 WHERE n0.sdc_doc_type = 'NC' AND n0.sdc_uid IN (SELECT s.sdc_uid FROM fss_vw_sales_document_status s WHERE s.doc_status = 'N')
              GROUP BY n0.sdc_reference_sdc_uid) n ON n.sdc_reference_sdc_uid = d.sdc_uid
 WHERE d.sdc_doc_type IN ('FT', 'ND') AND d.sdc_payment_terms = 'CREDIT'
   AND d.sdc_gross_total - COALESCE(a.paid, 0) - COALESCE(n.credited, 0) > 0
-- @@
CREATE VIEW fss_vw_buyer_credit_status AS
SELECT b.buy_uid,
       COALESCE(c.bcr_credit_limit, 0) AS credit_limit, COALESCE(c.bcr_term_days, 0) AS term_days,
       c.bcr_credit_limit IS NOT NULL AND c.bcr_credit_limit > 0 AS credit_authorized,
       c.bcr_authorized_by AS authorized_by, c.bcr_authorized_at AS authorized_at,
       COALESCE((SELECT sum(o.open_amount) FROM fss_vw_open_items o WHERE o.buy_uid = b.buy_uid), 0) AS open_amount,
       COALESCE((SELECT max(o.days_overdue) FROM fss_vw_open_items o WHERE o.buy_uid = b.buy_uid), 0) AS max_days_overdue
  FROM fss_buyer b
  LEFT JOIN fss_buyer_credit c ON c.bcr_uid = (SELECT c2.bcr_uid FROM fss_buyer_credit c2 WHERE c2.bcr_buy_uid = b.buy_uid AND c2.bcr_is_deleted = FALSE
                                                 AND c2.bcr_valid_from <= UTC_DATE() AND (c2.bcr_valid_to IS NULL OR c2.bcr_valid_to >= UTC_DATE())
                                               ORDER BY c2.bcr_valid_from DESC, c2.bcr_authorized_at DESC LIMIT 1)
-- @@
CREATE VIEW fss_vw_receivables_aging AS
SELECT b.buy_uid, b.buy_code, b.buy_full_name, cs.credit_limit AS buy_credit_limit,
       sum(o.open_amount) AS total_open,
       sum(CASE WHEN o.days_overdue = 0 THEN o.open_amount END) AS not_due,
       sum(CASE WHEN o.days_overdue BETWEEN 1 AND 30 THEN o.open_amount END) AS overdue_1_30,
       sum(CASE WHEN o.days_overdue BETWEEN 31 AND 60 THEN o.open_amount END) AS overdue_31_60,
       sum(CASE WHEN o.days_overdue BETWEEN 61 AND 90 THEN o.open_amount END) AS overdue_61_90,
       sum(CASE WHEN o.days_overdue > 90 THEN o.open_amount END) AS overdue_90_plus,
       cs.credit_limit - sum(o.open_amount) AS available_credit
  FROM fss_buyer b JOIN fss_vw_open_items o ON o.buy_uid = b.buy_uid
  JOIN fss_vw_buyer_credit_status cs ON cs.buy_uid = b.buy_uid
 GROUP BY b.buy_uid, b.buy_code, b.buy_full_name, cs.credit_limit
-- @@
CREATE VIEW fss_vw_landing_balance AS
SELECT l.lnd_uid, l.lnd_code, l.lnd_landed_at, i.lni_prd_id AS prd_id, i.lni_boxes AS landed_boxes,
       COALESCE(s.sold, 0) AS sold_boxes,
       COALESCE(o.crew, 0) AS crew_boxes,
       COALESCE(o.support, 0) AS support_boat_boxes,
       COALESCE(o.other, 0) AS other_boxes,
       i.lni_boxes - COALESCE(s.sold, 0) - COALESCE(o.crew, 0) - COALESCE(o.support, 0) - COALESCE(o.other, 0) AS remaining_boxes
  FROM fss_landing l
  JOIN fss_landing_item i ON i.lni_lnd_uid = l.lnd_uid AND i.lni_is_deleted = FALSE
  LEFT JOIN (SELECT d.sdc_lnd_uid, sl.sdl_prd_id,
                    sum((CASE WHEN d.sdc_doc_type = 'NC' THEN -1 ELSE 1 END)
                        * CASE WHEN pr.prd_uom_code IN ('BX','H87') OR COALESCE(pr.prd_nominal_weight_kg, 0) <= 0 THEN sl.sdl_quantity
                               ELSE round(sl.sdl_quantity / pr.prd_nominal_weight_kg, 1) END) AS sold
               FROM fss_sales_document d JOIN fss_sales_document_line sl ON sl.sdl_sdc_uid = d.sdc_uid
               JOIN fss_product pr ON pr.prd_id = sl.sdl_prd_id
              WHERE d.sdc_doc_type IN ('FR','FT','NC') AND d.sdc_lnd_uid IS NOT NULL AND d.sdc_uid IN (SELECT s.sdc_uid FROM fss_vw_sales_document_status s WHERE s.doc_status = 'N')
              GROUP BY d.sdc_lnd_uid, sl.sdl_prd_id) s ON s.sdc_lnd_uid = l.lnd_uid AND s.sdl_prd_id = i.lni_prd_id
  LEFT JOIN (SELECT lci_lnd_uid, lci_prd_id,
                    sum(CASE WHEN lci_item_type = 'CREW_SHARE' THEN lci_boxes END) AS crew,
                    sum(CASE WHEN lci_item_type = 'SUPPORT_BOAT' THEN lci_boxes END) AS support,
                    sum(CASE WHEN lci_item_type IN ('LOSS','DONATION','ADJUSTMENT') THEN lci_boxes END) AS other
               FROM fss_lot_closure_item WHERE lci_is_deleted = FALSE
              GROUP BY lci_lnd_uid, lci_prd_id) o ON o.lci_lnd_uid = l.lnd_uid AND o.lci_prd_id = i.lni_prd_id
-- @@
CREATE VIEW fss_vw_cash_session_balance AS
SELECT s.css_uid,
       COALESCE((SELECT sum(p.pay_amount) FROM fss_payment p JOIN fss_payment_method m ON m.pmt_id = p.pay_pmt_id
                  WHERE p.pay_css_uid = s.css_uid AND m.pmt_is_cash = TRUE AND p.pay_status <> 'REVERSED'
                    AND (p.pay_receipt_sdc_uid IS NULL OR p.pay_receipt_sdc_uid IN (SELECT x.sdc_uid FROM fss_vw_sales_document_status x WHERE x.doc_status = 'N'))), 0) AS cash_received,
       COALESCE((SELECT sum(m.csm_amount) FROM fss_cash_movement m WHERE m.csm_css_uid = s.css_uid AND m.csm_direction = 'IN' AND m.csm_is_deleted = FALSE), 0) AS cash_in,
       COALESCE((SELECT sum(m.csm_amount) FROM fss_cash_movement m WHERE m.csm_css_uid = s.css_uid AND m.csm_direction = 'OUT' AND m.csm_is_deleted = FALSE), 0) AS cash_out
  FROM fss_cash_session s
-- @@
CREATE VIEW ems_vw_expense_status AS
SELECT e.exp_uid,
       CASE WHEN e.exp_cancelled_at IS NOT NULL THEN 'CANCELLED'
            WHEN COALESCE(p.paid, 0) >= e.exp_gross_amount AND e.exp_gross_amount > 0 AND a.eap_decision = 'APPROVED' THEN 'PAID'
            WHEN e.exp_submitted_at IS NULL THEN 'DRAFT'
            WHEN a.eap_decision = 'REJECTED' THEN 'REJECTED'
            WHEN a.eap_decision = 'APPROVED' THEN 'APPROVED'
            ELSE 'SUBMITTED' END AS status,
       COALESCE((SELECT max(x.eap_level) FROM ems_expense_approval x WHERE x.eap_exp_uid = e.exp_uid AND x.eap_round = e.exp_submission_round
                    AND x.eap_decision = 'APPROVED'), 0) AS approval_level_done,
       a.eap_usr_id AS decided_by, a.eap_decided_at AS decided_at,
       CASE WHEN a.eap_decision = 'REJECTED' THEN a.eap_comment END AS rejection_reason,
       COALESCE(p.paid, 0) AS paid_amount,
       k.sic_result AS agt_result, k.sic_deductible_tax_pct AS deductible_tax_pct, k.sic_validated_at AS agt_validated_at
  FROM ems_expense e
  LEFT JOIN ems_expense_approval a ON a.eap_id = (SELECT x.eap_id FROM ems_expense_approval x WHERE x.eap_exp_uid = e.exp_uid
                                                   AND x.eap_round = e.exp_submission_round AND x.eap_is_final = TRUE ORDER BY x.eap_id DESC LIMIT 1)
  LEFT JOIN (SELECT epy_exp_uid, sum(epy_amount) AS paid FROM ems_expense_payment WHERE epy_is_deleted = FALSE GROUP BY epy_exp_uid) p ON p.epy_exp_uid = e.exp_uid
  LEFT JOIN ems_supplier_invoice_check k ON k.sic_exp_uid = e.exp_uid
 WHERE e.exp_is_deleted = FALSE
-- @@
CREATE VIEW ems_vw_expense_cost AS
SELECT e.exp_uid, e.exp_code, s.status AS exp_status, e.exp_expense_date, e.exp_exc_id, e.exp_cct_id, e.exp_vsl_id, e.exp_fis_uid, e.exp_csu_id, e.exp_cost_class,
       e.exp_cur_code, e.exp_gross_amount, e.exp_amount_aoa,
       round(e.exp_tax_amount * e.exp_exchange_rate * CASE WHEN e.exp_supplier_doc_type IN ('FT','FR') THEN COALESCE(s.deductible_tax_pct, 100) ELSE 0 END / 100.0, 2) AS deductible_vat_aoa,
       e.exp_amount_aoa - round(e.exp_tax_amount * e.exp_exchange_rate * CASE WHEN e.exp_supplier_doc_type IN ('FT','FR') THEN COALESCE(s.deductible_tax_pct, 100) ELSE 0 END / 100.0, 2) AS cost_aoa,
       s.paid_amount
  FROM ems_expense e JOIN ems_vw_expense_status s ON s.exp_uid = e.exp_uid
-- @@
CREATE VIEW ems_vw_advance_balance AS
SELECT a.ead_uid, a.ead_emp_id, a.ead_amount, COALESCE(d.pad_amount, 0) AS deducted, a.ead_amount - COALESCE(d.pad_amount, 0) AS balance,
       d.pad_pyi_id AS settled_pyi_id
  FROM ems_employee_advance a
  LEFT JOIN ems_payroll_advance_deduction d ON d.pad_ead_uid = a.ead_uid
 WHERE a.ead_is_deleted = FALSE
-- @@
CREATE VIEW emd_mv_daily_sales AS
SELECT d.sdc_document_date AS sale_date, l.sdl_prd_id AS prd_id,
       sum(CASE WHEN d.sdc_doc_type = 'NC' THEN -l.sdl_quantity ELSE l.sdl_quantity END) AS quantity,
       sum(CASE WHEN d.sdc_doc_type = 'NC' THEN -l.sdl_line_net_amount ELSE l.sdl_line_net_amount END) AS net_amount,
       sum(CASE WHEN d.sdc_payment_terms = 'CREDIT' THEN l.sdl_line_net_amount END) AS credit_net_amount,
       CAST(count(DISTINCT d.sdc_buy_uid) AS SIGNED) AS buyers
  FROM fss_sales_document d JOIN fss_sales_document_line l ON l.sdl_sdc_uid = d.sdc_uid
  JOIN fss_vw_sales_document_status s ON s.sdc_uid = d.sdc_uid AND s.doc_status = 'N'
 WHERE d.sdc_doc_type IN ('FT','FR','NC')
 GROUP BY d.sdc_document_date, l.sdl_prd_id
-- @@
CREATE VIEW emd_vw_trip_economics AS
WITH sales AS (
  SELECT COALESCE(d.sdc_fis_uid, l.lnd_fis_uid, r.lrc_fis_uid) AS fis_uid,
         sum(CASE WHEN d.sdc_doc_type = 'NC' THEN -d.sdc_net_total ELSE d.sdc_net_total END) AS revenue_net
    FROM fss_sales_document d JOIN fss_vw_sales_document_status s ON s.sdc_uid = d.sdc_uid AND s.doc_status = 'N'
    LEFT JOIN fss_landing l ON l.lnd_uid = d.sdc_lnd_uid
    LEFT JOIN fss_lot_reconciliation r ON r.lrc_lnd_uid = d.sdc_lnd_uid
   WHERE d.sdc_doc_type IN ('FT','FR','NC','ND') AND COALESCE(d.sdc_fis_uid, l.lnd_fis_uid, r.lrc_fis_uid) IS NOT NULL
   GROUP BY COALESCE(d.sdc_fis_uid, l.lnd_fis_uid, r.lrc_fis_uid)),
costs AS (
  SELECT c.exp_fis_uid AS fis_uid, sum(c.cost_aoa) AS direct_costs,
         sum(CASE WHEN e.exp_uom_code = 'LTR' THEN e.exp_quantity END) AS fuel_litres
    FROM ems_vw_expense_cost c JOIN ems_expense e ON e.exp_uid = c.exp_uid
   WHERE c.exp_status IN ('APPROVED','PAID') AND c.exp_fis_uid IS NOT NULL
   GROUP BY c.exp_fis_uid),
catch AS (
  SELECT ftv_fis_uid AS fis_uid, sum(ftv_estimated_weight_kg) AS est_catch_kg FROM fps_fishing_tanks_volumes WHERE ftv_is_deleted = FALSE GROUP BY ftv_fis_uid)
SELECT f.fis_uid, f.fis_code, f.fis_vsl_id, DATE(st.actual_departure_at) AS trip_date,
       (TIMESTAMPDIFF(MICROSECOND, st.actual_departure_at, st.actual_return_at) / 1000000) / 86400.0 AS days_at_sea,
       COALESCE(s.revenue_net, 0) AS revenue_net,
       COALESCE(c.direct_costs, 0) AS direct_costs,
       COALESCE(s.revenue_net, 0) - COALESCE(c.direct_costs, 0) AS margin,
       CASE WHEN COALESCE(s.revenue_net, 0) > 0 THEN (COALESCE(s.revenue_net, 0) - COALESCE(c.direct_costs, 0)) / s.revenue_net END AS margin_pct,
       COALESCE(k.est_catch_kg, 0) AS est_catch_kg,
       c.fuel_litres,
       CASE WHEN st.actual_return_at > st.actual_departure_at
            THEN COALESCE(k.est_catch_kg, 0) / ((TIMESTAMPDIFF(MICROSECOND, st.actual_departure_at, st.actual_return_at) / 1000000) / 86400.0) END AS cpue_kg_per_day
  FROM fps_fishing f
  JOIN fps_vw_fishing_status st ON st.fis_uid = f.fis_uid AND st.status = 'COMPLETED'
  LEFT JOIN sales s ON s.fis_uid = f.fis_uid
  LEFT JOIN costs c ON c.fis_uid = f.fis_uid
  LEFT JOIN catch k ON k.fis_uid = f.fis_uid
