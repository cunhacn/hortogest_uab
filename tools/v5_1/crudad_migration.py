# HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
# Copyright (c) Carlos Cunha 2026
"""v5.1 — gera as migrações MySQL das bases existentes (v5.0 → v5.1, CRUD/AD) comparando o esquema gerado da v5.0
(argumentos: hortogest_schema.json e hortogest_catalog.json antigos) com o atual (db/out/mysql). Entre a criação das
tabelas novas e a remoção das colunas antigas insere a cópia dos dados (DATA_* abaixo).

    python3 tools/v5_1/crudad_migration.py <schema_v50.json> <catalog_v50.json>
"""
import json, pathlib, re, sys
ROOT = pathlib.Path(__file__).resolve().parents[2]
OUT = ROOT / "db" / "out" / "mysql"
HEADER = "-- HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA\n-- Copyright (c) Carlos Cunha 2026\n"

def parse(statements):
    tables, alters, indexes, views = {}, {}, {}, {}
    for s in statements:
        if m := re.match(r"CREATE TABLE (\w+) \(\n(.*)\n\)", s, re.S):
            cols, cons = {}, {}
            for line in m.group(2).split(",\n"):
                line = line.strip()
                if c := re.match(r"CONSTRAINT (\w+) ", line): cons[c.group(1)] = line
                else: cols[line.split()[0]] = line
            tables[m.group(1)] = dict(stmt=s, cols=cols, cons=cons)
        elif m := re.match(r"ALTER TABLE (\w+) ADD CONSTRAINT (\w+) FOREIGN KEY \((\w+)\) REFERENCES (\w+)", s):
            alters[m.group(2)] = dict(table=m.group(1), col=m.group(3), ref=m.group(4), stmt=s)
        elif m := re.match(r"CREATE (?:UNIQUE )?INDEX (\w+) ON (\w+) \((.*)\)$", s, re.S):
            indexes[m.group(1)] = dict(table=m.group(2), expr=m.group(3), stmt=s)
        elif m := re.match(r"CREATE VIEW (\w+) AS", s):
            views[m.group(1)] = s
    return tables, alters, indexes, views

def migrate(old, new, data_before, data_after=()):
    ot, ofk, oix, ov = parse(old)
    nt, nfk, nix, nv = parse(new)
    out = []
    # 1. vistas antigas (dependem das colunas que vão sair)
    out += [f"DROP VIEW IF EXISTS {v}" for v in reversed(list(ov))]
    # 2. tabelas novas, com as FK e os índices
    created = [t for t in nt if t not in ot]
    out += [nt[t]["stmt"] for t in created]
    out += [f["stmt"] for f in nfk.values() if f["table"] in created]
    out += [i["stmt"] for i in nix.values() if i["table"] in created]
    # 3. colunas novas nas tabelas existentes
    changed = [t for t in nt if t in ot]
    for t in changed:
        prev = None
        for c, line in nt[t]["cols"].items():
            if c not in ot[t]["cols"]:
                # na mesma posição que no esquema novo (a coluna anterior já existe ou acabou de ser acrescentada)
                out.append(f"ALTER TABLE {t} ADD COLUMN {line.rstrip().rstrip(',')} {'AFTER ' + prev if prev else 'FIRST'}")
            prev = c
    # 4. cópia dos dados
    out += data_before
    # 5. restrições, índices e colunas que saem; tabelas removidas
    for t in changed:
        gone = [c for c in ot[t]["cols"] if c not in nt[t]["cols"]]
        for n, f in ofk.items():
            if f["table"] == t and (n not in nfk): out.append(f"ALTER TABLE {t} DROP FOREIGN KEY {n}")
        for n, i in oix.items():
            if i["table"] == t and (n not in nix or nix[n]["stmt"] != i["stmt"]): out.append(f"DROP INDEX {n} ON {t}")
        for n, line in ot[t]["cons"].items():
            if n in nt[t]["cons"] and nt[t]["cons"][n] == line: continue
            if " CHECK " in line: out.append(f"ALTER TABLE {t} DROP CHECK {n}")
            elif " UNIQUE " in line: out.append(f"ALTER TABLE {t} DROP INDEX {n}")
        if gone: out.append(f"ALTER TABLE {t} " + ", ".join(f"DROP COLUMN {c}" for c in gone))
    for t in [t for t in ot if t not in nt]:
        out += [f"ALTER TABLE {f['table']} DROP FOREIGN KEY {n}" for n, f in ofk.items() if f["ref"] == t and f["table"] in nt]
        out.append(f"DROP TABLE {t}")
    # 6. restrições e índices novos nas tabelas existentes
    for t in changed:
        for n, line in nt[t]["cons"].items():
            if n in ot[t]["cons"] and ot[t]["cons"][n] == line: continue
            out.append(f"ALTER TABLE {t} ADD {line}")
    out += [f["stmt"] for n, f in nfk.items() if f["table"] in changed and n not in ofk]
    out += [i["stmt"] for n, i in nix.items() if i["table"] in changed and (n not in oix or oix[n]["stmt"] != i["stmt"])]
    out += data_after
    # 7. vistas novas
    out += list(nv.values())
    return out

# ------------------------------------------------------------------ dados (antes de as colunas antigas saírem)
U = "LOWER(CONCAT_WS('-', HEX(RANDOM_BYTES(4)), HEX(RANDOM_BYTES(2)), CONCAT('7', SUBSTR(HEX(RANDOM_BYTES(2)), 2)), HEX(RANDOM_BYTES(2)), HEX(RANDOM_BYTES(6))))"
NOW = "UTC_TIMESTAMP(6)"
def key(table, prefix):
    """Chaves inteiras: a próxima da tabela de chaves (plt_key_sequence) — avançada no fim pelo número de linhas copiadas."""
    return f"(SELECT COALESCE(MAX({prefix}_id), 0) FROM {table})"
DATA_TENANT = [
 # FPS — partida, presenças, fim e cancelamento a partir da pesca e da escala
 f"""INSERT INTO fps_fishing_departure (fdp_uid, fdp_fis_uid, fdp_actual_departure_at, fdp_departure_por_id, fdp_master_emp_id, fdp_is_deleted, fdp_origin_dev_id, fdp_created_at, fdp_created_by, fdp_row_version)
SELECT {U}, fis_uid, fis_actual_departure_at, fis_departure_por_id, fis_master_emp_id, FALSE, fis_origin_dev_id, COALESCE(fis_updated_at, fis_created_at), fis_updated_by, 1
  FROM fps_fishing WHERE fis_actual_departure_at IS NOT NULL AND fis_status IN ('IN_PROGRESS','COMPLETED')""",
 f"""INSERT INTO fps_departure_attendance (dat_uid, dat_fdp_uid, dat_emp_id, dat_ejc_id, dat_present, dat_last_minute, dat_absence_reason, dat_is_deleted, dat_origin_dev_id, dat_created_at, dat_created_by, dat_row_version)
SELECT {U}, d.fdp_uid, c.fsc_emp_id, c.fsc_ejc_id, c.fsc_present, NOT c.fsc_is_planned, c.fsc_absence_reason, c.fsc_is_deleted, c.fsc_origin_dev_id, COALESCE(c.fsc_updated_at, c.fsc_created_at), c.fsc_updated_by, 1
  FROM fps_fishing_crew c JOIN fps_fishing_departure d ON d.fdp_fis_uid = c.fsc_fis_uid WHERE c.fsc_present IS NOT NULL""",
 # tripulantes de última hora passam a existir só nas presenças
 "DELETE FROM fps_fishing_crew WHERE fsc_is_planned = FALSE",
 f"""INSERT INTO fps_fishing_completion (fcm_uid, fcm_fis_uid, fcm_actual_return_at, fcm_landing_por_id, fcm_is_deleted, fcm_origin_dev_id, fcm_created_at, fcm_created_by, fcm_row_version)
SELECT {U}, fis_uid, fis_actual_return_at, COALESCE(fis_landing_por_id, fis_departure_por_id), FALSE, fis_origin_dev_id, COALESCE(fis_updated_at, fis_created_at), fis_updated_by, 1
  FROM fps_fishing WHERE fis_status = 'COMPLETED'""",
 f"""INSERT INTO fps_fishing_cancellation (fcn_uid, fcn_fis_uid, fcn_reason_code, fcn_reason_text, fcn_cancelled_at, fcn_source, fcn_is_deleted, fcn_created_at, fcn_created_by, fcn_row_version)
SELECT {U}, f.fis_uid, COALESCE(f.fis_cancel_reason_code, 'OTHER'), f.fis_cancel_reason_text,
       COALESCE((SELECT max(x.fsx_changed_at) FROM fps_fishing_status_change x WHERE x.fsx_fis_uid = f.fis_uid AND x.fsx_to_status = 'CANCELLED'), f.fis_updated_at, f.fis_created_at),
       CASE WHEN EXISTS (SELECT 1 FROM fps_fishing_status_change x WHERE x.fsx_fis_uid = f.fis_uid AND x.fsx_to_status = 'CANCELLED' AND x.fsx_source = 'RULE') THEN 'SCHEDULER' ELSE 'MANUAL' END,
       FALSE, COALESCE(f.fis_updated_at, f.fis_created_at), f.fis_updated_by, 1
  FROM fps_fishing f WHERE f.fis_status = 'CANCELLED'""",
 # FPS — autorização com risco vermelho registada nas observações (v5.0)
 """UPDATE fps_fishing SET fis_red_risk_auth_reason = LEFT(SUBSTRING_INDEX(fis_remarks, 'Autorização com risco vermelho: ', -1), 300), fis_red_risk_auth_at = COALESCE(fis_updated_at, fis_created_at)
 WHERE fis_remarks LIKE '%Autorização com risco vermelho: %'""",
 # FPS — estado inicial das embarcações sem histórico (ou com o estado atual diferente do último registado)
 f"""INSERT INTO fps_vessel_status_change (vsc_id, vsc_vsl_id, vsc_from_vss_id, vsc_to_vss_id, vsc_changed_at, vsc_reason, vsc_is_deleted, vsc_created_at, vsc_row_version)
SELECT {key('fps_vessel_status_change', 'vsc')} + ROW_NUMBER() OVER (ORDER BY v.vsl_id), v.vsl_id,
       (SELECT c.vsc_to_vss_id FROM fps_vessel_status_change c WHERE c.vsc_vsl_id = v.vsl_id ORDER BY c.vsc_changed_at DESC, c.vsc_id DESC LIMIT 1),
       v.vsl_vss_id, {NOW}, 'Estado atual na migração v5.1', FALSE, {NOW}, 1
  FROM fps_vessel v
 WHERE NOT EXISTS (SELECT 1 FROM fps_vessel_status_change c WHERE c.vsc_vsl_id = v.vsl_id)
    OR v.vsl_vss_id <> (SELECT c.vsc_to_vss_id FROM fps_vessel_status_change c WHERE c.vsc_vsl_id = v.vsl_id ORDER BY c.vsc_changed_at DESC, c.vsc_id DESC LIMIT 1)""",
 # FSS — certificação dos documentos (numeração, cadeia, assinatura)
 f"""INSERT INTO fss_document_certification (dce_uid, dce_sdc_uid, dce_ser_id, dce_number, dce_document_no, dce_is_contingency, dce_previous_sdc_uid, dce_chain_hash, dce_jws_signature,
       dce_signing_key_version, dce_qr_payload, dce_signed_at, dce_is_deleted, dce_origin_dev_id, dce_created_at, dce_created_by, dce_row_version)
SELECT {U}, sdc_uid, sdc_ser_id, sdc_number, sdc_document_no, sdc_is_contingency, sdc_previous_sdc_uid, sdc_chain_hash, sdc_jws_signature,
       sdc_signing_key_version, sdc_qr_payload, CASE WHEN sdc_jws_signature IS NOT NULL THEN COALESCE(sdc_updated_at, sdc_created_at) END, FALSE, sdc_origin_dev_id, sdc_created_at, sdc_created_by, 1
  FROM fss_sales_document""",
 f"""INSERT INTO fss_document_cancellation (dca_uid, dca_sdc_uid, dca_reason, dca_cancelled_at, dca_cancelled_by, dca_created_at, dca_created_by, dca_row_version)
SELECT {U}, sdc_uid, COALESCE(sdc_reason, 'Anulado (v5.0)'), COALESCE(sdc_updated_at, sdc_created_at), sdc_updated_by, COALESCE(sdc_updated_at, sdc_created_at), sdc_updated_by, 1
  FROM fss_sales_document WHERE sdc_doc_status = 'A'""",
 f"""INSERT INTO fss_print_record (prr_uid, prr_sdc_uid, prr_printed_at, prr_printed_by, prr_channel, prr_is_deleted, prr_created_at, prr_row_version)
SELECT {U}, d.sdc_uid, COALESCE(d.sdc_updated_at, d.sdc_created_at), d.sdc_operator_usr_id, 'POS', FALSE, COALESCE(d.sdc_updated_at, d.sdc_created_at), 1
  FROM fss_sales_document d
  JOIN (SELECT 1 AS n UNION ALL SELECT 2 UNION ALL SELECT 3 UNION ALL SELECT 4 UNION ALL SELECT 5 UNION ALL SELECT 6 UNION ALL SELECT 7 UNION ALL SELECT 8 UNION ALL SELECT 9) k ON k.n <= d.sdc_print_count""",
 # FSS — crédito autorizado e fecho dos lotes
 f"""INSERT INTO fss_buyer_credit (bcr_uid, bcr_buy_uid, bcr_credit_limit, bcr_term_days, bcr_valid_from, bcr_authorized_by, bcr_authorized_at, bcr_reason, bcr_is_deleted, bcr_created_at, bcr_row_version)
SELECT {U}, buy_uid, buy_credit_limit, buy_credit_term_days, DATE(COALESCE(buy_credit_authorized_at, buy_created_at)), COALESCE(buy_credit_authorized_by, '00000000-0000-0000-0000-000000000000'),
       COALESCE(buy_credit_authorized_at, buy_created_at), 'Crédito em vigor na migração v5.1', FALSE, {NOW}, 1
  FROM fss_buyer WHERE buy_credit_authorized = TRUE""",
 f"""INSERT INTO fss_lot_closure (lcl_uid, lcl_lnd_uid, lcl_closed_at, lcl_closed_by, lcl_is_deleted, lcl_created_at, lcl_row_version)
SELECT {U}, lnd_uid, COALESCE(lnd_closed_at, lnd_updated_at, lnd_created_at), lnd_updated_by, FALSE, COALESCE(lnd_closed_at, lnd_updated_at, lnd_created_at), 1
  FROM fss_landing WHERE lnd_status IN ('CLOSED','RECONCILED')""",
 f"""INSERT INTO fss_lot_reconciliation (lrc_uid, lrc_lnd_uid, lrc_fis_uid, lrc_landed_boxes, lrc_accounted_boxes, lrc_difference_boxes, lrc_reconciled_at, lrc_reconciled_by, lrc_remarks, lrc_created_at, lrc_row_version)
SELECT {U}, l.lnd_uid, l.lnd_fis_uid,
       COALESCE((SELECT sum(i.lni_boxes) FROM fss_landing_item i WHERE i.lni_lnd_uid = l.lnd_uid AND i.lni_is_deleted = FALSE), 0),
       COALESCE((SELECT sum(m.stm_boxes) FROM fss_stock_movement m WHERE m.stm_lnd_uid = l.lnd_uid AND m.stm_is_deleted = FALSE), 0),
       COALESCE((SELECT sum(i.lni_boxes) FROM fss_landing_item i WHERE i.lni_lnd_uid = l.lnd_uid AND i.lni_is_deleted = FALSE), 0)
         - COALESCE((SELECT sum(m.stm_boxes) FROM fss_stock_movement m WHERE m.stm_lnd_uid = l.lnd_uid AND m.stm_is_deleted = FALSE), 0),
       COALESCE(l.lnd_updated_at, l.lnd_created_at), l.lnd_updated_by, 'Reconciliado na v5.0', COALESCE(l.lnd_updated_at, l.lnd_created_at), 1
  FROM fss_landing l WHERE l.lnd_status = 'RECONCILED' AND l.lnd_fis_uid IS NOT NULL""",
 # FSS — saídas que não são vendas (as vendas passam a sair das linhas dos documentos)
 f"""INSERT INTO fss_lot_closure_item (lci_uid, lci_lnd_uid, lci_prd_id, lci_item_type, lci_boxes, lci_weight_kg, lci_emp_id, lci_fsb_uid, lci_reason, lci_occurred_at, lci_is_deleted, lci_origin_dev_id, lci_created_at, lci_created_by, lci_row_version)
SELECT {U}, m.stm_lnd_uid, m.stm_prd_id, m.stm_movement_type, m.stm_boxes, m.stm_weight_kg, m.stm_emp_id, m.stm_fsb_uid,
       COALESCE(m.stm_reason, CASE WHEN m.stm_movement_type IN ('LOSS','DONATION','ADJUSTMENT') THEN 'Movimento v5.0' END), m.stm_occurred_at, m.stm_is_deleted, m.stm_origin_dev_id, m.stm_created_at, m.stm_created_by, 1
  FROM fss_stock_movement m WHERE m.stm_movement_type <> 'SALE' AND m.stm_sdc_uid IS NULL AND m.stm_boxes <> 0""",
 # EMS — decisão final da ronda, validação AGT, descontos de adiantamentos, cancelamentos
 f"""UPDATE ems_expense_approval a JOIN ems_expense e ON e.exp_uid = a.eap_exp_uid
   SET a.eap_is_final = TRUE
 WHERE a.eap_round = e.exp_submission_round AND (a.eap_decision = 'REJECTED' OR (e.exp_status IN ('APPROVED','PAID') AND a.eap_level = e.exp_approval_level_done))""",
 f"""INSERT INTO ems_expense_approval (eap_id, eap_exp_uid, eap_round, eap_level, eap_role, eap_decision, eap_usr_id, eap_decided_at, eap_comment, eap_is_final, eap_created_at, eap_row_version)
SELECT {key('ems_expense_approval', 'eap')} + ROW_NUMBER() OVER (ORDER BY e.exp_uid), e.exp_uid, e.exp_submission_round, GREATEST(e.exp_approval_level_done, 1), 'MIGRATION',
       CASE WHEN e.exp_status = 'REJECTED' THEN 'REJECTED' ELSE 'APPROVED' END, COALESCE(e.exp_approved_by, e.exp_submitted_by, '00000000-0000-0000-0000-000000000000'),
       COALESCE(e.exp_approved_at, e.exp_updated_at, e.exp_created_at), e.exp_rejection_reason, TRUE, {NOW}, 1
  FROM ems_expense e
 WHERE e.exp_status IN ('APPROVED','PAID','REJECTED')
   AND NOT EXISTS (SELECT 1 FROM ems_expense_approval a WHERE a.eap_exp_uid = e.exp_uid AND a.eap_round = e.exp_submission_round AND a.eap_is_final = TRUE)""",
 "UPDATE ems_expense SET exp_submitted_at = COALESCE(exp_submitted_at, exp_updated_at, exp_created_at) WHERE exp_status NOT IN ('DRAFT','CANCELLED') AND exp_submitted_at IS NULL",
 "UPDATE ems_expense SET exp_cancelled_at = COALESCE(exp_updated_at, exp_created_at), exp_cancel_reason = 'Cancelada (v5.0)' WHERE exp_status = 'CANCELLED'",
 f"""INSERT INTO ems_supplier_invoice_check (sic_id, sic_exp_uid, sic_result, sic_validated_at, sic_deductible_tax_pct, sic_created_at, sic_row_version)
SELECT {key('ems_supplier_invoice_check', 'sic')} + ROW_NUMBER() OVER (ORDER BY exp_uid), exp_uid,
       CASE exp_agt_buyer_validation WHEN 'R' THEN 'REJECTED' WHEN 'N' THEN 'NOT_FOUND' ELSE 'ACCEPTED' END,
       COALESCE(exp_agt_validated_at, {NOW}), COALESCE(exp_deductible_tax_pct, 0), {NOW}, 1
  FROM ems_expense WHERE exp_agt_buyer_validation IS NOT NULL OR exp_deductible_tax_pct IS NOT NULL""",
 f"""INSERT INTO ems_payroll_advance_deduction (pad_id, pad_pyi_id, pad_ead_uid, pad_amount, pad_created_at, pad_row_version)
SELECT {key('ems_payroll_advance_deduction', 'pad')} + ROW_NUMBER() OVER (ORDER BY ead_uid), ead_settled_pyi_id, ead_uid, ead_amount, {NOW}, 1
  FROM ems_employee_advance WHERE ead_settled_pyi_id IS NOT NULL""",
 # PLT — credenciais, aprovação dos dispositivos, versão e última sincronização
 f"""INSERT INTO plt_user_credential (ucr_id, ucr_usr_id, ucr_pin_hash, ucr_two_factor_enabled, ucr_changed_at, ucr_created_at, ucr_row_version)
SELECT {key('plt_user_credential', 'ucr')} + ROW_NUMBER() OVER (ORDER BY usr_id), usr_id, usr_pos_pin_hash, usr_two_factor_enabled, COALESCE(usr_updated_at, usr_created_at), {NOW}, 1
  FROM plt_app_user""",
 f"""INSERT INTO plt_device_approval (dap_id, dap_dev_id, dap_decision, dap_decided_by, dap_decided_at, dap_reason, dap_created_at, dap_row_version)
SELECT {key('plt_device_approval', 'dap')} + ROW_NUMBER() OVER (ORDER BY dev_id), dev_id, CASE dev_status WHEN 'ACTIVE' THEN 'APPROVED' ELSE dev_status END,
       dev_updated_by, COALESCE(dev_updated_at, dev_created_at), 'Estado na migração v5.1', {NOW}, 1
  FROM plt_device WHERE dev_status IN ('ACTIVE','BLOCKED','RETIRED')""",
 "UPDATE plt_device SET dev_is_active = FALSE WHERE dev_status = 'RETIRED'",
 f"""UPDATE plt_sync_checkpoint c JOIN plt_device d ON d.dev_id = c.syc_dev_id SET c.syc_app_version = d.dev_app_version, c.syc_last_sync_at = d.dev_last_sync_at""",
]
# chaves inteiras atribuídas acima: a tabela de chaves continua a partir do maior valor
KEYS_TENANT = [("ems.payroll_advance_deduction", "ems_payroll_advance_deduction", "pad_id"), ("ems.supplier_invoice_check", "ems_supplier_invoice_check", "sic_id"),
               ("plt.user_credential", "plt_user_credential", "ucr_id"), ("plt.device_approval", "plt_device_approval", "dap_id"),
               ("ems.expense_approval", "ems_expense_approval", "eap_id"), ("fps.vessel_status_change", "fps_vessel_status_change", "vsc_id")]
DATA_CATALOG = [
 """INSERT INTO cat_company_branding (tbr_id, tbr_tnt_id, tbr_primary_color, tbr_logo, tbr_logo_mime, tbr_logo_updated_at, tbr_created_at, tbr_row_version)
SELECT tnt_id, tnt_id, tnt_primary_color, tnt_logo, tnt_logo_mime, tnt_logo_updated_at, UTC_TIMESTAMP(6), 1
  FROM cat_tenant WHERE tnt_primary_color IS NOT NULL OR tnt_logo IS NOT NULL""",
 """INSERT INTO cat_company_suspension (tsu_id, tsu_tnt_id, tsu_reason, tsu_suspended_at, tsu_suspended_by, tsu_created_at, tsu_row_version)
SELECT tnt_id, tnt_id, COALESCE(tnt_status_reason, 'Suspensa (v5.0)'), COALESCE(tnt_updated_at, tnt_created_at), tnt_updated_by, UTC_TIMESTAMP(6), 1
  FROM cat_tenant WHERE tnt_status = 'SUSPENDED'""",
 "UPDATE cat_tenant SET tnt_archived_at = COALESCE(tnt_updated_at, tnt_created_at) WHERE tnt_status = 'ARCHIVED'",
 "UPDATE cat_tenant SET tnt_provision_error = COALESCE(tnt_status_reason, 'Falhou') WHERE tnt_status = 'FAILED'",
 "UPDATE cat_tenant SET tnt_provisioned_at = NULL WHERE tnt_status IN ('FAILED','PROVISIONING')",
]
KEYS_CATALOG = [("cat.company_branding", "cat_company_branding", "tbr_id"), ("cat.company_suspension", "cat_company_suspension", "tsu_id")]

def key_seq(table, seq_prefix, items):
    return [f"""INSERT INTO {table} ({seq_prefix}_name, {seq_prefix}_next_value)
SELECT '{logical}', (SELECT COALESCE(MAX({col}), 0) + 1 FROM {phys})
ON DUPLICATE KEY UPDATE {seq_prefix}_next_value = GREATEST({seq_prefix}_next_value, (SELECT COALESCE(MAX({col}), 0) + 1 FROM {phys}))""" for logical, phys, col in items]

if __name__ == "__main__":
    old_s = json.load(open(sys.argv[1]))["statements"]; old_c = json.load(open(sys.argv[2]))["statements"]
    new_s = json.load(open(OUT / "hortogest_schema.json"))["statements"]; new_c = json.load(open(OUT / "hortogest_catalog.json"))["statements"]
    ks, kc = sys.argv[3], sys.argv[4]
    tenant = migrate(old_s, new_s, DATA_TENANT, key_seq("plt_key_sequence", ks, KEYS_TENANT))
    catalog = migrate(old_c, new_c, DATA_CATALOG, key_seq("cat_catalog_key_sequence", kc, KEYS_CATALOG))
    doc = ("-- v5.1 — reorganização CRUD/AD (ADR-052, ADR-053): tabelas de factos novas, cópia dos dados, colunas de estado retiradas\n"
           "-- e vistas de estado derivado. Gerado por tools/v5_1/crudad_migration.py. Instruções separadas pelas linhas de separação do TenantProvisioner.\n")
    (ROOT / "db" / "migrations" / "2026-12-15_crudad.sql").write_text(HEADER + doc + "\n" + "\n-- @@\n".join(tenant) + "\n")
    (ROOT / "db" / "migrations" / "catalog").mkdir(exist_ok=True)
    (ROOT / "db" / "migrations" / "catalog" / "2026-12-15_crudad.sql").write_text(HEADER + doc.replace("tabelas de factos novas", "imagem e suspensão das empresas") + "\n" + "\n-- @@\n".join(catalog) + "\n")
    print(len(tenant), "instruções (empresa);", len(catalog), "instruções (catálogo)")
