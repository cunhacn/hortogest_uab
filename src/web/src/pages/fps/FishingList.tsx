/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useState, type ReactNode } from "react";
import { Link, useNavigate } from "@tanstack/react-router";
import { useQueries, useQuery } from "@tanstack/react-query";
import { api, qs } from "../../api/client";
import { FISHING_STATUS, RISK, fmtDateTime, fmtNum } from "../../api/format";
import { useVessels } from "../../api/hooks";
import { FPS_WRITE, useSession } from "../../api/session";
import {
  Card,
  Chip,
  Empty,
  ErrorBox,
  Loading,
  Tabs,
} from "../../components/ui";

export interface FishingListItem {
  uid: string;
  code: string;
  status: string;
  vesselId: number;
  vessel: string;
  plannedDepartureAt: string;
  plannedReturnAt: string;
  actualDepartureAt: string | null;
  actualReturnAt: string | null;
  area: string | null;
  targetFish: string | null;
  master: string | null;
  riskLevel: string | null;
  crewCount: number;
  pendingReason: string | null;
  cancelReason: string | null;
  estimatedCatchKg: number | null;
}
interface VesselEvent {
  uid: string;
  description: string;
  status: string;
  plannedStart: string | null;
  plannedEnd: string | null;
  startAt: string | null;
  endAt: string | null;
  category: string;
}

// Datas sempre por dia de calendário (setDate), nunca somando 24 h: na mudança da hora (ex.: 25/10 em Portugal) somar
// 86 400 000 ms dava duas vezes o mesmo dia (o "domingo repetido").
const startOfDay = (d: Date) =>
  new Date(d.getFullYear(), d.getMonth(), d.getDate());
const addDays = (d: Date, n: number) =>
  new Date(d.getFullYear(), d.getMonth(), d.getDate() + n);
const monday = (d: Date) => addDays(startOfDay(d), -((d.getDay() + 6) % 7));
const dayKey = (d: Date) => `${d.getFullYear()}-${d.getMonth()}-${d.getDate()}`;
type CalMode = "month" | "weeks";
const TIMELINE_DAYS = 14;

/** Dias mostrados: no mês, semanas completas (segunda a domingo) que o contêm; na quinzena, 14 dias desde a segunda-feira. */
export function calendarDays(anchor: Date, mode: CalMode): Date[] {
  const first =
    mode === "month"
      ? monday(new Date(anchor.getFullYear(), anchor.getMonth(), 1))
      : monday(anchor);
  const last =
    mode === "month"
      ? addDays(
          monday(new Date(anchor.getFullYear(), anchor.getMonth() + 1, 0)),
          7,
        )
      : addDays(first, TIMELINE_DAYS);
  const days: Date[] = [];
  for (let d = first; d < last; d = addDays(d, 1)) days.push(d);
  return days;
}

/** Calendário e lista de pescas (FPS-RF-002, FPS-RF-005): pescas e indisponibilidades por embarcação. */
export function FishingList() {
  const { hasRole } = useSession();
  const [view, setView] = useState<"cal" | "list">("cal");
  const [mode, setMode] = useState<CalMode>("month");
  const [vesselId, setVesselId] = useState<number | "">("");
  const [anchor, setAnchor] = useState(() => startOfDay(new Date()));
  const [status, setStatus] = useState("");
  const days = calendarDays(anchor, mode);
  const first = days[0],
    last = addDays(days[days.length - 1], 1);
  const vessels = useVessels();
  const q = useQuery({
    queryKey: [
      "fishing",
      view,
      first.toISOString(),
      last.toISOString(),
      status,
    ],
    queryFn: () =>
      api.get<FishingListItem[]>(
        `/api/v1/fps/fishing${qs(view === "cal" ? { from: first.toISOString(), to: last.toISOString() } : { status })}`,
      ),
  });
  const active = (vessels.data ?? []).filter((v) => v.isActive);
  const shown =
    vesselId === "" ? active : active.filter((v) => v.id === vesselId);
  const fishing = (q.data ?? []).filter(
    (f) => vesselId === "" || f.vesselId === vesselId,
  );
  const move = (dir: -1 | 1) =>
    setAnchor(
      mode === "month"
        ? new Date(anchor.getFullYear(), anchor.getMonth() + dir, 1)
        : addDays(anchor, 7 * dir),
    );
  const title =
    mode === "month"
      ? anchor
          .toLocaleDateString("pt-PT", { month: "long", year: "numeric" })
          .replace(/^./, (c) => c.toUpperCase())
      : `${days[0].toLocaleDateString("pt-PT", { day: "numeric", month: "short" })} – ${days[days.length - 1].toLocaleDateString("pt-PT", { day: "numeric", month: "short", year: "numeric" })}`;
  return (
    <>
      <div className="between">
        <div>
          <h1>Pescas</h1>
          <div className="sub">Planeamento, execução e histórico</div>
        </div>
        {hasRole(...FPS_WRITE) && (
          <Link to="/fishing/new" className="btn pri">
            + Planear pesca
          </Link>
        )}
      </div>
      <Tabs
        value={view}
        onChange={setView}
        tabs={[
          ["cal", "Calendário"],
          ["list", "Lista"],
        ]}
      />
      {q.error && <ErrorBox error={q.error} />}
      {view === "cal" && (
        <>
          <div className="between" style={{ flexWrap: "wrap" }}>
            <div
              className="row"
              style={{ gap: 8, alignItems: "center", flexWrap: "wrap" }}
            >
              <button
                className="btn"
                aria-label={
                  mode === "month" ? "Mês anterior" : "Semana anterior"
                }
                onClick={() => move(-1)}
              >
                ‹
              </button>
              <button
                className="btn"
                onClick={() => setAnchor(startOfDay(new Date()))}
              >
                Hoje
              </button>
              <button
                className="btn"
                aria-label={
                  mode === "month" ? "Mês seguinte" : "Semana seguinte"
                }
                onClick={() => move(1)}
              >
                ›
              </button>
              <b className="cal-title" data-testid="cal-title">
                {title}
              </b>
            </div>
            <div
              className="row"
              style={{ gap: 8, alignItems: "center", flexWrap: "wrap" }}
            >
              <select
                className="input"
                style={{ width: 220 }}
                aria-label="Embarcação"
                value={vesselId}
                onChange={(e) =>
                  setVesselId(
                    e.target.value === "" ? "" : Number(e.target.value),
                  )
                }
              >
                <option value="">Todas as embarcações</option>
                {active.map((v) => (
                  <option key={v.id} value={v.id}>
                    {v.name}
                  </option>
                ))}
              </select>
              <div
                className="seg"
                role="group"
                aria-label="Vista do calendário"
              >
                <button
                  className={mode === "month" ? "on" : ""}
                  aria-pressed={mode === "month"}
                  onClick={() => setMode("month")}
                >
                  Mês
                </button>
                <button
                  className={mode === "weeks" ? "on" : ""}
                  aria-pressed={mode === "weeks"}
                  onClick={() => setMode("weeks")}
                >
                  2 semanas
                </button>
              </div>
            </div>
          </div>
          <div className="row small" style={{ gap: 10, flexWrap: "wrap" }}>
            {Object.entries(FISHING_STATUS).map(([k, v]) => (
              <span
                key={k}
                className={`ev ${k}`}
                style={{ padding: "2px 8px", borderRadius: 6 }}
              >
                {v.label}
              </span>
            ))}
            <span
              className="ev MAINT"
              style={{ padding: "2px 8px", borderRadius: 6 }}
            >
              Manutenção/avaria
            </span>
          </div>
          {vessels.data && q.data ? (
            mode === "month" ? (
              <MonthCalendar
                month={anchor.getMonth()}
                days={days}
                vessels={shown}
                fishing={fishing}
                showVessel={vesselId === ""}
              />
            ) : (
              <Calendar days={days} vessels={shown} fishing={fishing} />
            )
          ) : (
            <Loading />
          )}
        </>
      )}
      {view === "list" && (
        <>
          <div className="row" style={{ gap: 8, alignItems: "center" }}>
            <span className="small muted">Estado:</span>
            <select
              className="input"
              style={{ width: 200 }}
              value={status}
              onChange={(e) => setStatus(e.target.value)}
              aria-label="Filtrar por estado"
            >
              <option value="">Todos</option>
              {Object.entries(FISHING_STATUS).map(([k, v]) => (
                <option key={k} value={k}>
                  {v.label}
                </option>
              ))}
            </select>
          </div>
          {q.data ? <FishingTable rows={[...q.data].reverse()} /> : <Loading />}
        </>
      )}
    </>
  );
}

export function FishingTable({ rows }: { rows: FishingListItem[] }) {
  const nav = useNavigate();
  if (rows.length === 0)
    return (
      <Card>
        <Empty>Sem pescas.</Empty>
      </Card>
    );
  return (
    <Card flush>
      <table>
        <thead>
          <tr>
            <th>Pesca</th>
            <th>Embarcação</th>
            <th>Partida</th>
            <th>Regresso</th>
            <th>Zona</th>
            <th>Mestre</th>
            <th className="r">Trip.</th>
            <th className="r">Captura est.</th>
            <th>Estado</th>
            <th>Risco</th>
          </tr>
        </thead>
        <tbody>
          {rows.map((f) => (
            <tr
              key={f.uid}
              className="click"
              onClick={() =>
                nav({ to: "/fishing/$uid", params: { uid: f.uid } })
              }
            >
              <td className="bold">{f.code}</td>
              <td>{f.vessel}</td>
              <td className="num">
                {fmtDateTime(f.actualDepartureAt ?? f.plannedDepartureAt)}
              </td>
              <td className="num">
                {fmtDateTime(f.actualReturnAt ?? f.plannedReturnAt)}
              </td>
              <td>{f.area ?? "—"}</td>
              <td>{f.master ?? "—"}</td>
              <td className="r num">{f.crewCount}</td>
              <td className="r num">
                {f.estimatedCatchKg
                  ? `${fmtNum(f.estimatedCatchKg / 1000, 1)} t`
                  : "—"}
              </td>
              <td>
                <Chip
                  kind={FISHING_STATUS[f.status].chip}
                  title={f.pendingReason ?? undefined}
                >
                  {FISHING_STATUS[f.status].label}
                </Chip>
              </td>
              <td>
                {f.riskLevel ? (
                  <Chip kind={RISK[f.riskLevel].chip}>
                    {RISK[f.riskLevel].label.replace("Risco ", "")}
                  </Chip>
                ) : (
                  "—"
                )}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </Card>
  );
}

type VesselRow = { id: number; name: string; status: { name: string } };

/** Eventos ativos (manutenção/avaria) de cada embarcação e funções de sobreposição com um dia. */
function useVesselEvents(vessels: VesselRow[]) {
  const events = useQueries({
    queries: vessels.map((v) => ({
      queryKey: ["events", String(v.id)],
      queryFn: () =>
        api.get<VesselEvent[]>(`/api/v1/fps/vessels/${v.id}/events`),
    })),
  });
  const overlaps = (from: string | null, to: string | null, d: Date) => {
    if (!from) return false;
    const a = new Date(from).getTime(),
      b = to ? new Date(to).getTime() : Date.now() + 365 * 86_400_000;
    return a < addDays(d, 1).getTime() && b >= d.getTime();
  };
  return (vi: number, d: Date) =>
    (events[vi]?.data ?? []).filter(
      (e) =>
        (e.status === "IN_PROGRESS" || e.status === "PLANNED") &&
        overlaps(e.startAt ?? e.plannedStart, e.endAt ?? e.plannedEnd, d),
    );
}
const sameDay = (iso: string, d: Date) => dayKey(new Date(iso)) === dayKey(d);
const hhmm = (iso: string) =>
  new Date(iso).toLocaleTimeString("pt-PT", {
    hour: "2-digit",
    minute: "2-digit",
  });

/** Vista mensal: semanas completas de segunda a domingo; com "todas as embarcações" cada pesca indica a embarcação. */
function MonthCalendar({
  month,
  days,
  vessels,
  fishing,
  showVessel,
}: {
  month: number;
  days: Date[];
  vessels: VesselRow[];
  fishing: FishingListItem[];
  showVessel: boolean;
}) {
  const nav = useNavigate();
  const eventsOf = useVesselEvents(vessels);
  const today = dayKey(new Date());
  const weekdays = days
    .slice(0, 7)
    .map((d) =>
      d.toLocaleDateString("pt-PT", { weekday: "short" }).replace(".", ""),
    );
  return (
    <Card flush>
      <div className="month" data-testid="month-calendar">
        {weekdays.map((w, i) => (
          <div key={i} className="hd">
            {w}
          </div>
        ))}
        {days.map((d) => {
          const evs = vessels.flatMap((v, vi) =>
            eventsOf(vi, d).map((e) => ({ e, v })),
          );
          const fs = fishing.filter((f) =>
            sameDay(f.actualDepartureAt ?? f.plannedDepartureAt, d),
          );
          const out = d.getMonth() !== month;
          return (
            <div
              key={dayKey(d)}
              className={`day${out ? " out" : ""}${dayKey(d) === today ? " today" : ""}`}
            >
              <div className="dn">{d.getDate()}</div>
              {evs.map(({ e, v }) => (
                <div
                  key={`${v.id}:${e.uid}`}
                  className="ev MAINT"
                  title={`${v.name} — ${e.description}`}
                >
                  {showVessel ? `${v.name}: ` : ""}
                  {e.description}
                </div>
              ))}
              {fs.map((f) => (
                <div
                  key={f.uid}
                  className={`ev ${f.status}`}
                  title={`${f.code} · ${f.vessel} · ${FISHING_STATUS[f.status].label}${f.pendingReason ? ` — ${f.pendingReason}` : ""}`}
                  onClick={() =>
                    nav({ to: "/fishing/$uid", params: { uid: f.uid } })
                  }
                >
                  {f.riskLevel === "RED" ? "⚠ " : ""}
                  {hhmm(f.actualDepartureAt ?? f.plannedDepartureAt)}{" "}
                  {showVessel ? f.vessel : f.code.slice(-4)}
                </div>
              ))}
            </div>
          );
        })}
      </div>
    </Card>
  );
}

/** Vista de duas semanas: uma linha por embarcação. */
function Calendar({
  days,
  vessels,
  fishing,
}: {
  days: Date[];
  vessels: VesselRow[];
  fishing: FishingListItem[];
}) {
  const nav = useNavigate();
  const eventsOf = useVesselEvents(vessels);
  const today = dayKey(new Date());
  return (
    <Card flush>
      <div style={{ overflowX: "auto" }}>
        <div
          className="cal"
          style={{
            gridTemplateColumns: `120px repeat(${days.length}, minmax(0, 1fr))`,
          }}
        >
          <div className="hd" />
          {days.map((d) => (
            <div
              key={dayKey(d)}
              className="hd"
              style={{
                background:
                  dayKey(d) === today ? "var(--ocean-100)" : undefined,
              }}
            >
              {d.toLocaleDateString("pt-PT", { weekday: "short" })}
              <br />
              {d.getDate()}/{d.getMonth() + 1}
            </div>
          ))}
          {vessels.map((v, vi) => (
            <Row key={v.id}>
              <div className="vs">{v.name}</div>
              {days.map((d) => {
                const fs = fishing.filter(
                  (f) =>
                    f.vesselId === v.id &&
                    sameDay(f.actualDepartureAt ?? f.plannedDepartureAt, d),
                );
                return (
                  <div
                    key={dayKey(d)}
                    style={{
                      background:
                        dayKey(d) === today ? "var(--ocean-50)" : undefined,
                    }}
                  >
                    {eventsOf(vi, d).map((e) => (
                      <div
                        key={e.uid}
                        className="ev MAINT"
                        title={e.description}
                      >
                        {e.description}
                      </div>
                    ))}
                    {fs.map((f) => (
                      <div
                        key={f.uid}
                        className={`ev ${f.status}`}
                        title={`${f.code} · ${FISHING_STATUS[f.status].label}${f.pendingReason ? ` — ${f.pendingReason}` : ""}`}
                        onClick={() =>
                          nav({ to: "/fishing/$uid", params: { uid: f.uid } })
                        }
                      >
                        {f.riskLevel === "RED" ? "⚠ " : ""}
                        {f.code.slice(-4)} ·{" "}
                        {hhmm(f.actualDepartureAt ?? f.plannedDepartureAt)}
                      </div>
                    ))}
                  </div>
                );
              })}
            </Row>
          ))}
        </div>
      </div>
    </Card>
  );
}

const Row = ({ children }: { children: ReactNode }) => <>{children}</>;
