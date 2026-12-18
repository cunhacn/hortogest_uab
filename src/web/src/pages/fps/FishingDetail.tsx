/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useState } from "react";
import { Link, useParams } from "@tanstack/react-router";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "../../api/client";
import {
  FISHING_STATUS,
  RISK,
  fmtDateTime,
  fmtNum,
  fmtShort,
} from "../../api/format";
import { useOptions } from "../../api/hooks";
import { FPS_WRITE, useSession } from "../../api/session";
import { FormModal, isoToLocal, opts } from "../../components/Form";
import {
  Card,
  Chip,
  Empty,
  ErrorBox,
  Field,
  Loading,
  Modal,
  useToast,
} from "../../components/ui";
import type { FishingDetailData } from "./PlanFishing";
import { CrumbLabel } from "../../components/Crumbs";

/** Relatório da pesca (FPS-RF-005.b): manifesto, percurso, lances, produção, consumos e histórico. */
export function FishingDetail() {
  const { uid } = useParams({ strict: false }) as { uid: string };
  const { hasRole } = useSession();
  const canPlan = hasRole(...FPS_WRITE);
  const canOnboard = hasRole("MASTER", ...FPS_WRITE);
  const [modal, setModal] = useState<null | "cancel" | "start" | "complete">(
    null,
  );
  const q = useQuery({
    queryKey: ["fishing", uid],
    queryFn: () => api.get<FishingDetailData>(`/api/v1/fps/fishing/${uid}`),
  });
  if (q.isPending) return <Loading />;
  if (q.error) return <ErrorBox error={q.error} />;
  const d = q.data;
  const f = d.fishing;
  const st = FISHING_STATUS[f.status];
  const editable = f.status === "PLANNED" || f.status === "PENDING";
  return (
    <>
      <div className="between">
        <div>
          <CrumbLabel label={f.code} />
          <h1>
            {f.code} <Chip kind={st.chip}>{st.label}</Chip>{" "}
            {f.riskLevel && (
              <Chip kind={RISK[f.riskLevel].chip}>
                {RISK[f.riskLevel].label}
              </Chip>
            )}
          </h1>
          <div className="sub">
            <Link to="/fleet/$id" params={{ id: String(f.vesselId) }}>
              {f.vessel}
            </Link>{" "}
            · {f.area ?? "zona por definir"} ·{" "}
            {f.targetFish ?? "espécie por definir"} · Mestre {f.master ?? "—"}
          </div>
        </div>
        <div className="row" style={{ gap: 8 }}>
          {canPlan && editable && (
            <Link className="btn" to="/fishing/$uid/edit" params={{ uid }}>
              ✎ Editar
            </Link>
          )}
          {canPlan && editable && (
            <button className="btn danger" onClick={() => setModal("cancel")}>
              Cancelar pesca
            </button>
          )}
          {canOnboard && f.status === "PLANNED" && (
            <button className="btn ok" onClick={() => setModal("start")}>
              Iniciar pesca
            </button>
          )}
          {canOnboard && f.status === "IN_PROGRESS" && (
            <button className="btn ok" onClick={() => setModal("complete")}>
              Finalizar pesca
            </button>
          )}
        </div>
      </div>
      {f.status === "PENDING" && (
        <div className="banner a">
          ⚠ {f.pendingReason ?? "Pesca pendente."} Volta a planeada quando a
          embarcação estiver disponível; caso contrário é cancelada
          automaticamente no dia previsto (FPL-005).
        </div>
      )}
      {f.status === "CANCELLED" && (
        <div className="banner r">
          Cancelada: {f.cancelReasonCode}
          {f.cancelReasonText && ` — ${f.cancelReasonText}`}
        </div>
      )}
      {f.riskLevel === "RED" && f.status === "PLANNED" && (
        <div className="banner r">
          Risco meteorológico vermelho para o período: o início exige
          justificação da autorização (FPL-015).
        </div>
      )}

      <div className="grid g4">
        <Kpi
          label="Partida"
          value={fmtShort(f.actualDepartureAt ?? f.plannedDepartureAt)}
          note={f.actualDepartureAt ? "efetiva" : "planeada"}
        />
        <Kpi
          label="Regresso"
          value={fmtShort(f.actualReturnAt ?? f.plannedReturnAt)}
          note={
            f.actualReturnAt ? `efetivo · ${f.landingPort ?? ""}` : "planeado"
          }
        />
        <Kpi
          label="Captura estimada"
          value={
            d.summary.estimatedCatchKg
              ? `${fmtNum(d.summary.estimatedCatchKg / 1000, 2)} t`
              : "—"
          }
          note={
            d.summary.estimatedBoxes
              ? `${fmtNum(d.summary.estimatedBoxes)} caixas`
              : "pelos porões (FPL-020)"
          }
        />
        <Kpi
          label="Consumo / distância"
          value={
            d.summary.fuelUsedLitres !== null
              ? `${fmtNum(d.summary.fuelUsedLitres)} L`
              : "—"
          }
          note={
            d.summary.distanceNm !== null
              ? `${fmtNum(d.summary.distanceNm, 1)} NM · ${fmtNum(d.summary.durationHours, 1)} h`
              : "—"
          }
        />
      </div>

      <div className="row" style={{ alignItems: "flex-start" }}>
        <div className="col" style={{ flex: 1.4 }}>
          <Card
            flush
            title={`Manifesto — ${d.summary.peopleOnBoard || d.crew.length} pessoa(s)`}
          >
            <table>
              <thead>
                <tr>
                  <th>Tripulante</th>
                  <th>Função</th>
                  <th>Presença</th>
                  <th>Embarque</th>
                  <th>Desembarque</th>
                  <th className="r">Pontos</th>
                </tr>
              </thead>
              <tbody>
                {d.crew.map((c) => (
                  <tr key={c.uid}>
                    <td>
                      <b>{c.name}</b>
                    </td>
                    <td>{c.role}</td>
                    <td>
                      {c.present === null ? (
                        <span className="muted small">por confirmar</span>
                      ) : c.present ? (
                        <Chip kind="g">presente</Chip>
                      ) : (
                        <Chip kind="r" title={c.absenceReason ?? ""}>
                          faltou
                        </Chip>
                      )}
                    </td>
                    <td className="num small">{fmtShort(c.boardedAt)}</td>
                    <td className="num small">{fmtShort(c.disembarkedAt)}</td>
                    <td className="r num">{fmtNum(c.sharePoints, 1)}</td>
                  </tr>
                ))}
                {d.visitors.map((v) => (
                  <tr key={v.uid}>
                    <td>{v.fullName}</td>
                    <td colSpan={5} className="muted">
                      Visitante · {v.purpose}
                      {v.idDocNo && ` · doc. ${v.idDocNo}`}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
            {d.supportBoats.length > 0 && (
              <div className="small muted" style={{ padding: "10px 16px" }}>
                Barcos de apoio:{" "}
                {d.supportBoats
                  .map(
                    (b) =>
                      `${b.name} (${b.paymentType === "FISH" ? `${fmtNum(b.agreedBoxes)} caixas` : `${fmtNum(b.agreedAmount)} Kz`})`,
                  )
                  .join(" · ")}
              </div>
            )}
          </Card>
          <Card flush title="Lances">
            {d.operations.length === 0 ? (
              <Empty>Sem lances registados.</Empty>
            ) : (
              <table>
                <thead>
                  <tr>
                    <th>#</th>
                    <th>Arte</th>
                    <th>Início</th>
                    <th>Fim</th>
                    <th>Espécie</th>
                    <th className="r">Captura est.</th>
                  </tr>
                </thead>
                <tbody>
                  {d.operations.map((o) => (
                    <tr key={o.uid}>
                      <td>{o.seqNo}</td>
                      <td>{o.gear}</td>
                      <td className="num">{fmtShort(o.startAt)}</td>
                      <td className="num">{fmtShort(o.endAt)}</td>
                      <td>{o.fish ?? "—"}</td>
                      <td className="r num">{fmtNum(o.estimatedCatchKg)} kg</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            )}
          </Card>
          <Card flush title="Produção nos porões (estimativa)">
            {d.tanks.length === 0 ? (
              <Empty>Sem leituras dos porões.</Empty>
            ) : (
              <table>
                <thead>
                  <tr>
                    <th>Porão</th>
                    <th>Espécie</th>
                    <th className="r">Enchimento</th>
                    <th className="r">Volume</th>
                    <th className="r">Peso</th>
                    <th className="r">Caixas</th>
                  </tr>
                </thead>
                <tbody>
                  {d.tanks.map((t) => (
                    <tr key={t.uid}>
                      <td>{t.tank}</td>
                      <td>{t.fish}</td>
                      <td className="r num">{fmtNum(t.fillPercent, 0)} %</td>
                      <td className="r num">{fmtNum(t.volumeM3, 2)} m³</td>
                      <td className="r num">{fmtNum(t.weightKg)} kg</td>
                      <td className="r num">{fmtNum(t.boxes ?? 0, 1)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            )}
            {d.allocations.length > 0 && (
              <div className="small" style={{ padding: "10px 16px" }}>
                <b>Afetações:</b>{" "}
                {d.allocations
                  .map(
                    (a) =>
                      `${a.type === "SUPPORT_BOAT" ? `Barco ${a.boat}` : a.type === "CREW_SHARE" ? a.employee : a.type} — ${fmtNum(a.boxes, 1)} cx ${a.fish}`,
                  )
                  .join(" · ")}
              </div>
            )}
          </Card>
        </div>
        <div className="col" style={{ flex: 1 }}>
          <Card title="Percurso">
            {d.positions.length < 2 ? (
              <span className="muted">Sem posições registadas.</span>
            ) : (
              <Track positions={d.positions} />
            )}
          </Card>
          <Card title="Registos de bordo">
            {d.details.length === 0 && (
              <span className="muted">Sem registos.</span>
            )}
            {d.details.map((x) => (
              <div className="rule" key={x.uid}>
                <span className="st" style={{ background: "var(--ocean-500)" }}>
                  {x.phase === "DEPARTURE"
                    ? "↗"
                    : x.phase === "ARRIVAL"
                      ? "↘"
                      : "•"}
                </span>
                <span>
                  <b>
                    {(
                      {
                        DEPARTURE: "Partida",
                        ARRIVAL: "Chegada",
                        AT_SEA: "No mar",
                        LANDING: "Descarga",
                      } as Record<string, string>
                    )[x.phase] ?? x.phase}
                  </b>{" "}
                  · {fmtDateTime(x.recordedAt)}
                  <div className="small muted">
                    {x.fuelLitres !== null &&
                      `Gasóleo ${fmtNum(x.fuelLitres)} L`}
                    {x.engineHours !== null &&
                      ` · ${fmtNum(x.engineHours)} h motor`}
                    {x.logNm !== null && ` · ${fmtNum(x.logNm, 1)} NM`}
                    {x.remarks && ` · ${x.remarks}`}
                  </div>
                </span>
              </div>
            ))}
            {d.events.map((e) => (
              <div className="rule" key={e.uid}>
                <span className="st" style={{ background: "var(--red-600)" }}>
                  !
                </span>
                <span>
                  <b>{e.type}</b> {e.description}
                  <div className="small muted">{fmtDateTime(e.startAt)}</div>
                </span>
              </div>
            ))}
          </Card>
          <Card title="Histórico de estados">
            {d.history.map((h, i) => (
              <div className="rule" key={i}>
                <span className="st" style={{ background: "var(--ink-3)" }}>
                  →
                </span>
                <span>
                  {h.from
                    ? `${FISHING_STATUS[h.from]?.label ?? h.from} → `
                    : ""}
                  <b>{FISHING_STATUS[h.to]?.label ?? h.to}</b>
                  {h.ruleId && (
                    <>
                      {" "}
                      · <Chip kind="a">{h.ruleId}</Chip>
                    </>
                  )}
                  <div className="small muted">
                    {fmtDateTime(h.at)} ·{" "}
                    {(
                      {
                        USER: "utilizador",
                        SYNC: "app de bordo",
                        RULE: "regra automática",
                        JOB: "tarefa automática",
                      } as Record<string, string>
                    )[h.source] ?? h.source}
                    {h.reason && ` · ${h.reason}`}
                  </div>
                </span>
              </div>
            ))}
          </Card>
        </div>
      </div>
      {modal === "cancel" && (
        <FormModal
          title={`Cancelar ${f.code}`}
          onClose={() => setModal(null)}
          initial={{ reasonCode: "WEATHER" }}
          invalidate={[["fishing"], ["fps-summary"]]}
          success="Pesca cancelada."
          fields={[
            {
              key: "reasonCode",
              label: "Motivo",
              type: "select",
              required: true,
              options: opts([
                ["WEATHER", "Meteorologia"],
                ["VESSEL_UNAVAILABLE", "Embarcação indisponível"],
                ["CREW", "Tripulação"],
                ["LICENSE", "Licenças"],
                ["MANAGEMENT", "Decisão da gestão"],
                ["OTHER", "Outro"],
              ]),
            },
            { key: "reasonText", label: "Descrição", type: "textarea" },
          ]}
          submit={(b) => api.post(`/api/v1/fps/fishing/${uid}/cancel`, b)}
        />
      )}
      {modal === "start" && <StartModal d={d} onClose={() => setModal(null)} />}
      {modal === "complete" && (
        <CompleteModal d={d} onClose={() => setModal(null)} />
      )}
    </>
  );
}

const Kpi = ({
  label,
  value,
  note,
}: {
  label: string;
  value: string;
  note: string;
}) => (
  <div className="card kpi">
    <div className="label">{label}</div>
    <div className="val num" style={{ fontSize: 20 }}>
      {value}
    </div>
    <div className="delta muted">{note}</div>
  </div>
);

/** Trajeto em SVG (equirectangular local — suficiente para a escala de uma zona costeira). */
function Track({
  positions,
}: {
  positions: { lat: number; lon: number; at: string }[];
}) {
  const lats = positions.map((p) => p.lat),
    lons = positions.map((p) => p.lon);
  const [minLa, maxLa, minLo, maxLo] = [
    Math.min(...lats),
    Math.max(...lats),
    Math.min(...lons),
    Math.max(...lons),
  ];
  const W = 360,
    H = 220,
    pad = 14;
  const sx = (W - 2 * pad) / Math.max(maxLo - minLo, 1e-4),
    sy = (H - 2 * pad) / Math.max(maxLa - minLa, 1e-4),
    s = Math.min(sx, sy);
  const pt = (p: { lat: number; lon: number }) =>
    `${pad + (p.lon - minLo) * s},${H - pad - (p.lat - minLa) * s}`;
  return (
    <svg
      viewBox={`0 0 ${W} ${H}`}
      width="100%"
      role="img"
      aria-label="Percurso da embarcação"
      style={{ background: "var(--ocean-50)", borderRadius: 8 }}
    >
      <polyline
        points={positions.map(pt).join(" ")}
        fill="none"
        stroke="var(--ocean-500)"
        strokeWidth={2.5}
        strokeLinejoin="round"
      />
      <circle
        cx={pt(positions[0]).split(",")[0]}
        cy={pt(positions[0]).split(",")[1]}
        r={5}
        fill="var(--teal-600)"
      />
      <circle
        cx={pt(positions.at(-1)!).split(",")[0]}
        cy={pt(positions.at(-1)!).split(",")[1]}
        r={5}
        fill="var(--red-600)"
      />
      <text x={pad} y={H - 4} fontSize={10} fill="var(--ink-3)">
        {positions.length} posições · {fmtShort(positions[0].at)} →{" "}
        {fmtShort(positions.at(-1)!.at)}
      </text>
    </svg>
  );
}

function useInvalidateFishing() {
  const qc = useQueryClient();
  return () =>
    Promise.all(
      [["fishing"], ["fps-summary"]].map((k) =>
        qc.invalidateQueries({ queryKey: k }),
      ),
    );
}

/** Início pela web (alternativa à app de bordo): presenças, combustível, justificação de risco (FPL-013/015). */
function StartModal({
  d,
  onClose,
}: {
  d: FishingDetailData;
  onClose: () => void;
}) {
  const toast = useToast();
  const inv = useInvalidateFishing();
  const [pres, setPres] = useState(
    () =>
      Object.fromEntries(d.crew.map((c) => [c.employeeId, true])) as Record<
        number,
        boolean
      >,
  );
  const [fuel, setFuel] = useState("");
  const [hours, setHours] = useState("");
  const [at, setAt] = useState(isoToLocal(new Date().toISOString()));
  const [reason, setReason] = useState("");
  const m = useMutation({
    mutationFn: () =>
      api.post(`/api/v1/fps/fishing/${d.fishing.uid}/start`, {
        departureAt: new Date(at).toISOString(),
        fuelLitres: Number(fuel),
        engineHours: hours ? Number(hours) : null,
        presences: d.crew.map((c) => ({
          employeeId: c.employeeId,
          present: pres[c.employeeId],
          absenceReason: pres[c.employeeId] ? null : "Faltou",
        })),
        riskOverrideReason: reason || null,
      }),
    onSuccess: async () => {
      await inv();
      toast("Pesca iniciada.");
      onClose();
    },
  });
  return (
    <Modal
      title={`Iniciar ${d.fishing.code}`}
      onClose={onClose}
      footer={
        <>
          <button className="btn" onClick={onClose}>
            Cancelar
          </button>
          <button
            className="btn ok"
            disabled={!fuel || m.isPending}
            onClick={() => m.mutate()}
          >
            Iniciar pesca
          </button>
        </>
      }
    >
      <div className="form-grid">
        <Field label="Hora de partida">
          <input
            className="input"
            type="datetime-local"
            value={at}
            onChange={(e) => setAt(e.target.value)}
          />
        </Field>
        <Field label="Gasóleo a bordo (L) *">
          <input
            className="input"
            type="number"
            value={fuel}
            onChange={(e) => setFuel(e.target.value)}
          />
        </Field>
        <Field label="Horas de motor">
          <input
            className="input"
            type="number"
            value={hours}
            onChange={(e) => setHours(e.target.value)}
          />
        </Field>
      </div>
      <h3>Presenças (FPL-013: mestre presente e tripulação mínima)</h3>
      <div className="grid g2">
        {d.crew.map((c) => (
          <label key={c.employeeId}>
            <input
              type="checkbox"
              checked={pres[c.employeeId]}
              onChange={(e) =>
                setPres({ ...pres, [c.employeeId]: e.target.checked })
              }
            />{" "}
            {c.name} <span className="small muted">{c.role}</span>
          </label>
        ))}
      </div>
      {d.fishing.riskLevel === "RED" && (
        <Field label="Justificação da autorização com risco vermelho (FPL-015) *">
          <textarea
            className="input"
            value={reason}
            onChange={(e) => setReason(e.target.value)}
          />
        </Field>
      )}
      <ErrorBox error={m.error} />
    </Modal>
  );
}

/** Finalização: leitura dos porões (estimativa FPL-020), afetações e consumos (FPL-014). */
function CompleteModal({
  d,
  onClose,
}: {
  d: FishingDetailData;
  onClose: () => void;
}) {
  const toast = useToast();
  const inv = useInvalidateFishing();
  const tanksQ = useQuery({
    queryKey: ["tanks", String(d.fishing.vesselId)],
    queryFn: () =>
      api.get<
        {
          id: number;
          name: string;
          tankType: string;
          volumeM3: number;
          kgPerM3: number | null;
          isActive: boolean;
        }[]
      >(`/api/v1/fps/vessels/${d.fishing.vesselId}/tanks`),
  });
  const ports = useOptions("PORT", "por_id", "por_name");
  const fishOpts = useOptions("FISH", "fsh_id", "fsh_name_pt");
  const params = useQuery({
    queryKey: ["parameters"],
    queryFn: () =>
      api.get<{ code: string; value: string }[]>("/api/v1/plt/parameters"),
    staleTime: 600_000,
  });
  const boxKg = Number(
    params.data?.find((p) => p.code === "FPS_BOX_NOMINAL_KG")?.value ?? 25,
  );
  const [fill, setFill] = useState<
    Record<number, { pct: string; fish: string }>
  >({});
  const [fuel, setFuel] = useState("");
  const [log, setLog] = useState("");
  const [port, setPort] = useState(String(d.fishing.departurePortId));
  const [at, setAt] = useState(isoToLocal(new Date().toISOString()));
  const [boatBoxes, setBoatBoxes] = useState<Record<string, string>>(() =>
    Object.fromEntries(
      d.supportBoats.map((b) => [b.uid, String(b.agreedBoxes || "")]),
    ),
  );
  const holds = (tanksQ.data ?? []).filter(
    (t) => t.tankType === "FISH_HOLD" && t.isActive,
  );
  const defFish = String(d.fishing.targetFishId ?? fishOpts[0]?.value ?? "");
  const est = (t: (typeof holds)[number]) => {
    const p = Number(fill[t.id]?.pct || 0);
    const kg = ((t.volumeM3 * p) / 100) * (t.kgPerM3 ?? 0);
    return { kg, boxes: kg / boxKg };
  };
  const m = useMutation({
    mutationFn: () =>
      api.post(`/api/v1/fps/fishing/${d.fishing.uid}/complete`, {
        returnAt: new Date(at).toISOString(),
        landingPortId: Number(port),
        fuelLitres: Number(fuel),
        logNm: log ? Number(log) : null,
        tanks: holds
          .filter((t) => fill[t.id]?.pct)
          .map((t) => ({
            tankId: t.id,
            fishId: Number(fill[t.id].fish || defFish),
            fillPercent: Number(fill[t.id].pct),
          })),
        allocations: d.supportBoats
          .filter((b) => Number(boatBoxes[b.uid]) > 0)
          .map((b) => ({
            allocationType: "SUPPORT_BOAT",
            supportBoatUid: b.uid,
            fishId: Number(defFish),
            boxes: Number(boatBoxes[b.uid]),
          })),
      }),
    onSuccess: async () => {
      await inv();
      toast("Pesca finalizada — o resultado segue para a descarga e vendas.");
      onClose();
    },
  });
  const totalKg = holds.reduce((s, t) => s + est(t).kg, 0);
  return (
    <Modal
      title={`Finalizar ${d.fishing.code}`}
      onClose={onClose}
      footer={
        <>
          <button className="btn" onClick={onClose}>
            Cancelar
          </button>
          <button
            className="btn ok"
            disabled={!fuel || m.isPending}
            onClick={() => m.mutate()}
          >
            Finalizar pesca
          </button>
        </>
      }
    >
      <div className="form-grid">
        <Field label="Hora de chegada">
          <input
            className="input"
            type="datetime-local"
            value={at}
            onChange={(e) => setAt(e.target.value)}
          />
        </Field>
        <Field label="Porto de descarga">
          <select
            className="input"
            value={port}
            onChange={(e) => setPort(e.target.value)}
          >
            {ports.map((p) => (
              <option key={p.value} value={p.value}>
                {p.label}
              </option>
            ))}
          </select>
        </Field>
        <Field label="Gasóleo restante (L) *">
          <input
            className="input"
            type="number"
            value={fuel}
            onChange={(e) => setFuel(e.target.value)}
          />
        </Field>
        <Field label="Distância percorrida (NM)">
          <input
            className="input"
            type="number"
            value={log}
            onChange={(e) => setLog(e.target.value)}
          />
        </Field>
      </div>
      <h3>Porões — % de enchimento (FPL-020)</h3>
      {tanksQ.isPending ? (
        <Loading />
      ) : (
        holds.map((t) => (
          <div
            key={t.id}
            className="row"
            style={{ alignItems: "center", gap: 10 }}
          >
            <span style={{ width: 140 }}>
              <b>{t.name}</b>
              <div className="small muted">{fmtNum(t.volumeM3, 1)} m³</div>
            </span>
            <input
              className="input"
              type="number"
              min={0}
              max={100}
              style={{ width: 90 }}
              aria-label={`Enchimento ${t.name}`}
              value={fill[t.id]?.pct ?? ""}
              onChange={(e) =>
                setFill({
                  ...fill,
                  [t.id]: {
                    fish: fill[t.id]?.fish ?? defFish,
                    pct: e.target.value,
                  },
                })
              }
            />
            <span>%</span>
            <select
              className="input"
              value={fill[t.id]?.fish ?? defFish}
              onChange={(e) =>
                setFill({
                  ...fill,
                  [t.id]: { pct: fill[t.id]?.pct ?? "", fish: e.target.value },
                })
              }
            >
              {fishOpts.map((o) => (
                <option key={o.value} value={o.value}>
                  {o.label}
                </option>
              ))}
            </select>
            <span
              className="small muted num"
              style={{ width: 150, textAlign: "right" }}
            >
              ≈ {fmtNum(est(t).kg)} kg · {fmtNum(est(t).boxes, 0)} cx
            </span>
          </div>
        ))
      )}
      <div className="banner b">
        Total estimado: <b>{fmtNum(totalKg / 1000, 2)} t</b> (≈{" "}
        {fmtNum(totalKg / boxKg, 0)} caixas de {boxKg} kg). O peso real é
        apurado na descarga.
      </div>
      {d.supportBoats.length > 0 && (
        <>
          <h3>Pagamento aos barcos de apoio (caixas)</h3>
          {d.supportBoats.map((b) => (
            <Field key={b.uid} label={b.name}>
              <input
                className="input"
                type="number"
                value={boatBoxes[b.uid] ?? ""}
                onChange={(e) =>
                  setBoatBoxes({ ...boatBoxes, [b.uid]: e.target.value })
                }
              />
            </Field>
          ))}
        </>
      )}
      <ErrorBox error={m.error} />
    </Modal>
  );
}
