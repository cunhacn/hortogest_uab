# HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
# Copyright (c) Carlos Cunha 2026
"""v5.1 — converte uma única vez os dados de demonstração (db/seed/demo.xml) para o modelo CRUD/AD, com a mesma
correspondência da migração db/migrations/2026-12-15_crudad.sql (partidas, fins e cancelamentos das pescas, presenças,
crédito dos compradores, estado inicial das embarcações)."""
import pathlib, sys, uuid
ROOT = pathlib.Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "db"))
import dataset_xml as dx  # noqa: E402

path = ROOT / "db" / "seed" / "demo.xml"
x = dx.read(path)
T = {t["table"]: t for t in x["tables"]}
if "fps.fishing_departure" in T: sys.exit("demo.xml já convertido")
order = [t["table"] for t in x["tables"]]
def table(name, after):
    t = {"table": name, "match": [], "rows": []}
    x["tables"].insert(next(i for i, tt in enumerate(x["tables"]) if tt["table"] == after) + 1, t)
    T[name] = t
    return t
def uid(seed): return str(uuid.uuid5(uuid.NAMESPACE_URL, "hortogest:v5.1:" + seed))
def std(p, created, sync=True):
    r = {f"{p}_created_at": created, f"{p}_row_version": "1", f"{p}_created_by": None, f"{p}_updated_at": None, f"{p}_updated_by": None}
    if sync: r |= {f"{p}_is_deleted": "false", f"{p}_origin_dev_id": None}
    return r
chg = T["plt.change_log"]["rows"]
next_chg = [max(int(r["chg_id"]) for r in chg) + 1]
def log(table_name, key, at, vsl):
    chg.append({"chg_id": str(next_chg[0]), "chg_row_key": key, "chg_operation": "I", "chg_changed_at": at, "chg_table_name": table_name, "chg_scope_vsl_id": vsl})
    next_chg[0] += 1

# ---------------------------------------------------------------- FPS: pescas
fis = {r["fis_uid"]: r for r in T["fps.fishing"]["rows"]}
fdp = table("fps.fishing_departure", "fps.fishing_crew")
dat = table("fps.departure_attendance", "fps.fishing_departure")
fcm = table("fps.fishing_completion", "fps.departure_attendance")
fcn = table("fps.fishing_cancellation", "fps.fishing_completion")
dep_of = {}
for r in T["fps.fishing"]["rows"]:
    at = r["fis_updated_at"] or r["fis_created_at"]
    if r.get("fis_actual_departure_at"):
        k = uid("fdp:" + r["fis_uid"]); dep_of[r["fis_uid"]] = k
        fdp["rows"].append({"fdp_uid": k, "fdp_fis_uid": r["fis_uid"], "fdp_actual_departure_at": r["fis_actual_departure_at"],
                            "fdp_departure_por_id": r["fis_departure_por_id"], "fdp_master_emp_id": r["fis_master_emp_id"],
                            "fdp_fuel_on_board_l": None, "fdp_engine_hours": None, "fdp_remarks": None} | std("fdp", at))
        log("FISHING_DEPARTURE", k, at, r["fis_vsl_id"])
    if r["fis_status"] == "COMPLETED":
        k = uid("fcm:" + r["fis_uid"])
        fcm["rows"].append({"fcm_uid": k, "fcm_fis_uid": r["fis_uid"], "fcm_actual_return_at": r["fis_actual_return_at"],
                            "fcm_landing_por_id": r["fis_landing_por_id"] or r["fis_departure_por_id"], "fcm_fuel_left_l": None,
                            "fcm_miles_nm": None, "fcm_engine_hours": None, "fcm_remarks": None} | std("fcm", at))
        log("FISHING_COMPLETION", k, at, r["fis_vsl_id"])
    if r["fis_status"] == "CANCELLED":
        k = uid("fcn:" + r["fis_uid"])
        fcn["rows"].append({"fcn_uid": k, "fcn_fis_uid": r["fis_uid"], "fcn_reason_code": r["fis_cancel_reason_code"] or "OTHER",
                            "fcn_reason_text": r["fis_cancel_reason_text"], "fcn_cancelled_at": at, "fcn_source": "MANUAL"} | std("fcn", at))
        log("FISHING_CANCELLATION", k, at, r["fis_vsl_id"])
    for c in ("fis_status", "fis_actual_departure_at", "fis_actual_return_at", "fis_landing_por_id", "fis_risk_level",
              "fis_cancel_reason_code", "fis_cancel_reason_text", "fis_pending_reason"):
        r.pop(c, None)
    r |= {"fis_red_risk_auth_by": None, "fis_red_risk_auth_at": None, "fis_red_risk_auth_reason": None}
for c in T["fps.fishing_crew"]["rows"]:
    f = c["fsc_fis_uid"]
    if f in dep_of and c.get("fsc_present") is not None:
        k = uid("dat:" + c["fsc_uid"])
        dat["rows"].append({"dat_uid": k, "dat_fdp_uid": dep_of[f], "dat_emp_id": c["fsc_emp_id"], "dat_ejc_id": c["fsc_ejc_id"],
                            "dat_present": c["fsc_present"], "dat_last_minute": "false" if c.get("fsc_is_planned", "true") == "true" else "true",
                            "dat_absence_reason": c.get("fsc_absence_reason")} | std("dat", c["fsc_created_at"]))
        log("DEPARTURE_ATTENDANCE", k, c["fsc_created_at"], fis[f]["fis_vsl_id"])
    for k in ("fsc_is_planned", "fsc_present", "fsc_boarded_at", "fsc_disembarked_at", "fsc_absence_reason"):
        c.pop(k, None)
x["tables"].remove(T.pop("fps.fishing_status_change"))
chg[:] = [r for r in chg if r["chg_table_name"] != "FISHING_STATUS_CHANGE"]

# ---------------------------------------------------------------- FPS: estado inicial das embarcações
vsc = T["fps.vessel_status_change"]["rows"]
first = {}
for r in sorted(vsc, key=lambda r: r["vsc_changed_at"]):
    first.setdefault(r["vsc_vsl_id"], r)
next_vsc = max(int(r["vsc_id"]) for r in vsc) + 1
for v in T["fps.vessel"]["rows"]:
    initial = first[v["vsl_id"]]["vsc_from_vss_id"] if v["vsl_id"] in first else v["vsl_vss_id"]
    if initial:
        vsc.insert(0, {"vsc_id": str(next_vsc), "vsc_vsl_id": v["vsl_id"], "vsc_from_vss_id": None, "vsc_to_vss_id": initial,
                       "vsc_changed_at": v["vsl_created_at"], "vsc_vse_uid": None, "vsc_reason": "Estado inicial (v5.1)"} | std("vsc", v["vsl_created_at"]))
        log("VESSEL_STATUS_CHANGE", str(next_vsc), v["vsl_created_at"], v["vsl_id"])
        next_vsc += 1
    v.pop("vsl_vss_id")

# ---------------------------------------------------------------- FSS: crédito dos compradores
bcr = table("fss.buyer_credit", "fss.buyer")
for b in T["fss.buyer"]["rows"]:
    if b.get("buy_credit_authorized") == "true":
        k = uid("bcr:" + b["buy_uid"])
        bcr["rows"].append({"bcr_uid": k, "bcr_buy_uid": b["buy_uid"], "bcr_credit_limit": b["buy_credit_limit"], "bcr_term_days": b["buy_credit_term_days"],
                            "bcr_valid_from": "2026-01-01",   # antes de todas as vendas de demonstração "bcr_valid_to": None, "bcr_authorized_by": b["buy_credit_authorized_by"],
                            "bcr_authorized_at": b["buy_credit_authorized_at"] or b["buy_created_at"], "bcr_reason": None} | std("bcr", b["buy_created_at"]))
        log("BUYER_CREDIT", k, b["buy_created_at"], None)
    for c in ("buy_credit_authorized", "buy_credit_limit", "buy_credit_term_days", "buy_credit_authorized_by", "buy_credit_authorized_at", "buy_status"):
        b.pop(c, None)

# ---------------------------------------------------------------- EMS: adiantamentos (sem processamentos na demonstração)
for a in T["ems.employee_advance"]["rows"]:
    assert a.pop("ead_settled_pyi_id", None) is None

chg.sort(key=lambda r: int(r["chg_id"]))
dx.write(path, x["dataset"], x["tables"], x["description"], x["capturedAt"], x["base"])
print("demo.xml convertido:", {k: len(T[k]["rows"]) for k in ("fps.fishing_departure", "fps.departure_attendance", "fps.fishing_completion", "fss.buyer_credit")})
