# HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
# Copyright (c) Carlos Cunha 2026
"""v5.1 — reorganização CRUD/AD (ADR-052/053): aplica uma única vez ao modelo db/model/*.json as tabelas novas, as colunas
retiradas e as vistas de estado derivado. Executado uma vez; mantido para rastreabilidade (o modelo passa a ser a fonte)."""
import json, pathlib, sys
M = pathlib.Path(__file__).resolve().parents[2] / "db" / "model"
F = {p.stem: json.loads(p.read_text()) for p in M.glob("*.json")}
T = {t["name"]: (s, t) for s, d in F.items() for t in d["tables"]}
if "FISHING_DEPARTURE" in T: sys.exit("modelo já tem as alterações v5.1")

def C(name, typ, desc, null=False, fk=None, default=None, check=None, unique=False, values=None, label=None):
    c = dict(name=name, typ=typ, desc=desc, label=label or desc.rstrip("."))
    if null: c["null"] = True
    if fk: c["fk"] = fk
    if default is not None: c["default"] = default
    if check: c["check"] = check
    if unique: c["unique"] = True
    if values: c["values"] = [dict(value=v, label=l) for v, l in values]
    return c
def enum(vals): return "{c} IN (" + ",".join(f"'{v}'" for v, _ in vals) + ")"
def new(schema, name, prefix, logical, desc, kind, cols, sync=False, uid=True, public=None, uniques=None, checks=None, uc="", active=False):
    pk = C("UID", "UID", "Identificador (UUID v7, pode nascer offline).", default="uuidv7()", label="Identificador") if uid \
        else C("ID", "ID", "Identificador.", label="Identificador")
    pk["pk"] = True
    t = dict(schema=schema, name=name, prefix=prefix, logical=logical, desc=desc, cols=[pk] + cols, kind=kind, origin="Novo (v5.1 CRUD/AD)",
             audit=True, active_flag=active, sync=sync, uc=uc, key=name.lower())
    if public: t["public_model"] = public
    if uniques: t["uniques"] = uniques
    if checks: t["checks"] = checks
    F[schema]["tables"].append(t); T[name] = (schema, t)
def drop(tn, names):
    t = T[tn][1]; before = {c["name"] for c in t["cols"]}
    miss = set(names) - before
    assert not miss, (tn, miss)
    t["cols"] = [c for c in t["cols"] if c["name"] not in names]
    full = {f"{t['prefix']}_{n}" for n in names}
    for k in ("checks", "indexes"):
        if t.get(k): t[k] = [x for x in t[k] if not any(f in " ".join(str(y) for y in x) for f in full)]
    if t.get("uniques"): t["uniques"] = [u for u in t["uniques"] if not set(u) & set(names)]
def add(tn, cols, before=None):
    t = T[tn][1]
    i = next((i for i, c in enumerate(t["cols"]) if c["name"] == before), len(t["cols"]))
    t["cols"][i:i] = cols
def remove(tn):
    s, t = T.pop(tn); F[s]["tables"].remove(t)
def view(schema, name, label, sql, notes, before=None):
    v = dict(schema=schema, name=name, key=name, label=label, sql=sql.strip("\n"), notes=notes)
    vs = F[schema]["views"]
    i = next((i for i, x in enumerate(vs) if x["name"] == before), len(vs))
    vs.insert(i, v)
def setview(schema, name, sql, notes=None):
    v = next(x for x in F[schema]["views"] if x["name"] == name)
    v["sql"] = sql.strip("\n")
    if notes: v["notes"] = notes

# ================================================================== FPS
drop("FISHING", ["STATUS", "ACTUAL_DEPARTURE_AT", "ACTUAL_RETURN_AT", "LANDING_POR_ID", "RISK_LEVEL", "CANCEL_REASON_CODE", "CANCEL_REASON_TEXT", "PENDING_REASON"])
add("FISHING", [C("RED_RISK_AUTH_BY", "UUID", "Gestor de frota que autorizou a partida com risco vermelho (FPL-015).", null=True),
                C("RED_RISK_AUTH_AT", "TS", "Data/hora (UTC) da autorização com risco vermelho.", null=True),
                C("RED_RISK_AUTH_REASON", "VC(300)", "Justificação da autorização com risco vermelho.", null=True)], before="REMARKS")
f = T["FISHING"][1]
f["logical"] = "Pesca (plano)"
f["desc"] = ("Plano de pesca (embarcação, mestre, zona, espécie-alvo, datas planeadas) e autorização com risco vermelho (UC-FPS-06). "
             "A execução está em FISHING_DEPARTURE, nos lances e leituras, em FISHING_COMPLETION e FISHING_CANCELLATION; o estado é derivado (vw_fishing_status).")
drop("FISHING_CREW", ["IS_PLANNED", "PRESENT", "BOARDED_AT", "DISEMBARKED_AT", "ABSENCE_REASON"])
T["FISHING_CREW"][1]["desc"] = "Escala da tripulação planeada para a pesca (UC-FPS-08): tripulante, categoria e pontos de quinhão. As presenças à partida estão em DEPARTURE_ATTENDANCE."
drop("VESSEL", ["VSS_ID"])
T["VESSEL"][1]["desc"] += " O estado operacional é o da última mudança em VESSEL_STATUS_CHANGE (vw_vessel_status)."
remove("FISHING_STATUS_CHANGE")
new("fps", "FISHING_DEPARTURE", "FDP", "Partida da pesca",
    "Início da pesca a bordo ou no backoffice (UC-FPS-09): partida efetiva, porto, gasóleo e horas de motor à saída. Uma por pesca.", "T", [
    C("FIS_UID", "UUID", "Pesca.", fk="FISHING.FIS_UID", unique=True),
    C("ACTUAL_DEPARTURE_AT", "TS", "Partida efetiva."),
    C("DEPARTURE_POR_ID", "INT", "Porto de partida efetivo.", null=True, fk="PORT.POR_ID"),
    C("FUEL_ON_BOARD_L", "DEC(9,2)", "Gasóleo a bordo à partida, em litros.", null=True, check="{c} >= 0"),
    C("ENGINE_HOURS", "DEC(10,1)", "Contador de horas do motor à partida.", null=True),
    C("MASTER_EMP_ID", "INT", "Mestre que iniciou a pesca.", null=True, fk="EMPLOYEE.EMP_ID"),
    C("REMARKS", "VC(500)", "Observações à partida.", null=True)], sync=True, public="UN/CEFACT FLUX Fishing Activity (Departure)", uc="UC-FPS-09")
new("fps", "DEPARTURE_ATTENDANCE", "DAT", "Presença à partida",
    "Presença de cada tripulante à partida, incluindo tripulantes de última hora não escalados (FPL-011).", "T", [
    C("FDP_UID", "UUID", "Partida.", fk="FISHING_DEPARTURE.FDP_UID"),
    C("EMP_ID", "INT", "Tripulante.", fk="EMPLOYEE.EMP_ID"),
    C("EJC_ID", "INT", "Categoria a bordo.", fk="EMPLOYEE_JOB_CATEGORY.EJC_ID"),
    C("PRESENT", "BOOL", "Se está a bordo (1) ou faltou (0).", default="TRUE"),
    C("LAST_MINUTE", "BOOL", "Tripulante acrescentado à partida, fora da escala.", default="FALSE"),
    C("ABSENCE_REASON", "VC(200)", "Motivo da falta.", null=True)], sync=True, uniques=[["FDP_UID", "EMP_ID"]], uc="UC-FPS-09")
new("fps", "FISHING_COMPLETION", "FCM", "Fim da pesca",
    "Finalização da pesca (UC-FPS-11): regresso efetivo, porto de desembarque, gasóleo restante, milhas e horas de motor. Origina o evento fps.fishing.completed.v1.", "T", [
    C("FIS_UID", "UUID", "Pesca.", fk="FISHING.FIS_UID", unique=True),
    C("ACTUAL_RETURN_AT", "TS", "Regresso efetivo."),
    C("LANDING_POR_ID", "INT", "Porto de desembarque.", fk="PORT.POR_ID"),
    C("FUEL_LEFT_L", "DEC(9,2)", "Gasóleo restante, em litros.", null=True, check="{c} >= 0"),
    C("MILES_NM", "DEC(10,1)", "Milhas náuticas percorridas.", null=True),
    C("ENGINE_HOURS", "DEC(10,1)", "Contador de horas do motor no regresso.", null=True),
    C("REMARKS", "VC(500)", "Observações.", null=True)], sync=True, public="UN/CEFACT FLUX Fishing Activity (Arrival)", uc="UC-FPS-11")
CANCEL = [("WEATHER", "Meteorologia"), ("VESSEL_UNAVAILABLE", "Embarcação indisponível"), ("CREW", "Tripulação"), ("LICENSE", "Licença"),
          ("MANAGEMENT", "Decisão da direção"), ("OVERDUE", "Pendente no dia previsto"), ("OTHER", "Outro")]
new("fps", "FISHING_CANCELLATION", "FCN", "Cancelamento da pesca",
    "Cancelamento de uma pesca planeada ou pendente (UC-FPS-12), manual ou pelo agendador (FPL-005).", "T", [
    C("FIS_UID", "UUID", "Pesca.", fk="FISHING.FIS_UID", unique=True),
    C("REASON_CODE", "VC(20)", "Motivo do cancelamento.", check=enum(CANCEL), values=CANCEL),
    C("REASON_TEXT", "VC(300)", "Descrição do cancelamento.", null=True),
    C("CANCELLED_AT", "TS", "Data/hora (UTC) do cancelamento.", default="now()"),
    C("SOURCE", "VC(10)", "Origem: MANUAL ou SCHEDULER.", default="'MANUAL'", check="{c} IN ('MANUAL','SCHEDULER')")], sync=True, uc="UC-FPS-12")

view("fps", "vw_vessel_status", "Estado da embarcação", """
SELECT v.vsl_id, s.vss_id, s.vss_code, s.vss_name_pt, s.vss_allows_fishing, c.vsc_changed_at AS status_since
  FROM fps.vessel v
  JOIN fps.vessel_status_change c ON c.vsc_id = (SELECT c2.vsc_id FROM fps.vessel_status_change c2
                                                  WHERE c2.vsc_vsl_id = v.vsl_id AND c2.vsc_is_deleted = {{false}}
                                                  ORDER BY c2.vsc_changed_at DESC, c2.vsc_id DESC LIMIT 1)
  JOIN fps.vessel_status s ON s.vss_id = c.vsc_to_vss_id
""", "Estado operacional de cada embarcação: o da última mudança registada (UC-FPS-04).", before="vw_fleet_status")
view("fps", "vw_fishing_status", "Estado da pesca", """
SELECT f.fis_uid, f.fis_vsl_id,
       CASE WHEN c.fcn_uid IS NOT NULL THEN 'CANCELLED'
            WHEN m.fcm_uid IS NOT NULL THEN 'COMPLETED'
            WHEN d.fdp_uid IS NOT NULL THEN 'IN_PROGRESS'
            WHEN vs.vss_allows_fishing = {{false}} THEN 'PENDING'
            ELSE 'PLANNED' END AS status,
       d.fdp_actual_departure_at AS actual_departure_at, m.fcm_actual_return_at AS actual_return_at, m.fcm_landing_por_id AS landing_por_id,
       c.fcn_reason_code AS cancel_reason_code, c.fcn_reason_text AS cancel_reason_text, c.fcn_cancelled_at AS cancelled_at,
       CASE WHEN c.fcn_uid IS NULL AND d.fdp_uid IS NULL AND vs.vss_allows_fishing = {{false}}
            THEN {{concat('Embarcação indisponível: ', vs.vss_name_pt)}} END AS pending_reason
  FROM fps.fishing f
  LEFT JOIN fps.fishing_departure d ON d.fdp_fis_uid = f.fis_uid AND d.fdp_is_deleted = {{false}}
  LEFT JOIN fps.fishing_completion m ON m.fcm_fis_uid = f.fis_uid AND m.fcm_is_deleted = {{false}}
  LEFT JOIN fps.fishing_cancellation c ON c.fcn_fis_uid = f.fis_uid AND c.fcn_is_deleted = {{false}}
  LEFT JOIN fps.vw_vessel_status vs ON vs.vsl_id = f.fis_vsl_id
 WHERE f.fis_is_deleted = {{false}}
""", "Estado da pesca derivado dos factos (ADR-053): CANCELLED (cancelamento), COMPLETED (fim), IN_PROGRESS (partida), PENDING (embarcação indisponível, FPL-005) ou PLANNED.", before="vw_fleet_status")
setview("fps", "vw_fleet_status", """
SELECT v.vsl_id, v.vsl_name, v.vsl_registration_no, s.vss_code, s.vss_name_pt, s.vss_allows_fishing,
       (SELECT min(vc.vce_valid_to) FROM fps.vessel_certificate vc JOIN fps.certificate_type ct ON ct.cet_id = vc.vce_cet_id
         WHERE vc.vce_vsl_id = v.vsl_id AND vc.vce_is_active = {{true}} AND ct.cet_required_for_fishing = {{true}} AND vc.vce_valid_to >= {{today}}) AS next_required_doc_expiry,
       (SELECT max(e.vse_end_at) FROM fps.vessel_events e JOIN fps.vessel_maintenance_event m ON m.vme_vse_uid = e.vse_uid
         WHERE e.vse_vsl_id = v.vsl_id AND e.vse_status = 'DONE' AND m.vme_maintenance_type = 'PREVENTIVE') AS last_preventive_maintenance,
       (SELECT min(m.vme_next_due_date) FROM fps.vessel_events e JOIN fps.vessel_maintenance_event m ON m.vme_vse_uid = e.vse_uid
         WHERE e.vse_vsl_id = v.vsl_id AND m.vme_next_due_date >= {{today}}) AS next_maintenance_due
  FROM fps.vessel v JOIN fps.vw_vessel_status s ON s.vsl_id = v.vsl_id
 WHERE v.vsl_is_active = {{true}}
""")
setview("fps", "vw_crew_activity", """
SELECT e.emp_id, e.emp_full_name, {{month(s.actual_departure_at)}} AS month,
       {{bigint(count(DISTINCT s.fis_uid))}} AS trips,
       round(sum({{seconds(s.actual_departure_at, s.actual_return_at)}}) / 3600.0, 1) AS hours_at_sea,
       {{bigint(sum({{floor({{seconds(s.actual_departure_at, s.actual_return_at)}} / 86400)}} + 1))}} AS days_at_sea
  FROM fps.employee e
  JOIN fps.departure_attendance a ON a.dat_emp_id = e.emp_id AND a.dat_present = {{true}} AND a.dat_is_deleted = {{false}}
  JOIN fps.fishing_departure d ON d.fdp_uid = a.dat_fdp_uid
  JOIN fps.vw_fishing_status s ON s.fis_uid = d.fdp_fis_uid AND s.status = 'COMPLETED'
 GROUP BY e.emp_id, e.emp_full_name, {{month(s.actual_departure_at)}}
""", "Atividade no mar por tripulante e mês (presenças à partida das pescas concluídas).")

# ================================================================== FSS
drop("SALES_DOCUMENT", ["SER_ID", "NUMBER", "DOCUMENT_NO", "JWS_SIGNATURE", "SIGNING_KEY_VERSION", "PREVIOUS_SDC_UID", "CHAIN_HASH",
                        "QR_PAYLOAD", "IS_CONTINGENCY", "DOC_STATUS", "AGT_STATUS", "AGT_REQUEST_ID", "PRINT_COUNT"])
T["SALES_DOCUMENT"][1]["desc"] = ("Documento de venda (tabela única por tipo): FR — fatura-recibo (UC-FSS-04), FT — fatura (UC-FSS-05), RC — recibo (UC-FSS-07), "
    "NC/ND — nota de crédito/débito (UC-FSS-08a). Um documento emitido não é alterado: a certificação, a anulação, a comunicação à AGT e as impressões estão em tabelas próprias.")
T["SALES_DOCUMENT"][1].pop("uniques", None)
drop("BUYER", ["CREDIT_AUTHORIZED", "CREDIT_LIMIT", "CREDIT_TERM_DAYS", "CREDIT_AUTHORIZED_BY", "CREDIT_AUTHORIZED_AT", "STATUS"])
drop("LANDING", ["STATUS", "CLOSED_AT"])
drop("INVOICE_SERIES", ["NEXT_NO"])
drop("CASH_SESSION", ["EXPECTED_CASH", "DIFFERENCE"])
T["CASH_MOVEMENT"][1]["desc"] = "Movimentos de caixa que não são vendas (reforços, sangrias, despesas e adiantamentos pagos em numerário). As entradas por vendas e recibos são derivadas dos documentos."
remove("STOCK_MOVEMENT")
new("fss", "BUYER_CREDIT", "BCR", "Crédito do comprador",
    "Autorização de crédito de um comprador pela Direção (UC-FSS-09a): limite, prazo e validade. Vale a autorização mais recente em vigor.", "T", [
    C("BUY_UID", "UUID", "Comprador.", fk="BUYER.BUY_UID"),
    C("CREDIT_LIMIT", "MONEY", "Limite de crédito (0 = sem crédito).", check="{c} >= 0"),
    C("TERM_DAYS", "SMALLINT", "Prazo de pagamento, em dias.", check="{c} >= 0"),
    C("VALID_FROM", "DATE", "Início da validade."),
    C("VALID_TO", "DATE", "Fim da validade.", null=True),
    C("AUTHORIZED_BY", "UUID", "Utilizador da Direção que autorizou."),
    C("AUTHORIZED_AT", "TS", "Data/hora (UTC) da autorização.", default="now()"),
    C("REASON", "VC(300)", "Justificação.", null=True)], sync=True, uc="UC-FSS-09a")
new("fss", "LOT_CLOSURE", "LCL", "Fecho do lote",
    "Fecho do lote desembarcado (UC-FSS-15); uma reabertura justificada marca o fecho como reaberto.", "T", [
    C("LND_UID", "UUID", "Lote.", fk="LANDING.LND_UID"),
    C("CLOSED_AT", "TS", "Data/hora (UTC) do fecho.", default="now()"),
    C("CLOSED_BY", "UUID", "Utilizador que fechou.", null=True),
    C("REOPENED_AT", "TS", "Data/hora da reabertura.", null=True),
    C("REOPEN_REASON", "VC(300)", "Motivo da reabertura.", null=True)], sync=True, uc="UC-FSS-15",
    checks=[["CK_LCL_REOPEN", "LCL_REOPENED_AT IS NULL OR LCL_REOPEN_REASON IS NOT NULL"]])
ITEM = [("CREW_SHARE", "Quinhão em peixe"), ("SUPPORT_BOAT", "Barco de apoio"), ("LOSS", "Perda"), ("DONATION", "Doação"), ("ADJUSTMENT", "Acerto")]
new("fss", "LOT_CLOSURE_ITEM", "LCI", "Saída do lote (não venda)",
    "Saídas do lote que não são vendas: quinhão em peixe, barcos de apoio pagos em peixe, perdas, doações e acertos (UC-FSS-15). Substitui STOCK_MOVEMENT; as vendas saem das linhas dos documentos.", "T", [
    C("LND_UID", "UUID", "Lote.", fk="LANDING.LND_UID"),
    C("PRD_ID", "INT", "Produto.", fk="PRODUCT.PRD_ID"),
    C("ITEM_TYPE", "VC(15)", "Tipo de saída.", check=enum(ITEM), values=ITEM),
    C("BOXES", "DEC(7,1)", "Caixas (negativas só em acertos).", check="{c} <> 0"),
    C("WEIGHT_KG", "DEC(10,1)", "Peso em kg.", null=True),
    C("EMP_ID", "INT", "Tripulante (quinhão em peixe).", null=True, fk="EMPLOYEE.EMP_ID"),
    C("FSB_UID", "UUID", "Barco de apoio.", null=True, fk="FISHING_SUPPORT_BOATS.FSB_UID"),
    C("REASON", "VC(200)", "Motivo.", null=True),
    C("OCCURRED_AT", "TS", "Data/hora (UTC).", default="now()")], sync=True, uc="UC-FSS-15",
    checks=[["CK_LCI_REFS", "(LCI_ITEM_TYPE <> 'CREW_SHARE' OR LCI_EMP_ID IS NOT NULL) AND (LCI_ITEM_TYPE <> 'SUPPORT_BOAT' OR LCI_FSB_UID IS NOT NULL) "
                             "AND (LCI_ITEM_TYPE NOT IN ('LOSS','ADJUSTMENT') OR LCI_REASON IS NOT NULL) AND (LCI_ITEM_TYPE = 'ADJUSTMENT' OR LCI_BOXES > 0)"]])
new("fss", "LOT_RECONCILIATION", "LRC", "Reconciliação do lote",
    "Reconciliação do lote com a pesca de origem (UC-FSS-10): desembarcado = vendido + quinhão + barcos de apoio + outras saídas.", "T", [
    C("LND_UID", "UUID", "Lote.", fk="LANDING.LND_UID", unique=True),
    C("FIS_UID", "UUID", "Pesca de origem.", fk="FISHING.FIS_UID"),
    C("ESTIMATED_KG", "DEC(10,1)", "Captura estimada a bordo (porões).", null=True),
    C("LANDED_BOXES", "DEC(9,1)", "Caixas desembarcadas."),
    C("ACCOUNTED_BOXES", "DEC(9,1)", "Caixas justificadas (vendas, quinhão, apoio, outras saídas)."),
    C("DIFFERENCE_BOXES", "DEC(9,1)", "Diferença (desembarcado − justificado)."),
    C("RECONCILED_AT", "TS", "Data/hora (UTC) da reconciliação.", default="now()"),
    C("RECONCILED_BY", "UUID", "Utilizador (Financeiro).", null=True),
    C("REMARKS", "VC(500)", "Observações.", null=True)], uc="UC-FSS-10")
new("fss", "DOCUMENT_CERTIFICATION", "DCE", "Certificação do documento",
    "Numeração na série, encadeamento e assinatura de cada documento de venda (UC-FSS-06, incluído na emissão). Uma por documento; o número é dado pelo servidor ou, em contingência, pelo POS; a assinatura é sempre do servidor.", "T", [
    C("SDC_UID", "UUID", "Documento.", fk="SALES_DOCUMENT.SDC_UID", unique=True),
    C("SER_ID", "INT", "Série.", fk="INVOICE_SERIES.SER_ID"),
    C("NUMBER", "INT", "Número sequencial na série.", check="{c} > 0"),
    C("DOCUMENT_NO", "VC(60)", "Número do documento (ex.: FR HGPAB12FR2026/57).", unique=True),
    C("IS_CONTINGENCY", "BOOL", "Emitido em contingência (sem rede, numeração do POS).", default="FALSE"),
    C("PREVIOUS_SDC_UID", "UUID", "Documento anterior na cadeia da série.", null=True, fk="SALES_DOCUMENT.SDC_UID"),
    C("CHAIN_HASH", "CH(64)", "Hash SHA-256 em cadeia (FSSR-004).", null=True),
    C("JWS_SIGNATURE", "VC(1024)", "Assinatura JWS RS256 (FSSR-005).", null=True),
    C("SIGNING_KEY_VERSION", "SMALLINT", "Versão da chave usada.", null=True),
    C("QR_PAYLOAD", "VC(1000)", "Conteúdo do código QR.", null=True),
    C("SIGNED_AT", "TS", "Data/hora (UTC) da assinatura.", null=True)], sync=True, uid=True,
    public="AGT — Faturação Eletrónica (Decreto Presidencial n.º 71/25): numeração, hash e assinatura", uniques=[["SER_ID", "NUMBER"]], uc="UC-FSS-06")
new("fss", "DOCUMENT_CANCELLATION", "DCA", "Anulação do documento",
    "Anulação de um documento de venda com motivo (UC-FSS-08b). O estado A do documento é derivado; a anulação é comunicada à AGT.", "T", [
    C("SDC_UID", "UUID", "Documento anulado.", fk="SALES_DOCUMENT.SDC_UID", unique=True),
    C("REASON", "VC(300)", "Motivo da anulação."),
    C("CANCELLED_AT", "TS", "Data/hora (UTC) da anulação.", default="now()"),
    C("CANCELLED_BY", "UUID", "Utilizador (Financeiro ou Direção).", null=True)], uc="UC-FSS-08b")
new("fss", "PRINT_RECORD", "PRR", "Impressão do documento",
    "Cada impressão do talão ou do PDF (UC-FSS-14); a partir da segunda é uma 2.ª via.", "T", [
    C("SDC_UID", "UUID", "Documento.", fk="SALES_DOCUMENT.SDC_UID"),
    C("PRINTED_AT", "TS", "Data/hora (UTC).", default="now()"),
    C("PRINTED_BY", "UUID", "Utilizador.", null=True),
    C("CHANNEL", "VC(10)", "Canal: POS ou WEB.", default="'POS'", check="{c} IN ('POS','WEB')")], sync=True, uc="UC-FSS-14")

SDS = """(SELECT s.sdc_uid FROM fss.vw_sales_document_status s WHERE s.doc_status = 'N')"""
view("fss", "vw_sales_document_status", "Estado do documento de venda", """
SELECT d.sdc_uid, d.sdc_doc_type,
       CASE WHEN a.dca_uid IS NULL THEN 'N' ELSE 'A' END AS doc_status,
       CASE WHEN a.dca_uid IS NOT NULL AND NOT EXISTS (SELECT 1 FROM fss.agt_submission_document ag JOIN fss.agt_submission s ON s.ags_uid = ag.agd_ags_uid
                                                       WHERE ag.agd_sdc_uid = d.sdc_uid AND s.ags_submitted_at >= a.dca_cancelled_at) THEN 'PENDING'
            ELSE COALESCE((SELECT CASE WHEN ag.agd_result = 'VALID' THEN 'VALID' WHEN ag.agd_result = 'INVALID' THEN 'INVALID' ELSE 'SENT' END
                             FROM fss.agt_submission_document ag WHERE ag.agd_sdc_uid = d.sdc_uid ORDER BY ag.agd_id DESC LIMIT 1), 'PENDING') END AS agt_status,
       (SELECT s.ags_request_id FROM fss.agt_submission_document ag JOIN fss.agt_submission s ON s.ags_uid = ag.agd_ags_uid
         WHERE ag.agd_sdc_uid = d.sdc_uid ORDER BY ag.agd_id DESC LIMIT 1) AS agt_request_id,
       c.dce_document_no AS document_no, c.dce_is_contingency AS is_contingency, c.dce_jws_signature IS NOT NULL AS is_signed,
       (SELECT {{bigint(count(*))}} FROM fss.print_record p WHERE p.prr_sdc_uid = d.sdc_uid AND p.prr_is_deleted = {{false}}) AS print_count,
       a.dca_reason AS cancel_reason, a.dca_cancelled_at AS cancelled_at
  FROM fss.sales_document d
  LEFT JOIN fss.document_certification c ON c.dce_sdc_uid = d.sdc_uid
  LEFT JOIN fss.document_cancellation a ON a.dca_sdc_uid = d.sdc_uid
""", "Estado N/A (anulação), estado na AGT (PENDING/SENT/VALID/INVALID), número, assinatura e vias impressas de cada documento (ADR-053).", before="vw_open_items")
view("fss", "vw_landing_status", "Estado do lote", """
SELECT l.lnd_uid,
       CASE WHEN r.lrc_uid IS NOT NULL THEN 'RECONCILED' WHEN c.lcl_uid IS NOT NULL THEN 'CLOSED' ELSE 'OPEN' END AS status,
       c.lcl_closed_at AS closed_at, r.lrc_reconciled_at AS reconciled_at
  FROM fss.landing l
  LEFT JOIN fss.lot_closure c ON c.lcl_uid = (SELECT c2.lcl_uid FROM fss.lot_closure c2 WHERE c2.lcl_lnd_uid = l.lnd_uid AND c2.lcl_reopened_at IS NULL
                                               AND c2.lcl_is_deleted = {{false}} ORDER BY c2.lcl_closed_at DESC LIMIT 1)
  LEFT JOIN fss.lot_reconciliation r ON r.lrc_lnd_uid = l.lnd_uid
""", "OPEN, CLOSED ou RECONCILED, derivado de LOT_CLOSURE e LOT_RECONCILIATION (ADR-053).", before="vw_open_items")
setview("fss", "vw_open_items", f"""
SELECT d.sdc_uid, d.sdc_buy_uid AS buy_uid, st.document_no AS sdc_document_no, d.sdc_document_date, d.sdc_due_date,
       d.sdc_gross_total,
       COALESCE(a.paid, 0) AS paid_amount,
       COALESCE(n.credited, 0) AS credited_amount,
       d.sdc_gross_total - COALESCE(a.paid, 0) - COALESCE(n.credited, 0) AS open_amount,
       {{{{greatest({{{{days(d.sdc_due_date, {{{{today}}}})}}}}, 0)}}}} AS days_overdue
  FROM fss.sales_document d
  JOIN fss.vw_sales_document_status st ON st.sdc_uid = d.sdc_uid AND st.doc_status = 'N'
  LEFT JOIN (SELECT pa.pal_sdc_uid, sum(pa.pal_amount) AS paid
               FROM fss.payment_allocation pa JOIN fss.payment p ON p.pay_uid = pa.pal_pay_uid
              WHERE p.pay_status <> 'REVERSED' AND pa.pal_is_deleted = {{{{false}}}}
                AND (p.pay_receipt_sdc_uid IS NULL OR p.pay_receipt_sdc_uid IN {SDS})
              GROUP BY pa.pal_sdc_uid) a ON a.pal_sdc_uid = d.sdc_uid
  LEFT JOIN (SELECT n0.sdc_reference_sdc_uid, sum(n0.sdc_gross_total) AS credited
               FROM fss.sales_document n0 WHERE n0.sdc_doc_type = 'NC' AND n0.sdc_uid IN {SDS}
              GROUP BY n0.sdc_reference_sdc_uid) n ON n.sdc_reference_sdc_uid = d.sdc_uid
 WHERE d.sdc_doc_type IN ('FT', 'ND') AND d.sdc_payment_terms = 'CREDIT'
   AND d.sdc_gross_total - COALESCE(a.paid, 0) - COALESCE(n.credited, 0) > 0
""")
view("fss", "vw_buyer_credit_status", "Situação de crédito do comprador", """
SELECT b.buy_uid,
       COALESCE(c.bcr_credit_limit, 0) AS credit_limit, COALESCE(c.bcr_term_days, 0) AS term_days,
       c.bcr_credit_limit IS NOT NULL AND c.bcr_credit_limit > 0 AS credit_authorized,
       c.bcr_authorized_by AS authorized_by, c.bcr_authorized_at AS authorized_at,
       COALESCE((SELECT sum(o.open_amount) FROM fss.vw_open_items o WHERE o.buy_uid = b.buy_uid), 0) AS open_amount,
       COALESCE((SELECT max(o.days_overdue) FROM fss.vw_open_items o WHERE o.buy_uid = b.buy_uid), 0) AS max_days_overdue
  FROM fss.buyer b
  LEFT JOIN fss.buyer_credit c ON c.bcr_uid = (SELECT c2.bcr_uid FROM fss.buyer_credit c2 WHERE c2.bcr_buy_uid = b.buy_uid AND c2.bcr_is_deleted = {{false}}
                                                 AND c2.bcr_valid_from <= {{today}} AND (c2.bcr_valid_to IS NULL OR c2.bcr_valid_to >= {{today}})
                                               ORDER BY c2.bcr_valid_from DESC, c2.bcr_authorized_at DESC LIMIT 1)
""", "Limite e prazo de crédito em vigor (BUYER_CREDIT), saldo em aberto e maior atraso; o bloqueio por dívida vencida é calculado pela aplicação com o prazo de tolerância (FSSR-003).", before="vw_receivables_aging")
setview("fss", "vw_receivables_aging", """
SELECT b.buy_uid, b.buy_code, b.buy_full_name, cs.credit_limit AS buy_credit_limit,
       sum(o.open_amount) AS total_open,
       sum(CASE WHEN o.days_overdue = 0 THEN o.open_amount END) AS not_due,
       sum(CASE WHEN o.days_overdue BETWEEN 1 AND 30 THEN o.open_amount END) AS overdue_1_30,
       sum(CASE WHEN o.days_overdue BETWEEN 31 AND 60 THEN o.open_amount END) AS overdue_31_60,
       sum(CASE WHEN o.days_overdue BETWEEN 61 AND 90 THEN o.open_amount END) AS overdue_61_90,
       sum(CASE WHEN o.days_overdue > 90 THEN o.open_amount END) AS overdue_90_plus,
       cs.credit_limit - sum(o.open_amount) AS available_credit
  FROM fss.buyer b JOIN fss.vw_open_items o ON o.buy_uid = b.buy_uid
  JOIN fss.vw_buyer_credit_status cs ON cs.buy_uid = b.buy_uid
 GROUP BY b.buy_uid, b.buy_code, b.buy_full_name, cs.credit_limit
""")
setview("fss", "vw_landing_balance", f"""
SELECT l.lnd_uid, l.lnd_code, l.lnd_landed_at, i.lni_prd_id AS prd_id, i.lni_boxes AS landed_boxes,
       COALESCE(s.sold, 0) AS sold_boxes,
       COALESCE(o.crew, 0) AS crew_boxes,
       COALESCE(o.support, 0) AS support_boat_boxes,
       COALESCE(o.other, 0) AS other_boxes,
       i.lni_boxes - COALESCE(s.sold, 0) - COALESCE(o.crew, 0) - COALESCE(o.support, 0) - COALESCE(o.other, 0) AS remaining_boxes
  FROM fss.landing l
  JOIN fss.landing_item i ON i.lni_lnd_uid = l.lnd_uid AND i.lni_is_deleted = {{{{false}}}}
  LEFT JOIN (SELECT d.sdc_lnd_uid, sl.sdl_prd_id,
                    sum((CASE WHEN d.sdc_doc_type = 'NC' THEN -1 ELSE 1 END)
                        * CASE WHEN pr.prd_uom_code IN ('BX','H87') OR COALESCE(pr.prd_nominal_weight_kg, 0) <= 0 THEN sl.sdl_quantity
                               ELSE round(sl.sdl_quantity / pr.prd_nominal_weight_kg, 1) END) AS sold
               FROM fss.sales_document d JOIN fss.sales_document_line sl ON sl.sdl_sdc_uid = d.sdc_uid
               JOIN fss.product pr ON pr.prd_id = sl.sdl_prd_id
              WHERE d.sdc_doc_type IN ('FR','FT','NC') AND d.sdc_lnd_uid IS NOT NULL AND d.sdc_uid IN {SDS}
              GROUP BY d.sdc_lnd_uid, sl.sdl_prd_id) s ON s.sdc_lnd_uid = l.lnd_uid AND s.sdl_prd_id = i.lni_prd_id
  LEFT JOIN (SELECT lci_lnd_uid, lci_prd_id,
                    sum(CASE WHEN lci_item_type = 'CREW_SHARE' THEN lci_boxes END) AS crew,
                    sum(CASE WHEN lci_item_type = 'SUPPORT_BOAT' THEN lci_boxes END) AS support,
                    sum(CASE WHEN lci_item_type IN ('LOSS','DONATION','ADJUSTMENT') THEN lci_boxes END) AS other
               FROM fss.lot_closure_item WHERE lci_is_deleted = {{{{false}}}}
              GROUP BY lci_lnd_uid, lci_prd_id) o ON o.lci_lnd_uid = l.lnd_uid AND o.lci_prd_id = i.lni_prd_id
""", "Stock por lote e produto em caixas (ADR-053): desembarcado − vendido (linhas FR/FT − NC não anuladas, convertidas em caixas pelo peso nominal quando vendidas ao quilo) − saídas não venda (LOT_CLOSURE_ITEM).")
view("fss", "vw_cash_session_balance", "Balanço da sessão de caixa", """
SELECT s.css_uid,
       COALESCE((SELECT sum(p.pay_amount) FROM fss.payment p JOIN fss.payment_method m ON m.pmt_id = p.pay_pmt_id
                  WHERE p.pay_css_uid = s.css_uid AND m.pmt_is_cash = {{true}} AND p.pay_status <> 'REVERSED'
                    AND (p.pay_receipt_sdc_uid IS NULL OR p.pay_receipt_sdc_uid IN (SELECT x.sdc_uid FROM fss.vw_sales_document_status x WHERE x.doc_status = 'N'))), 0) AS cash_received,
       COALESCE((SELECT sum(m.csm_amount) FROM fss.cash_movement m WHERE m.csm_css_uid = s.css_uid AND m.csm_direction = 'IN' AND m.csm_is_deleted = {{false}}), 0) AS cash_in,
       COALESCE((SELECT sum(m.csm_amount) FROM fss.cash_movement m WHERE m.csm_css_uid = s.css_uid AND m.csm_direction = 'OUT' AND m.csm_is_deleted = {{false}}), 0) AS cash_out
  FROM fss.cash_session s
""", "Recebimentos em numerário (pagamentos da sessão cujo documento não foi anulado), entradas e saídas de caixa; o esperado é fundo + recebimentos + entradas − saídas, calculado pela aplicação (ADR-053, FSSR-011).")

# ================================================================== EMS
drop("EXPENSE", ["STATUS", "APPROVED_BY", "APPROVED_AT", "REJECTION_REASON", "APPROVAL_LEVEL_DONE", "AGT_BUYER_VALIDATION", "AGT_VALIDATED_AT", "DEDUCTIBLE_TAX_PCT"])
add("EXPENSE", [C("CANCELLED_AT", "TS", "Data/hora (UTC) em que o requerente cancelou a despesa (antes de paga).", null=True),
                C("CANCEL_REASON", "VC(300)", "Motivo do cancelamento.", null=True)], before="ORIGIN")
e = T["EXPENSE"][1]
e["desc"] = ("Despesa registada pelo requerente com comprovativo (UC-EMS-01), incluindo os rascunhos das despesas recorrentes, das remunerações e das sugeridas pelo FPS. "
             "A aprovação, o pagamento e a validação AGT estão em tabelas próprias; o estado é derivado (vw_expense_status).")
e.setdefault("indexes", []).append(["UX_EXP_SUPPLIER_DOC", "EXP_CSU_ID, EXP_SUPPLIER_DOC_NO", "EXP_SUPPLIER_DOC_NO IS NOT NULL AND EXP_CANCELLED_AT IS NULL AND EXP_IS_DELETED = {{false}}"])
e["indexes"].append(["IX_EXP_DATE", "EXP_EXPENSE_DATE", None])
add("EXPENSE_APPROVAL", [C("IS_FINAL", "BOOL", "A decisão fecha o circuito de aprovação da ronda (último nível aprovado ou rejeição).", default="FALSE")], before=None)
drop("EMPLOYEE_ADVANCE", ["SETTLED_PYI_ID"])
drop("PAYROLL_ITEM", ["ADVANCES_DEDUCTED"])
new("ems", "PAYROLL_ADVANCE_DEDUCTION", "PAD", "Desconto de adiantamento",
    "Desconto de um adiantamento (vale) numa linha do processamento de remunerações (parte do processamento, UC-EMS-07).", "T", [
    C("PYI_ID", "INT", "Linha do processamento.", fk="PAYROLL_ITEM.PYI_ID"),
    C("EAD_UID", "UUID", "Adiantamento descontado.", fk="EMPLOYEE_ADVANCE.EAD_UID", unique=True),
    C("AMOUNT", "MONEY", "Valor descontado.", check="{c} > 0")], uid=False, uc="UC-EMS-07")
AGTR = [("ACCEPTED", "Aceite"), ("REJECTED", "Recusada"), ("NOT_FOUND", "Não encontrada")]
new("ems", "SUPPLIER_INVOICE_CHECK", "SIC", "Validação da fatura do fornecedor",
    "Validação na AGT da fatura eletrónica do fornecedor associada a uma despesa (UC-EMS-10) e percentagem de IVA dedutível.", "T", [
    C("EXP_UID", "UUID", "Despesa.", fk="EXPENSE.EXP_UID", unique=True),
    C("RESULT", "VC(10)", "Resultado da validação.", check=enum(AGTR), values=AGTR),
    C("VALIDATED_AT", "TS", "Data/hora (UTC) da validação.", default="now()"),
    C("DEDUCTIBLE_TAX_PCT", "PCT", "Percentagem de IVA dedutível.", default="0"),
    C("RESPONSE", "JSON", "Resposta da AGT.", null=True)], uid=False, public="AGT — Faturação Eletrónica (validarDocumento)", uc="UC-EMS-10")
view("ems", "vw_expense_status", "Estado da despesa", """
SELECT e.exp_uid,
       CASE WHEN e.exp_cancelled_at IS NOT NULL THEN 'CANCELLED'
            WHEN COALESCE(p.paid, 0) >= e.exp_gross_amount AND e.exp_gross_amount > 0 AND a.eap_decision = 'APPROVED' THEN 'PAID'
            WHEN e.exp_submitted_at IS NULL THEN 'DRAFT'
            WHEN a.eap_decision = 'REJECTED' THEN 'REJECTED'
            WHEN a.eap_decision = 'APPROVED' THEN 'APPROVED'
            ELSE 'SUBMITTED' END AS status,
       COALESCE((SELECT max(x.eap_level) FROM ems.expense_approval x WHERE x.eap_exp_uid = e.exp_uid AND x.eap_round = e.exp_submission_round
                    AND x.eap_decision = 'APPROVED'), 0) AS approval_level_done,
       a.eap_usr_id AS decided_by, a.eap_decided_at AS decided_at,
       CASE WHEN a.eap_decision = 'REJECTED' THEN a.eap_comment END AS rejection_reason,
       COALESCE(p.paid, 0) AS paid_amount,
       k.sic_result AS agt_result, k.sic_deductible_tax_pct AS deductible_tax_pct, k.sic_validated_at AS agt_validated_at
  FROM ems.expense e
  LEFT JOIN ems.expense_approval a ON a.eap_id = (SELECT x.eap_id FROM ems.expense_approval x WHERE x.eap_exp_uid = e.exp_uid
                                                   AND x.eap_round = e.exp_submission_round AND x.eap_is_final = {{true}} ORDER BY x.eap_id DESC LIMIT 1)
  LEFT JOIN (SELECT epy_exp_uid, sum(epy_amount) AS paid FROM ems.expense_payment WHERE epy_is_deleted = {{false}} GROUP BY epy_exp_uid) p ON p.epy_exp_uid = e.exp_uid
  LEFT JOIN ems.supplier_invoice_check k ON k.sic_exp_uid = e.exp_uid
 WHERE e.exp_is_deleted = {{false}}
""", "DRAFT, SUBMITTED, APPROVED, REJECTED, PAID ou CANCELLED, derivado de EXPENSE, EXPENSE_APPROVAL (decisão final da ronda), EXPENSE_PAYMENT e SUPPLIER_INVOICE_CHECK (ADR-053).", before="vw_expense_cost")
setview("ems", "vw_expense_cost", """
SELECT e.exp_uid, e.exp_code, s.status AS exp_status, e.exp_expense_date, e.exp_exc_id, e.exp_cct_id, e.exp_vsl_id, e.exp_fis_uid, e.exp_csu_id, e.exp_cost_class,
       e.exp_cur_code, e.exp_gross_amount, e.exp_amount_aoa,
       round(e.exp_tax_amount * e.exp_exchange_rate * CASE WHEN e.exp_supplier_doc_type IN ('FT','FR') THEN COALESCE(s.deductible_tax_pct, 100) ELSE 0 END / 100.0, 2) AS deductible_vat_aoa,
       e.exp_amount_aoa - round(e.exp_tax_amount * e.exp_exchange_rate * CASE WHEN e.exp_supplier_doc_type IN ('FT','FR') THEN COALESCE(s.deductible_tax_pct, 100) ELSE 0 END / 100.0, 2) AS cost_aoa,
       s.paid_amount
  FROM ems.expense e JOIN ems.vw_expense_status s ON s.exp_uid = e.exp_uid
""")
view("ems", "vw_advance_balance", "Saldo dos adiantamentos", """
SELECT a.ead_uid, a.ead_emp_id, a.ead_amount, COALESCE(d.pad_amount, 0) AS deducted, a.ead_amount - COALESCE(d.pad_amount, 0) AS balance,
       d.pad_pyi_id AS settled_pyi_id
  FROM ems.employee_advance a
  LEFT JOIN ems.payroll_advance_deduction d ON d.pad_ead_uid = a.ead_uid
 WHERE a.ead_is_deleted = {{false}}
""", "Valor por descontar de cada adiantamento e linha do processamento que o descontou (ADR-053).")

# ================================================================== EMD
new("emd", "KPI_ALERT", "KAL", "Alerta de meta",
    "Alerta gerado quando um indicador ultrapassa o limiar de aviso ou crítico da meta (UC-EMD-06, tarefa emd.alerts).", "T", [
    C("KPI_CODE", "VC(30)", "Indicador.", fk="KPI_DEFINITION.KPI_CODE"),
    C("KPT_ID", "INT", "Meta.", fk="KPI_TARGET.KPT_ID"),
    C("VSL_ID", "INT", "Embarcação (se aplicável).", null=True, fk="VESSEL.VSL_ID"),
    C("PERIOD_START", "DATE", "Início do período avaliado."),
    C("LEVEL", "VC(8)", "Nível.", check="{c} IN ('WARNING','CRITICAL')", values=[("WARNING", "Aviso"), ("CRITICAL", "Crítico")]),
    C("VALUE", "DEC(18,4)", "Valor do indicador."),
    C("RAISED_AT", "TS", "Data/hora (UTC).", default="now()"),
    C("ACKNOWLEDGED_AT", "TS", "Visto pela Direção.", null=True)], uid=False, uniques=[["KPT_ID", "PERIOD_START", "LEVEL"]], uc="UC-EMD-06")
setview("emd", "mv_daily_sales", """
SELECT d.sdc_document_date AS sale_date, l.sdl_prd_id AS prd_id,
       sum(CASE WHEN d.sdc_doc_type = 'NC' THEN -l.sdl_quantity ELSE l.sdl_quantity END) AS quantity,
       sum(CASE WHEN d.sdc_doc_type = 'NC' THEN -l.sdl_line_net_amount ELSE l.sdl_line_net_amount END) AS net_amount,
       sum(CASE WHEN d.sdc_payment_terms = 'CREDIT' THEN l.sdl_line_net_amount END) AS credit_net_amount,
       {{bigint(count(DISTINCT d.sdc_buy_uid))}} AS buyers
  FROM fss.sales_document d JOIN fss.sales_document_line l ON l.sdl_sdc_uid = d.sdc_uid
  JOIN fss.vw_sales_document_status s ON s.sdc_uid = d.sdc_uid AND s.doc_status = 'N'
 WHERE d.sdc_doc_type IN ('FT','FR','NC')
 GROUP BY d.sdc_document_date, l.sdl_prd_id
""", "Vendas diárias por produto (vista normal; lida pelo recálculo dos indicadores, UC-EMD-08).")
setview("emd", "vw_trip_economics", """
WITH sales AS (
  SELECT COALESCE(d.sdc_fis_uid, l.lnd_fis_uid, r.lrc_fis_uid) AS fis_uid,
         sum(CASE WHEN d.sdc_doc_type = 'NC' THEN -d.sdc_net_total ELSE d.sdc_net_total END) AS revenue_net
    FROM fss.sales_document d JOIN fss.vw_sales_document_status s ON s.sdc_uid = d.sdc_uid AND s.doc_status = 'N'
    LEFT JOIN fss.landing l ON l.lnd_uid = d.sdc_lnd_uid
    LEFT JOIN fss.lot_reconciliation r ON r.lrc_lnd_uid = d.sdc_lnd_uid
   WHERE d.sdc_doc_type IN ('FT','FR','NC','ND') AND COALESCE(d.sdc_fis_uid, l.lnd_fis_uid, r.lrc_fis_uid) IS NOT NULL
   GROUP BY COALESCE(d.sdc_fis_uid, l.lnd_fis_uid, r.lrc_fis_uid)),
costs AS (
  SELECT c.exp_fis_uid AS fis_uid, sum(c.cost_aoa) AS direct_costs,
         sum(CASE WHEN e.exp_uom_code = 'LTR' THEN e.exp_quantity END) AS fuel_litres
    FROM ems.vw_expense_cost c JOIN ems.expense e ON e.exp_uid = c.exp_uid
   WHERE c.exp_status IN ('APPROVED','PAID') AND c.exp_fis_uid IS NOT NULL
   GROUP BY c.exp_fis_uid),
catch AS (
  SELECT ftv_fis_uid AS fis_uid, sum(ftv_estimated_weight_kg) AS est_catch_kg FROM fps.fishing_tanks_volumes WHERE ftv_is_deleted = {{false}} GROUP BY ftv_fis_uid)
SELECT f.fis_uid, f.fis_code, f.fis_vsl_id, {{date(st.actual_departure_at)}} AS trip_date,
       {{seconds(st.actual_departure_at, st.actual_return_at)}} / 86400.0 AS days_at_sea,
       COALESCE(s.revenue_net, 0) AS revenue_net,
       COALESCE(c.direct_costs, 0) AS direct_costs,
       COALESCE(s.revenue_net, 0) - COALESCE(c.direct_costs, 0) AS margin,
       CASE WHEN COALESCE(s.revenue_net, 0) > 0 THEN (COALESCE(s.revenue_net, 0) - COALESCE(c.direct_costs, 0)) / s.revenue_net END AS margin_pct,
       COALESCE(k.est_catch_kg, 0) AS est_catch_kg,
       c.fuel_litres,
       CASE WHEN st.actual_return_at > st.actual_departure_at
            THEN COALESCE(k.est_catch_kg, 0) / ({{seconds(st.actual_departure_at, st.actual_return_at)}} / 86400.0) END AS cpue_kg_per_day
  FROM fps.fishing f
  JOIN fps.vw_fishing_status st ON st.fis_uid = f.fis_uid AND st.status = 'COMPLETED'
  LEFT JOIN sales s ON s.fis_uid = f.fis_uid
  LEFT JOIN costs c ON c.fis_uid = f.fis_uid
  LEFT JOIN catch k ON k.fis_uid = f.fis_uid
""")

# ================================================================== PLT
drop("APP_USER", ["TWO_FACTOR_ENABLED", "POS_PIN_HASH", "LAST_LOGIN_AT"])
drop("DEVICE", ["STATUS", "APP_VERSION", "LAST_SYNC_AT"])
T["DEVICE"][1]["desc"] += " O registo é feito pelo próprio dispositivo (UC-PLT-03a); a aprovação está em DEVICE_APPROVAL e o estado é derivado (vw_device_status)."
add("SYNC_CHECKPOINT", [C("APP_VERSION", "VC(20)", "Versão da app no último contacto.", null=True),
                        C("LAST_SYNC_AT", "TS", "Última sincronização (envio ou receção).", null=True)])
new("plt", "USER_CREDENTIAL", "UCR", "Credenciais do utilizador",
    "PIN do utilizador (bordo e supervisor do POS) e indicação do segundo fator ativo (UC-PLT-14). O segredo TOTP fica no Identity do catálogo.", "S", [
    C("USR_ID", "UUID", "Utilizador.", fk="APP_USER.USR_ID", unique=True),
    C("PIN_HASH", "VC(200)", "Hash do PIN (PBKDF2).", null=True),
    C("TWO_FACTOR_ENABLED", "BOOL", "Segundo fator ativo.", default="FALSE"),
    C("CHANGED_AT", "TS", "Última alteração.", default="now()")], uid=False, public="RFC 6238 (TOTP); NIST SP 800-132 (PBKDF2)", uc="UC-PLT-14")
new("plt", "DEVICE_APPROVAL", "DAP", "Aprovação do dispositivo",
    "Aprovação, bloqueio ou retirada de um tablet ou POS registado, pelo administrador (UC-PLT-03b). Vale a decisão mais recente.", "S", [
    C("DEV_ID", "UUID", "Dispositivo.", fk="DEVICE.DEV_ID"),
    C("DECISION", "VC(10)", "Decisão.", check="{c} IN ('APPROVED','BLOCKED','RETIRED')",
      values=[("APPROVED", "Aprovado"), ("BLOCKED", "Bloqueado"), ("RETIRED", "Retirado")]),
    C("DECIDED_BY", "UUID", "Administrador.", null=True),
    C("DECIDED_AT", "TS", "Data/hora (UTC).", default="now()"),
    C("REASON", "VC(300)", "Motivo.", null=True)], uid=False, uc="UC-PLT-03b")
new("plt", "BACKUP_RECORD", "BKR", "Cópia de segurança",
    "Registo de cada cópia de segurança da base da empresa (UC-PLT-10).", "S", [
    C("STARTED_AT", "TS", "Início.", default="now()"),
    C("FINISHED_AT", "TS", "Fim.", null=True),
    C("SIZE_BYTES", "BIGINT", "Tamanho.", null=True),
    C("LOCATION", "VC(300)", "Local de armazenamento."),
    C("RESULT", "VC(10)", "Resultado.", check="{c} IN ('RUNNING','OK','FAILED')", default="'RUNNING'"),
    C("MESSAGE", "VC(500)", "Mensagem de erro.", null=True)], uid=False, uc="UC-PLT-10")
view("plt", "vw_device_status", "Estado do dispositivo", """
SELECT d.dev_id,
       CASE WHEN d.dev_is_active = {{false}} THEN 'RETIRED' WHEN a.dap_decision IS NULL THEN 'PENDING' WHEN a.dap_decision = 'APPROVED' THEN 'ACTIVE' ELSE a.dap_decision END AS status,
       a.dap_decided_at AS decided_at, a.dap_decided_by AS decided_by,
       (SELECT max(c.syc_last_sync_at) FROM plt.sync_checkpoint c WHERE c.syc_dev_id = d.dev_id) AS last_sync_at,
       (SELECT c.syc_app_version FROM plt.sync_checkpoint c WHERE c.syc_dev_id = d.dev_id AND c.syc_app_version IS NOT NULL ORDER BY c.syc_last_sync_at DESC LIMIT 1) AS app_version
  FROM plt.device d
  LEFT JOIN plt.device_approval a ON a.dap_id = (SELECT x.dap_id FROM plt.device_approval x WHERE x.dap_dev_id = d.dev_id ORDER BY x.dap_decided_at DESC, x.dap_id DESC LIMIT 1)
""", "PENDING, ACTIVE, BLOCKED ou RETIRED (DEVICE_APPROVAL), última sincronização e versão da app (SYNC_CHECKPOINT) (ADR-053).")

# ================================================================== CAT
drop("TENANT", ["STATUS", "STATUS_REASON", "PRIMARY_COLOR", "LOGO", "LOGO_MIME", "LOGO_UPDATED_AT"])
add("TENANT", [C("PROVISION_ERROR", "VC(500)", "Erro do último aprovisionamento falhado (a empresa fica FAILED até novo aprovisionamento).", null=True),
               C("ARCHIVED_AT", "TS", "Data/hora em que a empresa foi arquivada.", null=True)])
new("cat", "COMPANY_BRANDING", "TBR", "Imagem da empresa", "Logótipo e cor principal da empresa (UC-CAT-04).", "S", [
    C("TNT_ID", "INT", "Empresa.", fk="TENANT.TNT_ID", unique=True),
    C("PRIMARY_COLOR", "CH(7)", "Cor principal (#RRGGBB).", null=True),
    C("LOGO", "BYTES", "Logótipo.", null=True),
    C("LOGO_MIME", "VC(40)", "Tipo MIME do logótipo.", null=True),
    C("LOGO_UPDATED_AT", "TS", "Última alteração do logótipo.", null=True)], uid=False, uc="UC-CAT-04")
new("cat", "COMPANY_SUSPENSION", "TSU", "Suspensão da empresa",
    "Suspensão e reativação de uma empresa (UC-CAT-05); está suspensa enquanto houver uma suspensão sem data de reativação.", "S", [
    C("TNT_ID", "INT", "Empresa.", fk="TENANT.TNT_ID"),
    C("REASON", "VC(300)", "Motivo."),
    C("SUSPENDED_AT", "TS", "Início.", default="now()"),
    C("SUSPENDED_BY", "UUID", "Operador.", null=True),
    C("REACTIVATED_AT", "TS", "Reativação.", null=True),
    C("REACTIVATED_BY", "UUID", "Operador da reativação.", null=True)], uid=False, uc="UC-CAT-05")
view("cat", "vw_tenant_status", "Estado da empresa", """
SELECT t.tnt_id,
       CASE WHEN t.tnt_archived_at IS NOT NULL THEN 'ARCHIVED'
            WHEN EXISTS (SELECT 1 FROM cat.company_suspension s WHERE s.tsu_tnt_id = t.tnt_id AND s.tsu_reactivated_at IS NULL) THEN 'SUSPENDED'
            WHEN t.tnt_provisioned_at IS NOT NULL THEN 'ACTIVE'
            WHEN t.tnt_provision_error IS NOT NULL THEN 'FAILED'
            ELSE 'PROVISIONING' END AS status,
       (SELECT s.tsu_reason FROM cat.company_suspension s WHERE s.tsu_tnt_id = t.tnt_id AND s.tsu_reactivated_at IS NULL ORDER BY s.tsu_suspended_at DESC LIMIT 1) AS status_reason,
       (SELECT m.tmg_name FROM cat.tenant_migration m WHERE m.tmg_tnt_id = t.tnt_id ORDER BY m.tmg_name DESC LIMIT 1) AS last_migration
  FROM cat.tenant t
""", "PROVISIONING, ACTIVE, SUSPENDED, ARCHIVED ou FAILED, motivo da suspensão e última migração aplicada (ADR-053).")

for s, d in F.items():
    (M / f"{s}.json").write_text(json.dumps(d, ensure_ascii=False, indent=1) + "\n")
print("ok:", sum(len(d["tables"]) for d in F.values()), "tabelas,", sum(len(d["views"]) for d in F.values()), "vistas")
