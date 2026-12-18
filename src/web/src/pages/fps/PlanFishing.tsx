/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useEffect, useMemo, useState } from "react";
import { useNavigate, useParams } from "@tanstack/react-router";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, qs, type RuleViolation } from "../../api/client";
import { RISK, daysUntil, fmtDate, fmtNum, fmtTime } from "../../api/format";
import { useEmployees, useOptions, useRef, useVessels } from "../../api/hooks";
import { isoToLocal } from "../../components/Form";
import {
  Card,
  Chip,
  ErrorBox,
  Field,
  Loading,
  RuleList,
  useToast,
} from "../../components/ui";
import { CrumbLabel } from "../../components/Crumbs";

interface Eligibility {
  eligible: boolean;
  checks: { ruleId: string; ok: boolean; messages: string[] }[];
  violations: RuleViolation[];
  riskLevel: string | null;
  warnings: RuleViolation[];
}
export interface Forecast {
  area: { id: number; name: string };
  riskLevel: string | null;
  attribution: string;
  climate: {
    at: string;
    windKn: number | null;
    gustKn: number | null;
    beaufort: number | null;
    waveM: number | null;
    seaTempC: number | null;
  }[];
  currents: {
    at: string;
    velocityKn: number | null;
    directionDeg: number | null;
  }[];
  tides: {
    at: string;
    type: string;
    heightM: number;
    moonPhase: string | null;
  }[];
}
interface CrewSel {
  employeeId: number;
  jobCategoryId: number;
}
interface BoatSel {
  boatId: number;
  skipperName: string;
  crewCount: number;
  paymentType: string;
  agreedAmount: number;
  agreedBoxes: number;
}
interface Visitor {
  uid?: string;
  fullName: string;
  purpose: string;
  idDocNo?: string;
  phone?: string;
}

const CHECK_LABEL: Record<string, string> = {
  "FPL-002": "Embarcação num estado que permite pescar",
  "FPL-006": "Licença de pesca e certificados obrigatórios válidos",
  "FPL-007": "Licença válida com margem mínima na data da partida",
  "FPL-010": "Manutenção preventiva dentro do prazo",
};

/** Debounce simples para pedir as verificações ao servidor enquanto o utilizador escreve. */
function useDebounced<T>(value: T, ms = 400) {
  const [v, setV] = useState(value);
  useEffect(() => {
    const t = setTimeout(() => setV(value), ms);
    return () => clearTimeout(t);
  }, [value, ms]);
  return v;
}

function defaultDeparture() {
  const d = new Date();
  d.setDate(d.getDate() + 1);
  d.setHours(4, 30, 0, 0);
  return d;
}

/** Planear / editar pesca (FPS-RF-002) com verificação de regras pelo servidor em tempo real. */
export function PlanFishing() {
  const params = useParams({ strict: false }) as { uid?: string };
  const editing = params.uid;
  const nav = useNavigate();
  const qc = useQueryClient();
  const toast = useToast();
  const vessels = useVessels();
  const employees = useEmployees(true);
  const ports = useOptions("PORT", "por_id", "por_name");
  const areas = useOptions(
    "FISHING_AREA",
    "fia_id",
    (r) =>
      `${r.fia_name}${r.fia_distance_from_port_nm ? ` · ${r.fia_distance_from_port_nm} NM` : ""}`,
  );
  const fish = useOptions(
    "FISH",
    "fsh_id",
    (r) =>
      `${r.fsh_name_pt}${r.fsh_scientific_name ? ` — ${r.fsh_scientific_name}` : ""}`,
  );
  const boatsRef = useRef("BOATS");
  const cats = useRef("EMPLOYEE_JOB_CATEGORY");
  const existing = useQuery({
    queryKey: ["fishing", editing],
    enabled: !!editing,
    queryFn: () => api.get<FishingDetailData>(`/api/v1/fps/fishing/${editing}`),
  });

  const dep0 = defaultDeparture();
  const [form, setForm] = useState({
    vesselId: "",
    departure: isoToLocal(dep0.toISOString()),
    ret: isoToLocal(new Date(dep0.getTime() + 13.5 * 3600_000).toISOString()),
    portId: "1",
    areaId: "",
    fishId: "",
    masterId: "",
    remarks: "",
  });
  const [crew, setCrew] = useState<CrewSel[]>([]);
  const [boats, setBoats] = useState<BoatSel[]>([]);
  const [visitors, setVisitors] = useState<Visitor[]>([]);
  const [loaded, setLoaded] = useState(false);
  const set = (k: keyof typeof form) => (e: { target: { value: string } }) =>
    setForm((f) => ({ ...f, [k]: e.target.value }));

  useEffect(() => {
    if (!vessels.data || form.vesselId) return;
    const first =
      vessels.data.find((v) => v.isActive && v.status.allowsFishing) ??
      vessels.data[0];
    if (first && !editing)
      setForm((f) => ({ ...f, vesselId: String(first.id) }));
  }, [vessels.data, form.vesselId, editing]);

  useEffect(() => {
    const d = existing.data;
    if (!d || loaded) return;
    const f = d.fishing;
    setForm({
      vesselId: String(f.vesselId),
      departure: isoToLocal(f.plannedDepartureAt),
      ret: isoToLocal(f.plannedReturnAt),
      portId: String(f.departurePortId),
      areaId: f.areaId ? String(f.areaId) : "",
      fishId: f.targetFishId ? String(f.targetFishId) : "",
      masterId: f.masterEmployeeId ? String(f.masterEmployeeId) : "",
      remarks: f.remarks ?? "",
    });
    setCrew(
      d.crew.map((c) => ({
        employeeId: c.employeeId,
        jobCategoryId: c.jobCategoryId,
      })),
    );
    setBoats(
      d.supportBoats.map((b) => ({
        boatId: b.boatId,
        skipperName: b.skipperName ?? "",
        crewCount: b.crewCount ?? 0,
        paymentType: b.paymentType,
        agreedAmount: b.agreedAmount,
        agreedBoxes: b.agreedBoxes,
      })),
    );
    setVisitors(
      d.visitors.map((v) => ({
        uid: v.uid,
        fullName: v.fullName,
        purpose: v.purpose,
        idDocNo: v.idDocNo ?? "",
        phone: v.phone ?? "",
      })),
    );
    setLoaded(true);
  }, [existing.data, loaded]);

  const depIso = form.departure ? new Date(form.departure).toISOString() : "";
  const retIso = form.ret ? new Date(form.ret).toISOString() : "";
  const key = useDebounced({
    vesselId: form.vesselId,
    depIso,
    retIso,
    areaId: form.areaId,
  });
  const elig = useQuery({
    queryKey: ["eligibility", key],
    enabled: !!key.vesselId && !!key.depIso,
    queryFn: () =>
      api.get<Eligibility>(
        `/api/v1/fps/fishing/eligibility${qs({ vesselId: key.vesselId, departure: key.depIso, return: key.retIso, areaId: key.areaId })}`,
      ),
  });
  const forecast = useQuery({
    queryKey: ["forecast", key.areaId, key.depIso, key.retIso],
    enabled: !!key.areaId && !!key.depIso,
    queryFn: () =>
      api.get<Forecast>(
        `/api/v1/fps/environment/forecast${qs({ areaId: key.areaId, from: key.depIso, to: key.retIso })}`,
      ),
  });
  const crewKey = useDebounced(JSON.stringify({ crew, depIso, retIso }));
  const crewCheck = useQuery({
    queryKey: ["crew-check", editing, crewKey],
    enabled: crew.length > 0 && !!depIso && !!retIso,
    queryFn: () =>
      api.post<{ ok: boolean; violations: RuleViolation[] }>(
        "/api/v1/fps/fishing/crew-check",
        {
          fishingUid: editing,
          plannedDepartureAt: depIso,
          plannedReturnAt: retIso,
          crew,
        },
      ),
  });

  const capacity = (existing.data?.fishing.vesselCapacity ?? null) as
    | number
    | null;
  const empById = useMemo(
    () => new Map((employees.data ?? []).map((e) => [e.id, e])),
    [employees.data],
  );
  const masters = (employees.data ?? []).filter((e) => e.canBeMaster);
  const crewViolations = crewCheck.data?.violations ?? [];
  const violationsFor = (name: string) =>
    crewViolations.filter((v) => v.message.startsWith(name));

  const save = useMutation({
    mutationFn: async () => {
      const body = {
        vesselId: Number(form.vesselId),
        plannedDepartureAt: depIso,
        plannedReturnAt: retIso,
        departurePortId: Number(form.portId),
        areaId: form.areaId ? Number(form.areaId) : null,
        targetFishId: form.fishId ? Number(form.fishId) : null,
        masterEmployeeId: form.masterId ? Number(form.masterId) : null,
        remarks: form.remarks || null,
      };
      const uid = editing
        ? (await api.put(`/api/v1/fps/fishing/${editing}`, body, {
            ifMatch: existing.data?.fishing.rowVersion,
          }),
          editing)
        : (await api.post<{ uid: string }>("/api/v1/fps/fishing", body)).uid;
      await api.put(`/api/v1/fps/fishing/${uid}/crew`, {
        crew: crew.map((c) => ({ ...c, sharePoints: null })),
        supportBoats: boats,
        visitors: visitors.filter((v) => v.fullName.trim()),
      });
      return uid;
    },
    onSuccess: (uid) => {
      qc.invalidateQueries({ queryKey: ["fishing"] });
      qc.invalidateQueries({ queryKey: ["fps-summary"] });
      toast(editing ? "Pesca atualizada." : "Pesca planeada.");
      nav({ to: "/fishing/$uid", params: { uid } });
    },
  });

  if (
    vessels.isPending ||
    employees.isPending ||
    (editing && existing.isPending)
  )
    return <Loading />;
  const toggleCrew = (id: number, catId: number) =>
    setCrew((c) =>
      c.some((x) => x.employeeId === id)
        ? c.filter((x) => x.employeeId !== id)
        : [...c, { employeeId: id, jobCategoryId: catId }],
    );
  const masterCat = (cats.data ?? []).find((c) => c.ejc_can_be_master)
    ?.ejc_id as number | undefined;
  const pickMaster = (id: string) => {
    setForm((f) => ({ ...f, masterId: id }));
    const e = empById.get(Number(id));
    if (e && !crew.some((c) => c.employeeId === e.id))
      setCrew((c) => [
        { employeeId: e.id, jobCategoryId: masterCat ?? e.jobCategoryId },
        ...c,
      ]);
  };
  const blocking =
    (elig.data && !elig.data.eligible) || crewViolations.length > 0;

  return (
    <>
      <div className="between">
        <div>
          <CrumbLabel label={editing ? existing.data?.fishing.code : null} />
          <h1>
            {editing
              ? `Editar pesca ${existing.data?.fishing.code}`
              : "Planear pesca"}
          </h1>
          <div className="sub">
            {editing
              ? existing.data?.fishing.status
              : "nova pesca · o código é atribuído ao gravar"}
          </div>
        </div>
        <div className="row" style={{ gap: 8 }}>
          <button className="btn" onClick={() => history.back()}>
            Cancelar
          </button>
          <button
            className="btn pri"
            disabled={save.isPending || blocking || !form.vesselId}
            onClick={() => save.mutate()}
            title={blocking ? "Corrija as regras assinaladas" : undefined}
          >
            {save.isPending ? "A gravar…" : "Guardar pesca planeada"}
          </button>
        </div>
      </div>
      <ErrorBox error={save.error} />
      <div className="row" style={{ alignItems: "flex-start" }}>
        <div className="col" style={{ flex: 1.45 }}>
          <Card title="Dados da pesca">
            <div className="form-grid">
              <Field label="Embarcação *">
                <select
                  className="input"
                  aria-label="Embarcação"
                  value={form.vesselId}
                  onChange={set("vesselId")}
                >
                  {vessels
                    .data!.filter((v) => v.isActive)
                    .map((v) => (
                      <option key={v.id} value={v.id}>
                        {v.name} · {v.status.name}
                      </option>
                    ))}
                </select>
              </Field>
              <Field label="Mestre">
                <select
                  className="input"
                  aria-label="Mestre"
                  value={form.masterId}
                  onChange={(e) => pickMaster(e.target.value)}
                >
                  <option value="">—</option>
                  {masters.map((m) => (
                    <option key={m.id} value={m.id}>
                      {m.fullName}
                    </option>
                  ))}
                </select>
              </Field>
              <Field label="Partida planeada *">
                <input
                  className="input"
                  aria-label="Partida planeada"
                  type="datetime-local"
                  value={form.departure}
                  onChange={set("departure")}
                />
              </Field>
              <Field label="Regresso planeado *">
                <input
                  className="input"
                  aria-label="Regresso planeado"
                  type="datetime-local"
                  value={form.ret}
                  onChange={set("ret")}
                />
              </Field>
              <Field label="Porto de partida *">
                <select
                  className="input"
                  aria-label="Porto de partida"
                  value={form.portId}
                  onChange={set("portId")}
                >
                  {ports.map((p) => (
                    <option key={p.value} value={p.value}>
                      {p.label}
                    </option>
                  ))}
                </select>
              </Field>
              <Field label="Zona de pesca (FAO 47)">
                <select
                  className="input"
                  aria-label="Zona de pesca"
                  value={form.areaId}
                  onChange={set("areaId")}
                >
                  <option value="">—</option>
                  {areas.map((p) => (
                    <option key={p.value} value={p.value}>
                      {p.label}
                    </option>
                  ))}
                </select>
              </Field>
              <Field label="Espécie-alvo (ASFIS)">
                <select
                  className="input"
                  aria-label="Espécie-alvo"
                  value={form.fishId}
                  onChange={set("fishId")}
                >
                  <option value="">—</option>
                  {fish.map((p) => (
                    <option key={p.value} value={p.value}>
                      {p.label}
                    </option>
                  ))}
                </select>
              </Field>
              <Field label="Observações">
                <input
                  className="input"
                  value={form.remarks}
                  onChange={set("remarks")}
                />
              </Field>
            </div>
          </Card>
          <Card
            flush
            title={`Tripulação (${crew.length}${capacity ? ` de ${capacity} lugares` : ""})`}
          >
            <table>
              <thead>
                <tr>
                  <th />
                  <th>Tripulante</th>
                  <th>Função</th>
                  <th>Cédula marítima</th>
                  <th>Situação</th>
                  <th className="r">Pontos</th>
                </tr>
              </thead>
              <tbody>
                {(employees.data ?? []).map((e) => {
                  const sel = crew.some((c) => c.employeeId === e.id);
                  const vs = sel ? violationsFor(e.fullName) : [];
                  const book = e.seafarerBookExpiry
                    ? daysUntil(e.seafarerBookExpiry)
                    : null;
                  return (
                    <tr key={e.id} className={vs.length ? "bad" : ""}>
                      <td>
                        <input
                          type="checkbox"
                          aria-label={`Escalar ${e.fullName}`}
                          checked={sel}
                          onChange={() => toggleCrew(e.id, e.jobCategoryId)}
                        />
                      </td>
                      <td>
                        <b>{e.fullName}</b>
                        {e.shortName && (
                          <div className="small muted">{e.shortName}</div>
                        )}
                      </td>
                      <td>{e.jobCategory}</td>
                      <td>
                        {book === null ? (
                          <Chip kind="r">em falta</Chip>
                        ) : book < 0 ? (
                          <Chip kind="r">caducada</Chip>
                        ) : book <= 30 ? (
                          <Chip kind="a">
                            expira {fmtDate(e.seafarerBookExpiry)}
                          </Chip>
                        ) : (
                          <Chip kind="g">válida</Chip>
                        )}
                      </td>
                      <td>
                        {vs.length ? (
                          vs.map((v, i) => (
                            <Chip key={i} kind="r" title={v.message}>
                              {v.ruleId}
                            </Chip>
                          ))
                        ) : e.currentAbsence ? (
                          <Chip kind="a">ausente hoje</Chip>
                        ) : (
                          <span className="muted small">disponível</span>
                        )}
                      </td>
                      <td className="r num">{fmtNum(e.sharePoints, 1)}</td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
            {crewViolations.length > 0 && (
              <div style={{ padding: "8px 16px" }}>
                <RuleList violations={crewViolations} />
              </div>
            )}
          </Card>
          <Card title="Barcos de apoio e visitantes">
            <h3 style={{ marginBottom: 8 }}>Barcos de apoio</h3>
            {(boatsRef.data ?? [])
              .filter((b) => b.bts_is_active !== false)
              .map((b) => {
                const sel = boats.find((x) => x.boatId === b.bts_id);
                return (
                  <div
                    key={String(b.bts_id)}
                    className="row"
                    style={{ alignItems: "center", gap: 8, marginBottom: 6 }}
                  >
                    <label style={{ width: 150 }}>
                      <input
                        type="checkbox"
                        checked={!!sel}
                        onChange={() =>
                          setBoats(
                            sel
                              ? boats.filter((x) => x !== sel)
                              : [
                                  ...boats,
                                  {
                                    boatId: b.bts_id as number,
                                    skipperName: "",
                                    crewCount: 2,
                                    paymentType: "FISH",
                                    agreedAmount: 0,
                                    agreedBoxes: 0,
                                  },
                                ],
                          )
                        }
                      />{" "}
                      {String(b.bts_name)}
                    </label>
                    {sel && (
                      <>
                        <input
                          className="input"
                          placeholder="Responsável"
                          value={sel.skipperName}
                          onChange={(e) =>
                            setBoats(
                              boats.map((x) =>
                                x === sel
                                  ? { ...x, skipperName: e.target.value }
                                  : x,
                              ),
                            )
                          }
                        />
                        <select
                          className="input"
                          style={{ width: 130 }}
                          value={sel.paymentType}
                          onChange={(e) =>
                            setBoats(
                              boats.map((x) =>
                                x === sel
                                  ? { ...x, paymentType: e.target.value }
                                  : x,
                              ),
                            )
                          }
                        >
                          <option value="FISH">Em peixe</option>
                          <option value="CASH">Em dinheiro</option>
                          <option value="MIXED">Misto</option>
                        </select>
                        <input
                          className="input"
                          type="number"
                          style={{ width: 100 }}
                          title="Caixas acordadas"
                          value={sel.agreedBoxes}
                          onChange={(e) =>
                            setBoats(
                              boats.map((x) =>
                                x === sel
                                  ? {
                                      ...x,
                                      agreedBoxes: Number(e.target.value),
                                    }
                                  : x,
                              ),
                            )
                          }
                        />
                        <input
                          className="input"
                          type="number"
                          style={{ width: 120 }}
                          title="Valor acordado (Kz)"
                          value={sel.agreedAmount}
                          onChange={(e) =>
                            setBoats(
                              boats.map((x) =>
                                x === sel
                                  ? {
                                      ...x,
                                      agreedAmount: Number(e.target.value),
                                    }
                                  : x,
                              ),
                            )
                          }
                        />
                      </>
                    )}
                  </div>
                );
              })}
            <h3 style={{ margin: "12px 0 8px" }}>
              Visitantes (FPL-011: contam para a lotação)
            </h3>
            {visitors.map((v, i) => (
              <div key={i} className="row" style={{ gap: 8, marginBottom: 6 }}>
                <input
                  className="input"
                  placeholder="Nome"
                  value={v.fullName}
                  onChange={(e) =>
                    setVisitors(
                      visitors.map((x, j) =>
                        j === i ? { ...x, fullName: e.target.value } : x,
                      ),
                    )
                  }
                />
                <select
                  className="input"
                  style={{ width: 150 }}
                  value={v.purpose}
                  onChange={(e) =>
                    setVisitors(
                      visitors.map((x, j) =>
                        j === i ? { ...x, purpose: e.target.value } : x,
                      ),
                    )
                  }
                >
                  <option value="INSPECTOR">Inspetor</option>
                  <option value="OBSERVER">Observador</option>
                  <option value="TECHNICIAN">Técnico</option>
                  <option value="GUEST">Convidado</option>
                  <option value="OTHER">Outro</option>
                </select>
                <input
                  className="input"
                  style={{ width: 160 }}
                  placeholder="N.º documento"
                  value={v.idDocNo ?? ""}
                  onChange={(e) =>
                    setVisitors(
                      visitors.map((x, j) =>
                        j === i ? { ...x, idDocNo: e.target.value } : x,
                      ),
                    )
                  }
                />
                <button
                  className="btn danger"
                  onClick={() =>
                    setVisitors(visitors.filter((_, j) => j !== i))
                  }
                >
                  ×
                </button>
              </div>
            ))}
            <button
              className="btn"
              onClick={() =>
                setVisitors([
                  ...visitors,
                  { fullName: "", purpose: "OBSERVER" },
                ])
              }
            >
              + Visitante
            </button>
          </Card>
        </div>
        <div className="col" style={{ flex: 1 }}>
          <Card title="Verificação de regras (servidor)">
            {elig.isFetching && !elig.data ? (
              <Loading label="A verificar…" />
            ) : (
              elig.data && (
                <>
                  {elig.data.checks.map((c) => (
                    <div
                      className="rule"
                      key={c.ruleId}
                      data-testid={`rule-${c.ruleId}`}
                    >
                      <span
                        className="st"
                        style={{
                          background: c.ok
                            ? "var(--teal-600)"
                            : "var(--red-600)",
                        }}
                      >
                        {c.ok ? "✓" : "✕"}
                      </span>
                      <span>
                        <b>{c.ruleId}</b>{" "}
                        {c.ok ? CHECK_LABEL[c.ruleId] : c.messages.join(" ")}
                      </span>
                    </div>
                  ))}
                  <div className="rule">
                    <span
                      className="st"
                      style={{
                        background: crewViolations.length
                          ? "var(--red-600)"
                          : "var(--teal-600)",
                      }}
                    >
                      {crewViolations.length ? "✕" : "✓"}
                    </span>
                    <span>
                      <b>FPL-003/004/012/021</b>{" "}
                      {crewViolations.length
                        ? `${crewViolations.length} problema(s) na escala`
                        : crew.length
                          ? "Escala sem conflitos"
                          : "Escala por definir"}
                    </span>
                  </div>
                  {elig.data.warnings.map((w, i) => (
                    <div className="rule" key={i}>
                      <span
                        className="st"
                        style={{ background: "var(--amber-600)" }}
                      >
                        !
                      </span>
                      <span>
                        <b>{w.ruleId}</b> {w.message}
                      </span>
                    </div>
                  ))}
                </>
              )
            )}
          </Card>
          <ForecastCard
            forecast={forecast.data}
            loading={forecast.isFetching}
            hasArea={!!form.areaId}
          />
        </div>
      </div>
    </>
  );
}

export function ForecastCard({
  forecast,
  loading,
  hasArea,
}: {
  forecast?: Forecast;
  loading?: boolean;
  hasArea: boolean;
}) {
  if (!hasArea)
    return (
      <Card title="Condições previstas">
        <span className="muted">
          Escolha a zona de pesca para ver a previsão.
        </span>
      </Card>
    );
  if (loading && !forecast)
    return (
      <Card title="Condições previstas">
        <Loading />
      </Card>
    );
  if (!forecast) return null;
  const pts = forecast.climate.filter((_, i) => i % 3 === 0).slice(0, 10);
  const cur = (at: string) => forecast.currents.find((c) => c.at === at);
  return (
    <Card
      flush
      title={`Condições previstas · ${forecast.area.name}`}
      actions={
        forecast.riskLevel ? (
          <Chip kind={RISK[forecast.riskLevel].chip}>
            {RISK[forecast.riskLevel].label}
          </Chip>
        ) : (
          <Chip>sem previsão</Chip>
        )
      }
    >
      {pts.length === 0 ? (
        <div className="empty">
          Sem previsão para o período (o horizonte é de 3 a 7 dias).
        </div>
      ) : (
        <table>
          <thead>
            <tr>
              <th>Hora</th>
              <th>Vento</th>
              <th>Rajada</th>
              <th>Ondas</th>
              <th>Corrente</th>
            </tr>
          </thead>
          <tbody>
            {pts.map((p) => {
              const c = cur(p.at);
              const hot = (p.beaufort ?? 0) >= 6 || (p.waveM ?? 0) >= 2.5;
              const warm = (p.beaufort ?? 0) >= 5 || (p.waveM ?? 0) >= 1.8;
              return (
                <tr
                  key={p.at}
                  style={{
                    background: hot
                      ? "var(--red-100)"
                      : warm
                        ? "var(--amber-100)"
                        : undefined,
                  }}
                >
                  <td className="num">
                    {fmtDate(p.at).slice(0, 5)} {fmtTime(p.at)}
                  </td>
                  <td className="num">
                    {fmtNum(p.windKn, 0)} kn · F{p.beaufort ?? "?"}
                  </td>
                  <td className="num">{fmtNum(p.gustKn, 0)} kn</td>
                  <td className="num">{fmtNum(p.waveM, 1)} m</td>
                  <td className="num">
                    {c ? `${fmtNum(c.velocityKn, 1)} kn` : "—"}
                  </td>
                </tr>
              );
            })}
          </tbody>
        </table>
      )}
      <div className="small muted" style={{ padding: "10px 16px" }}>
        {forecast.tides.length > 0 && (
          <>
            Marés:{" "}
            {forecast.tides
              .slice(0, 4)
              .map(
                (t) =>
                  `${t.type === "HIGH" ? "PM" : "BM"} ${fmtTime(t.at)} ${fmtNum(t.heightM, 1)} m`,
              )
              .join(" · ")}
            <br />
          </>
        )}
        {forecast.attribution}
      </div>
    </Card>
  );
}

// Tipos do detalhe (partilhados com FishingDetail)
export interface FishingDetailData {
  fishing: {
    uid: string;
    code: string;
    status: string;
    vesselId: number;
    vessel: string;
    vesselCapacity: number | null;
    plannedDepartureAt: string;
    plannedReturnAt: string;
    actualDepartureAt: string | null;
    actualReturnAt: string | null;
    departurePortId: number;
    departurePort: string;
    landingPort: string | null;
    areaId: number | null;
    area: string | null;
    targetFishId: number | null;
    targetFish: string | null;
    masterEmployeeId: number | null;
    master: string | null;
    riskLevel: string | null;
    cancelReasonCode: string | null;
    cancelReasonText: string | null;
    pendingReason: string | null;
    remarks: string | null;
    rowVersion: number;
  };
  summary: {
    durationHours: number | null;
    fuelUsedLitres: number | null;
    distanceNm: number | null;
    estimatedCatchKg: number;
    estimatedBoxes: number;
    operations: number;
    peopleOnBoard: number;
    cpueKgPerDay: number | null;
  };
  crew: {
    uid: string;
    employeeId: number;
    name: string;
    jobCategoryId: number;
    role: string;
    canBeMaster: boolean;
    present: boolean | null;
    boardedAt: string | null;
    disembarkedAt: string | null;
    sharePoints: number;
    absenceReason: string | null;
    seafarerBookExpiry: string | null;
  }[];
  visitors: {
    uid: string;
    fullName: string;
    purpose: string;
    idDocNo: string | null;
    phone: string | null;
  }[];
  supportBoats: {
    uid: string;
    boatId: number;
    name: string;
    skipperName: string | null;
    crewCount: number | null;
    paymentType: string;
    agreedAmount: number;
    agreedBoxes: number;
  }[];
  details: {
    uid: string;
    recordedAt: string;
    phase: string;
    fuelLitres: number | null;
    engineHours: number | null;
    logNm: number | null;
    remarks: string | null;
  }[];
  operations: {
    uid: string;
    seqNo: number;
    gear: string;
    startAt: string;
    endAt: string | null;
    fish: string | null;
    estimatedCatchKg: number;
    result: string;
  }[];
  tanks: {
    uid: string;
    tankId: number;
    tank: string;
    fish: string;
    fillPercent: number;
    volumeM3: number;
    weightKg: number;
    boxes: number | null;
  }[];
  allocations: {
    uid: string;
    type: string;
    fish: string;
    boxes: number;
    employee: string | null;
    boat: string | null;
    remarks: string | null;
  }[];
  positions: { at: string; lat: number; lon: number; sog: number | null }[];
  history: {
    at: string;
    from: string | null;
    to: string;
    source: string;
    ruleId: string | null;
    reason: string | null;
  }[];
  events: {
    uid: string;
    type: string;
    description: string;
    startAt: string | null;
    status: string;
  }[];
}
