/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
-- HortoGest — base de uma empresa
-- Motor: MySQL 8.0.16+ (referência: 8.4 LTS). Gerado por db/generate.py a partir de db/model — não editar à mão.
-- Nomes físicos e tipos: db/dialects.py (igual a HortoGest.Infrastructure.Persistence.PhysicalNaming).

CREATE TABLE core_admin_subdivision (
    sub_code VARCHAR(6) NOT NULL  COMMENT 'Código ISO 3166-2 (ex.: AO-LUA, AO-BGU, AO-NAM).',
    sub_ctr_code CHAR(3) NOT NULL  COMMENT 'País a que pertence a subdivisão.',
    sub_name VARCHAR(80) NOT NULL  COMMENT 'Nome da subdivisão (ex.: Luanda, Benguela, Namibe).',
    sub_category VARCHAR(30)  COMMENT 'Categoria da subdivisão segundo a norma (ex.: província).',
    sub_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    CONSTRAINT pk_admin_subdivision PRIMARY KEY (sub_code)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Subdivisões administrativas — Províncias/regiões de cada país, usadas em moradas de compradores, portos e empresas.';

CREATE TABLE core_attachment (
    att_uid CHAR(36) NOT NULL  COMMENT 'Identificador do anexo (UUID v7).',
    att_entity_name VARCHAR(60) NOT NULL  COMMENT 'Tabela a que o anexo pertence (ex.: VESSEL, EXPENSE).',
    att_entity_key VARCHAR(64) NOT NULL  COMMENT 'Chave do registo a que o anexo pertence.',
    att_category VARCHAR(30) NOT NULL  COMMENT 'Categoria (PHOTO, RECEIPT, CERTIFICATE, INVOICE_PDF, SAFT, OTHER).',
    att_file_name VARCHAR(255) NOT NULL  COMMENT 'Nome original do ficheiro.',
    att_mime_type VARCHAR(100) NOT NULL  COMMENT 'Tipo MIME (IANA), ex.: image/jpeg.',
    att_size_bytes BIGINT NOT NULL  COMMENT 'Tamanho em bytes.',
    att_sha256 CHAR(64) NOT NULL  COMMENT 'Resumo SHA-256 em hexadecimal para integridade e deduplicação.',
    att_storage_key VARCHAR(400) NOT NULL  COMMENT 'Chave/caminho no armazenamento de objetos.',
    att_upload_status VARCHAR(12) DEFAULT 'PENDING' NOT NULL  COMMENT 'Estado do upload (PENDING enquanto o ficheiro ainda está no dispositivo).',
    att_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    att_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    att_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    att_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    att_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    att_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    att_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_attachment PRIMARY KEY (att_uid),
    CONSTRAINT ck_att_category CHECK (att_category IN ('PHOTO','RECEIPT','CERTIFICATE','INVOICE_PDF','SAFT','OTHER')),
    CONSTRAINT ck_att_size_bytes CHECK (att_size_bytes >= 0),
    CONSTRAINT ck_att_upload_status CHECK (att_upload_status IN ('PENDING','STORED','FAILED'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Anexos — Metadados de ficheiros (fotografias, comprovativos, certificados, PDF de faturas). O conteúdo binário fica num armazenamento de objetos (S3 compatível) em vez de BLOB na base de dados.';

CREATE TABLE core_bank (
    bnk_id INT NOT NULL  COMMENT 'Identificador do banco.',
    bnk_name VARCHAR(100) NOT NULL  COMMENT 'Nome do banco.',
    bnk_bic VARCHAR(11)  COMMENT 'Business Identifier Code (8 ou 11 caracteres).',
    bnk_ctr_code CHAR(3) DEFAULT 'AGO' NOT NULL  COMMENT 'País do banco.',
    bnk_local_code VARCHAR(10)  COMMENT 'Código do banco no sistema de pagamentos nacional (componente do IBAN angolano).',
    bnk_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    CONSTRAINT pk_bank PRIMARY KEY (bnk_id),
    CONSTRAINT ck_bnk_bic CHECK (REGEXP_LIKE(bnk_bic, '^[A-Z]{4}[A-Z]{2}[A-Z0-9]{2}([A-Z0-9]{3})?$', 'c'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Bancos comerciais — Bancos usados pela Hortomar, sócios, empregados e compradores (pagamentos por transferência e TPA).';

CREATE TABLE core_bank_account (
    bka_id INT NOT NULL  COMMENT 'Identificador da conta.',
    bka_cpy_id INT  COMMENT 'Entidade titular (preenchido se o titular for uma entidade).',
    bka_emp_id INT  COMMENT 'Empregado titular (preenchido se o titular for um empregado).',
    bka_bnk_id INT NOT NULL  COMMENT 'Banco da conta.',
    bka_iban VARCHAR(34) NOT NULL  COMMENT 'IBAN validado pelo algoritmo mod-97 (ISO 13616). Em Angola tem 25 caracteres (AO06...).',
    bka_cur_code CHAR(3) DEFAULT 'AOA' NOT NULL  COMMENT 'Moeda da conta.',
    bka_is_primary TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Conta preferencial para pagamentos/recebimentos.',
    bka_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    bka_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    bka_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    bka_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    bka_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    bka_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_bank_account PRIMARY KEY (bka_id),
    CONSTRAINT uq_bank_account_iban UNIQUE (bka_iban),
    CONSTRAINT ck_bka_owner CHECK ((CASE WHEN bka_cpy_id IS NULL THEN 0 ELSE 1 END) + (CASE WHEN bka_emp_id IS NULL THEN 0 ELSE 1 END) = 1)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Contas bancárias — Contas bancárias de entidades ou empregados (substitui os campos de IBAN/BIC do relatório intermédio na entidade Sócios).';

CREATE TABLE core_company (
    cpy_id INT NOT NULL  COMMENT 'Identificador da entidade.',
    cpy_party_type CHAR(1) DEFAULT 'O' NOT NULL  COMMENT 'Tipo de entidade: O = organização, P = pessoa singular.',
    cpy_name VARCHAR(150) NOT NULL  COMMENT 'Nome comercial ou nome da pessoa.',
    cpy_legal_name VARCHAR(200)  COMMENT 'Denominação social completa (para documentos fiscais).',
    cpy_tax_id VARCHAR(20)  COMMENT 'Número de Identificação Fiscal (NIF) atribuído pela AGT ou administração fiscal estrangeira.',
    cpy_ctr_code CHAR(3) DEFAULT 'AGO' NOT NULL  COMMENT 'País da sede/residência fiscal.',
    cpy_sub_code VARCHAR(6)  COMMENT 'Província/região (ISO 3166-2).',
    cpy_address_line VARCHAR(200)  COMMENT 'Morada (rua, número, bairro).',
    cpy_city VARCHAR(80)  COMMENT 'Localidade/município.',
    cpy_postal_code VARCHAR(20)  COMMENT 'Código postal (quando aplicável).',
    cpy_phone VARCHAR(16)  COMMENT 'Telefone em formato internacional E.164 (ex.: +244923000000).',
    cpy_email VARCHAR(254)  COMMENT 'Endereço de correio eletrónico.',
    cpy_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    cpy_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    cpy_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    cpy_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    cpy_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    cpy_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_company PRIMARY KEY (cpy_id),
    CONSTRAINT uq_company_ctr_code_tax_id UNIQUE (cpy_ctr_code, cpy_tax_id),
    CONSTRAINT ck_cpy_party_type CHECK (cpy_party_type IN ('O','P')),
    CONSTRAINT ck_cpy_phone CHECK (REGEXP_LIKE(cpy_phone, '^\\+[1-9][0-9]{6,14}$', 'c'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Empresas / Entidades — Entidades (empresas ou indivíduos) que podem ser proprietários, operadores, sócios, fornecedores ou compradores institucionais. Generalização das funções específicas.';

CREATE TABLE core_country (
    ctr_code CHAR(3) NOT NULL  COMMENT 'Código ISO 3166-1 alpha-3 (ex.: AGO).',
    ctr_code2 CHAR(2) NOT NULL  COMMENT 'Código ISO 3166-1 alpha-2 (ex.: AO); usado no campo customerCountry da AGT.',
    ctr_numeric_code CHAR(3)  COMMENT 'Código numérico ISO 3166-1 (ex.: 024).',
    ctr_name_pt VARCHAR(80) NOT NULL  COMMENT 'Nome do país em português.',
    ctr_name_en VARCHAR(80)  COMMENT 'Nome do país em inglês.',
    ctr_mmsi_mid VARCHAR(20)  COMMENT 'Maritime Identification Digits (MID) atribuídos ao país (ex.: 603 para Angola), separados por vírgula.',
    ctr_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    CONSTRAINT pk_country PRIMARY KEY (ctr_code),
    CONSTRAINT uq_country_code2 UNIQUE (ctr_code2)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Países — Tabela de países e respetivas bandeiras de registo.';

CREATE TABLE core_currency (
    cur_code CHAR(3) NOT NULL  COMMENT 'Código alfabético ISO 4217 (ex.: AOA, EUR, USD).',
    cur_numeric_code CHAR(3)  COMMENT 'Código numérico ISO 4217 (ex.: 973 para AOA).',
    cur_name VARCHAR(50) NOT NULL  COMMENT 'Nome da moeda.',
    cur_minor_unit SMALLINT DEFAULT 2 NOT NULL  COMMENT 'Número de casas decimais da moeda (ISO 4217).',
    cur_symbol VARCHAR(5)  COMMENT 'Símbolo para apresentação (ex.: Kz, €).',
    cur_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    CONSTRAINT pk_currency PRIMARY KEY (cur_code)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Moedas — Moedas usadas em custos, vendas e câmbios. Por defeito as vendas são feitas em AOA.';

CREATE TABLE core_exchange_rate (
    exr_id INT NOT NULL  COMMENT 'Identificador da taxa.',
    exr_from_cur_code CHAR(3) NOT NULL  COMMENT 'Moeda de origem.',
    exr_to_cur_code CHAR(3) NOT NULL  COMMENT 'Moeda de destino (normalmente AOA).',
    exr_rate_date DATE NOT NULL  COMMENT 'Data de referência da taxa.',
    exr_rate DECIMAL(18,8) NOT NULL  COMMENT 'Unidades da moeda de destino por 1 unidade da moeda de origem.',
    exr_source VARCHAR(30) DEFAULT 'BNA' NOT NULL  COMMENT 'Fonte da taxa (ex.: BNA).',
    exr_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    exr_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    exr_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    exr_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    exr_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_exchange_rate PRIMARY KEY (exr_id),
    CONSTRAINT uq_exchange_rate_from_cur_code_to_cur_code_rate_date UNIQUE (exr_from_cur_code, exr_to_cur_code, exr_rate_date),
    CONSTRAINT ck_exr_rate CHECK (exr_rate > 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Taxas de câmbio — Taxas de câmbio diárias (fonte de referência: Banco Nacional de Angola) para converter custos em moeda estrangeira para AOA.';

CREATE TABLE core_id_document_type (
    idt_id INT NOT NULL  COMMENT 'Identificador do tipo de documento.',
    idt_code VARCHAR(10) NOT NULL  COMMENT 'Código curto (ex.: BI, PASS, CR, CM).',
    idt_name VARCHAR(60) NOT NULL  COMMENT 'Designação do documento.',
    idt_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    CONSTRAINT pk_id_document_type PRIMARY KEY (idt_id),
    CONSTRAINT uq_id_document_type_code UNIQUE (idt_code)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Tipos de documento de identificação — Tipos de documento de identificação (Bilhete de Identidade, Passaporte, Cartão de Residente, Cédula Marítima). Origem: tabela TYPEDOCS do SQLite.';

CREATE TABLE core_port (
    por_id INT NOT NULL  COMMENT 'Identificador do porto.',
    por_unlocode CHAR(5)  COMMENT 'Código UN/LOCODE (2 letras do país + 3 do local, ex.: AOLAD Luanda). Nulo para desembarcadouros sem código.',
    por_name VARCHAR(100) NOT NULL  COMMENT 'Nome do porto/local.',
    por_pty_id INT NOT NULL  COMMENT 'Tipo de porto.',
    por_ctr_code CHAR(3) DEFAULT 'AGO' NOT NULL  COMMENT 'País do porto.',
    por_sub_code VARCHAR(6)  COMMENT 'Província.',
    por_latitude DECIMAL(9,6)  COMMENT 'Latitude WGS84 em graus decimais (ISO 6709).',
    por_longitude DECIMAL(9,6)  COMMENT 'Longitude WGS84 em graus decimais.',
    por_tide_station_ref VARCHAR(50)  COMMENT 'Referência da estação/local usado para tábua de marés.',
    por_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    por_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    por_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    por_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    por_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    por_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_port PRIMARY KEY (por_id),
    CONSTRAINT uq_port_unlocode UNIQUE (por_unlocode),
    CONSTRAINT ck_por_latitude CHECK (por_latitude BETWEEN -90 AND 90),
    CONSTRAINT ck_por_longitude CHECK (por_longitude BETWEEN -180 AND 180)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Portos — Portos e locais de desembarque usados pelas operações da Hortomar.';

CREATE TABLE core_port_type (
    pty_id INT NOT NULL  COMMENT 'Identificador do tipo de porto.',
    pty_name VARCHAR(50) NOT NULL  COMMENT 'Designação do tipo de porto.',
    pty_unlocode_function VARCHAR(8)  COMMENT 'Classificador de função UN/LOCODE correspondente (ex.: ''1'' porto).',
    pty_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    CONSTRAINT pk_port_type PRIMARY KEY (pty_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Tipos de porto — Tipos de porto (porto comercial, porto de pesca, cais/desembarcadouro, marina). Prefixo corrigido de PRT para PTY.';

CREATE TABLE core_system_parameter (
    par_code VARCHAR(60) NOT NULL  COMMENT 'Código do parâmetro (ex.: FPS_CREW_MIN_REST_HOURS).',
    par_module VARCHAR(4) NOT NULL  COMMENT 'Subsistema (FPS, FSS, EMS, EMD, PLT).',
    par_value VARCHAR(200) NOT NULL  COMMENT 'Valor do parâmetro (texto, convertido segundo DATA_TYPE).',
    par_data_type VARCHAR(10) NOT NULL  COMMENT 'Tipo de dados do valor.',
    par_uom_code VARCHAR(3)  COMMENT 'Unidade de medida do valor, quando aplicável.',
    par_description VARCHAR(300) NOT NULL  COMMENT 'Descrição do parâmetro e da regra que o usa.',
    par_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    par_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    par_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    par_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    par_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_system_parameter PRIMARY KEY (par_code),
    CONSTRAINT ck_par_module CHECK (par_module IN ('FPS','FSS','EMS','EMD','PLT')),
    CONSTRAINT ck_par_data_type CHECK (par_data_type IN ('INT','DECIMAL','BOOL','TEXT','DURATION'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Parâmetros do sistema — Parâmetros configuráveis que substituem os ''X horas/dias/meses'' das regras de negócio do relatório.';

CREATE TABLE core_unit_of_measure (
    uom_code VARCHAR(3) NOT NULL  COMMENT 'Código UN/ECE Rec. 20 (ex.: KGM quilograma, LTR litro, NMI milha náutica, HUR hora, BX caixa, H87 unidade).',
    uom_name VARCHAR(50) NOT NULL  COMMENT 'Nome da unidade em português.',
    uom_symbol VARCHAR(10)  COMMENT 'Símbolo de apresentação (ex.: kg, L, NM).',
    uom_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    CONSTRAINT pk_unit_of_measure PRIMARY KEY (uom_code)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Unidades de medida — Unidades de medida usadas em vendas, despesas, combustível e distâncias.';

CREATE TABLE plt_app_role (
    rol_code VARCHAR(20) NOT NULL  COMMENT 'Código do papel (ADMIN, MANAGEMENT, FLEET_MANAGER, MASTER, SALES_OPERATOR, FINANCE, ACCOUNTANT, PARTNER).',
    rol_name VARCHAR(60) NOT NULL  COMMENT 'Designação.',
    rol_description VARCHAR(300) NOT NULL  COMMENT 'Âmbito do papel.',
    CONSTRAINT pk_app_role PRIMARY KEY (rol_code)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Papéis — Papéis de acesso (RBAC) transversais aos subsistemas.';

CREATE TABLE plt_app_user (
    usr_id CHAR(36) NOT NULL  COMMENT 'Identificador (igual ao Id do utilizador Identity).',
    usr_username VARCHAR(60) NOT NULL  COMMENT 'Nome de utilizador.',
    usr_display_name VARCHAR(100) NOT NULL  COMMENT 'Nome a apresentar.',
    usr_email VARCHAR(254) NOT NULL  COMMENT 'Correio eletrónico.',
    usr_phone VARCHAR(16)  COMMENT 'Telefone E.164 (alertas SMS).',
    usr_emp_id INT  COMMENT 'Empregado correspondente (se aplicável).',
    usr_locale VARCHAR(10) DEFAULT 'pt-AO' NOT NULL  COMMENT 'Idioma/região (BCP 47).',
    usr_time_zone VARCHAR(40) DEFAULT 'Africa/Luanda' NOT NULL  COMMENT 'Fuso horário IANA.',
    usr_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    usr_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    usr_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    usr_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    usr_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    usr_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_app_user PRIMARY KEY (usr_id),
    CONSTRAINT uq_app_user_username UNIQUE (usr_username),
    CONSTRAINT uq_app_user_email UNIQUE (usr_email)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Utilizadores — Perfil aplicacional do utilizador; credenciais, 2FA (TOTP) e passkeys são geridos pelas tabelas do ASP.NET Core Identity, ligadas 1:1 por USR_ID.';

CREATE TABLE plt_audit_log (
    aud_id BIGINT NOT NULL  COMMENT 'Identificador.',
    aud_occurred_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora.',
    aud_usr_id CHAR(36)  COMMENT 'Utilizador.',
    aud_dev_id CHAR(36)  COMMENT 'Dispositivo.',
    aud_action VARCHAR(40) NOT NULL  COMMENT 'Ação (LOGIN, CREATE, UPDATE, DELETE, ISSUE_INVOICE, CANCEL_INVOICE, APPROVE, EXPORT...).',
    aud_entity_name VARCHAR(60)  COMMENT 'Entidade.',
    aud_entity_key VARCHAR(64)  COMMENT 'Chave do registo.',
    aud_old_values JSON  COMMENT 'Valores anteriores.',
    aud_new_values JSON  COMMENT 'Valores novos.',
    aud_ip_address VARCHAR(45)  COMMENT 'Endereço IP.',
    aud_correlation_id VARCHAR(64)  COMMENT 'Identificador de correlação (W3C Trace Context).',
    CONSTRAINT pk_audit_log PRIMARY KEY (aud_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Registo de auditoria — Histórico imutável (append-only) das ações dos utilizadores — exigido também pela certificação AGT.';

CREATE TABLE plt_change_log (
    chg_id BIGINT NOT NULL  COMMENT 'Versão global (monotónica).',
    chg_table_name VARCHAR(60) NOT NULL  COMMENT 'Tabela alterada.',
    chg_row_key VARCHAR(64) NOT NULL  COMMENT 'Chave do registo.',
    chg_operation CHAR(1) NOT NULL  COMMENT 'I insert, U update, D delete lógico.',
    chg_scope_vsl_id INT  COMMENT 'Embarcação de âmbito (para filtrar o que cada tablet recebe).',
    chg_changed_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora.',
    CONSTRAINT pk_change_log PRIMARY KEY (chg_id),
    CONSTRAINT ck_chg_operation CHECK (chg_operation IN ('I','U','D'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Registo de alterações (sincronização) — Feed de alterações monotónico usado pelos dispositivos para obter apenas o que mudou (pull incremental). Preenchido pela aplicação (regra ChangeFeedRule, v4.0).';

CREATE TABLE plt_device (
    dev_id CHAR(36) NOT NULL  COMMENT 'Identificador do dispositivo (gerado no registo).',
    dev_name VARCHAR(60) NOT NULL  COMMENT 'Nome (ex.: POS-DOCA-01, TAB-HORTOMAR-I).',
    dev_device_type VARCHAR(8) NOT NULL  COMMENT 'Tipo.',
    dev_model VARCHAR(60)  COMMENT 'Modelo (ex.: Sunmi V2 PRO).',
    dev_serial_no VARCHAR(60)  COMMENT 'Número de série.',
    dev_assigned_vsl_id INT  COMMENT 'Embarcação a que o tablet está afeto.',
    dev_public_key_pem LONGTEXT  COMMENT 'Chave pública do dispositivo (autenticação do dispositivo e assinatura dos lotes de sincronização).',
    dev_push_token VARCHAR(300)  COMMENT 'Token de notificações push.',
    dev_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    dev_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    dev_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    dev_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    dev_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    dev_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_device PRIMARY KEY (dev_id),
    CONSTRAINT uq_device_name UNIQUE (dev_name),
    CONSTRAINT uq_device_serial_no UNIQUE (dev_serial_no),
    CONSTRAINT ck_dev_device_type CHECK (dev_device_type IN ('POS','TABLET','PHONE','DESKTOP'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Dispositivos — Dispositivos móveis registados (tablets de bordo, POS Sunmi, telemóveis) — requisito do Administrador. O registo é feito pelo próprio dispositivo (UC-PLT-03a); a aprovação está em DEVICE_APPROVAL e o estado é derivado (vw_device_status).';

CREATE TABLE plt_external_api_config (
    exa_code VARCHAR(30) NOT NULL  COMMENT 'Código (OPEN_METEO_MARINE, WINDY_POINT, TIDES, AIS, AGT_FE).',
    exa_base_url VARCHAR(300) NOT NULL  COMMENT 'URL base.',
    exa_secret_ref VARCHAR(200)  COMMENT 'Referência da chave de API no cofre de segredos.',
    exa_poll_interval_min INT DEFAULT 180 NOT NULL  COMMENT 'Intervalo de atualização (minutos).',
    exa_daily_quota INT  COMMENT 'Quota diária de pedidos.',
    exa_last_success_at DATETIME(6)  COMMENT 'Última chamada bem-sucedida.',
    exa_last_error VARCHAR(1000)  COMMENT 'Último erro.',
    exa_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    exa_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    exa_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    exa_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    exa_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    exa_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_external_api_config PRIMARY KEY (exa_code)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Configuração de APIs externas — Fontes externas (Open-Meteo, Windy, tábua de marés, AIS, AGT) configuradas pelo Administrador; segredos ficam no cofre.';

CREATE TABLE plt_key_sequence (
    ksq_name VARCHAR(128) NOT NULL  COMMENT 'Nome lógico da tabela (esquema.tabela) cuja chave inteira é gerada.',
    ksq_next_value BIGINT NOT NULL  COMMENT 'Próximo valor ainda não reservado.',
    CONSTRAINT pk_key_sequence PRIMARY KEY (ksq_name)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Tabela de chaves — Tabela de chaves (padrão Key Table/HiLo, Fowler — PoEAA): próximo valor das chaves inteiras de cada tabela, sem AUTO_INCREMENT (ADR-004, ADR-041).';

CREATE TABLE plt_notification (
    ntf_uid CHAR(36) NOT NULL  COMMENT 'Identificador.',
    ntf_usr_id CHAR(36) NOT NULL  COMMENT 'Destinatário.',
    ntf_channel VARCHAR(6) NOT NULL  COMMENT 'Canal.',
    ntf_notification_type VARCHAR(25) NOT NULL  COMMENT 'Tipo.',
    ntf_severity VARCHAR(8) DEFAULT 'INFO' NOT NULL  COMMENT 'Gravidade.',
    ntf_title VARCHAR(120) NOT NULL  COMMENT 'Título.',
    ntf_body VARCHAR(1000) NOT NULL  COMMENT 'Mensagem.',
    ntf_entity_name VARCHAR(60)  COMMENT 'Entidade relacionada.',
    ntf_entity_key VARCHAR(64)  COMMENT 'Chave relacionada.',
    ntf_sent_at DATETIME(6)  COMMENT 'Envio.',
    ntf_read_at DATETIME(6)  COMMENT 'Leitura.',
    ntf_status VARCHAR(8) DEFAULT 'QUEUED' NOT NULL  COMMENT 'Estado.',
    ntf_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    ntf_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    ntf_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    ntf_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    ntf_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_notification PRIMARY KEY (ntf_uid),
    CONSTRAINT ck_ntf_channel CHECK (ntf_channel IN ('PUSH','EMAIL','SMS','IN_APP')),
    CONSTRAINT ck_ntf_notification_type CHECK (ntf_notification_type IN ('WEATHER_ALERT','LICENSE_EXPIRY','MAINTENANCE_DUE','FISHING_PENDING','FISHING_AUTO_CANCELLED','CREDIT_OVERDUE','EXPENSE_APPROVAL','KPI_BREACH','SYNC_CONFLICT','AGT_REJECTION','SYSTEM','EXPENSE_REJECTED','EXPENSE_TO_PAY','EXPENSE_SUGGESTED','EXPENSE_RECURRING','EXPENSE_DUE','PAYROLL','PROFIT_DISTRIBUTION')),
    CONSTRAINT ck_ntf_severity CHECK (ntf_severity IN ('INFO','WARNING','CRITICAL')),
    CONSTRAINT ck_ntf_status CHECK (ntf_status IN ('QUEUED','SENT','FAILED','READ'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Notificações — Alertas e notificações enviados aos utilizadores (meteorologia, licenças, manutenções, dívidas, metas).';

CREATE TABLE plt_outbox_message (
    obx_id CHAR(36) NOT NULL  COMMENT 'Identificador do evento.',
    obx_source_module VARCHAR(4) NOT NULL  COMMENT 'Módulo emissor.',
    obx_event_type VARCHAR(80) NOT NULL  COMMENT 'Tipo de evento (ex.: fps.fishing.completed.v1).',
    obx_payload JSON NOT NULL  COMMENT 'Conteúdo (formato CloudEvents 1.0).',
    obx_occurred_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora.',
    obx_processed_at DATETIME(6)  COMMENT 'Publicação concluída.',
    obx_attempts SMALLINT DEFAULT 0 NOT NULL  COMMENT 'Tentativas.',
    obx_last_error VARCHAR(1000)  COMMENT 'Último erro.',
    CONSTRAINT pk_outbox_message PRIMARY KEY (obx_id),
    CONSTRAINT ck_obx_source_module CHECK (obx_source_module IN ('FPS','FSS','EMS','EMD','PLT'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Mensagens de saída (outbox) — Eventos de integração gravados na mesma transação do negócio e publicados de forma assíncrona entre subsistemas (padrão Transactional Outbox).';

CREATE TABLE plt_sync_checkpoint (
    syc_id BIGINT NOT NULL  COMMENT 'Identificador.',
    syc_dev_id CHAR(36) NOT NULL  COMMENT 'Dispositivo.',
    syc_scope VARCHAR(30) NOT NULL  COMMENT 'Âmbito da sincronização (ex.: FPS_VESSEL_1, FSS_POS).',
    syc_last_pulled_chg_id BIGINT DEFAULT 0 NOT NULL  COMMENT 'Última versão recebida.',
    syc_last_push_at DATETIME(6)  COMMENT 'Último envio.',
    syc_app_version VARCHAR(20)  COMMENT 'Versão da app no último contacto.',
    syc_last_sync_at DATETIME(6)  COMMENT 'Última sincronização (envio ou receção).',
    CONSTRAINT pk_sync_checkpoint PRIMARY KEY (syc_id),
    CONSTRAINT uq_sync_checkpoint_dev_id_scope UNIQUE (syc_dev_id, syc_scope)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Pontos de sincronização — Última versão do CHANGE_LOG recebida por cada dispositivo e âmbito.';

CREATE TABLE plt_sync_inbox (
    syi_mutation_uid CHAR(36) NOT NULL  COMMENT 'Identificador da mutação (gerado no dispositivo).',
    syi_dev_id CHAR(36) NOT NULL  COMMENT 'Dispositivo de origem.',
    syi_table_name VARCHAR(60) NOT NULL  COMMENT 'Tabela alvo.',
    syi_row_key VARCHAR(64) NOT NULL  COMMENT 'Chave do registo.',
    syi_operation CHAR(1) NOT NULL  COMMENT 'I, U ou D.',
    syi_base_row_version INT  COMMENT 'Versão da linha que o dispositivo conhecia (deteção de conflitos).',
    syi_payload JSON NOT NULL  COMMENT 'Dados enviados.',
    syi_client_created_at DATETIME(6) NOT NULL  COMMENT 'Instante no dispositivo.',
    syi_received_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Receção no servidor.',
    syi_status VARCHAR(10) DEFAULT 'RECEIVED' NOT NULL  COMMENT 'Resultado.',
    syi_result JSON  COMMENT 'Detalhe (regra violada, versão do servidor em conflito).',
    CONSTRAINT pk_sync_inbox PRIMARY KEY (syi_mutation_uid),
    CONSTRAINT ck_syi_operation CHECK (syi_operation IN ('I','U','D')),
    CONSTRAINT ck_syi_status CHECK (syi_status IN ('RECEIVED','APPLIED','CONFLICT','REJECTED'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Caixa de entrada da sincronização — Mutações enviadas pelos dispositivos, com identificador gerado no cliente para processamento idempotente e registo de conflitos.';

CREATE TABLE plt_user_role (
    urs_id INT NOT NULL  COMMENT 'Identificador.',
    urs_usr_id CHAR(36) NOT NULL  COMMENT 'Utilizador.',
    urs_rol_code VARCHAR(20) NOT NULL  COMMENT 'Papel.',
    urs_vsl_id INT  COMMENT 'Embarcação a que o papel se limita (nulo = todas).',
    urs_valid_to DATE  COMMENT 'Fim da atribuição (nulo = sem fim).',
    urs_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    urs_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    urs_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    urs_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    urs_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_user_role PRIMARY KEY (urs_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Papéis do utilizador — Atribuição de papéis, opcionalmente restringida a uma embarcação.';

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
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Credenciais do utilizador — PIN do utilizador (bordo e supervisor do POS) e indicação do segundo fator ativo (UC-PLT-14). O segredo TOTP fica no Identity do catálogo.';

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
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Aprovação do dispositivo — Aprovação, bloqueio ou retirada de um tablet ou POS registado, pelo administrador (UC-PLT-03b). Vale a decisão mais recente.';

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
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Cópia de segurança — Registo de cada cópia de segurança da base da empresa (UC-PLT-10).';

CREATE TABLE fps_certificate_type (
    cet_id INT NOT NULL  COMMENT 'Identificador do tipo.',
    cet_code VARCHAR(20) NOT NULL  COMMENT 'Código (FISHING_LICENSE, SEAWORTHINESS, SAFETY, RADIO, INSURANCE, SANITARY).',
    cet_name_pt VARCHAR(80) NOT NULL  COMMENT 'Designação.',
    cet_issuing_authority VARCHAR(100)  COMMENT 'Entidade emissora habitual.',
    cet_required_for_fishing TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Se a validade deste documento é obrigatória para planear/iniciar pescas (FPL-006).',
    cet_renewal_lead_days SMALLINT DEFAULT 30 NOT NULL  COMMENT 'Antecedência do alerta de renovação, em dias.',
    cet_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    CONSTRAINT pk_certificate_type PRIMARY KEY (cet_id),
    CONSTRAINT uq_certificate_type_code UNIQUE (cet_code)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Tipo de licença/certificado — Tipos de licenças e certificados da embarcação (licença de pesca, navegabilidade, meios de salvação, rádio, seguro, sanitário).';

CREATE TABLE fps_company_operator (
    cop_id INT NOT NULL  COMMENT 'Identificador do operador.',
    cop_cpy_id INT NOT NULL  COMMENT 'Entidade.',
    cop_start_date DATE NOT NULL  COMMENT 'Início do período de operação.',
    cop_end_date DATE  COMMENT 'Fim do período de operação (nulo = em curso).',
    cop_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    cop_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    cop_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    cop_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    cop_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    cop_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_company_operator PRIMARY KEY (cop_id),
    CONSTRAINT ck_cop_dates CHECK (cop_end_date IS NULL OR cop_end_date >= cop_start_date)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Operadores — Especialização de Empresas: entidades que operam embarcações, com período de operação.';

CREATE TABLE fps_company_owner (
    cow_id INT NOT NULL  COMMENT 'Identificador do proprietário.',
    cow_cpy_id INT NOT NULL  COMMENT 'Entidade.',
    cow_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    cow_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    cow_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    cow_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    cow_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    cow_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_company_owner PRIMARY KEY (cow_id),
    CONSTRAINT uq_company_owner_cpy_id UNIQUE (cow_cpy_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Proprietários — Especialização de Empresas: entidades proprietárias registadas de embarcações.';

CREATE TABLE fps_company_partner (
    cpp_id INT NOT NULL  COMMENT 'Identificador do sócio.',
    cpp_cpy_id INT NOT NULL  COMMENT 'Entidade (pessoa ou empresa).',
    cpp_representative_name VARCHAR(100)  COMMENT 'Nome do representante legal (quando o sócio é uma empresa).',
    cpp_default_bka_id INT  COMMENT 'Conta bancária para pagamento de dividendos.',
    cpp_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    cpp_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    cpp_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    cpp_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    cpp_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    cpp_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_company_partner PRIMARY KEY (cpp_id),
    CONSTRAINT uq_company_partner_cpy_id UNIQUE (cpp_cpy_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Sócios — Especialização de Empresas: sócios/acionistas de embarcações. Dados bancários movidos para BANK_ACCOUNT.';

CREATE TABLE fps_events_type_info (
    eti_id INT NOT NULL  COMMENT 'Identificador do atributo.',
    eti_vet_id INT NOT NULL  COMMENT 'Tipo de evento.',
    eti_field_key VARCHAR(40) NOT NULL  COMMENT 'Chave técnica do atributo no JSON (ex.: engine_hours).',
    eti_label_pt VARCHAR(80) NOT NULL  COMMENT 'Rótulo apresentado no formulário.',
    eti_data_type VARCHAR(10) NOT NULL  COMMENT 'Tipo de dados.',
    eti_is_required TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Se é obrigatório.',
    eti_seq SMALLINT DEFAULT 0 NOT NULL  COMMENT 'Ordem no formulário.',
    eti_options JSON  COMMENT 'Opções válidas para tipo LIST.',
    eti_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    CONSTRAINT pk_events_type_info PRIMARY KEY (eti_id),
    CONSTRAINT uq_events_type_info_vet_id_field_key UNIQUE (eti_vet_id, eti_field_key),
    CONSTRAINT ck_eti_data_type CHECK (eti_data_type IN ('TEXT','NUMBER','DATE','BOOL','LIST'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Informação dos tipos de eventos — Definição de atributos adicionais por tipo de evento (formulários dinâmicos). Os valores são guardados em VSE_EXTRA_DATA (JSON) e validados contra esta definição.';

CREATE TABLE fps_fishing_gear_type (
    fgt_id INT NOT NULL  COMMENT 'Identificador da arte.',
    fgt_isscfg_code VARCHAR(10) NOT NULL  COMMENT 'Código ISSCFG Rev.1 (ex.: 01.1).',
    fgt_abbrev VARCHAR(5)  COMMENT 'Abreviatura padrão (ex.: PS).',
    fgt_name_en VARCHAR(100) NOT NULL  COMMENT 'Designação inglesa oficial.',
    fgt_name_pt VARCHAR(100) NOT NULL  COMMENT 'Designação portuguesa.',
    fgt_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    CONSTRAINT pk_fishing_gear_type PRIMARY KEY (fgt_id),
    CONSTRAINT uq_fishing_gear_type_isscfg_code UNIQUE (fgt_isscfg_code)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Arte de pesca — Tipos de arte de pesca (ex.: rede de cerco com retenida).';

CREATE TABLE fps_vessel (
    vsl_id INT NOT NULL  COMMENT 'Identificador interno da embarcação.',
    vsl_imo_no CHAR(7)  COMMENT 'Número IMO (7 dígitos com dígito de controlo). Opcional para embarcações não abrangidas.',
    vsl_name VARCHAR(60) NOT NULL  COMMENT 'Nome da embarcação.',
    vsl_registration_no VARCHAR(30) NOT NULL  COMMENT 'Matrícula nacional atribuída pela autoridade marítima.',
    vsl_registry_por_id INT  COMMENT 'Porto de registo.',
    vsl_flag_ctr_code CHAR(3) DEFAULT 'AGO' NOT NULL  COMMENT 'Bandeira (país de registo).',
    vsl_callsign VARCHAR(10)  COMMENT 'Indicativo internacional de chamada rádio (IRCS).',
    vsl_mmsi CHAR(9)  COMMENT 'Maritime Mobile Service Identity (9 dígitos; os 3 primeiros = MID do país).',
    vsl_vst_id INT NOT NULL  COMMENT 'Tipo de embarcação (ISSCFV).',
    vsl_main_fgt_id INT  COMMENT 'Arte de pesca principal (ISSCFG).',
    vsl_hull_material VARCHAR(20)  COMMENT 'Material do casco (STEEL, WOOD, FIBREGLASS, ALUMINIUM, OTHER).',
    vsl_length_overall_m DECIMAL(6,2) NOT NULL  COMMENT 'Comprimento fora a fora (LOA) em metros.',
    vsl_breadth_m DECIMAL(6,2) NOT NULL  COMMENT 'Boca (largura máxima) em metros.',
    vsl_depth_m DECIMAL(6,2)  COMMENT 'Pontal em metros.',
    vsl_gross_tonnage DECIMAL(9,2)  COMMENT 'Arqueação bruta (GT).',
    vsl_net_tonnage DECIMAL(9,2)  COMMENT 'Arqueação líquida (NT).',
    vsl_deadweight_t DECIMAL(9,2)  COMMENT 'Porte bruto em toneladas.',
    vsl_year_built SMALLINT  COMMENT 'Ano de construção (1900 até ao ano corrente; limite superior validado na aplicação).',
    vsl_builder_name VARCHAR(100)  COMMENT 'Estaleiro construtor.',
    vsl_ven_id INT NOT NULL  COMMENT 'Tipo de motor principal.',
    vsl_engine_power_kw DECIMAL(8,2)  COMMENT 'Potência do motor principal em kW.',
    vsl_fish_hold_capacity_m3 DECIMAL(8,2)  COMMENT 'Capacidade total dos porões de peixe em m³ (soma dos tanques).',
    vsl_crew_capacity SMALLINT  COMMENT 'Lotação máxima de pessoas a bordo (tripulação + visitantes).',
    vsl_cow_id INT NOT NULL  COMMENT 'Proprietário registado.',
    vsl_cop_id INT  COMMENT 'Operador atual.',
    vsl_total_cost DECIMAL(18,2) DEFAULT 0 NOT NULL  COMMENT 'Custo total acumulado (aquisição/construção + eventos CAPEX).',
    vsl_cost_cur_code CHAR(3) DEFAULT 'EUR' NOT NULL  COMMENT 'Moeda do custo total.',
    vsl_vlc_id INT NOT NULL  COMMENT 'Fase atual do ciclo de vida.',
    vsl_photo_att_uid CHAR(36)  COMMENT 'Fotografia principal (anexo).',
    vsl_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    vsl_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    vsl_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    vsl_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    vsl_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    vsl_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_vessel PRIMARY KEY (vsl_id),
    CONSTRAINT uq_vessel_imo_no UNIQUE (vsl_imo_no),
    CONSTRAINT uq_vessel_registration_no UNIQUE (vsl_registration_no),
    CONSTRAINT uq_vessel_mmsi UNIQUE (vsl_mmsi),
    CONSTRAINT ck_vsl_mmsi CHECK (REGEXP_LIKE(vsl_mmsi, '^[0-9]{9}$', 'c')),
    CONSTRAINT ck_vsl_hull_material CHECK (vsl_hull_material IN ('STEEL','WOOD','FIBREGLASS','ALUMINIUM','OTHER')),
    CONSTRAINT ck_vsl_length_overall_m CHECK (vsl_length_overall_m > 0),
    CONSTRAINT ck_vsl_breadth_m CHECK (vsl_breadth_m > 0),
    CONSTRAINT ck_vsl_year_built CHECK (vsl_year_built BETWEEN 1900 AND 2100),
    CONSTRAINT ck_vsl_crew_capacity CHECK (vsl_crew_capacity > 0),
    CONSTRAINT ck_vsl_total_cost CHECK (vsl_total_cost >= 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Embarcação — Dados de registo, dimensões, capacidade e custo da embarcação. Chave substituta VSL_ID (o número IMO é opcional para navios de pesca < 100 GT e passa a atributo único). O estado operacional é o da última mudança em VESSEL_STATUS_CHANGE (vw_vessel_status).';

CREATE TABLE fps_vessel_certificate (
    vce_id INT NOT NULL  COMMENT 'Identificador da licença/certificado.',
    vce_vsl_id INT NOT NULL  COMMENT 'Embarcação.',
    vce_cet_id INT NOT NULL  COMMENT 'Tipo de documento.',
    vce_number VARCHAR(50) NOT NULL  COMMENT 'Número da licença/certificado.',
    vce_issued_by VARCHAR(100)  COMMENT 'Entidade emissora.',
    vce_issue_date DATE  COMMENT 'Data de emissão.',
    vce_valid_from DATE NOT NULL  COMMENT 'Início da validade.',
    vce_valid_to DATE NOT NULL  COMMENT 'Fim da validade.',
    vce_authorized_fgt_id INT  COMMENT 'Arte de pesca autorizada (licenças de pesca).',
    vce_authorized_area VARCHAR(200)  COMMENT 'Zona/área autorizada, conforme licença.',
    vce_fee_amount DECIMAL(18,2)  COMMENT 'Custo da licença (gera despesa no EMS).',
    vce_fee_cur_code CHAR(3)  COMMENT 'Moeda do custo.',
    vce_document_att_uid CHAR(36)  COMMENT 'Cópia digital do documento.',
    vce_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    vce_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    vce_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    vce_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    vce_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    vce_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_vessel_certificate PRIMARY KEY (vce_id),
    CONSTRAINT ck_vce_dates CHECK (vce_valid_to >= vce_valid_from)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Licenças e certificados — Licenças de pesca e certificados da embarcação com validade (base das regras FPL-006 e FPL-007).';

CREATE TABLE fps_vessel_engine_type (
    ven_id INT NOT NULL  COMMENT 'Identificador do tipo de motor.',
    ven_name VARCHAR(60) NOT NULL  COMMENT 'Designação (ex.: Diesel interior, Fora de borda a gasolina).',
    ven_fuel_type VARCHAR(20) NOT NULL  COMMENT 'Combustível (DIESEL, GASOLINE, OTHER).',
    ven_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    CONSTRAINT pk_vessel_engine_type PRIMARY KEY (ven_id),
    CONSTRAINT ck_ven_fuel_type CHECK (ven_fuel_type IN ('DIESEL','GASOLINE','OTHER'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Tipo de motor — Tipo de motor instalado. Prefixo corrigido de VET para VEN (colisão com Tipos de Eventos).';

CREATE TABLE fps_vessel_equipment (
    veq_id INT NOT NULL  COMMENT 'Identificador do equipamento.',
    veq_vsl_id INT NOT NULL  COMMENT 'Embarcação onde está instalado.',
    veq_vqt_id INT NOT NULL  COMMENT 'Tipo de equipamento.',
    veq_fgt_id INT  COMMENT 'Arte de pesca (se o equipamento for uma rede/arte).',
    veq_name VARCHAR(80) NOT NULL  COMMENT 'Designação do equipamento.',
    veq_manufacturer VARCHAR(60)  COMMENT 'Fabricante.',
    veq_model VARCHAR(60)  COMMENT 'Modelo.',
    veq_serial_no VARCHAR(60)  COMMENT 'Número de série.',
    veq_install_date DATE  COMMENT 'Data de instalação.',
    veq_total_cost DECIMAL(18,2) DEFAULT 0 NOT NULL  COMMENT 'Custo de aquisição e instalação.',
    veq_cur_code CHAR(3)  COMMENT 'Moeda do custo.',
    veq_status VARCHAR(12) DEFAULT 'OPERATIONAL' NOT NULL  COMMENT 'Estado (substitui os códigos 0,1,3,4 do relatório).',
    veq_next_inspection_date DATE  COMMENT 'Próxima inspeção obrigatória.',
    veq_remarks VARCHAR(300)  COMMENT 'Observações.',
    veq_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    veq_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    veq_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    veq_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    veq_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    veq_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_vessel_equipment PRIMARY KEY (veq_id),
    CONSTRAINT ck_veq_total_cost CHECK (veq_total_cost >= 0),
    CONSTRAINT ck_veq_status CHECK (veq_status IN ('OPERATIONAL','DAMAGED','MISSING','REMOVED','OTHER'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Equipamento — Equipamentos instalados na embarcação.';

CREATE TABLE fps_vessel_equipment_type (
    vqt_id INT NOT NULL  COMMENT 'Identificador do tipo.',
    vqt_name VARCHAR(60) NOT NULL  COMMENT 'Designação (ex.: Sonar, GPS, Rádio VHF, Jangada salva-vidas).',
    vqt_category VARCHAR(20) NOT NULL  COMMENT 'Categoria.',
    vqt_requires_inspection TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Se o equipamento tem inspeções periódicas obrigatórias (ex.: meios de salvação).',
    vqt_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    CONSTRAINT pk_vessel_equipment_type PRIMARY KEY (vqt_id),
    CONSTRAINT ck_vqt_category CHECK (vqt_category IN ('FISHING','NAVIGATION','SAFETY','COMMUNICATION','PROPULSION','REFRIGERATION','OTHER'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Tipo de equipamento — Tipos de equipamento por categoria (pesca, navegação, segurança, comunicação, propulsão, refrigeração).';

CREATE TABLE fps_vessel_events (
    vse_uid CHAR(36) NOT NULL  COMMENT 'Identificador do evento (pode ser criado offline a bordo).',
    vse_vsl_id INT NOT NULL  COMMENT 'Embarcação.',
    vse_vet_id INT NOT NULL  COMMENT 'Tipo de evento.',
    vse_vlc_id INT NOT NULL  COMMENT 'Fase do ciclo de vida em que o evento ocorreu.',
    vse_description VARCHAR(200) NOT NULL  COMMENT 'Descrição resumida.',
    vse_detailed_description LONGTEXT  COMMENT 'Descrição detalhada.',
    vse_is_planned TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Se o evento foi planeado.',
    vse_status VARCHAR(12) DEFAULT 'PLANNED' NOT NULL  COMMENT 'Estado do evento.',
    vse_planned_start DATETIME(6)  COMMENT 'Início planeado.',
    vse_planned_end DATETIME(6)  COMMENT 'Fim planeado.',
    vse_start_at DATETIME(6)  COMMENT 'Início efetivo.',
    vse_end_at DATETIME(6)  COMMENT 'Fim efetivo.',
    vse_cost_impact DECIMAL(18,2) DEFAULT 0 NOT NULL  COMMENT 'Custo do evento.',
    vse_cur_code CHAR(3)  COMMENT 'Moeda do custo.',
    vse_cost_class VARCHAR(5) DEFAULT 'OPEX' NOT NULL  COMMENT 'CAPEX (soma ao custo da embarcação) ou OPEX (custo operacional).',
    vse_fis_uid CHAR(36)  COMMENT 'Pesca durante a qual ocorreu (ex.: avaria no mar).',
    vse_latitude DECIMAL(9,6)  COMMENT 'Latitude da ocorrência.',
    vse_longitude DECIMAL(9,6)  COMMENT 'Longitude da ocorrência.',
    vse_extra_data JSON  COMMENT 'Atributos adicionais definidos em EVENTS_TYPE_INFO.',
    vse_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    vse_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    vse_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    vse_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    vse_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    vse_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    vse_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_vessel_events PRIMARY KEY (vse_uid),
    CONSTRAINT ck_vse_status CHECK (vse_status IN ('PLANNED','IN_PROGRESS','DONE','CANCELLED')),
    CONSTRAINT ck_vse_cost_impact CHECK (vse_cost_impact >= 0),
    CONSTRAINT ck_vse_cost_class CHECK (vse_cost_class IN ('CAPEX','OPEX','NONE')),
    CONSTRAINT ck_vse_dates CHECK (vse_end_at IS NULL OR vse_start_at IS NULL OR vse_end_at >= vse_start_at)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Eventos da embarcação — Eventos e atividades na vida da embarcação, planeados ou não, com custo e duração.';

CREATE TABLE fps_vessel_events_type (
    vet_id INT NOT NULL  COMMENT 'Identificador do tipo.',
    vet_name VARCHAR(60) NOT NULL  COMMENT 'Designação.',
    vet_category VARCHAR(20) NOT NULL  COMMENT 'Categoria.',
    vet_default_vss_id INT  COMMENT 'Estado que o evento impõe à embarcação ao iniciar (ex.: avaria → Avariada).',
    vet_is_maintenance TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Se exige detalhe de manutenção (VESSEL_MAINTENANCE_EVENT).',
    vet_default_cost_class VARCHAR(5) DEFAULT 'OPEX' NOT NULL  COMMENT 'Classificação de custo por defeito (CAPEX, OPEX, NONE).',
    vet_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    CONSTRAINT pk_vessel_events_type PRIMARY KEY (vet_id),
    CONSTRAINT ck_vet_category CHECK (vet_category IN ('CONSTRUCTION','LICENSING','MAINTENANCE','REPAIR','BREAKDOWN','INCIDENT','INSPECTION','OTHER')),
    CONSTRAINT ck_vet_default_cost_class CHECK (vet_default_cost_class IN ('CAPEX','OPEX','NONE'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Tipos de eventos — Tipos de eventos (instalação, licenciamento, manutenção, avaria, incidente, inspeção).';

CREATE TABLE fps_vessel_lifecycle (
    vlc_id INT NOT NULL  COMMENT 'Identificador da fase.',
    vlc_code VARCHAR(20) NOT NULL  COMMENT 'Código (DESIGN, CONSTRUCTION, OPERATION, END_OF_LIFE).',
    vlc_name_pt VARCHAR(50) NOT NULL  COMMENT 'Designação em português.',
    vlc_seq SMALLINT NOT NULL  COMMENT 'Ordem da fase no ciclo de vida.',
    CONSTRAINT pk_vessel_lifecycle PRIMARY KEY (vlc_id),
    CONSTRAINT uq_vessel_lifecycle_code UNIQUE (vlc_code)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Ciclo de vida da embarcação — Fases do ciclo de vida (Desenho, Construção, Operação, Fim de vida), segundo Ang et al. (2017).';

CREATE TABLE fps_vessel_lifecycle_change (
    vlcc_id INT NOT NULL  COMMENT 'Identificador da transição.',
    vlcc_vsl_id INT NOT NULL  COMMENT 'Embarcação.',
    vlcc_from_vlc_id INT  COMMENT 'Fase anterior.',
    vlcc_to_vlc_id INT NOT NULL  COMMENT 'Nova fase.',
    vlcc_changed_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora da transição.',
    vlcc_reason VARCHAR(300)  COMMENT 'Motivo/observações.',
    vlcc_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    vlcc_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    vlcc_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    vlcc_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    vlcc_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_vessel_lifecycle_change PRIMARY KEY (vlcc_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Mudança de ciclo de vida — Transições entre fases do ciclo de vida (regra FPL-001).';

CREATE TABLE fps_vessel_maintenance_event (
    vme_id INT NOT NULL  COMMENT 'Identificador da manutenção.',
    vme_vse_uid CHAR(36) NOT NULL  COMMENT 'Evento associado.',
    vme_maintenance_type VARCHAR(12) NOT NULL  COMMENT 'Tipo segundo EN 13306.',
    vme_supplier_cpy_id INT  COMMENT 'Estaleiro/oficina responsável.',
    vme_location_por_id INT  COMMENT 'Local onde foi realizada.',
    vme_work_order_no VARCHAR(30)  COMMENT 'Número da ordem de trabalho.',
    vme_engine_hours DECIMAL(10,1)  COMMENT 'Horas de motor no momento da manutenção.',
    vme_next_due_date DATE  COMMENT 'Data prevista da próxima manutenção preventiva.',
    vme_next_due_engine_hours DECIMAL(10,1)  COMMENT 'Horas de motor previstas para a próxima manutenção.',
    vme_responsible_emp_id INT  COMMENT 'Responsável técnico interno.',
    vme_result VARCHAR(10)  COMMENT 'Resultado.',
    vme_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    vme_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    vme_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    vme_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    vme_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    vme_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    vme_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_vessel_maintenance_event PRIMARY KEY (vme_id),
    CONSTRAINT uq_vessel_maintenance_event_vse_uid UNIQUE (vme_vse_uid),
    CONSTRAINT ck_vme_maintenance_type CHECK (vme_maintenance_type IN ('PREVENTIVE','CORRECTIVE','PREDICTIVE')),
    CONSTRAINT ck_vme_result CHECK (vme_result IN ('OK','PARTIAL','FAILED'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Evento de manutenção — Informação específica de manutenções (extensão 1:1 de VESSEL_EVENTS).';

CREATE TABLE fps_vessel_maintenance_event_details (
    vmed_id INT NOT NULL  COMMENT 'Identificador da linha.',
    vmed_vme_id INT NOT NULL  COMMENT 'Manutenção.',
    vmed_line_no SMALLINT NOT NULL  COMMENT 'Número da linha.',
    vmed_item_type VARCHAR(10) NOT NULL  COMMENT 'Tipo de item.',
    vmed_description VARCHAR(200) NOT NULL  COMMENT 'Descrição do trabalho/material.',
    vmed_veq_id INT  COMMENT 'Equipamento intervencionado.',
    vmed_quantity DECIMAL(14,3) DEFAULT 1 NOT NULL  COMMENT 'Quantidade.',
    vmed_uom_code VARCHAR(3) DEFAULT 'H87' NOT NULL  COMMENT 'Unidade de medida.',
    vmed_unit_cost DECIMAL(18,2) DEFAULT 0 NOT NULL  COMMENT 'Custo unitário.',
    vmed_total_cost DECIMAL(18,2) DEFAULT 0 NOT NULL  COMMENT 'Custo total da linha (quantidade × custo unitário).',
    vmed_cur_code CHAR(3) DEFAULT 'AOA' NOT NULL  COMMENT 'Moeda.',
    vmed_exp_uid CHAR(36)  COMMENT 'Despesa correspondente no EMS.',
    vmed_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    vmed_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    vmed_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    vmed_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    vmed_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    vmed_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    vmed_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_vessel_maintenance_event_details PRIMARY KEY (vmed_id),
    CONSTRAINT uq_vessel_maintenance_event_details_vme_id_line_no UNIQUE (vmed_vme_id, vmed_line_no),
    CONSTRAINT ck_vmed_item_type CHECK (vmed_item_type IN ('PART','MATERIAL','LABOUR','SERVICE')),
    CONSTRAINT ck_vmed_quantity CHECK (vmed_quantity > 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Detalhes da manutenção — Linhas da manutenção: peças, materiais, mão-de-obra e serviços com custos.';

CREATE TABLE fps_vessel_partners (
    vsp_id INT NOT NULL  COMMENT 'Identificador da quota.',
    vsp_vsl_id INT NOT NULL  COMMENT 'Embarcação.',
    vsp_cpp_id INT NOT NULL  COMMENT 'Sócio.',
    vsp_share_percent DECIMAL(7,4) NOT NULL  COMMENT 'Percentagem da participação (0 < x ≤ 100). A soma das quotas ativas de uma embarcação tem de ser 100% (FPL-009).',
    vsp_capital_amount DECIMAL(18,2)  COMMENT 'Capital investido pelo sócio.',
    vsp_capital_cur_code CHAR(3)  COMMENT 'Moeda do capital investido.',
    vsp_start_date DATE NOT NULL  COMMENT 'Data de início da participação.',
    vsp_end_date DATE  COMMENT 'Data de fim da participação (nulo = em vigor).',
    vsp_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    vsp_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    vsp_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    vsp_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    vsp_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    vsp_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_vessel_partners PRIMARY KEY (vsp_id),
    CONSTRAINT ck_vsp_share_percent CHECK (vsp_share_percent > 0 AND vsp_share_percent <= 100),
    CONSTRAINT ck_vsp_capital_amount CHECK (vsp_capital_amount >= 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Sócios da embarcação — Quotas atuais de cada sócio por embarcação (regras FPL-008 e FPL-009).';

CREATE TABLE fps_vessel_partners_history (
    vph_id INT NOT NULL  COMMENT 'Identificador do movimento.',
    vph_vsl_id INT NOT NULL  COMMENT 'Embarcação.',
    vph_cpp_id INT NOT NULL  COMMENT 'Sócio afetado.',
    vph_change_type VARCHAR(20) NOT NULL  COMMENT 'Tipo de movimento.',
    vph_effective_date DATE NOT NULL  COMMENT 'Data de eficácia do movimento.',
    vph_old_percent DECIMAL(7,4) DEFAULT 0 NOT NULL  COMMENT 'Percentagem antes do movimento.',
    vph_new_percent DECIMAL(7,4) DEFAULT 0 NOT NULL  COMMENT 'Percentagem após o movimento.',
    vph_amount DECIMAL(18,2)  COMMENT 'Valor envolvido (preço da transferência ou capital).',
    vph_cur_code CHAR(3)  COMMENT 'Moeda do valor.',
    vph_counterparty_cpp_id INT  COMMENT 'Sócio contraparte numa transferência.',
    vph_document_att_uid CHAR(36)  COMMENT 'Documento de suporte (acordo, escritura).',
    vph_remarks VARCHAR(300)  COMMENT 'Observações.',
    vph_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    vph_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    vph_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    vph_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    vph_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_vessel_partners_history PRIMARY KEY (vph_id),
    CONSTRAINT ck_vph_change_type CHECK (vph_change_type IN ('ENTRY','EXIT','TRANSFER_IN','TRANSFER_OUT','CAPITAL_INCREASE','ADJUSTMENT'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Histórico de quotas dos sócios — Movimentos nas quotas: entrada/saída de sócios, transferências, aumentos de capital.';

CREATE TABLE fps_vessel_status (
    vss_id INT NOT NULL  COMMENT 'Identificador do estado.',
    vss_code VARCHAR(20) NOT NULL  COMMENT 'Código (OPERATIONAL, BROKEN_DOWN, IN_MAINTENANCE, INOPERATIONAL, ...).',
    vss_name_pt VARCHAR(50) NOT NULL  COMMENT 'Designação em português.',
    vss_vlc_id INT NOT NULL  COMMENT 'Fase do ciclo de vida em que o estado é válido.',
    vss_allows_fishing TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Se TRUE, a embarcação pode ter pescas planeadas/iniciadas (regra FPL-002).',
    CONSTRAINT pk_vessel_status PRIMARY KEY (vss_id),
    CONSTRAINT uq_vessel_status_code UNIQUE (vss_code)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Estado da embarcação — Estados possíveis por fase de ciclo de vida (na Operação: Operacional, Avariada, Em manutenção, Inoperacional).';

CREATE TABLE fps_vessel_status_change (
    vsc_id BIGINT NOT NULL  COMMENT 'Identificador da transição.',
    vsc_vsl_id INT NOT NULL  COMMENT 'Embarcação.',
    vsc_from_vss_id INT  COMMENT 'Estado anterior.',
    vsc_to_vss_id INT NOT NULL  COMMENT 'Novo estado.',
    vsc_changed_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora da transição.',
    vsc_vse_uid CHAR(36)  COMMENT 'Evento que despoletou a transição.',
    vsc_reason VARCHAR(300)  COMMENT 'Motivo.',
    vsc_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    vsc_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    vsc_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    vsc_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    vsc_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    vsc_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    vsc_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_vessel_status_change PRIMARY KEY (vsc_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Mudança de estado da embarcação — Transições de estado (normalmente despoletadas por um evento: manutenção, avaria).';

CREATE TABLE fps_vessel_tanks_details (
    vtd_id INT NOT NULL  COMMENT 'Identificador do tanque.',
    vtd_vsl_id INT NOT NULL  COMMENT 'Embarcação.',
    vtd_name VARCHAR(40) NOT NULL  COMMENT 'Designação (ex.: Porão 1 BB).',
    vtd_tank_type VARCHAR(12) NOT NULL  COMMENT 'Tipo de tanque.',
    vtd_preservation VARCHAR(10) DEFAULT 'NONE' NOT NULL  COMMENT 'Conservação: NONE, ICE (gelo), RSW (água do mar refrigerada), CSW (água do mar arrefecida), FREEZER.',
    vtd_length_m DECIMAL(6,2)  COMMENT 'Comprimento em metros.',
    vtd_width_m DECIMAL(6,2)  COMMENT 'Largura em metros.',
    vtd_height_m DECIMAL(6,2)  COMMENT 'Altura em metros.',
    vtd_volume_m3 DECIMAL(8,3) NOT NULL  COMMENT 'Volume útil em m³ (medido ou calculado).',
    vtd_kg_per_m3 DECIMAL(8,2)  COMMENT 'Fator de conversão volume→peso usado na estimativa de produção (específico do tanque e conservação).',
    vtd_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    vtd_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    vtd_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    vtd_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    vtd_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    vtd_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_vessel_tanks_details PRIMARY KEY (vtd_id),
    CONSTRAINT ck_vtd_tank_type CHECK (vtd_tank_type IN ('FISH_HOLD','FUEL','WATER','OTHER')),
    CONSTRAINT ck_vtd_preservation CHECK (vtd_preservation IN ('NONE','ICE','RSW','CSW','FREEZER')),
    CONSTRAINT ck_vtd_volume_m3 CHECK (vtd_volume_m3 > 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Detalhes dos tanques — Tanques/porões da embarcação, dimensões e tipo de conservação.';

CREATE TABLE fps_vessel_type (
    vst_id INT NOT NULL  COMMENT 'Identificador do tipo.',
    vst_name VARCHAR(80) NOT NULL  COMMENT 'Designação em português.',
    vst_isscfv_code VARCHAR(10)  COMMENT 'Código ISSCFV (FAO CWP).',
    vst_isscfv_abbrev VARCHAR(5)  COMMENT 'Abreviatura padrão ISSCFV.',
    vst_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    CONSTRAINT pk_vessel_type PRIMARY KEY (vst_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Tipo de embarcação — Classificação do tipo de embarcação de pesca (ex.: cercador com retenida).';

CREATE TABLE fps_employee (
    emp_id INT NOT NULL  COMMENT 'Identificador do empregado.',
    emp_number VARCHAR(15) NOT NULL  COMMENT 'Número mecanográfico.',
    emp_full_name VARCHAR(150) NOT NULL  COMMENT 'Nome completo.',
    emp_short_name VARCHAR(40)  COMMENT 'Nome curto/alcunha usado no dia-a-dia.',
    emp_sex SMALLINT DEFAULT 0 NOT NULL  COMMENT 'Sexo segundo ISO/IEC 5218 (0 desconhecido, 1 masculino, 2 feminino, 9 não aplicável).',
    emp_birth_date DATE  COMMENT 'Data de nascimento.',
    emp_nationality_ctr_code CHAR(3) DEFAULT 'AGO' NOT NULL  COMMENT 'Nacionalidade.',
    emp_idt_id INT  COMMENT 'Tipo de documento de identificação.',
    emp_id_doc_no VARCHAR(30)  COMMENT 'Número do documento de identificação.',
    emp_id_doc_expiry DATE  COMMENT 'Validade do documento de identificação.',
    emp_tax_id VARCHAR(20)  COMMENT 'NIF.',
    emp_social_security_no VARCHAR(20)  COMMENT 'Número de inscrição no INSS.',
    emp_seafarer_book_no VARCHAR(30)  COMMENT 'Número da cédula marítima (tripulação).',
    emp_seafarer_book_expiry DATE  COMMENT 'Validade da cédula marítima.',
    emp_phone VARCHAR(16)  COMMENT 'Telefone E.164.',
    emp_email VARCHAR(254)  COMMENT 'Correio eletrónico.',
    emp_address VARCHAR(200)  COMMENT 'Morada.',
    emp_emergency_contact VARCHAR(150)  COMMENT 'Nome e telefone do contacto de emergência.',
    emp_ept_id INT NOT NULL  COMMENT 'Tipo de empregado.',
    emp_ejc_id INT NOT NULL  COMMENT 'Categoria profissional.',
    emp_hire_date DATE NOT NULL  COMMENT 'Data de admissão.',
    emp_termination_date DATE  COMMENT 'Data de cessação.',
    emp_status VARCHAR(12) DEFAULT 'ACTIVE' NOT NULL  COMMENT 'Situação (do SQLite EMPLOYEE_STATUS).',
    emp_base_salary DECIMAL(18,2) DEFAULT 0 NOT NULL  COMMENT 'Salário base mensal (assalariados).',
    emp_salary_cur_code CHAR(3) DEFAULT 'AOA' NOT NULL  COMMENT 'Moeda do salário.',
    emp_share_points DECIMAL(5,2)  COMMENT 'Pontos de quinhão individuais (substitui PaymtPerc do SQLite); nulo = valor da categoria.',
    emp_photo_att_uid CHAR(36)  COMMENT 'Fotografia.',
    emp_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    emp_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    emp_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    emp_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    emp_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    emp_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_employee PRIMARY KEY (emp_id),
    CONSTRAINT uq_employee_number UNIQUE (emp_number),
    CONSTRAINT ck_emp_sex CHECK (emp_sex IN (0,1,2,9)),
    CONSTRAINT ck_emp_phone CHECK (REGEXP_LIKE(emp_phone, '^\\+[1-9][0-9]{6,14}$', 'c')),
    CONSTRAINT ck_emp_status CHECK (emp_status IN ('ACTIVE','ON_LEAVE','SUSPENDED','TERMINATED')),
    CONSTRAINT ck_emp_base_salary CHECK (emp_base_salary >= 0),
    CONSTRAINT ck_emp_dates CHECK (emp_termination_date IS NULL OR emp_termination_date >= emp_hire_date)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Empregado — Dados do pessoal (tripulação, vendedoras e pessoal de terra), incluindo informação exigida por lei. Funde PERSONNEL do SQLite.';

CREATE TABLE fps_employee_absence (
    eab_uid CHAR(36) NOT NULL  COMMENT 'Identificador da ausência.',
    eab_emp_id INT NOT NULL  COMMENT 'Empregado.',
    eab_absence_type VARCHAR(15) NOT NULL  COMMENT 'Tipo de ausência.',
    eab_start_date DATE NOT NULL  COMMENT 'Início.',
    eab_end_date DATE NOT NULL  COMMENT 'Fim.',
    eab_remarks VARCHAR(200)  COMMENT 'Observações (sem informação clínica).',
    eab_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    eab_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    eab_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    eab_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    eab_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    eab_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    eab_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_employee_absence PRIMARY KEY (eab_uid),
    CONSTRAINT ck_eab_absence_type CHECK (eab_absence_type IN ('VACATION','SICK_LEAVE','JUSTIFIED','UNJUSTIFIED','OTHER')),
    CONSTRAINT ck_eab_dates CHECK (eab_end_date >= eab_start_date)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Ausências — Ausências do pessoal (necessárias para o Relatório do Pessoal, FPS-RF-005.c). Apenas o tipo é registado — sem dados clínicos.';

CREATE TABLE fps_employee_job_category (
    ejc_id INT NOT NULL  COMMENT 'Identificador.',
    ejc_name VARCHAR(50) NOT NULL  COMMENT 'Designação local.',
    ejc_isco08_code CHAR(4)  COMMENT 'Grupo unitário ISCO-08 correspondente.',
    ejc_is_crew TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Se a categoria embarca (tripulação).',
    ejc_can_be_master TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Se pode comandar a embarcação (mestre/arrais).',
    ejc_default_share_points DECIMAL(5,2) DEFAULT 1 NOT NULL  COMMENT 'Pontos de quinhão por defeito para remuneração à parte.',
    ejc_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    CONSTRAINT pk_employee_job_category PRIMARY KEY (ejc_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Categoria profissional — Categoria do empregado (mestre, contramestre, maquinista, marinheiro, argoleiro, cozinheiro, vendedora, administrativo) mapeada para a ISCO-08.';

CREATE TABLE fps_employee_type (
    ept_id INT NOT NULL  COMMENT 'Identificador.',
    ept_name VARCHAR(50) NOT NULL  COMMENT 'Designação.',
    ept_pay_scheme VARCHAR(15) NOT NULL  COMMENT 'Esquema de remuneração.',
    ept_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    CONSTRAINT pk_employee_type PRIMARY KEY (ept_id),
    CONSTRAINT ck_ept_pay_scheme CHECK (ept_pay_scheme IN ('MONTHLY_SALARY','CATCH_SHARE','PER_TRIP','DAILY'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Tipo de empregado — Vínculo e forma de remuneração (assalariado, avençado/à parte, diarista).';

CREATE TABLE fps_boats (
    bts_id INT NOT NULL  COMMENT 'Identificador.',
    bts_name VARCHAR(60) NOT NULL  COMMENT 'Nome do barco.',
    bts_registration_no VARCHAR(30)  COMMENT 'Matrícula.',
    bts_owner_cpy_id INT  COMMENT 'Proprietário.',
    bts_length_m DECIMAL(5,2)  COMMENT 'Comprimento (m).',
    bts_engine_hp DECIMAL(6,1)  COMMENT 'Potência do motor (cv).',
    bts_contact_phone VARCHAR(16)  COMMENT 'Telefone de contacto.',
    bts_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    bts_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    bts_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    bts_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    bts_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    bts_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_boats PRIMARY KEY (bts_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Barcos de apoio — Pequenas embarcações (botes/chatas) contratadas para apoiar o cerco.';

CREATE TABLE fps_climate_info (
    cli_id BIGINT NOT NULL  COMMENT 'Identificador.',
    cli_fia_id INT  COMMENT 'Zona de pesca (quando a previsão é por zona).',
    cli_latitude DECIMAL(9,6) NOT NULL  COMMENT 'Latitude do ponto.',
    cli_longitude DECIMAL(9,6) NOT NULL  COMMENT 'Longitude do ponto.',
    cli_valid_at DATETIME(6) NOT NULL  COMMENT 'Instante a que os valores se referem.',
    cli_issued_at DATETIME(6)  COMMENT 'Instante de emissão da previsão.',
    cli_is_observed TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'TRUE se for observação registada a bordo; FALSE se previsão.',
    cli_wind_speed_kn DECIMAL(5,1)  COMMENT 'Velocidade do vento (nós).',
    cli_wind_gust_kn DECIMAL(5,1)  COMMENT 'Rajada (nós).',
    cli_wind_dir_deg SMALLINT  COMMENT 'Direção do vento (graus).',
    cli_beaufort SMALLINT  COMMENT 'Força do vento na escala de Beaufort (derivada).',
    cli_wave_height_m DECIMAL(4,2)  COMMENT 'Altura significativa da onda (m).',
    cli_wave_period_s DECIMAL(4,1)  COMMENT 'Período da onda (s).',
    cli_wave_dir_deg SMALLINT  COMMENT 'Direção da onda (graus).',
    cli_swell_height_m DECIMAL(4,2)  COMMENT 'Altura da ondulação (swell) (m).',
    cli_precipitation_mm DECIMAL(5,1)  COMMENT 'Precipitação (mm).',
    cli_visibility_km DECIMAL(5,1)  COMMENT 'Visibilidade (km).',
    cli_air_temp_c DECIMAL(4,1)  COMMENT 'Temperatura do ar (°C).',
    cli_sea_surface_temp_c DECIMAL(4,1)  COMMENT 'Temperatura da superfície do mar (°C).',
    cli_pressure_hpa DECIMAL(6,1)  COMMENT 'Pressão atmosférica (hPa).',
    cli_source VARCHAR(20) NOT NULL  COMMENT 'Fonte (OPEN_METEO, WINDY, CREW).',
    cli_model VARCHAR(40)  COMMENT 'Modelo numérico usado pela fonte.',
    CONSTRAINT pk_climate_info PRIMARY KEY (cli_id),
    CONSTRAINT ck_cli_wind_dir_deg CHECK (cli_wind_dir_deg BETWEEN 0 AND 360),
    CONSTRAINT ck_cli_beaufort CHECK (cli_beaufort BETWEEN 0 AND 12),
    CONSTRAINT ck_cli_source CHECK (cli_source IN ('OPEN_METEO','WINDY','CREW','OTHER'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Clima (meteorologia marinha) — Previsões e observações meteorológicas e de agitação marítima por ponto/zona.';

CREATE TABLE fps_fish (
    fsh_id INT NOT NULL  COMMENT 'Identificador.',
    fsh_asfis_3a_code CHAR(3)  COMMENT 'Código FAO 3-alfa.',
    fsh_taxocode VARCHAR(13)  COMMENT 'Código taxonómico ASFIS.',
    fsh_scientific_name VARCHAR(100) NOT NULL  COMMENT 'Nome científico (ex.: Trachurus trecae).',
    fsh_name_en VARCHAR(100)  COMMENT 'Nome comum FAO em inglês.',
    fsh_name_pt VARCHAR(100) NOT NULL  COMMENT 'Nome comum em português.',
    fsh_local_name VARCHAR(60)  COMMENT 'Designação comercial local (ex.: carapau, carapeta, sardinha, cavala).',
    fsh_fsf_id INT NOT NULL  COMMENT 'Família.',
    fsh_isscaap_group SMALLINT  COMMENT 'Grupo ISSCAAP.',
    fsh_is_pelagic TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Se é espécie pelágica.',
    fsh_min_landing_size_cm DECIMAL(5,1)  COMMENT 'Tamanho mínimo legal de captura/desembarque (cm), se definido.',
    fsh_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    CONSTRAINT pk_fish PRIMARY KEY (fsh_id),
    CONSTRAINT uq_fish_asfis_3a_code UNIQUE (fsh_asfis_3a_code)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Peixe (espécie) — Catálogo de espécies, em especial pelágicas (carapau, sardinela, cavala).';

CREATE TABLE fps_fish_family (
    fsf_id INT NOT NULL  COMMENT 'Identificador.',
    fsf_scientific_name VARCHAR(60) NOT NULL  COMMENT 'Nome científico da família.',
    fsf_order_name VARCHAR(60)  COMMENT 'Ordem taxonómica (conforme ASFIS).',
    fsf_name_pt VARCHAR(60)  COMMENT 'Nome comum em português.',
    fsf_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    CONSTRAINT pk_fish_family PRIMARY KEY (fsf_id),
    CONSTRAINT uq_fish_family_scientific_name UNIQUE (fsf_scientific_name)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Família do peixe — Famílias taxonómicas (ex.: Carangidae, Clupeidae, Scombridae).';

CREATE TABLE fps_fishing (
    fis_uid CHAR(36) NOT NULL  COMMENT 'Identificador da pesca (UUID v7, pode nascer offline).',
    fis_code VARCHAR(20) NOT NULL  COMMENT 'Código legível (ex.: P-2026-0042).',
    fis_vsl_id INT NOT NULL  COMMENT 'Embarcação.',
    fis_planned_departure_at DATETIME(6) NOT NULL  COMMENT 'Partida planeada.',
    fis_planned_return_at DATETIME(6) NOT NULL  COMMENT 'Regresso planeado.',
    fis_departure_por_id INT NOT NULL  COMMENT 'Porto de partida.',
    fis_planned_fia_id INT  COMMENT 'Zona de pesca planeada.',
    fis_target_fsh_id INT  COMMENT 'Espécie-alvo.',
    fis_master_emp_id INT  COMMENT 'Mestre/arrais responsável (CaptainID no SQLite).',
    fis_red_risk_auth_by CHAR(36)  COMMENT 'Gestor de frota que autorizou a partida com risco vermelho (FPL-015).',
    fis_red_risk_auth_at DATETIME(6)  COMMENT 'Data/hora (UTC) da autorização com risco vermelho.',
    fis_red_risk_auth_reason VARCHAR(300)  COMMENT 'Justificação da autorização com risco vermelho.',
    fis_remarks LONGTEXT  COMMENT 'Observações.',
    fis_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    fis_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    fis_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    fis_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    fis_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    fis_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    fis_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_fishing PRIMARY KEY (fis_uid),
    CONSTRAINT uq_fishing_code UNIQUE (fis_code),
    CONSTRAINT ck_fis_planned_dates CHECK (fis_planned_return_at > fis_planned_departure_at)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Pesca (plano) — Plano de pesca (embarcação, mestre, zona, espécie-alvo, datas planeadas) e autorização com risco vermelho (UC-FPS-06). A execução está em FISHING_DEPARTURE, nos lances e leituras, em FISHING_COMPLETION e FISHING_CANCELLATION; o estado é derivado (vw_fishing_status).';

CREATE TABLE fps_fishing_area (
    fia_id INT NOT NULL  COMMENT 'Identificador da zona.',
    fia_name VARCHAR(80) NOT NULL  COMMENT 'Designação local da zona.',
    fia_fao_area_code VARCHAR(12) DEFAULT '47' NOT NULL  COMMENT 'Área/subárea FAO (ex.: 47).',
    fia_center_lat DECIMAL(9,6) NOT NULL  COMMENT 'Latitude do centroide.',
    fia_center_lon DECIMAL(9,6) NOT NULL  COMMENT 'Longitude do centroide.',
    fia_geometry JSON  COMMENT 'Polígono GeoJSON (RFC 7946) da zona.',
    fia_depth_min_m DECIMAL(7,1)  COMMENT 'Profundidade mínima (m).',
    fia_depth_max_m DECIMAL(7,1)  COMMENT 'Profundidade máxima (m).',
    fia_base_por_id INT  COMMENT 'Porto de referência.',
    fia_distance_from_port_nm DECIMAL(7,1)  COMMENT 'Distância ao porto de referência em milhas náuticas.',
    fia_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    fia_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    fia_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    fia_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    fia_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    fia_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_fishing_area PRIMARY KEY (fia_id),
    CONSTRAINT ck_fia_center_lat CHECK (fia_center_lat BETWEEN -90 AND 90),
    CONSTRAINT ck_fia_center_lon CHECK (fia_center_lon BETWEEN -180 AND 180)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Zonas de pesca — Zonas onde a pesca é efetuada, com geometria e profundidade.';

CREATE TABLE fps_fishing_crew (
    fsc_uid CHAR(36) NOT NULL  COMMENT 'Identificador.',
    fsc_fis_uid CHAR(36) NOT NULL  COMMENT 'Pesca.',
    fsc_emp_id INT NOT NULL  COMMENT 'Empregado.',
    fsc_ejc_id INT NOT NULL  COMMENT 'Função nesta pesca.',
    fsc_share_points DECIMAL(5,2)  COMMENT 'Pontos de quinhão nesta pesca.',
    fsc_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    fsc_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    fsc_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    fsc_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    fsc_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    fsc_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    fsc_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_fishing_crew PRIMARY KEY (fsc_uid),
    CONSTRAINT uq_fishing_crew_fis_uid_emp_id UNIQUE (fsc_fis_uid, fsc_emp_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Pessoal a bordo — Escala da tripulação planeada para a pesca (UC-FPS-08): tripulante, categoria e pontos de quinhão. As presenças à partida estão em DEPARTURE_ATTENDANCE.';

CREATE TABLE fps_fishing_details (
    fsd_uid CHAR(36) NOT NULL  COMMENT 'Identificador da leitura.',
    fsd_fis_uid CHAR(36) NOT NULL  COMMENT 'Pesca.',
    fsd_recorded_at DATETIME(6) NOT NULL  COMMENT 'Instante da leitura.',
    fsd_phase VARCHAR(10) NOT NULL  COMMENT 'Fase (DEPARTURE, AT_SEA, ARRIVAL, LANDING).',
    fsd_latitude DECIMAL(9,6)  COMMENT 'Latitude.',
    fsd_longitude DECIMAL(9,6)  COMMENT 'Longitude.',
    fsd_fuel_level_l DECIMAL(9,1)  COMMENT 'Nível de combustível (litros).',
    fsd_engine_hours DECIMAL(10,1)  COMMENT 'Contador de horas do motor.',
    fsd_log_nm DECIMAL(10,1)  COMMENT 'Odómetro/milhas percorridas acumuladas (NM).',
    fsd_obs_beaufort SMALLINT  COMMENT 'Vento observado (Beaufort).',
    fsd_obs_sea_state SMALLINT  COMMENT 'Estado do mar observado (escala de Douglas 0-9).',
    fsd_remarks VARCHAR(300)  COMMENT 'Observações.',
    fsd_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    fsd_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    fsd_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    fsd_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    fsd_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    fsd_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    fsd_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_fishing_details PRIMARY KEY (fsd_uid),
    CONSTRAINT ck_fsd_phase CHECK (fsd_phase IN ('DEPARTURE','AT_SEA','ARRIVAL','LANDING')),
    CONSTRAINT ck_fsd_fuel_level_l CHECK (fsd_fuel_level_l >= 0),
    CONSTRAINT ck_fsd_obs_beaufort CHECK (fsd_obs_beaufort BETWEEN 0 AND 12),
    CONSTRAINT ck_fsd_obs_sea_state CHECK (fsd_obs_sea_state BETWEEN 0 AND 9)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Detalhes da pesca (diário de bordo) — Leituras operacionais ao longo da viagem: partida, lances, regresso — combustível, horas de motor, milhas, posição.';

CREATE TABLE fps_fishing_operation (
    fop_uid CHAR(36) NOT NULL  COMMENT 'Identificador do lance.',
    fop_fis_uid CHAR(36) NOT NULL  COMMENT 'Pesca.',
    fop_seq_no SMALLINT NOT NULL  COMMENT 'Número sequencial do lance na viagem.',
    fop_fgt_id INT NOT NULL  COMMENT 'Arte usada.',
    fop_fia_id INT  COMMENT 'Zona de pesca.',
    fop_start_at DATETIME(6) NOT NULL  COMMENT 'Início do lance.',
    fop_end_at DATETIME(6)  COMMENT 'Fim do lance.',
    fop_start_lat DECIMAL(9,6)  COMMENT 'Latitude no início.',
    fop_start_lon DECIMAL(9,6)  COMMENT 'Longitude no início.',
    fop_main_fsh_id INT  COMMENT 'Espécie predominante.',
    fop_estimated_catch_kg DECIMAL(10,1) DEFAULT 0 NOT NULL  COMMENT 'Captura estimada (kg).',
    fop_result VARCHAR(12) DEFAULT 'SUCCESS' NOT NULL  COMMENT 'Resultado do lance.',
    fop_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    fop_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    fop_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    fop_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    fop_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    fop_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    fop_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_fishing_operation PRIMARY KEY (fop_uid),
    CONSTRAINT uq_fishing_operation_fis_uid_seq_no UNIQUE (fop_fis_uid, fop_seq_no),
    CONSTRAINT ck_fop_estimated_catch_kg CHECK (fop_estimated_catch_kg >= 0),
    CONSTRAINT ck_fop_result CHECK (fop_result IN ('SUCCESS','EMPTY','GEAR_DAMAGE','ABORTED'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Lance de pesca — Cada lance (largada e alagem da rede) com posição, arte e captura estimada.';

CREATE TABLE fps_fishing_production_allocations (
    fpa_uid CHAR(36) NOT NULL  COMMENT 'Identificador.',
    fpa_fis_uid CHAR(36) NOT NULL  COMMENT 'Pesca.',
    fpa_allocation_type VARCHAR(15) NOT NULL  COMMENT 'Destino.',
    fpa_fsb_uid CHAR(36)  COMMENT 'Barco de apoio beneficiário.',
    fpa_emp_id INT  COMMENT 'Tripulante beneficiário.',
    fpa_fsh_id INT NOT NULL  COMMENT 'Espécie.',
    fpa_boxes DECIMAL(7,1) DEFAULT 0 NOT NULL  COMMENT 'Número de caixas.',
    fpa_weight_kg DECIMAL(10,1)  COMMENT 'Peso (kg).',
    fpa_estimated_value DECIMAL(18,2)  COMMENT 'Valor estimado ao preço do dia (para custos/quinhões).',
    fpa_remarks VARCHAR(200)  COMMENT 'Observações.',
    fpa_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    fpa_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    fpa_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    fpa_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    fpa_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    fpa_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    fpa_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_fishing_production_allocations PRIMARY KEY (fpa_uid),
    CONSTRAINT ck_fpa_allocation_type CHECK (fpa_allocation_type IN ('SUPPORT_BOAT','CREW_SHARE','LOSS','DISCARD','DONATION','OTHER')),
    CONSTRAINT ck_fpa_boxes CHECK (fpa_boxes >= 0),
    CONSTRAINT ck_fpa_target CHECK ((fpa_allocation_type <> 'SUPPORT_BOAT' OR fpa_fsb_uid IS NOT NULL) AND (fpa_allocation_type <> 'CREW_SHARE' OR fpa_emp_id IS NOT NULL))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Alocação da produção — Produto distribuído no fim da pesca que não é vendido: barcos de apoio, quinhão em peixe da tripulação, perdas/rejeições.';

CREATE TABLE fps_fishing_support_boats (
    fsb_uid CHAR(36) NOT NULL  COMMENT 'Identificador.',
    fsb_fis_uid CHAR(36) NOT NULL  COMMENT 'Pesca.',
    fsb_bts_id INT NOT NULL  COMMENT 'Barco de apoio.',
    fsb_skipper_name VARCHAR(100)  COMMENT 'Responsável do barco.',
    fsb_crew_count SMALLINT  COMMENT 'Número de pessoas.',
    fsb_payment_type VARCHAR(10) DEFAULT 'FISH' NOT NULL  COMMENT 'Forma de pagamento acordada: dinheiro, caixas de peixe ou misto.',
    fsb_agreed_amount DECIMAL(18,2) DEFAULT 0 NOT NULL  COMMENT 'Valor acordado (componente dinheiro).',
    fsb_cur_code CHAR(3) DEFAULT 'AOA' NOT NULL  COMMENT 'Moeda.',
    fsb_agreed_boxes DECIMAL(7,1) DEFAULT 0 NOT NULL  COMMENT 'Caixas acordadas (componente peixe).',
    fsb_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    fsb_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    fsb_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    fsb_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    fsb_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    fsb_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    fsb_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_fishing_support_boats PRIMARY KEY (fsb_uid),
    CONSTRAINT uq_fishing_support_boats_fis_uid_bts_id UNIQUE (fsb_fis_uid, fsb_bts_id),
    CONSTRAINT ck_fsb_payment_type CHECK (fsb_payment_type IN ('CASH','FISH','MIXED'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Barcos de apoio à pesca — Barcos de apoio que participaram numa pesca e o acordo de pagamento.';

CREATE TABLE fps_fishing_tanks_volumes (
    ftv_uid CHAR(36) NOT NULL  COMMENT 'Identificador.',
    ftv_fis_uid CHAR(36) NOT NULL  COMMENT 'Pesca.',
    ftv_vtd_id INT NOT NULL  COMMENT 'Tanque.',
    ftv_fsh_id INT NOT NULL  COMMENT 'Espécie predominante no tanque.',
    ftv_fill_percent DECIMAL(7,4) NOT NULL  COMMENT 'Percentagem de enchimento.',
    ftv_estimated_volume_m3 DECIMAL(8,3) NOT NULL  COMMENT 'Volume estimado (m³) = volume do tanque × enchimento.',
    ftv_estimated_weight_kg DECIMAL(10,1) NOT NULL  COMMENT 'Peso estimado (kg) = volume × fator kg/m³.',
    ftv_estimated_boxes DECIMAL(7,1)  COMMENT 'Caixas estimadas = peso / peso nominal da caixa.',
    ftv_recorded_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Instante do registo.',
    ftv_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    ftv_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    ftv_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    ftv_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    ftv_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    ftv_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    ftv_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_fishing_tanks_volumes PRIMARY KEY (ftv_uid),
    CONSTRAINT uq_fishing_tanks_volumes_fis_uid_vtd_id_fsh_id UNIQUE (ftv_fis_uid, ftv_vtd_id, ftv_fsh_id),
    CONSTRAINT ck_ftv_fill_percent CHECK (ftv_fill_percent BETWEEN 0 AND 100)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Produção da pesca (estimada) — Estimativa da captura por tanque com base no enchimento — o valor real só se conhece no desembarque/venda.';

CREATE TABLE fps_fishing_visitor (
    fsv_uid CHAR(36) NOT NULL  COMMENT 'Identificador.',
    fsv_fis_uid CHAR(36) NOT NULL  COMMENT 'Pesca.',
    fsv_full_name VARCHAR(150) NOT NULL  COMMENT 'Nome completo.',
    fsv_idt_id INT  COMMENT 'Tipo de documento.',
    fsv_id_doc_no VARCHAR(30)  COMMENT 'Número do documento.',
    fsv_purpose VARCHAR(12) NOT NULL  COMMENT 'Motivo do embarque.',
    fsv_phone VARCHAR(16)  COMMENT 'Telefone E.164.',
    fsv_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    fsv_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    fsv_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    fsv_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    fsv_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    fsv_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    fsv_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_fishing_visitor PRIMARY KEY (fsv_uid),
    CONSTRAINT ck_fsv_purpose CHECK (fsv_purpose IN ('INSPECTOR','OBSERVER','TECHNICIAN','GUEST','OTHER'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Visitantes a bordo — Pessoas a bordo que não são tripulação (fiscais, observadores, técnicos) — completam o manifesto. Origem: BOAT_TRIP_VISITOR do SQLite.';

CREATE TABLE fps_sea_currents_info (
    sci_id BIGINT NOT NULL  COMMENT 'Identificador.',
    sci_fia_id INT  COMMENT 'Zona de pesca.',
    sci_latitude DECIMAL(9,6) NOT NULL  COMMENT 'Latitude.',
    sci_longitude DECIMAL(9,6) NOT NULL  COMMENT 'Longitude.',
    sci_valid_at DATETIME(6) NOT NULL  COMMENT 'Instante de validade.',
    sci_issued_at DATETIME(6)  COMMENT 'Instante de emissão.',
    sci_velocity_kn DECIMAL(4,2)  COMMENT 'Velocidade da corrente (nós).',
    sci_direction_deg SMALLINT  COMMENT 'Direção da corrente (graus).',
    sci_sea_level_m DECIMAL(5,2)  COMMENT 'Nível do mar incluindo maré, relativo ao nível médio (m).',
    sci_source VARCHAR(20) DEFAULT 'OPEN_METEO' NOT NULL  COMMENT 'Fonte dos dados.',
    CONSTRAINT pk_sea_currents_info PRIMARY KEY (sci_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Correntes marítimas — Velocidade e direção das correntes e nível do mar por ponto/zona.';

CREATE TABLE fps_sea_tides_info (
    sti_id BIGINT NOT NULL  COMMENT 'Identificador.',
    sti_por_id INT NOT NULL  COMMENT 'Porto/estação de referência.',
    sti_event_at DATETIME(6) NOT NULL  COMMENT 'Data/hora da maré.',
    sti_event_type VARCHAR(4) NOT NULL  COMMENT 'HIGH (preia-mar) ou LOW (baixa-mar).',
    sti_height_m DECIMAL(5,2) NOT NULL  COMMENT 'Altura da maré em metros.',
    sti_coefficient SMALLINT  COMMENT 'Coeficiente de maré.',
    sti_moon_phase VARCHAR(15)  COMMENT 'Fase da lua.',
    sti_fish_activity_index SMALLINT  COMMENT 'Índice de atividade do peixe (0-100) quando fornecido pela fonte.',
    sti_source VARCHAR(30) NOT NULL  COMMENT 'Fonte (ex.: TABUA_MARES, OPEN_METEO).',
    sti_retrieved_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora da obtenção.',
    CONSTRAINT pk_sea_tides_info PRIMARY KEY (sti_id),
    CONSTRAINT uq_sea_tides_info_por_id_event_at_source UNIQUE (sti_por_id, sti_event_at, sti_source),
    CONSTRAINT ck_sti_event_type CHECK (sti_event_type IN ('HIGH','LOW')),
    CONSTRAINT ck_sti_fish_activity_index CHECK (sti_fish_activity_index BETWEEN 0 AND 100)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Marés — Previsões de preia-mar/baixa-mar por porto/estação, com índice de atividade do peixe (dados externos, guardados para histórico).';

CREATE TABLE fps_vessel_position (
    vpo_id BIGINT NOT NULL  COMMENT 'Identificador.',
    vpo_vsl_id INT NOT NULL  COMMENT 'Embarcação.',
    vpo_fis_uid CHAR(36)  COMMENT 'Pesca em curso.',
    vpo_recorded_at DATETIME(6) NOT NULL  COMMENT 'Instante (UTC).',
    vpo_latitude DECIMAL(9,6) NOT NULL  COMMENT 'Latitude.',
    vpo_longitude DECIMAL(9,6) NOT NULL  COMMENT 'Longitude.',
    vpo_sog_kn DECIMAL(4,1)  COMMENT 'Velocidade sobre o fundo (nós).',
    vpo_cog_deg DECIMAL(4,1)  COMMENT 'Rumo sobre o fundo (graus).',
    vpo_source VARCHAR(10) NOT NULL  COMMENT 'Origem.',
    vpo_device_mutation_uid CHAR(36)  COMMENT 'Identificador gerado no dispositivo (idempotência da sincronização).',
    CONSTRAINT pk_vessel_position PRIMARY KEY (vpo_id),
    CONSTRAINT uq_vessel_position_device_mutation_uid UNIQUE (vpo_device_mutation_uid),
    CONSTRAINT ck_vpo_latitude CHECK (vpo_latitude BETWEEN -90 AND 90),
    CONSTRAINT ck_vpo_longitude CHECK (vpo_longitude BETWEEN -180 AND 180),
    CONSTRAINT ck_vpo_source CHECK (vpo_source IN ('TABLET_GPS','AIS_API','MANUAL'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Posições da embarcação — Trajeto (GPS do tablet ou AIS) com amostragem configurável para poupar dados.';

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
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Partida da pesca — Início da pesca a bordo ou no backoffice (UC-FPS-09): partida efetiva, porto, gasóleo e horas de motor à saída. Uma por pesca.';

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
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Presença à partida — Presença de cada tripulante à partida, incluindo tripulantes de última hora não escalados (FPL-011).';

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
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Fim da pesca — Finalização da pesca (UC-FPS-11): regresso efetivo, porto de desembarque, gasóleo restante, milhas e horas de motor. Origina o evento fps.fishing.completed.v1.';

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
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Cancelamento da pesca — Cancelamento de uma pesca planeada ou pendente (UC-FPS-12), manual ou pelo agendador (FPL-005).';

CREATE TABLE fss_buyer (
    buy_uid CHAR(36) NOT NULL  COMMENT 'Identificador (pode ser criado no POS durante uma venda).',
    buy_code VARCHAR(15) NOT NULL  COMMENT 'Código curto do comprador (impresso no talão).',
    buy_full_name VARCHAR(150) NOT NULL  COMMENT 'Nome completo.',
    buy_nickname VARCHAR(40)  COMMENT 'Nome pelo qual é conhecida na praça.',
    buy_sex SMALLINT DEFAULT 0 NOT NULL  COMMENT 'Sexo (ISO/IEC 5218).',
    buy_tax_id VARCHAR(20)  COMMENT 'NIF. Quando ausente, as faturas usam o NIF genérico de consumidor final definido pela AGT.',
    buy_idt_id INT  COMMENT 'Tipo de documento de identificação.',
    buy_id_doc_no VARCHAR(30)  COMMENT 'Número do documento de identificação.',
    buy_phone1 VARCHAR(16)  COMMENT 'Telefone principal (E.164).',
    buy_phone2 VARCHAR(16)  COMMENT 'Telefone alternativo (E.164).',
    buy_cpy_id INT  COMMENT 'Empresa, quando o comprador é institucional.',
    buy_sub_code VARCHAR(6)  COMMENT 'Província de atividade.',
    buy_market_name VARCHAR(80)  COMMENT 'Mercado/praça onde revende.',
    buy_photo_att_uid CHAR(36)  COMMENT 'Fotografia (identificação visual na doca).',
    buy_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    buy_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    buy_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    buy_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    buy_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    buy_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    buy_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    buy_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_buyer PRIMARY KEY (buy_uid),
    CONSTRAINT uq_buyer_code UNIQUE (buy_code),
    CONSTRAINT ck_buy_sex CHECK (buy_sex IN (0,1,2,9)),
    CONSTRAINT ck_buy_phone1 CHECK (REGEXP_LIKE(buy_phone1, '^\\+[1-9][0-9]{6,14}$', 'c'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Compradores (peixeiras) — Registo dos compradores, em especial peixeiras, incluindo autorização e limite de crédito (FSSR-001). Origem: BUYER do SQLite.';

CREATE TABLE fss_invoice_series (
    ser_id INT NOT NULL  COMMENT 'Identificador.',
    ser_code VARCHAR(60) NOT NULL  COMMENT 'Código da série atribuído pela AGT (seriesCode).',
    ser_doc_type CHAR(2) NOT NULL  COMMENT 'Tipo de documento AGT (FT, FR, NC, ND, RC, RG, ...).',
    ser_series_year SMALLINT NOT NULL  COMMENT 'Ano da série.',
    ser_establishment_no VARCHAR(20) DEFAULT 'SEDE' NOT NULL  COMMENT 'Estabelecimento (SEDE ou filial registada no Portal do Contribuinte).',
    ser_dev_id CHAR(36)  COMMENT 'Dispositivo POS a que a série está atribuída (nulo = backoffice).',
    ser_is_contingency TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Série de contingência (seriesContingencyIndicator = C).',
    ser_first_no INT DEFAULT 1 NOT NULL  COMMENT 'Primeiro número autorizado.',
    ser_last_no INT  COMMENT 'Último número autorizado (authorizedQuantity).',
    ser_status VARCHAR(10) DEFAULT 'REQUESTED' NOT NULL  COMMENT 'Estado da série.',
    ser_agt_response JSON  COMMENT 'Resposta do serviço solicitarSerie.',
    ser_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    ser_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    ser_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    ser_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    ser_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_invoice_series PRIMARY KEY (ser_id),
    CONSTRAINT uq_invoice_series_code UNIQUE (ser_code),
    CONSTRAINT ck_ser_doc_type CHECK (ser_doc_type IN ('FA','FT','FR','FG','GF','AC','AR','TV','RC','RG','RE','ND','NC','AF','RP','RA','CS','LD')),
    CONSTRAINT ck_ser_status CHECK (ser_status IN ('REQUESTED','ACTIVE','EXHAUSTED','CLOSED'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Séries de faturação — Séries de numeração autorizadas pela AGT (serviço solicitarSerie), uma por tipo de documento, ano, estabelecimento e dispositivo — permite numeração offline sem colisões.';

CREATE TABLE fss_payment (
    pay_uid CHAR(36) NOT NULL  COMMENT 'Identificador.',
    pay_buy_uid CHAR(36)  COMMENT 'Comprador.',
    pay_receipt_sdc_uid CHAR(36)  COMMENT 'Documento de quitação (FR ou RC).',
    pay_paid_at DATETIME(6) NOT NULL  COMMENT 'Data/hora do pagamento.',
    pay_amount DECIMAL(18,2) NOT NULL  COMMENT 'Montante recebido.',
    pay_cur_code CHAR(3) DEFAULT 'AOA' NOT NULL  COMMENT 'Moeda.',
    pay_pmt_id INT NOT NULL  COMMENT 'Meio de pagamento.',
    pay_transaction_ref VARCHAR(60)  COMMENT 'Referência da transação TPA/transferência.',
    pay_bka_id INT  COMMENT 'Conta da Hortomar onde o valor entra.',
    pay_css_uid CHAR(36)  COMMENT 'Sessão de caixa (pagamentos no POS).',
    pay_status VARCHAR(10) DEFAULT 'CONFIRMED' NOT NULL  COMMENT 'Estado.',
    pay_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    pay_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    pay_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    pay_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    pay_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    pay_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    pay_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_payment PRIMARY KEY (pay_uid),
    CONSTRAINT ck_pay_amount CHECK (pay_amount > 0),
    CONSTRAINT ck_pay_status CHECK (pay_status IN ('CONFIRMED','PENDING','REVERSED'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Recebimentos — Pagamentos recebidos de compradores (numerário, TPA, transferência), ligados ao recibo/fatura-recibo emitido.';

CREATE TABLE fss_payment_allocation (
    pal_uid CHAR(36) NOT NULL  COMMENT 'Identificador.',
    pal_pay_uid CHAR(36) NOT NULL  COMMENT 'Recebimento.',
    pal_sdc_uid CHAR(36) NOT NULL  COMMENT 'Fatura liquidada.',
    pal_amount DECIMAL(18,2) NOT NULL  COMMENT 'Montante imputado.',
    pal_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    pal_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    pal_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    pal_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    pal_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    pal_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    pal_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_payment_allocation PRIMARY KEY (pal_uid),
    CONSTRAINT uq_payment_allocation_pay_uid_sdc_uid UNIQUE (pal_pay_uid, pal_sdc_uid),
    CONSTRAINT ck_pal_amount CHECK (pal_amount > 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Imputação de recebimentos — Imputação de cada recebimento às faturas em dívida (conta corrente do comprador).';

CREATE TABLE fss_payment_method (
    pmt_id INT NOT NULL  COMMENT 'Identificador.',
    pmt_code VARCHAR(2) NOT NULL  COMMENT 'Código SAF-T PaymentMechanism (ex.: NU numerário, CD cartão de débito, TB transferência).',
    pmt_name VARCHAR(50) NOT NULL  COMMENT 'Designação.',
    pmt_requires_reference TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Exige referência da transação (ex.: talão TPA).',
    pmt_is_cash TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Afeta o saldo físico de caixa.',
    pmt_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    CONSTRAINT pk_payment_method PRIMARY KEY (pmt_id),
    CONSTRAINT uq_payment_method_code UNIQUE (pmt_code)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Meios de pagamento — Meios de pagamento (numerário, cartão Multicaixa/TPA, transferência, referência). Origem: PAYMENT_TYPE do SQLite.';

CREATE TABLE fss_product (
    prd_id INT NOT NULL  COMMENT 'Identificador.',
    prd_code VARCHAR(30) NOT NULL  COMMENT 'Código do produto (productCode na fatura eletrónica).',
    prd_name VARCHAR(100) NOT NULL  COMMENT 'Descrição do produto (productDescription).',
    prd_fsh_id INT  COMMENT 'Espécie.',
    prd_presentation VARCHAR(15) DEFAULT 'FRESH_WHOLE' NOT NULL  COMMENT 'Apresentação.',
    prd_uom_code VARCHAR(3) DEFAULT 'BX' NOT NULL  COMMENT 'Unidade de venda (BX caixa, KGM quilograma).',
    prd_nominal_weight_kg DECIMAL(6,2)  COMMENT 'Peso nominal por unidade de venda (ex.: caixa de 25 kg).',
    prd_txr_id INT NOT NULL  COMMENT 'Taxa de imposto por defeito.',
    prd_txe_code VARCHAR(5)  COMMENT 'Motivo de isenção por defeito (se isento).',
    prd_isscfc_code VARCHAR(15)  COMMENT 'Código ISSCFC (opcional, estatística).',
    prd_photo_att_uid CHAR(36)  COMMENT 'Fotografia do produto (botões do POS).',
    prd_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    prd_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    prd_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    prd_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    prd_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    prd_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_product PRIMARY KEY (prd_id),
    CONSTRAINT uq_product_code UNIQUE (prd_code),
    CONSTRAINT ck_prd_presentation CHECK (prd_presentation IN ('FRESH_WHOLE','CHILLED','FROZEN','DRIED','OTHER'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Produtos — Artigos vendáveis (espécie × apresentação × unidade de venda, normalmente a caixa). Origem: PRODUCT do SQLite.';

CREATE TABLE fss_product_price (
    prc_uid CHAR(36) NOT NULL  COMMENT 'Identificador.',
    prc_prd_id INT NOT NULL  COMMENT 'Produto.',
    prc_valid_from DATETIME(6) NOT NULL  COMMENT 'Início da validade.',
    prc_valid_to DATETIME(6)  COMMENT 'Fim da validade (nulo = em vigor).',
    prc_unit_price DECIMAL(18,2) NOT NULL  COMMENT 'Preço unitário sem imposto.',
    prc_min_unit_price DECIMAL(18,2)  COMMENT 'Preço mínimo permitido sem autorização de supervisor.',
    prc_cur_code CHAR(3) DEFAULT 'AOA' NOT NULL  COMMENT 'Moeda.',
    prc_lnd_uid CHAR(36)  COMMENT 'Desembarque específico a que o preço se aplica (opcional).',
    prc_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    prc_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    prc_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    prc_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    prc_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    prc_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    prc_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_product_price PRIMARY KEY (prc_uid),
    CONSTRAINT ck_prc_unit_price CHECK (prc_unit_price >= 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Preços — Preço de venda por produto e período (normalmente fixado por dia/desembarque pela direção), com preço mínimo.';

CREATE TABLE fss_sales_document (
    sdc_uid CHAR(36) NOT NULL  COMMENT 'Identificador interno.',
    sdc_doc_type CHAR(2) NOT NULL  COMMENT 'Tipo de documento AGT (igual ao da série).',
    sdc_document_date DATE NOT NULL  COMMENT 'Data do documento (documentDate).',
    sdc_system_entry_at DATETIME(6) NOT NULL  COMMENT 'Data/hora de registo e assinatura (systemEntryDate).',
    sdc_buy_uid CHAR(36)  COMMENT 'Comprador.',
    sdc_customer_tax_id VARCHAR(50) NOT NULL  COMMENT 'NIF do adquirente no documento (customerTaxID).',
    sdc_customer_country CHAR(2) DEFAULT 'AO' NOT NULL  COMMENT 'País do adquirente (ISO 3166-1 alpha-2).',
    sdc_customer_name VARCHAR(200) NOT NULL  COMMENT 'Nome do adquirente (companyName).',
    sdc_lnd_uid CHAR(36)  COMMENT 'Desembarque de origem do produto.',
    sdc_fis_uid CHAR(36)  COMMENT 'Pesca de origem (após reconciliação).',
    sdc_payment_terms VARCHAR(6) DEFAULT 'CASH' NOT NULL  COMMENT 'CASH (pronto pagamento) ou CREDIT (a crédito).',
    sdc_due_date DATE  COMMENT 'Data de vencimento (vendas a crédito).',
    sdc_net_total DECIMAL(18,2) NOT NULL  COMMENT 'Total sem impostos (netTotal).',
    sdc_tax_payable DECIMAL(18,2) NOT NULL  COMMENT 'Total de impostos (taxPayable).',
    sdc_gross_total DECIMAL(18,2) NOT NULL  COMMENT 'Total com impostos (grossTotal).',
    sdc_cur_code CHAR(3) DEFAULT 'AOA' NOT NULL  COMMENT 'Moeda.',
    sdc_exchange_rate DECIMAL(18,8)  COMMENT 'Câmbio (apenas documentos em moeda estrangeira).',
    sdc_reference_sdc_uid CHAR(36)  COMMENT 'Documento de origem (obrigatório em NC/ND).',
    sdc_reason VARCHAR(300)  COMMENT 'Motivo (retificação ou anulação).',
    sdc_operator_usr_id CHAR(36) NOT NULL  COMMENT 'Utilizador que emitiu.',
    sdc_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    sdc_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    sdc_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    sdc_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    sdc_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    sdc_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    sdc_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_sales_document PRIMARY KEY (sdc_uid),
    CONSTRAINT ck_sdc_doc_type CHECK (sdc_doc_type IN ('FT','FR','NC','ND','RC','RG','AR','FA')),
    CONSTRAINT ck_sdc_payment_terms CHECK (sdc_payment_terms IN ('CASH','CREDIT')),
    CONSTRAINT ck_sdc_net_total CHECK (sdc_net_total >= 0),
    CONSTRAINT ck_sdc_tax_payable CHECK (sdc_tax_payable >= 0),
    CONSTRAINT ck_sdc_totals CHECK (sdc_gross_total = sdc_net_total + sdc_tax_payable),
    CONSTRAINT ck_sdc_reference CHECK (sdc_doc_type NOT IN ('NC','ND') OR sdc_reference_sdc_uid IS NOT NULL),
    CONSTRAINT ck_sdc_credit_due CHECK (sdc_payment_terms <> 'CREDIT' OR (sdc_due_date IS NOT NULL AND sdc_doc_type IN ('FT','ND')))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Documentos de venda — Documento de venda (tabela única por tipo): FR — fatura-recibo (UC-FSS-04), FT — fatura (UC-FSS-05), RC — recibo (UC-FSS-07), NC/ND — nota de crédito/débito (UC-FSS-08a). Um documento emitido não é alterado: a certificação, a anulação, a comunicação à AGT e as impressões estão em tabelas próprias.';

CREATE TABLE fss_sales_document_line (
    sdl_uid CHAR(36) NOT NULL  COMMENT 'Identificador.',
    sdl_sdc_uid CHAR(36) NOT NULL  COMMENT 'Documento.',
    sdl_line_no SMALLINT NOT NULL  COMMENT 'Número da linha (sequencial a partir de 1).',
    sdl_prd_id INT NOT NULL  COMMENT 'Produto.',
    sdl_product_code VARCHAR(30) NOT NULL  COMMENT 'Código do produto no momento da venda (productCode).',
    sdl_description VARCHAR(200) NOT NULL  COMMENT 'Descrição (productDescription).',
    sdl_quantity DECIMAL(14,3) NOT NULL  COMMENT 'Quantidade.',
    sdl_uom_code VARCHAR(3) NOT NULL  COMMENT 'Unidade (unitOfMeasure).',
    sdl_unit_price_base DECIMAL(18,2) NOT NULL  COMMENT 'Preço unitário antes de descontos e impostos (unitPriceBase).',
    sdl_discount_amount DECIMAL(18,2) DEFAULT 0 NOT NULL  COMMENT 'Desconto total da linha.',
    sdl_unit_price DECIMAL(18,2) NOT NULL  COMMENT 'Preço unitário após desconto, sem impostos (unitPrice).',
    sdl_settlement_amount DECIMAL(18,2) DEFAULT 0 NOT NULL  COMMENT 'Desconto de liquidação (settlementAmount).',
    sdl_line_net_amount DECIMAL(18,2) NOT NULL  COMMENT 'Valor líquido da linha (quantidade × preço unitário).',
    sdl_txr_id INT NOT NULL  COMMENT 'Taxa de imposto aplicada.',
    sdl_tax_percent DECIMAL(7,4) NOT NULL  COMMENT 'Percentagem do imposto no momento da venda.',
    sdl_tax_amount DECIMAL(18,2) NOT NULL  COMMENT 'Imposto da linha (arredondado ao cêntimo superior, conforme AGT).',
    sdl_txe_code VARCHAR(5)  COMMENT 'Motivo de isenção (obrigatório se taxa ISE).',
    sdl_reference_sdl_uid CHAR(36)  COMMENT 'Linha do documento de origem (NC/ND).',
    sdl_price_approved_by CHAR(36)  COMMENT 'Supervisor que autorizou o preço abaixo do mínimo (FSSR-006).',
    sdl_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    sdl_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    sdl_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    sdl_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    sdl_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    sdl_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    sdl_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_sales_document_line PRIMARY KEY (sdl_uid),
    CONSTRAINT uq_sales_document_line_sdc_uid_line_no UNIQUE (sdl_sdc_uid, sdl_line_no),
    CONSTRAINT ck_sdl_quantity CHECK (sdl_quantity > 0),
    CONSTRAINT ck_sdl_discount_amount CHECK (sdl_discount_amount >= 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Linhas dos documentos de venda — Linhas de produto com preços, descontos e impostos (estrutura lines[] da AGT).';

CREATE TABLE fss_tax_exemption_reason (
    txe_code VARCHAR(5) NOT NULL  COMMENT 'Código AGT do motivo de isenção.',
    txe_description VARCHAR(300) NOT NULL  COMMENT 'Descrição.',
    txe_legal_basis VARCHAR(200)  COMMENT 'Norma legal aplicável.',
    txe_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    CONSTRAINT pk_tax_exemption_reason PRIMARY KEY (txe_code)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Motivos de isenção — Códigos de motivo de isenção de IVA a indicar nas linhas isentas (lista oficial AGT a carregar).';

CREATE TABLE fss_tax_rate (
    txr_id INT NOT NULL  COMMENT 'Identificador.',
    txr_tax_type VARCHAR(4) NOT NULL  COMMENT 'Tipo de imposto AGT.',
    txr_tax_code VARCHAR(3) NOT NULL  COMMENT 'Código de taxa AGT.',
    txr_region VARCHAR(6) DEFAULT 'AO' NOT NULL  COMMENT 'Região fiscal (AO ou AO-CAB para Cabinda).',
    txr_percentage DECIMAL(7,4) NOT NULL  COMMENT 'Taxa em percentagem.',
    txr_valid_from DATE NOT NULL  COMMENT 'Início de vigência.',
    txr_valid_to DATE  COMMENT 'Fim de vigência.',
    txr_description VARCHAR(150)  COMMENT 'Descrição (ex.: IVA taxa normal).',
    txr_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    txr_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    txr_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    txr_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    txr_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_tax_rate PRIMARY KEY (txr_id),
    CONSTRAINT ck_txr_tax_type CHECK (txr_tax_type IN ('IVA','IS','IEC','CEOC','NS')),
    CONSTRAINT ck_txr_tax_code CHECK (txr_tax_code IN ('NOR','INT','RED','ISE','OUT')),
    CONSTRAINT ck_txr_percentage CHECK (txr_percentage >= 0 AND txr_percentage <= 100)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Taxas de imposto — Taxas de IVA/Imposto de Selo aplicáveis, com tipos e códigos conforme a especificação da faturação eletrónica AGT.';

CREATE TABLE fss_landing (
    lnd_uid CHAR(36) NOT NULL  COMMENT 'Identificador.',
    lnd_code VARCHAR(20) NOT NULL  COMMENT 'Código legível (ex.: D-2026-0042).',
    lnd_fis_uid CHAR(36)  COMMENT 'Pesca de origem (nula até à reconciliação).',
    lnd_vsl_id INT  COMMENT 'Embarcação.',
    lnd_por_id INT NOT NULL  COMMENT 'Local de desembarque.',
    lnd_landed_at DATETIME(6) NOT NULL  COMMENT 'Data/hora do desembarque.',
    lnd_remarks VARCHAR(300)  COMMENT 'Observações.',
    lnd_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    lnd_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    lnd_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    lnd_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    lnd_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    lnd_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    lnd_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_landing PRIMARY KEY (lnd_uid),
    CONSTRAINT uq_landing_code UNIQUE (lnd_code)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Desembarque — Lote desembarcado no cais. Pode existir sem pesca associada (venda direta, FSS-RF-002) e ser reconciliado depois.';

CREATE TABLE fss_landing_item (
    lni_uid CHAR(36) NOT NULL  COMMENT 'Identificador.',
    lni_lnd_uid CHAR(36) NOT NULL  COMMENT 'Desembarque.',
    lni_prd_id INT NOT NULL  COMMENT 'Produto.',
    lni_boxes DECIMAL(7,1) NOT NULL  COMMENT 'Caixas desembarcadas.',
    lni_weight_kg DECIMAL(10,1)  COMMENT 'Peso total (kg), se pesado.',
    lni_freshness_grade VARCHAR(5)  COMMENT 'Categoria de frescura (EXTRA, A, B).',
    lni_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    lni_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    lni_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    lni_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    lni_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    lni_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    lni_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_landing_item PRIMARY KEY (lni_uid),
    CONSTRAINT uq_landing_item_lnd_uid_prd_id UNIQUE (lni_lnd_uid, lni_prd_id),
    CONSTRAINT ck_lni_boxes CHECK (lni_boxes >= 0),
    CONSTRAINT ck_lni_freshness_grade CHECK (lni_freshness_grade IN ('EXTRA','A','B'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Itens do desembarque — Quantidades desembarcadas por produto (caixas e peso).';

CREATE TABLE fss_cash_movement (
    csm_uid CHAR(36) NOT NULL  COMMENT 'Identificador.',
    csm_css_uid CHAR(36) NOT NULL  COMMENT 'Sessão de caixa.',
    csm_direction VARCHAR(3) NOT NULL  COMMENT 'IN ou OUT.',
    csm_amount DECIMAL(18,2) NOT NULL  COMMENT 'Montante.',
    csm_reason VARCHAR(200) NOT NULL  COMMENT 'Motivo.',
    csm_exp_uid CHAR(36)  COMMENT 'Despesa paga a partir da caixa.',
    csm_occurred_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora.',
    csm_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    csm_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    csm_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    csm_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    csm_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    csm_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    csm_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_cash_movement PRIMARY KEY (csm_uid),
    CONSTRAINT ck_csm_direction CHECK (csm_direction IN ('IN','OUT')),
    CONSTRAINT ck_csm_amount CHECK (csm_amount > 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Movimentos de caixa — Movimentos de caixa que não são vendas (reforços, sangrias, despesas e adiantamentos pagos em numerário). As entradas por vendas e recibos são derivadas dos documentos.';

CREATE TABLE fss_cash_session (
    css_uid CHAR(36) NOT NULL  COMMENT 'Identificador.',
    css_dev_id CHAR(36) NOT NULL  COMMENT 'Dispositivo (POS).',
    css_operator_usr_id CHAR(36) NOT NULL  COMMENT 'Operador.',
    css_lnd_uid CHAR(36)  COMMENT 'Desembarque principal da sessão.',
    css_opened_at DATETIME(6) NOT NULL  COMMENT 'Abertura.',
    css_opening_float DECIMAL(18,2) DEFAULT 0 NOT NULL  COMMENT 'Fundo de maneio inicial.',
    css_closed_at DATETIME(6)  COMMENT 'Fecho.',
    css_counted_cash DECIMAL(18,2)  COMMENT 'Numerário contado no fecho.',
    css_status VARCHAR(8) DEFAULT 'OPEN' NOT NULL  COMMENT 'Estado.',
    css_remarks VARCHAR(300)  COMMENT 'Justificação da diferença de caixa (FSSR-011).',
    css_verified_by CHAR(36)  COMMENT 'Quem validou o fecho (Financeiro).',
    css_verified_at DATETIME(6)  COMMENT 'Quando foi validado o fecho.',
    css_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    css_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    css_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    css_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    css_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    css_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    css_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_cash_session PRIMARY KEY (css_uid),
    CONSTRAINT ck_css_status CHECK (css_status IN ('OPEN','CLOSED','VERIFIED')),
    CONSTRAINT ck_css_verified CHECK (css_status <> 'VERIFIED' OR css_verified_by IS NOT NULL)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Sessões de caixa — Abertura e fecho de caixa por operador/dispositivo, com conferência do numerário.';

CREATE TABLE fss_agt_submission (
    ags_uid CHAR(36) NOT NULL  COMMENT 'Identificador.',
    ags_submission_uuid CHAR(36) NOT NULL  COMMENT 'submissionUUID enviado (idempotência).',
    ags_request_id VARCHAR(15)  COMMENT 'requestID devolvido pela AGT.',
    ags_submitted_at DATETIME(6) NOT NULL  COMMENT 'Instante do envio.',
    ags_document_count SMALLINT NOT NULL  COMMENT 'Número de documentos (numberOfEntries).',
    ags_http_status SMALLINT  COMMENT 'Código HTTP da resposta.',
    ags_validation_status VARCHAR(12) DEFAULT 'SENT' NOT NULL  COMMENT 'Estado da validação assíncrona.',
    ags_response JSON  COMMENT 'Resposta completa (para auditoria).',
    ags_last_checked_at DATETIME(6)  COMMENT 'Última consulta de estado.',
    ags_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    ags_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    ags_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    ags_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    ags_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_agt_submission PRIMARY KEY (ags_uid),
    CONSTRAINT uq_agt_submission_submission_uuid UNIQUE (ags_submission_uuid),
    CONSTRAINT ck_ags_document_count CHECK (ags_document_count BETWEEN 1 AND 30),
    CONSTRAINT ck_ags_validation_status CHECK (ags_validation_status IN ('SENT','PROCESSING','DONE','REJECTED','ERROR'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Submissões à AGT — Pedidos registarFactura enviados à AGT (máx. 30 documentos por pedido) e seu estado de validação.';

CREATE TABLE fss_agt_submission_document (
    agd_id BIGINT NOT NULL  COMMENT 'Identificador.',
    agd_ags_uid CHAR(36) NOT NULL  COMMENT 'Submissão.',
    agd_sdc_uid CHAR(36) NOT NULL  COMMENT 'Documento.',
    agd_result VARCHAR(10) DEFAULT 'PENDING' NOT NULL  COMMENT 'Resultado.',
    agd_error_code VARCHAR(5)  COMMENT 'Código de erro AGT (ex.: E09, E46).',
    agd_error_desc VARCHAR(500)  COMMENT 'Descrição do erro.',
    agd_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    agd_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    agd_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    agd_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    agd_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_agt_submission_document PRIMARY KEY (agd_id),
    CONSTRAINT uq_agt_submission_document_ags_uid_sdc_uid UNIQUE (agd_ags_uid, agd_sdc_uid),
    CONSTRAINT ck_agd_result CHECK (agd_result IN ('PENDING','VALID','INVALID'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Documentos submetidos — Resultado da validação AGT por documento.';

CREATE TABLE fss_saft_export (
    sfx_id INT NOT NULL  COMMENT 'Identificador.',
    sfx_file_type VARCHAR(12) NOT NULL  COMMENT 'Tipo de ficheiro.',
    sfx_period_start DATE NOT NULL  COMMENT 'Início do período.',
    sfx_period_end DATE NOT NULL  COMMENT 'Fim do período.',
    sfx_file_att_uid CHAR(36) NOT NULL  COMMENT 'Ficheiro XML gerado.',
    sfx_generated_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora de geração.',
    sfx_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    sfx_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    sfx_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    sfx_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    sfx_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_saft_export PRIMARY KEY (sfx_id),
    CONSTRAINT ck_sfx_file_type CHECK (sfx_file_type IN ('BILLING','ACCOUNTING','INVENTORY'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Exportações SAF-T (AO) — Ficheiros SAF-T (AO) gerados por período para entrega/consulta da AGT.';

CREATE TABLE fss_signing_key (
    sgk_id INT NOT NULL  COMMENT 'Identificador.',
    sgk_purpose VARCHAR(20) NOT NULL  COMMENT 'Finalidade.',
    sgk_key_version SMALLINT NOT NULL  COMMENT 'Versão da chave.',
    sgk_public_key_pem LONGTEXT NOT NULL  COMMENT 'Chave pública em PEM.',
    sgk_vault_key_ref VARCHAR(200) NOT NULL  COMMENT 'Referência da chave privada no cofre de segredos/HSM.',
    sgk_valid_from DATETIME(6) NOT NULL  COMMENT 'Início de utilização.',
    sgk_revoked_at DATETIME(6)  COMMENT 'Revogação (chave comprometida ou substituída).',
    sgk_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    sgk_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    sgk_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    sgk_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    sgk_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_signing_key PRIMARY KEY (sgk_id),
    CONSTRAINT uq_signing_key_purpose_key_version UNIQUE (sgk_purpose, sgk_key_version),
    CONSTRAINT ck_sgk_purpose CHECK (sgk_purpose IN ('TAXPAYER_DOCUMENT','SOFTWARE_PRODUCER'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Chaves de assinatura — Metadados das chaves RSA (contribuinte e produtor de software). As chaves privadas residem num cofre/HSM, nunca na base de dados.';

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
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Crédito do comprador — Autorização de crédito de um comprador pela Direção (UC-FSS-09a): limite, prazo e validade. Vale a autorização mais recente em vigor.';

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
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Fecho do lote — Fecho do lote desembarcado (UC-FSS-15); uma reabertura justificada marca o fecho como reaberto.';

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
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Saída do lote (não venda) — Saídas do lote que não são vendas: quinhão em peixe, barcos de apoio pagos em peixe, perdas, doações e acertos (UC-FSS-15). Substitui STOCK_MOVEMENT; as vendas saem das linhas dos documentos.';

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
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Reconciliação do lote — Reconciliação do lote com a pesca de origem (UC-FSS-10): desembarcado = vendido + quinhão + barcos de apoio + outras saídas.';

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
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Certificação do documento — Numeração na série, encadeamento e assinatura de cada documento de venda (UC-FSS-06, incluído na emissão). Uma por documento; o número é dado pelo servidor ou, em contingência, pelo POS; a assinatura é sempre do servidor.';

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
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Anulação do documento — Anulação de um documento de venda com motivo (UC-FSS-08b). O estado A do documento é derivado; a anulação é comunicada à AGT.';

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
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Impressão do documento — Cada impressão do talão ou do PDF (UC-FSS-14); a partir da segunda é uma 2.ª via.';

CREATE TABLE ems_approval_rule (
    apr_id INT NOT NULL  COMMENT 'Identificador.',
    apr_exc_id INT  COMMENT 'Categoria (nula = todas).',
    apr_min_amount_aoa DECIMAL(18,2) DEFAULT 0 NOT NULL  COMMENT 'Valor mínimo (AOA) a partir do qual a regra se aplica.',
    apr_max_amount_aoa DECIMAL(18,2)  COMMENT 'Valor máximo (nulo = sem limite).',
    apr_approver_role VARCHAR(20) NOT NULL  COMMENT 'Papel que pode aprovar.',
    apr_approval_level SMALLINT DEFAULT 1 NOT NULL  COMMENT 'Nível sequencial (1 = primeira aprovação).',
    apr_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    apr_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    apr_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    apr_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    apr_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    apr_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_approval_rule PRIMARY KEY (apr_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Regras de aprovação — Limites de valor por categoria que definem quem aprova as despesas (segregação de funções).';

CREATE TABLE ems_company_supplier (
    csu_id INT NOT NULL  COMMENT 'Identificador.',
    csu_cpy_id INT NOT NULL  COMMENT 'Entidade.',
    csu_default_exc_id INT  COMMENT 'Categoria de despesa habitual.',
    csu_payment_term_days SMALLINT DEFAULT 0 NOT NULL  COMMENT 'Prazo de pagamento acordado (dias).',
    csu_default_bka_id INT  COMMENT 'Conta bancária para pagamentos.',
    csu_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    csu_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    csu_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    csu_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    csu_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    csu_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_company_supplier PRIMARY KEY (csu_id),
    CONSTRAINT uq_company_supplier_cpy_id UNIQUE (csu_cpy_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Fornecedores — Especialização de Empresas: fornecedores de bens e serviços (combustível, gelo, estaleiros, peças). Funde SELLER do SQLite.';

CREATE TABLE ems_cost_center (
    cct_id INT NOT NULL  COMMENT 'Identificador.',
    cct_code VARCHAR(20) NOT NULL  COMMENT 'Código.',
    cct_name VARCHAR(80) NOT NULL  COMMENT 'Designação.',
    cct_center_type VARCHAR(10) NOT NULL  COMMENT 'Tipo.',
    cct_vsl_id INT  COMMENT 'Embarcação (centros do tipo VESSEL).',
    cct_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    cct_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    cct_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    cct_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    cct_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    cct_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_cost_center PRIMARY KEY (cct_id),
    CONSTRAINT uq_cost_center_code UNIQUE (cct_code),
    CONSTRAINT uq_cost_center_vsl_id UNIQUE (cct_vsl_id),
    CONSTRAINT ck_cct_center_type CHECK (cct_center_type IN ('VESSEL','ADMIN','SALES','OTHER')),
    CONSTRAINT ck_cct_vessel CHECK (cct_center_type <> 'VESSEL' OR cct_vsl_id IS NOT NULL)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Centros de custo — Centros de custo (uma por embarcação, administração, vendas) para apuramento de resultados.';

CREATE TABLE ems_expense (
    exp_uid CHAR(36) NOT NULL  COMMENT 'Identificador (pode ser registada no telemóvel/tablet).',
    exp_code VARCHAR(20) NOT NULL  COMMENT 'Código legível (ex.: D-2026-00123).',
    exp_exc_id INT NOT NULL  COMMENT 'Categoria.',
    exp_cct_id INT NOT NULL  COMMENT 'Centro de custo.',
    exp_vsl_id INT  COMMENT 'Embarcação.',
    exp_fis_uid CHAR(36)  COMMENT 'Pesca.',
    exp_vse_uid CHAR(36)  COMMENT 'Evento da embarcação (ex.: manutenção).',
    exp_csu_id INT  COMMENT 'Fornecedor.',
    exp_supplier_doc_type VARCHAR(4) DEFAULT 'FT' NOT NULL  COMMENT 'Tipo do documento do fornecedor (FT, FR, RC, VD venda a dinheiro, NONE).',
    exp_supplier_doc_no VARCHAR(60)  COMMENT 'Número do documento do fornecedor.',
    exp_supplier_tax_id VARCHAR(20)  COMMENT 'NIF do fornecedor no documento.',
    exp_expense_date DATE NOT NULL  COMMENT 'Data da despesa.',
    exp_description VARCHAR(300) NOT NULL  COMMENT 'Descrição.',
    exp_quantity DECIMAL(14,3)  COMMENT 'Quantidade (ex.: litros de combustível).',
    exp_uom_code VARCHAR(3)  COMMENT 'Unidade da quantidade.',
    exp_net_amount DECIMAL(18,2) NOT NULL  COMMENT 'Valor sem IVA.',
    exp_tax_amount DECIMAL(18,2) DEFAULT 0 NOT NULL  COMMENT 'IVA suportado.',
    exp_gross_amount DECIMAL(18,2) NOT NULL  COMMENT 'Valor total.',
    exp_cur_code CHAR(3) DEFAULT 'AOA' NOT NULL  COMMENT 'Moeda.',
    exp_exchange_rate DECIMAL(18,8) DEFAULT 1 NOT NULL  COMMENT 'Câmbio para AOA à data da despesa.',
    exp_amount_aoa DECIMAL(18,2) NOT NULL  COMMENT 'Valor total convertido em AOA (base dos indicadores).',
    exp_cost_class VARCHAR(5) DEFAULT 'OPEX' NOT NULL  COMMENT 'CAPEX ou OPEX.',
    exp_due_date DATE  COMMENT 'Data-limite de pagamento.',
    exp_receipt_att_uid CHAR(36)  COMMENT 'Fotografia/PDF do comprovativo.',
    exp_submitted_by CHAR(36)  COMMENT 'Quem submeteu.',
    exp_submitted_at DATETIME(6)  COMMENT 'Quando foi submetida.',
    exp_recurring_rex_id INT  COMMENT 'Despesa recorrente que a originou.',
    exp_vce_id INT  COMMENT 'Licença/certificado que originou a despesa (FPS-RF-007, EMSR-010).',
    exp_fsb_uid CHAR(36)  COMMENT 'Barco de apoio da pesca cuja componente em dinheiro originou a despesa.',
    exp_submission_round SMALLINT DEFAULT 0 NOT NULL  COMMENT 'N.º da submissão (incrementa a cada nova submissão após rejeição) — agrupa as aprovações.',
    exp_cancelled_at DATETIME(6)  COMMENT 'Data/hora (UTC) em que o requerente cancelou a despesa (antes de paga).',
    exp_cancel_reason VARCHAR(300)  COMMENT 'Motivo do cancelamento.',
    exp_origin VARCHAR(12) DEFAULT 'MANUAL' NOT NULL  COMMENT 'Origem do registo.',
    exp_remarks VARCHAR(300)  COMMENT 'Observações.',
    exp_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    exp_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    exp_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    exp_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    exp_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    exp_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    exp_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_expense PRIMARY KEY (exp_uid),
    CONSTRAINT uq_expense_code UNIQUE (exp_code),
    CONSTRAINT ck_exp_supplier_doc_type CHECK (exp_supplier_doc_type IN ('FT','FR','RC','VD','NONE')),
    CONSTRAINT ck_exp_net_amount CHECK (exp_net_amount >= 0),
    CONSTRAINT ck_exp_tax_amount CHECK (exp_tax_amount >= 0),
    CONSTRAINT ck_exp_cost_class CHECK (exp_cost_class IN ('CAPEX','OPEX')),
    CONSTRAINT ck_exp_origin CHECK (exp_origin IN ('MANUAL','MOBILE','EVENT','LICENSE','SUPPORT_BOAT','RECURRING','PAYROLL')),
    CONSTRAINT ck_exp_gross CHECK (exp_gross_amount = exp_net_amount + exp_tax_amount)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Despesas — Despesa registada pelo requerente com comprovativo (UC-EMS-01), incluindo os rascunhos das despesas recorrentes, das remunerações e das sugeridas pelo FPS. A aprovação, o pagamento e a validação AGT estão em tabelas próprias; o estado é derivado (vw_expense_status).';

CREATE TABLE ems_expense_approval (
    eap_id BIGINT NOT NULL  COMMENT 'Identificador.',
    eap_exp_uid CHAR(36) NOT NULL  COMMENT 'Despesa.',
    eap_round SMALLINT NOT NULL  COMMENT 'Submissão a que a decisão respeita.',
    eap_level SMALLINT NOT NULL  COMMENT 'Nível de aprovação.',
    eap_role VARCHAR(20) NOT NULL  COMMENT 'Papel exigido pela regra.',
    eap_decision VARCHAR(10) NOT NULL  COMMENT 'Decisão.',
    eap_usr_id CHAR(36) NOT NULL  COMMENT 'Quem decidiu.',
    eap_decided_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Quando.',
    eap_comment VARCHAR(300)  COMMENT 'Comentário ou motivo da rejeição.',
    eap_is_final TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'A decisão fecha o circuito de aprovação da ronda (último nível aprovado ou rejeição).',
    eap_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    eap_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    eap_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    eap_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    eap_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_expense_approval PRIMARY KEY (eap_id),
    CONSTRAINT uq_expense_approval_exp_uid_round_level UNIQUE (eap_exp_uid, eap_round, eap_level),
    CONSTRAINT ck_eap_level CHECK (eap_level >= 1),
    CONSTRAINT ck_eap_decision CHECK (eap_decision IN ('APPROVED','REJECTED'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Aprovações de despesas — Decisões de aprovação/rejeição por nível e por submissão (rasto da segregação de funções, EMSR-002/003).';

CREATE TABLE ems_expense_category (
    exc_id INT NOT NULL  COMMENT 'Identificador.',
    exc_code VARCHAR(20) NOT NULL  COMMENT 'Código interno (ex.: FUEL, MAINT, CREW_SHARE).',
    exc_name VARCHAR(80) NOT NULL  COMMENT 'Designação.',
    exc_parent_exc_id INT  COMMENT 'Categoria-mãe (hierarquia).',
    exc_pgc_account VARCHAR(12)  COMMENT 'Conta PGC correspondente (definida pelo contabilista certificado).',
    exc_default_cost_class VARCHAR(5) DEFAULT 'OPEX' NOT NULL  COMMENT 'CAPEX ou OPEX por defeito.',
    exc_requires_vessel TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Exige associação a uma embarcação.',
    exc_requires_fishing TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Exige associação a uma pesca (ex.: combustível da viagem).',
    exc_requires_receipt TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Exige comprovativo para submeter (EMSR-001); falso para encargos bancários e remunerações.',
    exc_is_common_trip_cost TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Conta como custo comum da viagem no cálculo do quinhão (EMSR-007).',
    exc_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    exc_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    exc_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    exc_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    exc_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    exc_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_expense_category PRIMARY KEY (exc_id),
    CONSTRAINT uq_expense_category_code UNIQUE (exc_code),
    CONSTRAINT ck_exc_default_cost_class CHECK (exc_default_cost_class IN ('CAPEX','OPEX'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Categorias de despesa — Categorias de custo mapeadas para contas do Plano Geral de Contabilidade de Angola (classe 7 — custos e perdas por natureza). Funde EXPENSE_TYPE do SQLite.';

CREATE TABLE ems_expense_payment (
    epy_uid CHAR(36) NOT NULL  COMMENT 'Identificador.',
    epy_exp_uid CHAR(36) NOT NULL  COMMENT 'Despesa.',
    epy_paid_at DATETIME(6) NOT NULL  COMMENT 'Data/hora do pagamento.',
    epy_amount DECIMAL(18,2) NOT NULL  COMMENT 'Montante pago (na moeda da despesa).',
    epy_pmt_id INT NOT NULL  COMMENT 'Meio de pagamento.',
    epy_from_bka_id INT  COMMENT 'Conta da Hortomar debitada.',
    epy_reference VARCHAR(60)  COMMENT 'Referência da transferência/cheque.',
    epy_csm_uid CHAR(36)  COMMENT 'Movimento de caixa (pagamentos em numerário).',
    epy_paid_by CHAR(36)  COMMENT 'Quem registou o pagamento.',
    epy_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    epy_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    epy_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    epy_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    epy_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    epy_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    epy_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_expense_payment PRIMARY KEY (epy_uid),
    CONSTRAINT ck_epy_amount CHECK (epy_amount > 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Pagamentos de despesas — Pagamentos (totais ou parciais) das despesas aprovadas.';

CREATE TABLE ems_recurring_expense (
    rex_id INT NOT NULL  COMMENT 'Identificador.',
    rex_name VARCHAR(80) NOT NULL  COMMENT 'Designação.',
    rex_exc_id INT NOT NULL  COMMENT 'Categoria.',
    rex_cct_id INT NOT NULL  COMMENT 'Centro de custo.',
    rex_csu_id INT  COMMENT 'Fornecedor.',
    rex_amount DECIMAL(18,2) NOT NULL  COMMENT 'Valor previsto.',
    rex_cur_code CHAR(3) DEFAULT 'AOA' NOT NULL  COMMENT 'Moeda.',
    rex_frequency VARCHAR(10) NOT NULL  COMMENT 'Periodicidade.',
    rex_next_due_date DATE NOT NULL  COMMENT 'Próxima ocorrência.',
    rex_vsl_id INT  COMMENT 'Embarcação (quando a categoria a exige).',
    rex_description VARCHAR(300)  COMMENT 'Descrição copiada para a despesa gerada.',
    rex_end_date DATE  COMMENT 'Fim do contrato (nulo = sem fim).',
    rex_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    rex_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    rex_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    rex_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    rex_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    rex_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_recurring_expense PRIMARY KEY (rex_id),
    CONSTRAINT ck_rex_amount CHECK (rex_amount >= 0),
    CONSTRAINT ck_rex_frequency CHECK (rex_frequency IN ('MONTHLY','QUARTERLY','YEARLY'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Despesas recorrentes — Modelos de despesas periódicas (rendas, seguros, comunicações) que geram rascunhos automaticamente.';

CREATE TABLE ems_employee_advance (
    ead_uid CHAR(36) NOT NULL  COMMENT 'Identificador.',
    ead_emp_id INT NOT NULL  COMMENT 'Empregado.',
    ead_advance_date DATE NOT NULL  COMMENT 'Data.',
    ead_amount DECIMAL(18,2) NOT NULL  COMMENT 'Montante.',
    ead_csm_uid CHAR(36)  COMMENT 'Movimento de caixa (se pago em numerário).',
    ead_reason VARCHAR(200)  COMMENT 'Motivo.',
    ead_pmt_id INT  COMMENT 'Meio de pagamento.',
    ead_registered_by CHAR(36)  COMMENT 'Quem registou.',
    ead_is_deleted TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Marca de eliminação lógica (tombstone) propagada na sincronização offline.',
    ead_origin_dev_id CHAR(36)  COMMENT 'Dispositivo onde o registo foi criado.',
    ead_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    ead_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    ead_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    ead_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    ead_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_employee_advance PRIMARY KEY (ead_uid),
    CONSTRAINT ck_ead_amount CHECK (ead_amount > 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Adiantamentos (vales) — Adiantamentos ao pessoal a descontar no processamento seguinte.';

CREATE TABLE ems_irt_bracket (
    itb_id INT NOT NULL  COMMENT 'Identificador.',
    itb_valid_from DATE NOT NULL  COMMENT 'Início de vigência da tabela.',
    itb_lower_aoa DECIMAL(18,2) NOT NULL  COMMENT 'Limite inferior do escalão (exclusivo, exceto o 1.º).',
    itb_upper_aoa DECIMAL(18,2)  COMMENT 'Limite superior do escalão (inclusivo; nulo = sem limite).',
    itb_fixed_aoa DECIMAL(18,2) DEFAULT 0 NOT NULL  COMMENT 'Parcela fixa.',
    itb_rate_pct DECIMAL(7,4) NOT NULL  COMMENT 'Taxa marginal.',
    itb_excess_over_aoa DECIMAL(18,2) DEFAULT 0 NOT NULL  COMMENT 'Valor sobre cujo excesso se aplica a taxa.',
    itb_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    itb_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    itb_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    itb_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    itb_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_irt_bracket PRIMARY KEY (itb_id),
    CONSTRAINT uq_irt_bracket_valid_from_lower_aoa UNIQUE (itb_valid_from, itb_lower_aoa),
    CONSTRAINT ck_itb_lower_aoa CHECK (itb_lower_aoa >= 0),
    CONSTRAINT ck_itb_fixed_aoa CHECK (itb_fixed_aoa >= 0),
    CONSTRAINT ck_itb_rate_pct CHECK (itb_rate_pct BETWEEN 0 AND 100)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Tabela do IRT (Grupo A) — Escalões do Imposto sobre os Rendimentos do Trabalho, Grupo A — Código do IRT (Lei n.º 18/14) com as alterações da Lei n.º 28/20 e da Lei n.º 14/25 (OGE 2026). IRT = parcela fixa + (matéria coletável − excesso) × taxa.';

CREATE TABLE ems_payroll_item (
    pyi_id INT NOT NULL  COMMENT 'Identificador.',
    pyi_pyr_id INT NOT NULL  COMMENT 'Processamento.',
    pyi_emp_id INT NOT NULL  COMMENT 'Empregado.',
    pyi_basis DECIMAL(18,2) NOT NULL  COMMENT 'Base de cálculo (salário base ou pontos de quinhão).',
    pyi_taxable_amount DECIMAL(18,2) DEFAULT 0 NOT NULL  COMMENT 'Matéria coletável do IRT (bruto − INSS do trabalhador).',
    pyi_gross_amount DECIMAL(18,2) NOT NULL  COMMENT 'Remuneração bruta.',
    pyi_inss_employee DECIMAL(18,2) DEFAULT 0 NOT NULL  COMMENT 'Contribuição INSS do trabalhador.',
    pyi_inss_employer DECIMAL(18,2) DEFAULT 0 NOT NULL  COMMENT 'Contribuição INSS da entidade empregadora (custo).',
    pyi_irt_amount DECIMAL(18,2) DEFAULT 0 NOT NULL  COMMENT 'Imposto sobre os Rendimentos do Trabalho retido.',
    pyi_net_amount DECIMAL(18,2) NOT NULL  COMMENT 'Valor líquido a pagar.',
    pyi_exp_uid CHAR(36)  COMMENT 'Despesa gerada para pagamento.',
    pyi_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    pyi_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    pyi_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    pyi_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    pyi_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_payroll_item PRIMARY KEY (pyi_id),
    CONSTRAINT uq_payroll_item_pyr_id_emp_id UNIQUE (pyi_pyr_id, pyi_emp_id),
    CONSTRAINT ck_pyi_gross_amount CHECK (pyi_gross_amount >= 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Itens de remuneração — Remuneração de cada empregado num processamento (bruto, descontos INSS/IRT, adiantamentos, líquido).';

CREATE TABLE ems_payroll_run (
    pyr_id INT NOT NULL  COMMENT 'Identificador.',
    pyr_run_type VARCHAR(15) NOT NULL  COMMENT 'Tipo de processamento.',
    pyr_period_start DATE NOT NULL  COMMENT 'Início do período.',
    pyr_period_end DATE NOT NULL  COMMENT 'Fim do período.',
    pyr_fis_uid CHAR(36)  COMMENT 'Pesca (processamentos CATCH_SHARE).',
    pyr_share_pool_amount DECIMAL(18,2)  COMMENT 'Montante a repartir pela tripulação (CATCH_SHARE).',
    pyr_net_revenue_aoa DECIMAL(18,2)  COMMENT 'Receita líquida da pesca usada no cálculo (CATCH_SHARE).',
    pyr_common_costs_aoa DECIMAL(18,2)  COMMENT 'Custos comuns da viagem usados no cálculo (CATCH_SHARE).',
    pyr_crew_percent DECIMAL(7,4)  COMMENT 'Percentagem da tripulação usada (EMS_CREW_SHARE_PERCENT no momento do cálculo).',
    pyr_total_employer_inss DECIMAL(18,2) DEFAULT 0 NOT NULL  COMMENT 'Total do INSS da entidade empregadora (custo).',
    pyr_approved_at DATETIME(6)  COMMENT 'Quando foi aprovado.',
    pyr_status VARCHAR(10) DEFAULT 'DRAFT' NOT NULL  COMMENT 'Estado.',
    pyr_total_gross DECIMAL(18,2) DEFAULT 0 NOT NULL  COMMENT 'Total bruto.',
    pyr_total_net DECIMAL(18,2) DEFAULT 0 NOT NULL  COMMENT 'Total líquido.',
    pyr_approved_by CHAR(36)  COMMENT 'Aprovado por.',
    pyr_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    pyr_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    pyr_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    pyr_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    pyr_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_payroll_run PRIMARY KEY (pyr_id),
    CONSTRAINT ck_pyr_run_type CHECK (pyr_run_type IN ('MONTHLY_SALARY','CATCH_SHARE')),
    CONSTRAINT ck_pyr_status CHECK (pyr_status IN ('DRAFT','APPROVED','PAID','CANCELLED')),
    CONSTRAINT ck_pyr_sod CHECK (pyr_approved_by IS NULL OR pyr_created_by IS NULL OR pyr_approved_by <> pyr_created_by),
    CONSTRAINT ck_pyr_share CHECK (pyr_run_type <> 'CATCH_SHARE' OR pyr_fis_uid IS NOT NULL)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Processamento de remunerações — Processamento de salários mensais ou de quinhões por pesca (remuneração à parte).';

CREATE TABLE ems_profit_distribution (
    pds_id INT NOT NULL  COMMENT 'Identificador.',
    pds_vsl_id INT NOT NULL  COMMENT 'Embarcação.',
    pds_period_start DATE NOT NULL  COMMENT 'Início do período.',
    pds_period_end DATE NOT NULL  COMMENT 'Fim do período.',
    pds_revenue_aoa DECIMAL(18,2) NOT NULL  COMMENT 'Receitas (vendas líquidas) do período.',
    pds_expenses_aoa DECIMAL(18,2) NOT NULL  COMMENT 'Despesas imputadas do período.',
    pds_result_aoa DECIMAL(18,2) NOT NULL  COMMENT 'Resultado = receitas − despesas.',
    pds_retained_aoa DECIMAL(18,2) DEFAULT 0 NOT NULL  COMMENT 'Montante retido (reservas/fundo de manutenção).',
    pds_distributable_aoa DECIMAL(18,2) NOT NULL  COMMENT 'Montante a distribuir.',
    pds_status VARCHAR(10) DEFAULT 'DRAFT' NOT NULL  COMMENT 'Estado.',
    pds_approved_by CHAR(36)  COMMENT 'Aprovado por.',
    pds_approved_at DATETIME(6)  COMMENT 'Quando foi aprovada.',
    pds_remarks VARCHAR(300)  COMMENT 'Observações (ex.: fundamento da retenção).',
    pds_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    pds_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    pds_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    pds_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    pds_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_profit_distribution PRIMARY KEY (pds_id),
    CONSTRAINT uq_profit_distribution_vsl_id_period_start_period_end UNIQUE (pds_vsl_id, pds_period_start, pds_period_end),
    CONSTRAINT ck_pds_retained_aoa CHECK (pds_retained_aoa >= 0),
    CONSTRAINT ck_pds_distributable_aoa CHECK (pds_distributable_aoa >= 0),
    CONSTRAINT ck_pds_status CHECK (pds_status IN ('DRAFT','APPROVED','PAID','CANCELLED')),
    CONSTRAINT ck_pds_result CHECK (pds_result_aoa = pds_revenue_aoa - pds_expenses_aoa),
    CONSTRAINT ck_pds_dist CHECK (pds_distributable_aoa <= GREATEST(pds_result_aoa - pds_retained_aoa, 0))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Apuramento e distribuição de resultados — Apuramento do resultado por embarcação e período e montante distribuível aos sócios (FPS-RF-004).';

CREATE TABLE ems_profit_distribution_share (
    pdh_id INT NOT NULL  COMMENT 'Identificador.',
    pdh_pds_id INT NOT NULL  COMMENT 'Distribuição.',
    pdh_cpp_id INT NOT NULL  COMMENT 'Sócio.',
    pdh_share_percent DECIMAL(7,4) NOT NULL  COMMENT 'Quota usada no cálculo.',
    pdh_amount_aoa DECIMAL(18,2) NOT NULL  COMMENT 'Montante atribuído.',
    pdh_paid_at DATETIME(6)  COMMENT 'Data do pagamento.',
    pdh_bka_id INT  COMMENT 'Conta de destino.',
    pdh_reference VARCHAR(60)  COMMENT 'Referência da transferência.',
    pdh_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    pdh_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    pdh_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    pdh_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    pdh_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_profit_distribution_share PRIMARY KEY (pdh_id),
    CONSTRAINT uq_profit_distribution_share_pds_id_cpp_id UNIQUE (pdh_pds_id, pdh_cpp_id),
    CONSTRAINT ck_pdh_share_percent CHECK (pdh_share_percent > 0 AND pdh_share_percent <= 100),
    CONSTRAINT ck_pdh_amount_aoa CHECK (pdh_amount_aoa >= 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Quotas da distribuição — Montante atribuído a cada sócio segundo a quota em vigor no período (snapshot).';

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
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Desconto de adiantamento — Desconto de um adiantamento (vale) numa linha do processamento de remunerações (parte do processamento, UC-EMS-07).';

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
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Validação da fatura do fornecedor — Validação na AGT da fatura eletrónica do fornecedor associada a uma despesa (UC-EMS-10) e percentagem de IVA dedutível.';

CREATE TABLE emd_dashboard (
    dsh_id INT NOT NULL  COMMENT 'Identificador.',
    dsh_name VARCHAR(80) NOT NULL  COMMENT 'Nome do painel.',
    dsh_owner_usr_id CHAR(36) NOT NULL  COMMENT 'Dono do painel.',
    dsh_is_shared TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Visível para outros utilizadores com acesso ao EMD.',
    dsh_is_default TINYINT(1) DEFAULT FALSE NOT NULL  COMMENT 'Painel inicial do dono.',
    dsh_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    dsh_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    dsh_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    dsh_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    dsh_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_dashboard PRIMARY KEY (dsh_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Painéis — Painéis guardados (por utilizador ou partilhados).';

CREATE TABLE emd_dashboard_widget (
    dsw_id INT NOT NULL  COMMENT 'Identificador.',
    dsw_dsh_id INT NOT NULL  COMMENT 'Painel.',
    dsw_kpi_code VARCHAR(30) NOT NULL  COMMENT 'Indicador apresentado.',
    dsw_visual VARCHAR(12) NOT NULL  COMMENT 'Tipo de visualização.',
    dsw_layout JSON NOT NULL  COMMENT 'Posição e tamanho na grelha (x, y, w, h).',
    dsw_filters JSON  COMMENT 'Filtros aplicados (período, embarcação, espécie).',
    dsw_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    dsw_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    dsw_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    dsw_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    dsw_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_dashboard_widget PRIMARY KEY (dsw_id),
    CONSTRAINT ck_dsw_visual CHECK (dsw_visual IN ('STAT','LINE','BAR','TABLE','GAUGE','MAP'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Componentes do painel — Gráficos/cartões de um painel, com o indicador, tipo de visualização, posição e filtros.';

CREATE TABLE emd_kpi_definition (
    kpi_code VARCHAR(30) NOT NULL  COMMENT 'Código do indicador (ex.: CPUE_KG_PER_DAY).',
    kpi_name VARCHAR(100) NOT NULL  COMMENT 'Designação.',
    kpi_description VARCHAR(500) NOT NULL  COMMENT 'Descrição e interpretação.',
    kpi_formula VARCHAR(500) NOT NULL  COMMENT 'Fórmula de cálculo (documental).',
    kpi_uom_code VARCHAR(3)  COMMENT 'Unidade do valor.',
    kpi_unit_label VARCHAR(20)  COMMENT 'Rótulo da unidade (ex.: kg/dia, %, Kz).',
    kpi_perspective VARCHAR(10) NOT NULL  COMMENT 'Perspetiva BSC.',
    kpi_indicator_type VARCHAR(7) NOT NULL  COMMENT 'LEADING (antecipa resultados) ou LAGGING (mede resultados).',
    kpi_direction VARCHAR(6) NOT NULL  COMMENT 'Sentido desejável.',
    kpi_source_view VARCHAR(60) NOT NULL  COMMENT 'Vista/materialized view que calcula o indicador.',
    kpi_is_active TINYINT(1) DEFAULT TRUE NOT NULL  COMMENT 'Indica se o registo está ativo (desativação lógica para auditoria).',
    kpi_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    kpi_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    kpi_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    kpi_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    kpi_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_kpi_definition PRIMARY KEY (kpi_code),
    CONSTRAINT ck_kpi_perspective CHECK (kpi_perspective IN ('FINANCIAL','CUSTOMER','PROCESS','LEARNING')),
    CONSTRAINT ck_kpi_indicator_type CHECK (kpi_indicator_type IN ('LEADING','LAGGING')),
    CONSTRAINT ck_kpi_direction CHECK (kpi_direction IN ('UP','DOWN','TARGET'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Definição de indicadores — Catálogo de indicadores (KPI) com fórmula, unidade, perspetiva Balanced Scorecard e tipo (leading/lagging).';

CREATE TABLE emd_kpi_snapshot (
    kps_id BIGINT NOT NULL  COMMENT 'Identificador.',
    kps_kpi_code VARCHAR(30) NOT NULL  COMMENT 'Indicador.',
    kps_snapshot_date DATE NOT NULL  COMMENT 'Dia a que o valor respeita.',
    kps_vsl_id INT  COMMENT 'Embarcação (nula = total).',
    kps_fsh_id INT  COMMENT 'Espécie (nula = todas).',
    kps_value DECIMAL(18,4) NOT NULL  COMMENT 'Valor calculado.',
    kps_computed_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora do cálculo.',
    CONSTRAINT pk_kpi_snapshot PRIMARY KEY (kps_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Valores dos indicadores — Valores pré-calculados por dia/embarcação/espécie para garantir tempos de resposta < 20 s (EMD-RN-002).';

CREATE TABLE emd_kpi_target (
    kpt_id INT NOT NULL  COMMENT 'Identificador.',
    kpt_kpi_code VARCHAR(30) NOT NULL  COMMENT 'Indicador.',
    kpt_vsl_id INT  COMMENT 'Embarcação (nula = empresa).',
    kpt_period_start DATE NOT NULL  COMMENT 'Início do período.',
    kpt_period_end DATE NOT NULL  COMMENT 'Fim do período.',
    kpt_target_value DECIMAL(18,4) NOT NULL  COMMENT 'Valor-meta.',
    kpt_warning_value DECIMAL(18,4)  COMMENT 'Limiar de aviso (amarelo).',
    kpt_critical_value DECIMAL(18,4)  COMMENT 'Limiar crítico (vermelho) — gera notificação.',
    kpt_created_at DATETIME(6) DEFAULT (UTC_TIMESTAMP(6)) NOT NULL  COMMENT 'Data/hora (UTC) de criação do registo.',
    kpt_created_by CHAR(36)  COMMENT 'Utilizador que criou o registo.',
    kpt_updated_at DATETIME(6)  COMMENT 'Data/hora (UTC) da última alteração.',
    kpt_updated_by CHAR(36)  COMMENT 'Utilizador que fez a última alteração.',
    kpt_row_version INT DEFAULT 1 NOT NULL  COMMENT 'Versão da linha para controlo de concorrência otimista.',
    CONSTRAINT pk_kpi_target PRIMARY KEY (kpt_id),
    CONSTRAINT ck_kpt_period CHECK (kpt_period_end >= kpt_period_start)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Metas dos indicadores — Metas e limiares de alerta por indicador, período e (opcionalmente) embarcação.';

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
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='Alerta de meta — Alerta gerado quando um indicador ultrapassa o limiar de aviso ou crítico da meta (UC-EMD-06, tarefa emd.alerts).';

ALTER TABLE core_admin_subdivision ADD CONSTRAINT fk_admin_subdivision_ctr_code FOREIGN KEY (sub_ctr_code) REFERENCES core_country (ctr_code);

ALTER TABLE core_attachment ADD CONSTRAINT fk_attachment_origin_dev_id FOREIGN KEY (att_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE core_bank ADD CONSTRAINT fk_bank_ctr_code FOREIGN KEY (bnk_ctr_code) REFERENCES core_country (ctr_code);

ALTER TABLE core_bank_account ADD CONSTRAINT fk_bank_account_cpy_id FOREIGN KEY (bka_cpy_id) REFERENCES core_company (cpy_id);

ALTER TABLE core_bank_account ADD CONSTRAINT fk_bank_account_emp_id FOREIGN KEY (bka_emp_id) REFERENCES fps_employee (emp_id);

ALTER TABLE core_bank_account ADD CONSTRAINT fk_bank_account_bnk_id FOREIGN KEY (bka_bnk_id) REFERENCES core_bank (bnk_id);

ALTER TABLE core_bank_account ADD CONSTRAINT fk_bank_account_cur_code FOREIGN KEY (bka_cur_code) REFERENCES core_currency (cur_code);

ALTER TABLE core_company ADD CONSTRAINT fk_company_ctr_code FOREIGN KEY (cpy_ctr_code) REFERENCES core_country (ctr_code);

ALTER TABLE core_company ADD CONSTRAINT fk_company_sub_code FOREIGN KEY (cpy_sub_code) REFERENCES core_admin_subdivision (sub_code);

ALTER TABLE core_exchange_rate ADD CONSTRAINT fk_exchange_rate_from_cur_code FOREIGN KEY (exr_from_cur_code) REFERENCES core_currency (cur_code);

ALTER TABLE core_exchange_rate ADD CONSTRAINT fk_exchange_rate_to_cur_code FOREIGN KEY (exr_to_cur_code) REFERENCES core_currency (cur_code);

ALTER TABLE core_port ADD CONSTRAINT fk_port_pty_id FOREIGN KEY (por_pty_id) REFERENCES core_port_type (pty_id);

ALTER TABLE core_port ADD CONSTRAINT fk_port_ctr_code FOREIGN KEY (por_ctr_code) REFERENCES core_country (ctr_code);

ALTER TABLE core_port ADD CONSTRAINT fk_port_sub_code FOREIGN KEY (por_sub_code) REFERENCES core_admin_subdivision (sub_code);

ALTER TABLE core_system_parameter ADD CONSTRAINT fk_system_parameter_uom_code FOREIGN KEY (par_uom_code) REFERENCES core_unit_of_measure (uom_code);

ALTER TABLE plt_app_user ADD CONSTRAINT fk_app_user_emp_id FOREIGN KEY (usr_emp_id) REFERENCES fps_employee (emp_id);

ALTER TABLE plt_device ADD CONSTRAINT fk_device_assigned_vsl_id FOREIGN KEY (dev_assigned_vsl_id) REFERENCES fps_vessel (vsl_id);

ALTER TABLE plt_notification ADD CONSTRAINT fk_notification_usr_id FOREIGN KEY (ntf_usr_id) REFERENCES plt_app_user (usr_id);

ALTER TABLE plt_sync_checkpoint ADD CONSTRAINT fk_sync_checkpoint_dev_id FOREIGN KEY (syc_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE plt_sync_inbox ADD CONSTRAINT fk_sync_inbox_dev_id FOREIGN KEY (syi_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE plt_user_role ADD CONSTRAINT fk_user_role_usr_id FOREIGN KEY (urs_usr_id) REFERENCES plt_app_user (usr_id);

ALTER TABLE plt_user_role ADD CONSTRAINT fk_user_role_rol_code FOREIGN KEY (urs_rol_code) REFERENCES plt_app_role (rol_code);

ALTER TABLE plt_user_role ADD CONSTRAINT fk_user_role_vsl_id FOREIGN KEY (urs_vsl_id) REFERENCES fps_vessel (vsl_id);

ALTER TABLE plt_user_credential ADD CONSTRAINT fk_user_credential_usr_id FOREIGN KEY (ucr_usr_id) REFERENCES plt_app_user (usr_id);

ALTER TABLE plt_device_approval ADD CONSTRAINT fk_device_approval_dev_id FOREIGN KEY (dap_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fps_company_operator ADD CONSTRAINT fk_company_operator_cpy_id FOREIGN KEY (cop_cpy_id) REFERENCES core_company (cpy_id);

ALTER TABLE fps_company_owner ADD CONSTRAINT fk_company_owner_cpy_id FOREIGN KEY (cow_cpy_id) REFERENCES core_company (cpy_id);

ALTER TABLE fps_company_partner ADD CONSTRAINT fk_company_partner_cpy_id FOREIGN KEY (cpp_cpy_id) REFERENCES core_company (cpy_id);

ALTER TABLE fps_company_partner ADD CONSTRAINT fk_company_partner_default_bka_id FOREIGN KEY (cpp_default_bka_id) REFERENCES core_bank_account (bka_id);

ALTER TABLE fps_events_type_info ADD CONSTRAINT fk_events_type_info_vet_id FOREIGN KEY (eti_vet_id) REFERENCES fps_vessel_events_type (vet_id);

ALTER TABLE fps_vessel ADD CONSTRAINT fk_vessel_registry_por_id FOREIGN KEY (vsl_registry_por_id) REFERENCES core_port (por_id);

ALTER TABLE fps_vessel ADD CONSTRAINT fk_vessel_flag_ctr_code FOREIGN KEY (vsl_flag_ctr_code) REFERENCES core_country (ctr_code);

ALTER TABLE fps_vessel ADD CONSTRAINT fk_vessel_vst_id FOREIGN KEY (vsl_vst_id) REFERENCES fps_vessel_type (vst_id);

ALTER TABLE fps_vessel ADD CONSTRAINT fk_vessel_main_fgt_id FOREIGN KEY (vsl_main_fgt_id) REFERENCES fps_fishing_gear_type (fgt_id);

ALTER TABLE fps_vessel ADD CONSTRAINT fk_vessel_ven_id FOREIGN KEY (vsl_ven_id) REFERENCES fps_vessel_engine_type (ven_id);

ALTER TABLE fps_vessel ADD CONSTRAINT fk_vessel_cow_id FOREIGN KEY (vsl_cow_id) REFERENCES fps_company_owner (cow_id);

ALTER TABLE fps_vessel ADD CONSTRAINT fk_vessel_cop_id FOREIGN KEY (vsl_cop_id) REFERENCES fps_company_operator (cop_id);

ALTER TABLE fps_vessel ADD CONSTRAINT fk_vessel_cost_cur_code FOREIGN KEY (vsl_cost_cur_code) REFERENCES core_currency (cur_code);

ALTER TABLE fps_vessel ADD CONSTRAINT fk_vessel_vlc_id FOREIGN KEY (vsl_vlc_id) REFERENCES fps_vessel_lifecycle (vlc_id);

ALTER TABLE fps_vessel ADD CONSTRAINT fk_vessel_photo_att_uid FOREIGN KEY (vsl_photo_att_uid) REFERENCES core_attachment (att_uid);

ALTER TABLE fps_vessel_certificate ADD CONSTRAINT fk_vessel_certificate_vsl_id FOREIGN KEY (vce_vsl_id) REFERENCES fps_vessel (vsl_id);

ALTER TABLE fps_vessel_certificate ADD CONSTRAINT fk_vessel_certificate_cet_id FOREIGN KEY (vce_cet_id) REFERENCES fps_certificate_type (cet_id);

ALTER TABLE fps_vessel_certificate ADD CONSTRAINT fk_vessel_certificate_authorized_fgt_id FOREIGN KEY (vce_authorized_fgt_id) REFERENCES fps_fishing_gear_type (fgt_id);

ALTER TABLE fps_vessel_certificate ADD CONSTRAINT fk_vessel_certificate_fee_cur_code FOREIGN KEY (vce_fee_cur_code) REFERENCES core_currency (cur_code);

ALTER TABLE fps_vessel_certificate ADD CONSTRAINT fk_vessel_certificate_document_att_uid FOREIGN KEY (vce_document_att_uid) REFERENCES core_attachment (att_uid);

ALTER TABLE fps_vessel_equipment ADD CONSTRAINT fk_vessel_equipment_vsl_id FOREIGN KEY (veq_vsl_id) REFERENCES fps_vessel (vsl_id);

ALTER TABLE fps_vessel_equipment ADD CONSTRAINT fk_vessel_equipment_vqt_id FOREIGN KEY (veq_vqt_id) REFERENCES fps_vessel_equipment_type (vqt_id);

ALTER TABLE fps_vessel_equipment ADD CONSTRAINT fk_vessel_equipment_fgt_id FOREIGN KEY (veq_fgt_id) REFERENCES fps_fishing_gear_type (fgt_id);

ALTER TABLE fps_vessel_equipment ADD CONSTRAINT fk_vessel_equipment_cur_code FOREIGN KEY (veq_cur_code) REFERENCES core_currency (cur_code);

ALTER TABLE fps_vessel_events ADD CONSTRAINT fk_vessel_events_vsl_id FOREIGN KEY (vse_vsl_id) REFERENCES fps_vessel (vsl_id);

ALTER TABLE fps_vessel_events ADD CONSTRAINT fk_vessel_events_vet_id FOREIGN KEY (vse_vet_id) REFERENCES fps_vessel_events_type (vet_id);

ALTER TABLE fps_vessel_events ADD CONSTRAINT fk_vessel_events_vlc_id FOREIGN KEY (vse_vlc_id) REFERENCES fps_vessel_lifecycle (vlc_id);

ALTER TABLE fps_vessel_events ADD CONSTRAINT fk_vessel_events_cur_code FOREIGN KEY (vse_cur_code) REFERENCES core_currency (cur_code);

ALTER TABLE fps_vessel_events ADD CONSTRAINT fk_vessel_events_fis_uid FOREIGN KEY (vse_fis_uid) REFERENCES fps_fishing (fis_uid);

ALTER TABLE fps_vessel_events ADD CONSTRAINT fk_vessel_events_origin_dev_id FOREIGN KEY (vse_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fps_vessel_events_type ADD CONSTRAINT fk_vessel_events_type_default_vss_id FOREIGN KEY (vet_default_vss_id) REFERENCES fps_vessel_status (vss_id);

ALTER TABLE fps_vessel_lifecycle_change ADD CONSTRAINT fk_vessel_lifecycle_change_vsl_id FOREIGN KEY (vlcc_vsl_id) REFERENCES fps_vessel (vsl_id);

ALTER TABLE fps_vessel_lifecycle_change ADD CONSTRAINT fk_vessel_lifecycle_change_from_vlc_id FOREIGN KEY (vlcc_from_vlc_id) REFERENCES fps_vessel_lifecycle (vlc_id);

ALTER TABLE fps_vessel_lifecycle_change ADD CONSTRAINT fk_vessel_lifecycle_change_to_vlc_id FOREIGN KEY (vlcc_to_vlc_id) REFERENCES fps_vessel_lifecycle (vlc_id);

ALTER TABLE fps_vessel_maintenance_event ADD CONSTRAINT fk_vessel_maintenance_event_vse_uid FOREIGN KEY (vme_vse_uid) REFERENCES fps_vessel_events (vse_uid);

ALTER TABLE fps_vessel_maintenance_event ADD CONSTRAINT fk_vessel_maintenance_event_supplier_cpy_id FOREIGN KEY (vme_supplier_cpy_id) REFERENCES core_company (cpy_id);

ALTER TABLE fps_vessel_maintenance_event ADD CONSTRAINT fk_vessel_maintenance_event_location_por_id FOREIGN KEY (vme_location_por_id) REFERENCES core_port (por_id);

ALTER TABLE fps_vessel_maintenance_event ADD CONSTRAINT fk_vessel_maintenance_event_responsible_emp_id FOREIGN KEY (vme_responsible_emp_id) REFERENCES fps_employee (emp_id);

ALTER TABLE fps_vessel_maintenance_event ADD CONSTRAINT fk_vessel_maintenance_event_origin_dev_id FOREIGN KEY (vme_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fps_vessel_maintenance_event_details ADD CONSTRAINT fk_vessel_maintenance_event_details_vme_id FOREIGN KEY (vmed_vme_id) REFERENCES fps_vessel_maintenance_event (vme_id);

ALTER TABLE fps_vessel_maintenance_event_details ADD CONSTRAINT fk_vessel_maintenance_event_details_veq_id FOREIGN KEY (vmed_veq_id) REFERENCES fps_vessel_equipment (veq_id);

ALTER TABLE fps_vessel_maintenance_event_details ADD CONSTRAINT fk_vessel_maintenance_event_details_uom_code FOREIGN KEY (vmed_uom_code) REFERENCES core_unit_of_measure (uom_code);

ALTER TABLE fps_vessel_maintenance_event_details ADD CONSTRAINT fk_vessel_maintenance_event_details_cur_code FOREIGN KEY (vmed_cur_code) REFERENCES core_currency (cur_code);

ALTER TABLE fps_vessel_maintenance_event_details ADD CONSTRAINT fk_vessel_maintenance_event_details_exp_uid FOREIGN KEY (vmed_exp_uid) REFERENCES ems_expense (exp_uid);

ALTER TABLE fps_vessel_maintenance_event_details ADD CONSTRAINT fk_vessel_maintenance_event_details_origin_dev_id FOREIGN KEY (vmed_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fps_vessel_partners ADD CONSTRAINT fk_vessel_partners_vsl_id FOREIGN KEY (vsp_vsl_id) REFERENCES fps_vessel (vsl_id);

ALTER TABLE fps_vessel_partners ADD CONSTRAINT fk_vessel_partners_cpp_id FOREIGN KEY (vsp_cpp_id) REFERENCES fps_company_partner (cpp_id);

ALTER TABLE fps_vessel_partners ADD CONSTRAINT fk_vessel_partners_capital_cur_code FOREIGN KEY (vsp_capital_cur_code) REFERENCES core_currency (cur_code);

ALTER TABLE fps_vessel_partners_history ADD CONSTRAINT fk_vessel_partners_history_vsl_id FOREIGN KEY (vph_vsl_id) REFERENCES fps_vessel (vsl_id);

ALTER TABLE fps_vessel_partners_history ADD CONSTRAINT fk_vessel_partners_history_cpp_id FOREIGN KEY (vph_cpp_id) REFERENCES fps_company_partner (cpp_id);

ALTER TABLE fps_vessel_partners_history ADD CONSTRAINT fk_vessel_partners_history_cur_code FOREIGN KEY (vph_cur_code) REFERENCES core_currency (cur_code);

ALTER TABLE fps_vessel_partners_history ADD CONSTRAINT fk_vessel_partners_history_counterparty_cpp_id FOREIGN KEY (vph_counterparty_cpp_id) REFERENCES fps_company_partner (cpp_id);

ALTER TABLE fps_vessel_partners_history ADD CONSTRAINT fk_vessel_partners_history_document_att_uid FOREIGN KEY (vph_document_att_uid) REFERENCES core_attachment (att_uid);

ALTER TABLE fps_vessel_status ADD CONSTRAINT fk_vessel_status_vlc_id FOREIGN KEY (vss_vlc_id) REFERENCES fps_vessel_lifecycle (vlc_id);

ALTER TABLE fps_vessel_status_change ADD CONSTRAINT fk_vessel_status_change_vsl_id FOREIGN KEY (vsc_vsl_id) REFERENCES fps_vessel (vsl_id);

ALTER TABLE fps_vessel_status_change ADD CONSTRAINT fk_vessel_status_change_from_vss_id FOREIGN KEY (vsc_from_vss_id) REFERENCES fps_vessel_status (vss_id);

ALTER TABLE fps_vessel_status_change ADD CONSTRAINT fk_vessel_status_change_to_vss_id FOREIGN KEY (vsc_to_vss_id) REFERENCES fps_vessel_status (vss_id);

ALTER TABLE fps_vessel_status_change ADD CONSTRAINT fk_vessel_status_change_vse_uid FOREIGN KEY (vsc_vse_uid) REFERENCES fps_vessel_events (vse_uid);

ALTER TABLE fps_vessel_status_change ADD CONSTRAINT fk_vessel_status_change_origin_dev_id FOREIGN KEY (vsc_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fps_vessel_tanks_details ADD CONSTRAINT fk_vessel_tanks_details_vsl_id FOREIGN KEY (vtd_vsl_id) REFERENCES fps_vessel (vsl_id);

ALTER TABLE fps_employee ADD CONSTRAINT fk_employee_nationality_ctr_code FOREIGN KEY (emp_nationality_ctr_code) REFERENCES core_country (ctr_code);

ALTER TABLE fps_employee ADD CONSTRAINT fk_employee_idt_id FOREIGN KEY (emp_idt_id) REFERENCES core_id_document_type (idt_id);

ALTER TABLE fps_employee ADD CONSTRAINT fk_employee_ept_id FOREIGN KEY (emp_ept_id) REFERENCES fps_employee_type (ept_id);

ALTER TABLE fps_employee ADD CONSTRAINT fk_employee_ejc_id FOREIGN KEY (emp_ejc_id) REFERENCES fps_employee_job_category (ejc_id);

ALTER TABLE fps_employee ADD CONSTRAINT fk_employee_salary_cur_code FOREIGN KEY (emp_salary_cur_code) REFERENCES core_currency (cur_code);

ALTER TABLE fps_employee ADD CONSTRAINT fk_employee_photo_att_uid FOREIGN KEY (emp_photo_att_uid) REFERENCES core_attachment (att_uid);

ALTER TABLE fps_employee_absence ADD CONSTRAINT fk_employee_absence_emp_id FOREIGN KEY (eab_emp_id) REFERENCES fps_employee (emp_id);

ALTER TABLE fps_employee_absence ADD CONSTRAINT fk_employee_absence_origin_dev_id FOREIGN KEY (eab_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fps_boats ADD CONSTRAINT fk_boats_owner_cpy_id FOREIGN KEY (bts_owner_cpy_id) REFERENCES core_company (cpy_id);

ALTER TABLE fps_climate_info ADD CONSTRAINT fk_climate_info_fia_id FOREIGN KEY (cli_fia_id) REFERENCES fps_fishing_area (fia_id);

ALTER TABLE fps_fish ADD CONSTRAINT fk_fish_fsf_id FOREIGN KEY (fsh_fsf_id) REFERENCES fps_fish_family (fsf_id);

ALTER TABLE fps_fishing ADD CONSTRAINT fk_fishing_vsl_id FOREIGN KEY (fis_vsl_id) REFERENCES fps_vessel (vsl_id);

ALTER TABLE fps_fishing ADD CONSTRAINT fk_fishing_departure_por_id FOREIGN KEY (fis_departure_por_id) REFERENCES core_port (por_id);

ALTER TABLE fps_fishing ADD CONSTRAINT fk_fishing_planned_fia_id FOREIGN KEY (fis_planned_fia_id) REFERENCES fps_fishing_area (fia_id);

ALTER TABLE fps_fishing ADD CONSTRAINT fk_fishing_target_fsh_id FOREIGN KEY (fis_target_fsh_id) REFERENCES fps_fish (fsh_id);

ALTER TABLE fps_fishing ADD CONSTRAINT fk_fishing_master_emp_id FOREIGN KEY (fis_master_emp_id) REFERENCES fps_employee (emp_id);

ALTER TABLE fps_fishing ADD CONSTRAINT fk_fishing_origin_dev_id FOREIGN KEY (fis_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fps_fishing_area ADD CONSTRAINT fk_fishing_area_base_por_id FOREIGN KEY (fia_base_por_id) REFERENCES core_port (por_id);

ALTER TABLE fps_fishing_crew ADD CONSTRAINT fk_fishing_crew_fis_uid FOREIGN KEY (fsc_fis_uid) REFERENCES fps_fishing (fis_uid);

ALTER TABLE fps_fishing_crew ADD CONSTRAINT fk_fishing_crew_emp_id FOREIGN KEY (fsc_emp_id) REFERENCES fps_employee (emp_id);

ALTER TABLE fps_fishing_crew ADD CONSTRAINT fk_fishing_crew_ejc_id FOREIGN KEY (fsc_ejc_id) REFERENCES fps_employee_job_category (ejc_id);

ALTER TABLE fps_fishing_crew ADD CONSTRAINT fk_fishing_crew_origin_dev_id FOREIGN KEY (fsc_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fps_fishing_details ADD CONSTRAINT fk_fishing_details_fis_uid FOREIGN KEY (fsd_fis_uid) REFERENCES fps_fishing (fis_uid);

ALTER TABLE fps_fishing_details ADD CONSTRAINT fk_fishing_details_origin_dev_id FOREIGN KEY (fsd_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fps_fishing_operation ADD CONSTRAINT fk_fishing_operation_fis_uid FOREIGN KEY (fop_fis_uid) REFERENCES fps_fishing (fis_uid);

ALTER TABLE fps_fishing_operation ADD CONSTRAINT fk_fishing_operation_fgt_id FOREIGN KEY (fop_fgt_id) REFERENCES fps_fishing_gear_type (fgt_id);

ALTER TABLE fps_fishing_operation ADD CONSTRAINT fk_fishing_operation_fia_id FOREIGN KEY (fop_fia_id) REFERENCES fps_fishing_area (fia_id);

ALTER TABLE fps_fishing_operation ADD CONSTRAINT fk_fishing_operation_main_fsh_id FOREIGN KEY (fop_main_fsh_id) REFERENCES fps_fish (fsh_id);

ALTER TABLE fps_fishing_operation ADD CONSTRAINT fk_fishing_operation_origin_dev_id FOREIGN KEY (fop_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fps_fishing_production_allocations ADD CONSTRAINT fk_fishing_production_allocations_fis_uid FOREIGN KEY (fpa_fis_uid) REFERENCES fps_fishing (fis_uid);

ALTER TABLE fps_fishing_production_allocations ADD CONSTRAINT fk_fishing_production_allocations_fsb_uid FOREIGN KEY (fpa_fsb_uid) REFERENCES fps_fishing_support_boats (fsb_uid);

ALTER TABLE fps_fishing_production_allocations ADD CONSTRAINT fk_fishing_production_allocations_emp_id FOREIGN KEY (fpa_emp_id) REFERENCES fps_employee (emp_id);

ALTER TABLE fps_fishing_production_allocations ADD CONSTRAINT fk_fishing_production_allocations_fsh_id FOREIGN KEY (fpa_fsh_id) REFERENCES fps_fish (fsh_id);

ALTER TABLE fps_fishing_production_allocations ADD CONSTRAINT fk_fishing_production_allocations_origin_dev_id FOREIGN KEY (fpa_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fps_fishing_support_boats ADD CONSTRAINT fk_fishing_support_boats_fis_uid FOREIGN KEY (fsb_fis_uid) REFERENCES fps_fishing (fis_uid);

ALTER TABLE fps_fishing_support_boats ADD CONSTRAINT fk_fishing_support_boats_bts_id FOREIGN KEY (fsb_bts_id) REFERENCES fps_boats (bts_id);

ALTER TABLE fps_fishing_support_boats ADD CONSTRAINT fk_fishing_support_boats_cur_code FOREIGN KEY (fsb_cur_code) REFERENCES core_currency (cur_code);

ALTER TABLE fps_fishing_support_boats ADD CONSTRAINT fk_fishing_support_boats_origin_dev_id FOREIGN KEY (fsb_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fps_fishing_tanks_volumes ADD CONSTRAINT fk_fishing_tanks_volumes_fis_uid FOREIGN KEY (ftv_fis_uid) REFERENCES fps_fishing (fis_uid);

ALTER TABLE fps_fishing_tanks_volumes ADD CONSTRAINT fk_fishing_tanks_volumes_vtd_id FOREIGN KEY (ftv_vtd_id) REFERENCES fps_vessel_tanks_details (vtd_id);

ALTER TABLE fps_fishing_tanks_volumes ADD CONSTRAINT fk_fishing_tanks_volumes_fsh_id FOREIGN KEY (ftv_fsh_id) REFERENCES fps_fish (fsh_id);

ALTER TABLE fps_fishing_tanks_volumes ADD CONSTRAINT fk_fishing_tanks_volumes_origin_dev_id FOREIGN KEY (ftv_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fps_fishing_visitor ADD CONSTRAINT fk_fishing_visitor_fis_uid FOREIGN KEY (fsv_fis_uid) REFERENCES fps_fishing (fis_uid);

ALTER TABLE fps_fishing_visitor ADD CONSTRAINT fk_fishing_visitor_idt_id FOREIGN KEY (fsv_idt_id) REFERENCES core_id_document_type (idt_id);

ALTER TABLE fps_fishing_visitor ADD CONSTRAINT fk_fishing_visitor_origin_dev_id FOREIGN KEY (fsv_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fps_sea_currents_info ADD CONSTRAINT fk_sea_currents_info_fia_id FOREIGN KEY (sci_fia_id) REFERENCES fps_fishing_area (fia_id);

ALTER TABLE fps_sea_tides_info ADD CONSTRAINT fk_sea_tides_info_por_id FOREIGN KEY (sti_por_id) REFERENCES core_port (por_id);

ALTER TABLE fps_vessel_position ADD CONSTRAINT fk_vessel_position_vsl_id FOREIGN KEY (vpo_vsl_id) REFERENCES fps_vessel (vsl_id);

ALTER TABLE fps_vessel_position ADD CONSTRAINT fk_vessel_position_fis_uid FOREIGN KEY (vpo_fis_uid) REFERENCES fps_fishing (fis_uid);

ALTER TABLE fps_fishing_departure ADD CONSTRAINT fk_fishing_departure_fis_uid FOREIGN KEY (fdp_fis_uid) REFERENCES fps_fishing (fis_uid);

ALTER TABLE fps_fishing_departure ADD CONSTRAINT fk_fishing_departure_departure_por_id FOREIGN KEY (fdp_departure_por_id) REFERENCES core_port (por_id);

ALTER TABLE fps_fishing_departure ADD CONSTRAINT fk_fishing_departure_master_emp_id FOREIGN KEY (fdp_master_emp_id) REFERENCES fps_employee (emp_id);

ALTER TABLE fps_fishing_departure ADD CONSTRAINT fk_fishing_departure_origin_dev_id FOREIGN KEY (fdp_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fps_departure_attendance ADD CONSTRAINT fk_departure_attendance_fdp_uid FOREIGN KEY (dat_fdp_uid) REFERENCES fps_fishing_departure (fdp_uid);

ALTER TABLE fps_departure_attendance ADD CONSTRAINT fk_departure_attendance_emp_id FOREIGN KEY (dat_emp_id) REFERENCES fps_employee (emp_id);

ALTER TABLE fps_departure_attendance ADD CONSTRAINT fk_departure_attendance_ejc_id FOREIGN KEY (dat_ejc_id) REFERENCES fps_employee_job_category (ejc_id);

ALTER TABLE fps_departure_attendance ADD CONSTRAINT fk_departure_attendance_origin_dev_id FOREIGN KEY (dat_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fps_fishing_completion ADD CONSTRAINT fk_fishing_completion_fis_uid FOREIGN KEY (fcm_fis_uid) REFERENCES fps_fishing (fis_uid);

ALTER TABLE fps_fishing_completion ADD CONSTRAINT fk_fishing_completion_landing_por_id FOREIGN KEY (fcm_landing_por_id) REFERENCES core_port (por_id);

ALTER TABLE fps_fishing_completion ADD CONSTRAINT fk_fishing_completion_origin_dev_id FOREIGN KEY (fcm_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fps_fishing_cancellation ADD CONSTRAINT fk_fishing_cancellation_fis_uid FOREIGN KEY (fcn_fis_uid) REFERENCES fps_fishing (fis_uid);

ALTER TABLE fps_fishing_cancellation ADD CONSTRAINT fk_fishing_cancellation_origin_dev_id FOREIGN KEY (fcn_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fss_buyer ADD CONSTRAINT fk_buyer_idt_id FOREIGN KEY (buy_idt_id) REFERENCES core_id_document_type (idt_id);

ALTER TABLE fss_buyer ADD CONSTRAINT fk_buyer_cpy_id FOREIGN KEY (buy_cpy_id) REFERENCES core_company (cpy_id);

ALTER TABLE fss_buyer ADD CONSTRAINT fk_buyer_sub_code FOREIGN KEY (buy_sub_code) REFERENCES core_admin_subdivision (sub_code);

ALTER TABLE fss_buyer ADD CONSTRAINT fk_buyer_photo_att_uid FOREIGN KEY (buy_photo_att_uid) REFERENCES core_attachment (att_uid);

ALTER TABLE fss_buyer ADD CONSTRAINT fk_buyer_origin_dev_id FOREIGN KEY (buy_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fss_invoice_series ADD CONSTRAINT fk_invoice_series_dev_id FOREIGN KEY (ser_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fss_payment ADD CONSTRAINT fk_payment_buy_uid FOREIGN KEY (pay_buy_uid) REFERENCES fss_buyer (buy_uid);

ALTER TABLE fss_payment ADD CONSTRAINT fk_payment_receipt_sdc_uid FOREIGN KEY (pay_receipt_sdc_uid) REFERENCES fss_sales_document (sdc_uid);

ALTER TABLE fss_payment ADD CONSTRAINT fk_payment_cur_code FOREIGN KEY (pay_cur_code) REFERENCES core_currency (cur_code);

ALTER TABLE fss_payment ADD CONSTRAINT fk_payment_pmt_id FOREIGN KEY (pay_pmt_id) REFERENCES fss_payment_method (pmt_id);

ALTER TABLE fss_payment ADD CONSTRAINT fk_payment_bka_id FOREIGN KEY (pay_bka_id) REFERENCES core_bank_account (bka_id);

ALTER TABLE fss_payment ADD CONSTRAINT fk_payment_css_uid FOREIGN KEY (pay_css_uid) REFERENCES fss_cash_session (css_uid);

ALTER TABLE fss_payment ADD CONSTRAINT fk_payment_origin_dev_id FOREIGN KEY (pay_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fss_payment_allocation ADD CONSTRAINT fk_payment_allocation_pay_uid FOREIGN KEY (pal_pay_uid) REFERENCES fss_payment (pay_uid);

ALTER TABLE fss_payment_allocation ADD CONSTRAINT fk_payment_allocation_sdc_uid FOREIGN KEY (pal_sdc_uid) REFERENCES fss_sales_document (sdc_uid);

ALTER TABLE fss_payment_allocation ADD CONSTRAINT fk_payment_allocation_origin_dev_id FOREIGN KEY (pal_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fss_product ADD CONSTRAINT fk_product_fsh_id FOREIGN KEY (prd_fsh_id) REFERENCES fps_fish (fsh_id);

ALTER TABLE fss_product ADD CONSTRAINT fk_product_uom_code FOREIGN KEY (prd_uom_code) REFERENCES core_unit_of_measure (uom_code);

ALTER TABLE fss_product ADD CONSTRAINT fk_product_txr_id FOREIGN KEY (prd_txr_id) REFERENCES fss_tax_rate (txr_id);

ALTER TABLE fss_product ADD CONSTRAINT fk_product_txe_code FOREIGN KEY (prd_txe_code) REFERENCES fss_tax_exemption_reason (txe_code);

ALTER TABLE fss_product ADD CONSTRAINT fk_product_photo_att_uid FOREIGN KEY (prd_photo_att_uid) REFERENCES core_attachment (att_uid);

ALTER TABLE fss_product_price ADD CONSTRAINT fk_product_price_prd_id FOREIGN KEY (prc_prd_id) REFERENCES fss_product (prd_id);

ALTER TABLE fss_product_price ADD CONSTRAINT fk_product_price_cur_code FOREIGN KEY (prc_cur_code) REFERENCES core_currency (cur_code);

ALTER TABLE fss_product_price ADD CONSTRAINT fk_product_price_lnd_uid FOREIGN KEY (prc_lnd_uid) REFERENCES fss_landing (lnd_uid);

ALTER TABLE fss_product_price ADD CONSTRAINT fk_product_price_origin_dev_id FOREIGN KEY (prc_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fss_sales_document ADD CONSTRAINT fk_sales_document_buy_uid FOREIGN KEY (sdc_buy_uid) REFERENCES fss_buyer (buy_uid);

ALTER TABLE fss_sales_document ADD CONSTRAINT fk_sales_document_lnd_uid FOREIGN KEY (sdc_lnd_uid) REFERENCES fss_landing (lnd_uid);

ALTER TABLE fss_sales_document ADD CONSTRAINT fk_sales_document_fis_uid FOREIGN KEY (sdc_fis_uid) REFERENCES fps_fishing (fis_uid);

ALTER TABLE fss_sales_document ADD CONSTRAINT fk_sales_document_cur_code FOREIGN KEY (sdc_cur_code) REFERENCES core_currency (cur_code);

ALTER TABLE fss_sales_document ADD CONSTRAINT fk_sales_document_reference_sdc_uid FOREIGN KEY (sdc_reference_sdc_uid) REFERENCES fss_sales_document (sdc_uid);

ALTER TABLE fss_sales_document ADD CONSTRAINT fk_sales_document_operator_usr_id FOREIGN KEY (sdc_operator_usr_id) REFERENCES plt_app_user (usr_id);

ALTER TABLE fss_sales_document ADD CONSTRAINT fk_sales_document_origin_dev_id FOREIGN KEY (sdc_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fss_sales_document_line ADD CONSTRAINT fk_sales_document_line_sdc_uid FOREIGN KEY (sdl_sdc_uid) REFERENCES fss_sales_document (sdc_uid);

ALTER TABLE fss_sales_document_line ADD CONSTRAINT fk_sales_document_line_prd_id FOREIGN KEY (sdl_prd_id) REFERENCES fss_product (prd_id);

ALTER TABLE fss_sales_document_line ADD CONSTRAINT fk_sales_document_line_uom_code FOREIGN KEY (sdl_uom_code) REFERENCES core_unit_of_measure (uom_code);

ALTER TABLE fss_sales_document_line ADD CONSTRAINT fk_sales_document_line_txr_id FOREIGN KEY (sdl_txr_id) REFERENCES fss_tax_rate (txr_id);

ALTER TABLE fss_sales_document_line ADD CONSTRAINT fk_sales_document_line_txe_code FOREIGN KEY (sdl_txe_code) REFERENCES fss_tax_exemption_reason (txe_code);

ALTER TABLE fss_sales_document_line ADD CONSTRAINT fk_sales_document_line_reference_sdl_uid FOREIGN KEY (sdl_reference_sdl_uid) REFERENCES fss_sales_document_line (sdl_uid);

ALTER TABLE fss_sales_document_line ADD CONSTRAINT fk_sales_document_line_price_approved_by FOREIGN KEY (sdl_price_approved_by) REFERENCES plt_app_user (usr_id);

ALTER TABLE fss_sales_document_line ADD CONSTRAINT fk_sales_document_line_origin_dev_id FOREIGN KEY (sdl_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fss_landing ADD CONSTRAINT fk_landing_fis_uid FOREIGN KEY (lnd_fis_uid) REFERENCES fps_fishing (fis_uid);

ALTER TABLE fss_landing ADD CONSTRAINT fk_landing_vsl_id FOREIGN KEY (lnd_vsl_id) REFERENCES fps_vessel (vsl_id);

ALTER TABLE fss_landing ADD CONSTRAINT fk_landing_por_id FOREIGN KEY (lnd_por_id) REFERENCES core_port (por_id);

ALTER TABLE fss_landing ADD CONSTRAINT fk_landing_origin_dev_id FOREIGN KEY (lnd_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fss_landing_item ADD CONSTRAINT fk_landing_item_lnd_uid FOREIGN KEY (lni_lnd_uid) REFERENCES fss_landing (lnd_uid);

ALTER TABLE fss_landing_item ADD CONSTRAINT fk_landing_item_prd_id FOREIGN KEY (lni_prd_id) REFERENCES fss_product (prd_id);

ALTER TABLE fss_landing_item ADD CONSTRAINT fk_landing_item_origin_dev_id FOREIGN KEY (lni_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fss_cash_movement ADD CONSTRAINT fk_cash_movement_css_uid FOREIGN KEY (csm_css_uid) REFERENCES fss_cash_session (css_uid);

ALTER TABLE fss_cash_movement ADD CONSTRAINT fk_cash_movement_exp_uid FOREIGN KEY (csm_exp_uid) REFERENCES ems_expense (exp_uid);

ALTER TABLE fss_cash_movement ADD CONSTRAINT fk_cash_movement_origin_dev_id FOREIGN KEY (csm_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fss_cash_session ADD CONSTRAINT fk_cash_session_dev_id FOREIGN KEY (css_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fss_cash_session ADD CONSTRAINT fk_cash_session_operator_usr_id FOREIGN KEY (css_operator_usr_id) REFERENCES plt_app_user (usr_id);

ALTER TABLE fss_cash_session ADD CONSTRAINT fk_cash_session_lnd_uid FOREIGN KEY (css_lnd_uid) REFERENCES fss_landing (lnd_uid);

ALTER TABLE fss_cash_session ADD CONSTRAINT fk_cash_session_verified_by FOREIGN KEY (css_verified_by) REFERENCES plt_app_user (usr_id);

ALTER TABLE fss_cash_session ADD CONSTRAINT fk_cash_session_origin_dev_id FOREIGN KEY (css_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fss_agt_submission_document ADD CONSTRAINT fk_agt_submission_document_ags_uid FOREIGN KEY (agd_ags_uid) REFERENCES fss_agt_submission (ags_uid);

ALTER TABLE fss_agt_submission_document ADD CONSTRAINT fk_agt_submission_document_sdc_uid FOREIGN KEY (agd_sdc_uid) REFERENCES fss_sales_document (sdc_uid);

ALTER TABLE fss_saft_export ADD CONSTRAINT fk_saft_export_file_att_uid FOREIGN KEY (sfx_file_att_uid) REFERENCES core_attachment (att_uid);

ALTER TABLE fss_buyer_credit ADD CONSTRAINT fk_buyer_credit_buy_uid FOREIGN KEY (bcr_buy_uid) REFERENCES fss_buyer (buy_uid);

ALTER TABLE fss_buyer_credit ADD CONSTRAINT fk_buyer_credit_origin_dev_id FOREIGN KEY (bcr_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fss_lot_closure ADD CONSTRAINT fk_lot_closure_lnd_uid FOREIGN KEY (lcl_lnd_uid) REFERENCES fss_landing (lnd_uid);

ALTER TABLE fss_lot_closure ADD CONSTRAINT fk_lot_closure_origin_dev_id FOREIGN KEY (lcl_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fss_lot_closure_item ADD CONSTRAINT fk_lot_closure_item_lnd_uid FOREIGN KEY (lci_lnd_uid) REFERENCES fss_landing (lnd_uid);

ALTER TABLE fss_lot_closure_item ADD CONSTRAINT fk_lot_closure_item_prd_id FOREIGN KEY (lci_prd_id) REFERENCES fss_product (prd_id);

ALTER TABLE fss_lot_closure_item ADD CONSTRAINT fk_lot_closure_item_emp_id FOREIGN KEY (lci_emp_id) REFERENCES fps_employee (emp_id);

ALTER TABLE fss_lot_closure_item ADD CONSTRAINT fk_lot_closure_item_fsb_uid FOREIGN KEY (lci_fsb_uid) REFERENCES fps_fishing_support_boats (fsb_uid);

ALTER TABLE fss_lot_closure_item ADD CONSTRAINT fk_lot_closure_item_origin_dev_id FOREIGN KEY (lci_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fss_lot_reconciliation ADD CONSTRAINT fk_lot_reconciliation_lnd_uid FOREIGN KEY (lrc_lnd_uid) REFERENCES fss_landing (lnd_uid);

ALTER TABLE fss_lot_reconciliation ADD CONSTRAINT fk_lot_reconciliation_fis_uid FOREIGN KEY (lrc_fis_uid) REFERENCES fps_fishing (fis_uid);

ALTER TABLE fss_document_certification ADD CONSTRAINT fk_document_certification_sdc_uid FOREIGN KEY (dce_sdc_uid) REFERENCES fss_sales_document (sdc_uid);

ALTER TABLE fss_document_certification ADD CONSTRAINT fk_document_certification_ser_id FOREIGN KEY (dce_ser_id) REFERENCES fss_invoice_series (ser_id);

ALTER TABLE fss_document_certification ADD CONSTRAINT fk_document_certification_previous_sdc_uid FOREIGN KEY (dce_previous_sdc_uid) REFERENCES fss_sales_document (sdc_uid);

ALTER TABLE fss_document_certification ADD CONSTRAINT fk_document_certification_origin_dev_id FOREIGN KEY (dce_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE fss_document_cancellation ADD CONSTRAINT fk_document_cancellation_sdc_uid FOREIGN KEY (dca_sdc_uid) REFERENCES fss_sales_document (sdc_uid);

ALTER TABLE fss_print_record ADD CONSTRAINT fk_print_record_sdc_uid FOREIGN KEY (prr_sdc_uid) REFERENCES fss_sales_document (sdc_uid);

ALTER TABLE fss_print_record ADD CONSTRAINT fk_print_record_origin_dev_id FOREIGN KEY (prr_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE ems_approval_rule ADD CONSTRAINT fk_approval_rule_exc_id FOREIGN KEY (apr_exc_id) REFERENCES ems_expense_category (exc_id);

ALTER TABLE ems_approval_rule ADD CONSTRAINT fk_approval_rule_approver_role FOREIGN KEY (apr_approver_role) REFERENCES plt_app_role (rol_code);

ALTER TABLE ems_company_supplier ADD CONSTRAINT fk_company_supplier_cpy_id FOREIGN KEY (csu_cpy_id) REFERENCES core_company (cpy_id);

ALTER TABLE ems_company_supplier ADD CONSTRAINT fk_company_supplier_default_exc_id FOREIGN KEY (csu_default_exc_id) REFERENCES ems_expense_category (exc_id);

ALTER TABLE ems_company_supplier ADD CONSTRAINT fk_company_supplier_default_bka_id FOREIGN KEY (csu_default_bka_id) REFERENCES core_bank_account (bka_id);

ALTER TABLE ems_cost_center ADD CONSTRAINT fk_cost_center_vsl_id FOREIGN KEY (cct_vsl_id) REFERENCES fps_vessel (vsl_id);

ALTER TABLE ems_expense ADD CONSTRAINT fk_expense_exc_id FOREIGN KEY (exp_exc_id) REFERENCES ems_expense_category (exc_id);

ALTER TABLE ems_expense ADD CONSTRAINT fk_expense_cct_id FOREIGN KEY (exp_cct_id) REFERENCES ems_cost_center (cct_id);

ALTER TABLE ems_expense ADD CONSTRAINT fk_expense_vsl_id FOREIGN KEY (exp_vsl_id) REFERENCES fps_vessel (vsl_id);

ALTER TABLE ems_expense ADD CONSTRAINT fk_expense_fis_uid FOREIGN KEY (exp_fis_uid) REFERENCES fps_fishing (fis_uid);

ALTER TABLE ems_expense ADD CONSTRAINT fk_expense_vse_uid FOREIGN KEY (exp_vse_uid) REFERENCES fps_vessel_events (vse_uid);

ALTER TABLE ems_expense ADD CONSTRAINT fk_expense_csu_id FOREIGN KEY (exp_csu_id) REFERENCES ems_company_supplier (csu_id);

ALTER TABLE ems_expense ADD CONSTRAINT fk_expense_uom_code FOREIGN KEY (exp_uom_code) REFERENCES core_unit_of_measure (uom_code);

ALTER TABLE ems_expense ADD CONSTRAINT fk_expense_cur_code FOREIGN KEY (exp_cur_code) REFERENCES core_currency (cur_code);

ALTER TABLE ems_expense ADD CONSTRAINT fk_expense_receipt_att_uid FOREIGN KEY (exp_receipt_att_uid) REFERENCES core_attachment (att_uid);

ALTER TABLE ems_expense ADD CONSTRAINT fk_expense_submitted_by FOREIGN KEY (exp_submitted_by) REFERENCES plt_app_user (usr_id);

ALTER TABLE ems_expense ADD CONSTRAINT fk_expense_recurring_rex_id FOREIGN KEY (exp_recurring_rex_id) REFERENCES ems_recurring_expense (rex_id);

ALTER TABLE ems_expense ADD CONSTRAINT fk_expense_vce_id FOREIGN KEY (exp_vce_id) REFERENCES fps_vessel_certificate (vce_id);

ALTER TABLE ems_expense ADD CONSTRAINT fk_expense_fsb_uid FOREIGN KEY (exp_fsb_uid) REFERENCES fps_fishing_support_boats (fsb_uid);

ALTER TABLE ems_expense ADD CONSTRAINT fk_expense_origin_dev_id FOREIGN KEY (exp_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE ems_expense_approval ADD CONSTRAINT fk_expense_approval_exp_uid FOREIGN KEY (eap_exp_uid) REFERENCES ems_expense (exp_uid);

ALTER TABLE ems_expense_approval ADD CONSTRAINT fk_expense_approval_role FOREIGN KEY (eap_role) REFERENCES plt_app_role (rol_code);

ALTER TABLE ems_expense_approval ADD CONSTRAINT fk_expense_approval_usr_id FOREIGN KEY (eap_usr_id) REFERENCES plt_app_user (usr_id);

ALTER TABLE ems_expense_category ADD CONSTRAINT fk_expense_category_parent_exc_id FOREIGN KEY (exc_parent_exc_id) REFERENCES ems_expense_category (exc_id);

ALTER TABLE ems_expense_payment ADD CONSTRAINT fk_expense_payment_exp_uid FOREIGN KEY (epy_exp_uid) REFERENCES ems_expense (exp_uid);

ALTER TABLE ems_expense_payment ADD CONSTRAINT fk_expense_payment_pmt_id FOREIGN KEY (epy_pmt_id) REFERENCES fss_payment_method (pmt_id);

ALTER TABLE ems_expense_payment ADD CONSTRAINT fk_expense_payment_from_bka_id FOREIGN KEY (epy_from_bka_id) REFERENCES core_bank_account (bka_id);

ALTER TABLE ems_expense_payment ADD CONSTRAINT fk_expense_payment_csm_uid FOREIGN KEY (epy_csm_uid) REFERENCES fss_cash_movement (csm_uid);

ALTER TABLE ems_expense_payment ADD CONSTRAINT fk_expense_payment_paid_by FOREIGN KEY (epy_paid_by) REFERENCES plt_app_user (usr_id);

ALTER TABLE ems_expense_payment ADD CONSTRAINT fk_expense_payment_origin_dev_id FOREIGN KEY (epy_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE ems_recurring_expense ADD CONSTRAINT fk_recurring_expense_exc_id FOREIGN KEY (rex_exc_id) REFERENCES ems_expense_category (exc_id);

ALTER TABLE ems_recurring_expense ADD CONSTRAINT fk_recurring_expense_cct_id FOREIGN KEY (rex_cct_id) REFERENCES ems_cost_center (cct_id);

ALTER TABLE ems_recurring_expense ADD CONSTRAINT fk_recurring_expense_csu_id FOREIGN KEY (rex_csu_id) REFERENCES ems_company_supplier (csu_id);

ALTER TABLE ems_recurring_expense ADD CONSTRAINT fk_recurring_expense_cur_code FOREIGN KEY (rex_cur_code) REFERENCES core_currency (cur_code);

ALTER TABLE ems_recurring_expense ADD CONSTRAINT fk_recurring_expense_vsl_id FOREIGN KEY (rex_vsl_id) REFERENCES fps_vessel (vsl_id);

ALTER TABLE ems_employee_advance ADD CONSTRAINT fk_employee_advance_emp_id FOREIGN KEY (ead_emp_id) REFERENCES fps_employee (emp_id);

ALTER TABLE ems_employee_advance ADD CONSTRAINT fk_employee_advance_csm_uid FOREIGN KEY (ead_csm_uid) REFERENCES fss_cash_movement (csm_uid);

ALTER TABLE ems_employee_advance ADD CONSTRAINT fk_employee_advance_pmt_id FOREIGN KEY (ead_pmt_id) REFERENCES fss_payment_method (pmt_id);

ALTER TABLE ems_employee_advance ADD CONSTRAINT fk_employee_advance_registered_by FOREIGN KEY (ead_registered_by) REFERENCES plt_app_user (usr_id);

ALTER TABLE ems_employee_advance ADD CONSTRAINT fk_employee_advance_origin_dev_id FOREIGN KEY (ead_origin_dev_id) REFERENCES plt_device (dev_id);

ALTER TABLE ems_payroll_item ADD CONSTRAINT fk_payroll_item_pyr_id FOREIGN KEY (pyi_pyr_id) REFERENCES ems_payroll_run (pyr_id);

ALTER TABLE ems_payroll_item ADD CONSTRAINT fk_payroll_item_emp_id FOREIGN KEY (pyi_emp_id) REFERENCES fps_employee (emp_id);

ALTER TABLE ems_payroll_item ADD CONSTRAINT fk_payroll_item_exp_uid FOREIGN KEY (pyi_exp_uid) REFERENCES ems_expense (exp_uid);

ALTER TABLE ems_payroll_run ADD CONSTRAINT fk_payroll_run_fis_uid FOREIGN KEY (pyr_fis_uid) REFERENCES fps_fishing (fis_uid);

ALTER TABLE ems_payroll_run ADD CONSTRAINT fk_payroll_run_approved_by FOREIGN KEY (pyr_approved_by) REFERENCES plt_app_user (usr_id);

ALTER TABLE ems_profit_distribution ADD CONSTRAINT fk_profit_distribution_vsl_id FOREIGN KEY (pds_vsl_id) REFERENCES fps_vessel (vsl_id);

ALTER TABLE ems_profit_distribution ADD CONSTRAINT fk_profit_distribution_approved_by FOREIGN KEY (pds_approved_by) REFERENCES plt_app_user (usr_id);

ALTER TABLE ems_profit_distribution_share ADD CONSTRAINT fk_profit_distribution_share_pds_id FOREIGN KEY (pdh_pds_id) REFERENCES ems_profit_distribution (pds_id);

ALTER TABLE ems_profit_distribution_share ADD CONSTRAINT fk_profit_distribution_share_cpp_id FOREIGN KEY (pdh_cpp_id) REFERENCES fps_company_partner (cpp_id);

ALTER TABLE ems_profit_distribution_share ADD CONSTRAINT fk_profit_distribution_share_bka_id FOREIGN KEY (pdh_bka_id) REFERENCES core_bank_account (bka_id);

ALTER TABLE ems_payroll_advance_deduction ADD CONSTRAINT fk_payroll_advance_deduction_pyi_id FOREIGN KEY (pad_pyi_id) REFERENCES ems_payroll_item (pyi_id);

ALTER TABLE ems_payroll_advance_deduction ADD CONSTRAINT fk_payroll_advance_deduction_ead_uid FOREIGN KEY (pad_ead_uid) REFERENCES ems_employee_advance (ead_uid);

ALTER TABLE ems_supplier_invoice_check ADD CONSTRAINT fk_supplier_invoice_check_exp_uid FOREIGN KEY (sic_exp_uid) REFERENCES ems_expense (exp_uid);

ALTER TABLE emd_dashboard ADD CONSTRAINT fk_dashboard_owner_usr_id FOREIGN KEY (dsh_owner_usr_id) REFERENCES plt_app_user (usr_id);

ALTER TABLE emd_dashboard_widget ADD CONSTRAINT fk_dashboard_widget_dsh_id FOREIGN KEY (dsw_dsh_id) REFERENCES emd_dashboard (dsh_id);

ALTER TABLE emd_dashboard_widget ADD CONSTRAINT fk_dashboard_widget_kpi_code FOREIGN KEY (dsw_kpi_code) REFERENCES emd_kpi_definition (kpi_code);

ALTER TABLE emd_kpi_definition ADD CONSTRAINT fk_kpi_definition_uom_code FOREIGN KEY (kpi_uom_code) REFERENCES core_unit_of_measure (uom_code);

ALTER TABLE emd_kpi_snapshot ADD CONSTRAINT fk_kpi_snapshot_kpi_code FOREIGN KEY (kps_kpi_code) REFERENCES emd_kpi_definition (kpi_code);

ALTER TABLE emd_kpi_snapshot ADD CONSTRAINT fk_kpi_snapshot_vsl_id FOREIGN KEY (kps_vsl_id) REFERENCES fps_vessel (vsl_id);

ALTER TABLE emd_kpi_snapshot ADD CONSTRAINT fk_kpi_snapshot_fsh_id FOREIGN KEY (kps_fsh_id) REFERENCES fps_fish (fsh_id);

ALTER TABLE emd_kpi_target ADD CONSTRAINT fk_kpi_target_kpi_code FOREIGN KEY (kpt_kpi_code) REFERENCES emd_kpi_definition (kpi_code);

ALTER TABLE emd_kpi_target ADD CONSTRAINT fk_kpi_target_vsl_id FOREIGN KEY (kpt_vsl_id) REFERENCES fps_vessel (vsl_id);

ALTER TABLE emd_kpi_alert ADD CONSTRAINT fk_kpi_alert_kpi_code FOREIGN KEY (kal_kpi_code) REFERENCES emd_kpi_definition (kpi_code);

ALTER TABLE emd_kpi_alert ADD CONSTRAINT fk_kpi_alert_kpt_id FOREIGN KEY (kal_kpt_id) REFERENCES emd_kpi_target (kpt_id);

ALTER TABLE emd_kpi_alert ADD CONSTRAINT fk_kpi_alert_vsl_id FOREIGN KEY (kal_vsl_id) REFERENCES fps_vessel (vsl_id);

CREATE INDEX ix_sub_ctr_code ON core_admin_subdivision (sub_ctr_code);

CREATE INDEX ix_att_origin_dev_id ON core_attachment (att_origin_dev_id);

CREATE INDEX ix_att_entity ON core_attachment (att_entity_name, att_entity_key);

CREATE INDEX ix_bnk_ctr_code ON core_bank (bnk_ctr_code);

CREATE INDEX ix_bka_cpy_id ON core_bank_account (bka_cpy_id);

CREATE INDEX ix_bka_emp_id ON core_bank_account (bka_emp_id);

CREATE INDEX ix_bka_bnk_id ON core_bank_account (bka_bnk_id);

CREATE INDEX ix_bka_cur_code ON core_bank_account (bka_cur_code);

CREATE INDEX ix_cpy_ctr_code ON core_company (cpy_ctr_code);

CREATE INDEX ix_cpy_sub_code ON core_company (cpy_sub_code);

CREATE INDEX ix_exr_from_cur_code ON core_exchange_rate (exr_from_cur_code);

CREATE INDEX ix_exr_to_cur_code ON core_exchange_rate (exr_to_cur_code);

CREATE INDEX ix_por_pty_id ON core_port (por_pty_id);

CREATE INDEX ix_por_ctr_code ON core_port (por_ctr_code);

CREATE INDEX ix_por_sub_code ON core_port (por_sub_code);

CREATE INDEX ix_par_uom_code ON core_system_parameter (par_uom_code);

CREATE INDEX ix_usr_emp_id ON plt_app_user (usr_emp_id);

CREATE INDEX ix_aud_entity ON plt_audit_log (aud_entity_name, aud_entity_key);

CREATE INDEX ix_chg_table ON plt_change_log (chg_table_name, chg_id);

CREATE INDEX ix_dev_assigned_vsl_id ON plt_device (dev_assigned_vsl_id);

CREATE INDEX ix_ntf_usr_id ON plt_notification (ntf_usr_id);

CREATE INDEX ix_obx_pending ON plt_outbox_message (obx_occurred_at);

CREATE INDEX ix_syc_dev_id ON plt_sync_checkpoint (syc_dev_id);

CREATE INDEX ix_syi_dev_id ON plt_sync_inbox (syi_dev_id);

CREATE INDEX ix_urs_usr_id ON plt_user_role (urs_usr_id);

CREATE INDEX ix_urs_rol_code ON plt_user_role (urs_rol_code);

CREATE INDEX ix_urs_vsl_id ON plt_user_role (urs_vsl_id);

CREATE INDEX ix_ucr_usr_id ON plt_user_credential (ucr_usr_id);

CREATE INDEX ix_dap_dev_id ON plt_device_approval (dap_dev_id);

CREATE INDEX ix_cop_cpy_id ON fps_company_operator (cop_cpy_id);

CREATE INDEX ix_cow_cpy_id ON fps_company_owner (cow_cpy_id);

CREATE INDEX ix_cpp_cpy_id ON fps_company_partner (cpp_cpy_id);

CREATE INDEX ix_cpp_default_bka_id ON fps_company_partner (cpp_default_bka_id);

CREATE INDEX ix_eti_vet_id ON fps_events_type_info (eti_vet_id);

CREATE INDEX ix_vsl_registry_por_id ON fps_vessel (vsl_registry_por_id);

CREATE INDEX ix_vsl_flag_ctr_code ON fps_vessel (vsl_flag_ctr_code);

CREATE INDEX ix_vsl_vst_id ON fps_vessel (vsl_vst_id);

CREATE INDEX ix_vsl_main_fgt_id ON fps_vessel (vsl_main_fgt_id);

CREATE INDEX ix_vsl_ven_id ON fps_vessel (vsl_ven_id);

CREATE INDEX ix_vsl_cow_id ON fps_vessel (vsl_cow_id);

CREATE INDEX ix_vsl_cop_id ON fps_vessel (vsl_cop_id);

CREATE INDEX ix_vsl_cost_cur_code ON fps_vessel (vsl_cost_cur_code);

CREATE INDEX ix_vsl_vlc_id ON fps_vessel (vsl_vlc_id);

CREATE INDEX ix_vsl_photo_att_uid ON fps_vessel (vsl_photo_att_uid);

CREATE INDEX ix_vce_vsl_id ON fps_vessel_certificate (vce_vsl_id);

CREATE INDEX ix_vce_cet_id ON fps_vessel_certificate (vce_cet_id);

CREATE INDEX ix_vce_authorized_fgt_id ON fps_vessel_certificate (vce_authorized_fgt_id);

CREATE INDEX ix_vce_fee_cur_code ON fps_vessel_certificate (vce_fee_cur_code);

CREATE INDEX ix_vce_document_att_uid ON fps_vessel_certificate (vce_document_att_uid);

CREATE INDEX ix_veq_vsl_id ON fps_vessel_equipment (veq_vsl_id);

CREATE INDEX ix_veq_vqt_id ON fps_vessel_equipment (veq_vqt_id);

CREATE INDEX ix_veq_fgt_id ON fps_vessel_equipment (veq_fgt_id);

CREATE INDEX ix_veq_cur_code ON fps_vessel_equipment (veq_cur_code);

CREATE INDEX ix_vse_vsl_id ON fps_vessel_events (vse_vsl_id);

CREATE INDEX ix_vse_vet_id ON fps_vessel_events (vse_vet_id);

CREATE INDEX ix_vse_vlc_id ON fps_vessel_events (vse_vlc_id);

CREATE INDEX ix_vse_cur_code ON fps_vessel_events (vse_cur_code);

CREATE INDEX ix_vse_fis_uid ON fps_vessel_events (vse_fis_uid);

CREATE INDEX ix_vse_origin_dev_id ON fps_vessel_events (vse_origin_dev_id);

CREATE INDEX ix_vse_vsl_start ON fps_vessel_events (vse_vsl_id, vse_start_at);

CREATE INDEX ix_vet_default_vss_id ON fps_vessel_events_type (vet_default_vss_id);

CREATE INDEX ix_vlcc_vsl_id ON fps_vessel_lifecycle_change (vlcc_vsl_id);

CREATE INDEX ix_vlcc_from_vlc_id ON fps_vessel_lifecycle_change (vlcc_from_vlc_id);

CREATE INDEX ix_vlcc_to_vlc_id ON fps_vessel_lifecycle_change (vlcc_to_vlc_id);

CREATE INDEX ix_vme_vse_uid ON fps_vessel_maintenance_event (vme_vse_uid);

CREATE INDEX ix_vme_supplier_cpy_id ON fps_vessel_maintenance_event (vme_supplier_cpy_id);

CREATE INDEX ix_vme_location_por_id ON fps_vessel_maintenance_event (vme_location_por_id);

CREATE INDEX ix_vme_responsible_emp_id ON fps_vessel_maintenance_event (vme_responsible_emp_id);

CREATE INDEX ix_vme_origin_dev_id ON fps_vessel_maintenance_event (vme_origin_dev_id);

CREATE INDEX ix_vmed_vme_id ON fps_vessel_maintenance_event_details (vmed_vme_id);

CREATE INDEX ix_vmed_veq_id ON fps_vessel_maintenance_event_details (vmed_veq_id);

CREATE INDEX ix_vmed_uom_code ON fps_vessel_maintenance_event_details (vmed_uom_code);

CREATE INDEX ix_vmed_cur_code ON fps_vessel_maintenance_event_details (vmed_cur_code);

CREATE INDEX ix_vmed_exp_uid ON fps_vessel_maintenance_event_details (vmed_exp_uid);

CREATE INDEX ix_vmed_origin_dev_id ON fps_vessel_maintenance_event_details (vmed_origin_dev_id);

CREATE INDEX ix_vsp_vsl_id ON fps_vessel_partners (vsp_vsl_id);

CREATE INDEX ix_vsp_cpp_id ON fps_vessel_partners (vsp_cpp_id);

CREATE INDEX ix_vsp_capital_cur_code ON fps_vessel_partners (vsp_capital_cur_code);

CREATE UNIQUE INDEX ux_vsp_active_partner ON fps_vessel_partners ((CASE WHEN vsp_is_active = TRUE THEN vsp_vsl_id END), (CASE WHEN vsp_is_active = TRUE THEN vsp_cpp_id END));

CREATE INDEX ix_vph_vsl_id ON fps_vessel_partners_history (vph_vsl_id);

CREATE INDEX ix_vph_cpp_id ON fps_vessel_partners_history (vph_cpp_id);

CREATE INDEX ix_vph_cur_code ON fps_vessel_partners_history (vph_cur_code);

CREATE INDEX ix_vph_counterparty_cpp_id ON fps_vessel_partners_history (vph_counterparty_cpp_id);

CREATE INDEX ix_vph_document_att_uid ON fps_vessel_partners_history (vph_document_att_uid);

CREATE INDEX ix_vss_vlc_id ON fps_vessel_status (vss_vlc_id);

CREATE INDEX ix_vsc_vsl_id ON fps_vessel_status_change (vsc_vsl_id);

CREATE INDEX ix_vsc_from_vss_id ON fps_vessel_status_change (vsc_from_vss_id);

CREATE INDEX ix_vsc_to_vss_id ON fps_vessel_status_change (vsc_to_vss_id);

CREATE INDEX ix_vsc_vse_uid ON fps_vessel_status_change (vsc_vse_uid);

CREATE INDEX ix_vsc_origin_dev_id ON fps_vessel_status_change (vsc_origin_dev_id);

CREATE INDEX ix_vtd_vsl_id ON fps_vessel_tanks_details (vtd_vsl_id);

CREATE INDEX ix_emp_nationality_ctr_code ON fps_employee (emp_nationality_ctr_code);

CREATE INDEX ix_emp_idt_id ON fps_employee (emp_idt_id);

CREATE INDEX ix_emp_ept_id ON fps_employee (emp_ept_id);

CREATE INDEX ix_emp_ejc_id ON fps_employee (emp_ejc_id);

CREATE INDEX ix_emp_salary_cur_code ON fps_employee (emp_salary_cur_code);

CREATE INDEX ix_emp_photo_att_uid ON fps_employee (emp_photo_att_uid);

CREATE INDEX ix_eab_emp_id ON fps_employee_absence (eab_emp_id);

CREATE INDEX ix_eab_origin_dev_id ON fps_employee_absence (eab_origin_dev_id);

CREATE INDEX ix_bts_owner_cpy_id ON fps_boats (bts_owner_cpy_id);

CREATE INDEX ix_cli_fia_id ON fps_climate_info (cli_fia_id);

CREATE INDEX ix_cli_point_time ON fps_climate_info (cli_latitude, cli_longitude, cli_valid_at);

CREATE INDEX ix_fsh_fsf_id ON fps_fish (fsh_fsf_id);

CREATE INDEX ix_fis_vsl_id ON fps_fishing (fis_vsl_id);

CREATE INDEX ix_fis_departure_por_id ON fps_fishing (fis_departure_por_id);

CREATE INDEX ix_fis_planned_fia_id ON fps_fishing (fis_planned_fia_id);

CREATE INDEX ix_fis_target_fsh_id ON fps_fishing (fis_target_fsh_id);

CREATE INDEX ix_fis_master_emp_id ON fps_fishing (fis_master_emp_id);

CREATE INDEX ix_fis_origin_dev_id ON fps_fishing (fis_origin_dev_id);

CREATE INDEX ix_fis_vsl_dep ON fps_fishing (fis_vsl_id, fis_planned_departure_at);

CREATE INDEX ix_fia_base_por_id ON fps_fishing_area (fia_base_por_id);

CREATE INDEX ix_fsc_fis_uid ON fps_fishing_crew (fsc_fis_uid);

CREATE INDEX ix_fsc_emp_id ON fps_fishing_crew (fsc_emp_id);

CREATE INDEX ix_fsc_ejc_id ON fps_fishing_crew (fsc_ejc_id);

CREATE INDEX ix_fsc_origin_dev_id ON fps_fishing_crew (fsc_origin_dev_id);

CREATE INDEX ix_fsd_fis_uid ON fps_fishing_details (fsd_fis_uid);

CREATE INDEX ix_fsd_origin_dev_id ON fps_fishing_details (fsd_origin_dev_id);

CREATE INDEX ix_fop_fis_uid ON fps_fishing_operation (fop_fis_uid);

CREATE INDEX ix_fop_fgt_id ON fps_fishing_operation (fop_fgt_id);

CREATE INDEX ix_fop_fia_id ON fps_fishing_operation (fop_fia_id);

CREATE INDEX ix_fop_main_fsh_id ON fps_fishing_operation (fop_main_fsh_id);

CREATE INDEX ix_fop_origin_dev_id ON fps_fishing_operation (fop_origin_dev_id);

CREATE INDEX ix_fpa_fis_uid ON fps_fishing_production_allocations (fpa_fis_uid);

CREATE INDEX ix_fpa_fsb_uid ON fps_fishing_production_allocations (fpa_fsb_uid);

CREATE INDEX ix_fpa_emp_id ON fps_fishing_production_allocations (fpa_emp_id);

CREATE INDEX ix_fpa_fsh_id ON fps_fishing_production_allocations (fpa_fsh_id);

CREATE INDEX ix_fpa_origin_dev_id ON fps_fishing_production_allocations (fpa_origin_dev_id);

CREATE INDEX ix_fsb_fis_uid ON fps_fishing_support_boats (fsb_fis_uid);

CREATE INDEX ix_fsb_bts_id ON fps_fishing_support_boats (fsb_bts_id);

CREATE INDEX ix_fsb_cur_code ON fps_fishing_support_boats (fsb_cur_code);

CREATE INDEX ix_fsb_origin_dev_id ON fps_fishing_support_boats (fsb_origin_dev_id);

CREATE INDEX ix_ftv_fis_uid ON fps_fishing_tanks_volumes (ftv_fis_uid);

CREATE INDEX ix_ftv_vtd_id ON fps_fishing_tanks_volumes (ftv_vtd_id);

CREATE INDEX ix_ftv_fsh_id ON fps_fishing_tanks_volumes (ftv_fsh_id);

CREATE INDEX ix_ftv_origin_dev_id ON fps_fishing_tanks_volumes (ftv_origin_dev_id);

CREATE INDEX ix_fsv_fis_uid ON fps_fishing_visitor (fsv_fis_uid);

CREATE INDEX ix_fsv_idt_id ON fps_fishing_visitor (fsv_idt_id);

CREATE INDEX ix_fsv_origin_dev_id ON fps_fishing_visitor (fsv_origin_dev_id);

CREATE INDEX ix_sci_fia_id ON fps_sea_currents_info (sci_fia_id);

CREATE INDEX ix_sti_por_id ON fps_sea_tides_info (sti_por_id);

CREATE INDEX ix_vpo_vsl_id ON fps_vessel_position (vpo_vsl_id);

CREATE INDEX ix_vpo_fis_uid ON fps_vessel_position (vpo_fis_uid);

CREATE INDEX ix_vpo_vsl_time ON fps_vessel_position (vpo_vsl_id, vpo_recorded_at);

CREATE INDEX ix_fdp_fis_uid ON fps_fishing_departure (fdp_fis_uid);

CREATE INDEX ix_fdp_departure_por_id ON fps_fishing_departure (fdp_departure_por_id);

CREATE INDEX ix_fdp_master_emp_id ON fps_fishing_departure (fdp_master_emp_id);

CREATE INDEX ix_fdp_origin_dev_id ON fps_fishing_departure (fdp_origin_dev_id);

CREATE INDEX ix_dat_fdp_uid ON fps_departure_attendance (dat_fdp_uid);

CREATE INDEX ix_dat_emp_id ON fps_departure_attendance (dat_emp_id);

CREATE INDEX ix_dat_ejc_id ON fps_departure_attendance (dat_ejc_id);

CREATE INDEX ix_dat_origin_dev_id ON fps_departure_attendance (dat_origin_dev_id);

CREATE INDEX ix_fcm_fis_uid ON fps_fishing_completion (fcm_fis_uid);

CREATE INDEX ix_fcm_landing_por_id ON fps_fishing_completion (fcm_landing_por_id);

CREATE INDEX ix_fcm_origin_dev_id ON fps_fishing_completion (fcm_origin_dev_id);

CREATE INDEX ix_fcn_fis_uid ON fps_fishing_cancellation (fcn_fis_uid);

CREATE INDEX ix_fcn_origin_dev_id ON fps_fishing_cancellation (fcn_origin_dev_id);

CREATE INDEX ix_buy_idt_id ON fss_buyer (buy_idt_id);

CREATE INDEX ix_buy_cpy_id ON fss_buyer (buy_cpy_id);

CREATE INDEX ix_buy_sub_code ON fss_buyer (buy_sub_code);

CREATE INDEX ix_buy_photo_att_uid ON fss_buyer (buy_photo_att_uid);

CREATE INDEX ix_buy_origin_dev_id ON fss_buyer (buy_origin_dev_id);

CREATE INDEX ix_ser_dev_id ON fss_invoice_series (ser_dev_id);

CREATE INDEX ix_pay_buy_uid ON fss_payment (pay_buy_uid);

CREATE INDEX ix_pay_receipt_sdc_uid ON fss_payment (pay_receipt_sdc_uid);

CREATE INDEX ix_pay_cur_code ON fss_payment (pay_cur_code);

CREATE INDEX ix_pay_pmt_id ON fss_payment (pay_pmt_id);

CREATE INDEX ix_pay_bka_id ON fss_payment (pay_bka_id);

CREATE INDEX ix_pay_css_uid ON fss_payment (pay_css_uid);

CREATE INDEX ix_pay_origin_dev_id ON fss_payment (pay_origin_dev_id);

CREATE INDEX ix_pal_pay_uid ON fss_payment_allocation (pal_pay_uid);

CREATE INDEX ix_pal_sdc_uid ON fss_payment_allocation (pal_sdc_uid);

CREATE INDEX ix_pal_origin_dev_id ON fss_payment_allocation (pal_origin_dev_id);

CREATE INDEX ix_prd_fsh_id ON fss_product (prd_fsh_id);

CREATE INDEX ix_prd_uom_code ON fss_product (prd_uom_code);

CREATE INDEX ix_prd_txr_id ON fss_product (prd_txr_id);

CREATE INDEX ix_prd_txe_code ON fss_product (prd_txe_code);

CREATE INDEX ix_prd_photo_att_uid ON fss_product (prd_photo_att_uid);

CREATE INDEX ix_prc_prd_id ON fss_product_price (prc_prd_id);

CREATE INDEX ix_prc_cur_code ON fss_product_price (prc_cur_code);

CREATE INDEX ix_prc_lnd_uid ON fss_product_price (prc_lnd_uid);

CREATE INDEX ix_prc_origin_dev_id ON fss_product_price (prc_origin_dev_id);

CREATE INDEX ix_sdc_buy_uid ON fss_sales_document (sdc_buy_uid);

CREATE INDEX ix_sdc_lnd_uid ON fss_sales_document (sdc_lnd_uid);

CREATE INDEX ix_sdc_fis_uid ON fss_sales_document (sdc_fis_uid);

CREATE INDEX ix_sdc_cur_code ON fss_sales_document (sdc_cur_code);

CREATE INDEX ix_sdc_reference_sdc_uid ON fss_sales_document (sdc_reference_sdc_uid);

CREATE INDEX ix_sdc_operator_usr_id ON fss_sales_document (sdc_operator_usr_id);

CREATE INDEX ix_sdc_origin_dev_id ON fss_sales_document (sdc_origin_dev_id);

CREATE INDEX ix_sdc_buyer_date ON fss_sales_document (sdc_buy_uid, sdc_document_date);

CREATE INDEX ix_sdl_sdc_uid ON fss_sales_document_line (sdl_sdc_uid);

CREATE INDEX ix_sdl_prd_id ON fss_sales_document_line (sdl_prd_id);

CREATE INDEX ix_sdl_uom_code ON fss_sales_document_line (sdl_uom_code);

CREATE INDEX ix_sdl_txr_id ON fss_sales_document_line (sdl_txr_id);

CREATE INDEX ix_sdl_txe_code ON fss_sales_document_line (sdl_txe_code);

CREATE INDEX ix_sdl_reference_sdl_uid ON fss_sales_document_line (sdl_reference_sdl_uid);

CREATE INDEX ix_sdl_price_approved_by ON fss_sales_document_line (sdl_price_approved_by);

CREATE INDEX ix_sdl_origin_dev_id ON fss_sales_document_line (sdl_origin_dev_id);

CREATE INDEX ix_lnd_fis_uid ON fss_landing (lnd_fis_uid);

CREATE INDEX ix_lnd_vsl_id ON fss_landing (lnd_vsl_id);

CREATE INDEX ix_lnd_por_id ON fss_landing (lnd_por_id);

CREATE INDEX ix_lnd_origin_dev_id ON fss_landing (lnd_origin_dev_id);

CREATE INDEX ix_lni_lnd_uid ON fss_landing_item (lni_lnd_uid);

CREATE INDEX ix_lni_prd_id ON fss_landing_item (lni_prd_id);

CREATE INDEX ix_lni_origin_dev_id ON fss_landing_item (lni_origin_dev_id);

CREATE INDEX ix_csm_css_uid ON fss_cash_movement (csm_css_uid);

CREATE INDEX ix_csm_exp_uid ON fss_cash_movement (csm_exp_uid);

CREATE INDEX ix_csm_origin_dev_id ON fss_cash_movement (csm_origin_dev_id);

CREATE INDEX ix_css_dev_id ON fss_cash_session (css_dev_id);

CREATE INDEX ix_css_operator_usr_id ON fss_cash_session (css_operator_usr_id);

CREATE INDEX ix_css_lnd_uid ON fss_cash_session (css_lnd_uid);

CREATE INDEX ix_css_verified_by ON fss_cash_session (css_verified_by);

CREATE INDEX ix_css_origin_dev_id ON fss_cash_session (css_origin_dev_id);

CREATE INDEX ix_agd_ags_uid ON fss_agt_submission_document (agd_ags_uid);

CREATE INDEX ix_agd_sdc_uid ON fss_agt_submission_document (agd_sdc_uid);

CREATE INDEX ix_sfx_file_att_uid ON fss_saft_export (sfx_file_att_uid);

CREATE INDEX ix_bcr_buy_uid ON fss_buyer_credit (bcr_buy_uid);

CREATE INDEX ix_bcr_origin_dev_id ON fss_buyer_credit (bcr_origin_dev_id);

CREATE INDEX ix_lcl_lnd_uid ON fss_lot_closure (lcl_lnd_uid);

CREATE INDEX ix_lcl_origin_dev_id ON fss_lot_closure (lcl_origin_dev_id);

CREATE INDEX ix_lci_lnd_uid ON fss_lot_closure_item (lci_lnd_uid);

CREATE INDEX ix_lci_prd_id ON fss_lot_closure_item (lci_prd_id);

CREATE INDEX ix_lci_emp_id ON fss_lot_closure_item (lci_emp_id);

CREATE INDEX ix_lci_fsb_uid ON fss_lot_closure_item (lci_fsb_uid);

CREATE INDEX ix_lci_origin_dev_id ON fss_lot_closure_item (lci_origin_dev_id);

CREATE INDEX ix_lrc_lnd_uid ON fss_lot_reconciliation (lrc_lnd_uid);

CREATE INDEX ix_lrc_fis_uid ON fss_lot_reconciliation (lrc_fis_uid);

CREATE INDEX ix_dce_sdc_uid ON fss_document_certification (dce_sdc_uid);

CREATE INDEX ix_dce_ser_id ON fss_document_certification (dce_ser_id);

CREATE INDEX ix_dce_previous_sdc_uid ON fss_document_certification (dce_previous_sdc_uid);

CREATE INDEX ix_dce_origin_dev_id ON fss_document_certification (dce_origin_dev_id);

CREATE INDEX ix_dca_sdc_uid ON fss_document_cancellation (dca_sdc_uid);

CREATE INDEX ix_prr_sdc_uid ON fss_print_record (prr_sdc_uid);

CREATE INDEX ix_prr_origin_dev_id ON fss_print_record (prr_origin_dev_id);

CREATE INDEX ix_apr_exc_id ON ems_approval_rule (apr_exc_id);

CREATE INDEX ix_apr_approver_role ON ems_approval_rule (apr_approver_role);

CREATE INDEX ix_csu_cpy_id ON ems_company_supplier (csu_cpy_id);

CREATE INDEX ix_csu_default_exc_id ON ems_company_supplier (csu_default_exc_id);

CREATE INDEX ix_csu_default_bka_id ON ems_company_supplier (csu_default_bka_id);

CREATE INDEX ix_cct_vsl_id ON ems_cost_center (cct_vsl_id);

CREATE INDEX ix_exp_exc_id ON ems_expense (exp_exc_id);

CREATE INDEX ix_exp_cct_id ON ems_expense (exp_cct_id);

CREATE INDEX ix_exp_vsl_id ON ems_expense (exp_vsl_id);

CREATE INDEX ix_exp_fis_uid ON ems_expense (exp_fis_uid);

CREATE INDEX ix_exp_vse_uid ON ems_expense (exp_vse_uid);

CREATE INDEX ix_exp_csu_id ON ems_expense (exp_csu_id);

CREATE INDEX ix_exp_uom_code ON ems_expense (exp_uom_code);

CREATE INDEX ix_exp_cur_code ON ems_expense (exp_cur_code);

CREATE INDEX ix_exp_receipt_att_uid ON ems_expense (exp_receipt_att_uid);

CREATE INDEX ix_exp_submitted_by ON ems_expense (exp_submitted_by);

CREATE INDEX ix_exp_recurring_rex_id ON ems_expense (exp_recurring_rex_id);

CREATE INDEX ix_exp_vce_id ON ems_expense (exp_vce_id);

CREATE INDEX ix_exp_fsb_uid ON ems_expense (exp_fsb_uid);

CREATE INDEX ix_exp_origin_dev_id ON ems_expense (exp_origin_dev_id);

CREATE INDEX ix_exp_fis ON ems_expense (exp_fis_uid);

CREATE UNIQUE INDEX ux_exp_supplier_doc ON ems_expense ((CASE WHEN exp_supplier_doc_no IS NOT NULL AND exp_cancelled_at IS NULL AND exp_is_deleted = FALSE THEN exp_csu_id END), (CASE WHEN exp_supplier_doc_no IS NOT NULL AND exp_cancelled_at IS NULL AND exp_is_deleted = FALSE THEN exp_supplier_doc_no END));

CREATE INDEX ix_exp_date ON ems_expense (exp_expense_date);

CREATE INDEX ix_eap_exp_uid ON ems_expense_approval (eap_exp_uid);

CREATE INDEX ix_eap_role ON ems_expense_approval (eap_role);

CREATE INDEX ix_eap_usr_id ON ems_expense_approval (eap_usr_id);

CREATE INDEX ix_exc_parent_exc_id ON ems_expense_category (exc_parent_exc_id);

CREATE INDEX ix_epy_exp_uid ON ems_expense_payment (epy_exp_uid);

CREATE INDEX ix_epy_pmt_id ON ems_expense_payment (epy_pmt_id);

CREATE INDEX ix_epy_from_bka_id ON ems_expense_payment (epy_from_bka_id);

CREATE INDEX ix_epy_csm_uid ON ems_expense_payment (epy_csm_uid);

CREATE INDEX ix_epy_paid_by ON ems_expense_payment (epy_paid_by);

CREATE INDEX ix_epy_origin_dev_id ON ems_expense_payment (epy_origin_dev_id);

CREATE INDEX ix_rex_exc_id ON ems_recurring_expense (rex_exc_id);

CREATE INDEX ix_rex_cct_id ON ems_recurring_expense (rex_cct_id);

CREATE INDEX ix_rex_csu_id ON ems_recurring_expense (rex_csu_id);

CREATE INDEX ix_rex_cur_code ON ems_recurring_expense (rex_cur_code);

CREATE INDEX ix_rex_vsl_id ON ems_recurring_expense (rex_vsl_id);

CREATE INDEX ix_ead_emp_id ON ems_employee_advance (ead_emp_id);

CREATE INDEX ix_ead_csm_uid ON ems_employee_advance (ead_csm_uid);

CREATE INDEX ix_ead_pmt_id ON ems_employee_advance (ead_pmt_id);

CREATE INDEX ix_ead_registered_by ON ems_employee_advance (ead_registered_by);

CREATE INDEX ix_ead_origin_dev_id ON ems_employee_advance (ead_origin_dev_id);

CREATE INDEX ix_pyi_pyr_id ON ems_payroll_item (pyi_pyr_id);

CREATE INDEX ix_pyi_emp_id ON ems_payroll_item (pyi_emp_id);

CREATE INDEX ix_pyi_exp_uid ON ems_payroll_item (pyi_exp_uid);

CREATE INDEX ix_pyr_fis_uid ON ems_payroll_run (pyr_fis_uid);

CREATE INDEX ix_pyr_approved_by ON ems_payroll_run (pyr_approved_by);

CREATE INDEX ix_pds_vsl_id ON ems_profit_distribution (pds_vsl_id);

CREATE INDEX ix_pds_approved_by ON ems_profit_distribution (pds_approved_by);

CREATE INDEX ix_pdh_pds_id ON ems_profit_distribution_share (pdh_pds_id);

CREATE INDEX ix_pdh_cpp_id ON ems_profit_distribution_share (pdh_cpp_id);

CREATE INDEX ix_pdh_bka_id ON ems_profit_distribution_share (pdh_bka_id);

CREATE INDEX ix_pad_pyi_id ON ems_payroll_advance_deduction (pad_pyi_id);

CREATE INDEX ix_pad_ead_uid ON ems_payroll_advance_deduction (pad_ead_uid);

CREATE INDEX ix_sic_exp_uid ON ems_supplier_invoice_check (sic_exp_uid);

CREATE INDEX ix_dsh_owner_usr_id ON emd_dashboard (dsh_owner_usr_id);

CREATE INDEX ix_dsw_dsh_id ON emd_dashboard_widget (dsw_dsh_id);

CREATE INDEX ix_dsw_kpi_code ON emd_dashboard_widget (dsw_kpi_code);

CREATE INDEX ix_kpi_uom_code ON emd_kpi_definition (kpi_uom_code);

CREATE INDEX ix_kps_kpi_code ON emd_kpi_snapshot (kps_kpi_code);

CREATE INDEX ix_kps_vsl_id ON emd_kpi_snapshot (kps_vsl_id);

CREATE INDEX ix_kps_fsh_id ON emd_kpi_snapshot (kps_fsh_id);

CREATE UNIQUE INDEX ux_kps_key ON emd_kpi_snapshot (kps_kpi_code, kps_snapshot_date, (COALESCE(kps_vsl_id,0)), (COALESCE(kps_fsh_id,0)));

CREATE INDEX ix_kpt_kpi_code ON emd_kpi_target (kpt_kpi_code);

CREATE INDEX ix_kpt_vsl_id ON emd_kpi_target (kpt_vsl_id);

CREATE INDEX ix_kal_kpi_code ON emd_kpi_alert (kal_kpi_code);

CREATE INDEX ix_kal_kpt_id ON emd_kpi_alert (kal_kpt_id);

CREATE INDEX ix_kal_vsl_id ON emd_kpi_alert (kal_vsl_id);

CREATE VIEW plt_vw_device_status AS
SELECT d.dev_id,
       CASE WHEN d.dev_is_active = FALSE THEN 'RETIRED' WHEN a.dap_decision IS NULL THEN 'PENDING' WHEN a.dap_decision = 'APPROVED' THEN 'ACTIVE' ELSE a.dap_decision END AS status,
       a.dap_decided_at AS decided_at, a.dap_decided_by AS decided_by,
       (SELECT max(c.syc_last_sync_at) FROM plt_sync_checkpoint c WHERE c.syc_dev_id = d.dev_id) AS last_sync_at,
       (SELECT c.syc_app_version FROM plt_sync_checkpoint c WHERE c.syc_dev_id = d.dev_id AND c.syc_app_version IS NOT NULL ORDER BY c.syc_last_sync_at DESC LIMIT 1) AS app_version
  FROM plt_device d
  LEFT JOIN plt_device_approval a ON a.dap_id = (SELECT x.dap_id FROM plt_device_approval x WHERE x.dap_dev_id = d.dev_id ORDER BY x.dap_decided_at DESC, x.dap_id DESC LIMIT 1);

CREATE VIEW fps_vw_vessel_status AS
SELECT v.vsl_id, s.vss_id, s.vss_code, s.vss_name_pt, s.vss_allows_fishing, c.vsc_changed_at AS status_since
  FROM fps_vessel v
  JOIN fps_vessel_status_change c ON c.vsc_id = (SELECT c2.vsc_id FROM fps_vessel_status_change c2
                                                  WHERE c2.vsc_vsl_id = v.vsl_id AND c2.vsc_is_deleted = FALSE
                                                  ORDER BY c2.vsc_changed_at DESC, c2.vsc_id DESC LIMIT 1)
  JOIN fps_vessel_status s ON s.vss_id = c.vsc_to_vss_id;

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
 WHERE f.fis_is_deleted = FALSE;

CREATE VIEW fps_vw_fleet_status AS
SELECT v.vsl_id, v.vsl_name, v.vsl_registration_no, s.vss_code, s.vss_name_pt, s.vss_allows_fishing,
       (SELECT min(vc.vce_valid_to) FROM fps_vessel_certificate vc JOIN fps_certificate_type ct ON ct.cet_id = vc.vce_cet_id
         WHERE vc.vce_vsl_id = v.vsl_id AND vc.vce_is_active = TRUE AND ct.cet_required_for_fishing = TRUE AND vc.vce_valid_to >= UTC_DATE()) AS next_required_doc_expiry,
       (SELECT max(e.vse_end_at) FROM fps_vessel_events e JOIN fps_vessel_maintenance_event m ON m.vme_vse_uid = e.vse_uid
         WHERE e.vse_vsl_id = v.vsl_id AND e.vse_status = 'DONE' AND m.vme_maintenance_type = 'PREVENTIVE') AS last_preventive_maintenance,
       (SELECT min(m.vme_next_due_date) FROM fps_vessel_events e JOIN fps_vessel_maintenance_event m ON m.vme_vse_uid = e.vse_uid
         WHERE e.vse_vsl_id = v.vsl_id AND m.vme_next_due_date >= UTC_DATE()) AS next_maintenance_due
  FROM fps_vessel v JOIN fps_vw_vessel_status s ON s.vsl_id = v.vsl_id
 WHERE v.vsl_is_active = TRUE;

CREATE VIEW fps_vw_crew_activity AS
SELECT e.emp_id, e.emp_full_name, CAST(DATE_FORMAT(s.actual_departure_at, '%Y-%m-01') AS DATE) AS month,
       CAST(count(DISTINCT s.fis_uid) AS SIGNED) AS trips,
       round(sum((TIMESTAMPDIFF(MICROSECOND, s.actual_departure_at, s.actual_return_at) / 1000000)) / 3600.0, 1) AS hours_at_sea,
       CAST(sum(FLOOR((TIMESTAMPDIFF(MICROSECOND, s.actual_departure_at, s.actual_return_at) / 1000000) / 86400) + 1) AS SIGNED) AS days_at_sea
  FROM fps_employee e
  JOIN fps_departure_attendance a ON a.dat_emp_id = e.emp_id AND a.dat_present = TRUE AND a.dat_is_deleted = FALSE
  JOIN fps_fishing_departure d ON d.fdp_uid = a.dat_fdp_uid
  JOIN fps_vw_fishing_status s ON s.fis_uid = d.fdp_fis_uid AND s.status = 'COMPLETED'
 GROUP BY e.emp_id, e.emp_full_name, CAST(DATE_FORMAT(s.actual_departure_at, '%Y-%m-01') AS DATE);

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
  LEFT JOIN fss_document_cancellation a ON a.dca_sdc_uid = d.sdc_uid;

CREATE VIEW fss_vw_landing_status AS
SELECT l.lnd_uid,
       CASE WHEN r.lrc_uid IS NOT NULL THEN 'RECONCILED' WHEN c.lcl_uid IS NOT NULL THEN 'CLOSED' ELSE 'OPEN' END AS status,
       c.lcl_closed_at AS closed_at, r.lrc_reconciled_at AS reconciled_at
  FROM fss_landing l
  LEFT JOIN fss_lot_closure c ON c.lcl_uid = (SELECT c2.lcl_uid FROM fss_lot_closure c2 WHERE c2.lcl_lnd_uid = l.lnd_uid AND c2.lcl_reopened_at IS NULL
                                               AND c2.lcl_is_deleted = FALSE ORDER BY c2.lcl_closed_at DESC LIMIT 1)
  LEFT JOIN fss_lot_reconciliation r ON r.lrc_lnd_uid = l.lnd_uid;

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
   AND d.sdc_gross_total - COALESCE(a.paid, 0) - COALESCE(n.credited, 0) > 0;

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
                                               ORDER BY c2.bcr_valid_from DESC, c2.bcr_authorized_at DESC LIMIT 1);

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
 GROUP BY b.buy_uid, b.buy_code, b.buy_full_name, cs.credit_limit;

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
              GROUP BY lci_lnd_uid, lci_prd_id) o ON o.lci_lnd_uid = l.lnd_uid AND o.lci_prd_id = i.lni_prd_id;

CREATE VIEW fss_vw_cash_session_balance AS
SELECT s.css_uid,
       COALESCE((SELECT sum(p.pay_amount) FROM fss_payment p JOIN fss_payment_method m ON m.pmt_id = p.pay_pmt_id
                  WHERE p.pay_css_uid = s.css_uid AND m.pmt_is_cash = TRUE AND p.pay_status <> 'REVERSED'
                    AND (p.pay_receipt_sdc_uid IS NULL OR p.pay_receipt_sdc_uid IN (SELECT x.sdc_uid FROM fss_vw_sales_document_status x WHERE x.doc_status = 'N'))), 0) AS cash_received,
       COALESCE((SELECT sum(m.csm_amount) FROM fss_cash_movement m WHERE m.csm_css_uid = s.css_uid AND m.csm_direction = 'IN' AND m.csm_is_deleted = FALSE), 0) AS cash_in,
       COALESCE((SELECT sum(m.csm_amount) FROM fss_cash_movement m WHERE m.csm_css_uid = s.css_uid AND m.csm_direction = 'OUT' AND m.csm_is_deleted = FALSE), 0) AS cash_out
  FROM fss_cash_session s;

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
 WHERE e.exp_is_deleted = FALSE;

CREATE VIEW ems_vw_expense_cost AS
SELECT e.exp_uid, e.exp_code, s.status AS exp_status, e.exp_expense_date, e.exp_exc_id, e.exp_cct_id, e.exp_vsl_id, e.exp_fis_uid, e.exp_csu_id, e.exp_cost_class,
       e.exp_cur_code, e.exp_gross_amount, e.exp_amount_aoa,
       round(e.exp_tax_amount * e.exp_exchange_rate * CASE WHEN e.exp_supplier_doc_type IN ('FT','FR') THEN COALESCE(s.deductible_tax_pct, 100) ELSE 0 END / 100.0, 2) AS deductible_vat_aoa,
       e.exp_amount_aoa - round(e.exp_tax_amount * e.exp_exchange_rate * CASE WHEN e.exp_supplier_doc_type IN ('FT','FR') THEN COALESCE(s.deductible_tax_pct, 100) ELSE 0 END / 100.0, 2) AS cost_aoa,
       s.paid_amount
  FROM ems_expense e JOIN ems_vw_expense_status s ON s.exp_uid = e.exp_uid;

CREATE VIEW ems_vw_advance_balance AS
SELECT a.ead_uid, a.ead_emp_id, a.ead_amount, COALESCE(d.pad_amount, 0) AS deducted, a.ead_amount - COALESCE(d.pad_amount, 0) AS balance,
       d.pad_pyi_id AS settled_pyi_id
  FROM ems_employee_advance a
  LEFT JOIN ems_payroll_advance_deduction d ON d.pad_ead_uid = a.ead_uid
 WHERE a.ead_is_deleted = FALSE;

CREATE VIEW emd_mv_daily_sales AS
SELECT d.sdc_document_date AS sale_date, l.sdl_prd_id AS prd_id,
       sum(CASE WHEN d.sdc_doc_type = 'NC' THEN -l.sdl_quantity ELSE l.sdl_quantity END) AS quantity,
       sum(CASE WHEN d.sdc_doc_type = 'NC' THEN -l.sdl_line_net_amount ELSE l.sdl_line_net_amount END) AS net_amount,
       sum(CASE WHEN d.sdc_payment_terms = 'CREDIT' THEN l.sdl_line_net_amount END) AS credit_net_amount,
       CAST(count(DISTINCT d.sdc_buy_uid) AS SIGNED) AS buyers
  FROM fss_sales_document d JOIN fss_sales_document_line l ON l.sdl_sdc_uid = d.sdc_uid
  JOIN fss_vw_sales_document_status s ON s.sdc_uid = d.sdc_uid AND s.doc_status = 'N'
 WHERE d.sdc_doc_type IN ('FT','FR','NC')
 GROUP BY d.sdc_document_date, l.sdl_prd_id;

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
  LEFT JOIN catch k ON k.fis_uid = f.fis_uid;
