/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { Link, useNavigate } from "@tanstack/react-router";
import { useQuery } from "@tanstack/react-query";
import { api } from "../../api/client";
import {
  FISHING_STATUS,
  RISK,
  fmtDate,
  fmtDateTime,
  fmtNum,
} from "../../api/format";
import { FPS_WRITE, useSession } from "../../api/session";
import { Card, Chip, Empty, ErrorBox, Loading } from "../../components/ui";

interface Summary {
  fleet: {
    id: number;
    name: string;
    status: string;
    statusCode: string;
    allowsFishing: boolean;
    nextRequiredDocExpiry: string | null;
    lastPreventiveMaintenance: string | null;
    nextMaintenanceDue: string | null;
  }[];
  upcoming: {
    uid: string;
    code: string;
    vessel: string;
    status: string;
    plannedDepartureAt: string;
    riskLevel: string | null;
    crewCount: number;
    area: string | null;
  }[];
  expiringCertificates: {
    vessel: string;
    type: string;
    validTo: string;
    daysLeft: number;
  }[];
  month: {
    planned: number;
    completed: number;
    cancelled: number;
    estimatedCatchKg: number;
    daysAtSea: number;
    cpueKgPerDay: number | null;
  };
}

export const vesselChip = (code: string) =>
  code === "OPERATIONAL"
    ? "g"
    : code === "BROKEN_DOWN"
      ? "r"
      : code === "IN_MAINTENANCE"
        ? "a"
        : "n";

/** Painel do FPS (FPS-RF-010): estado da frota, próximas pescas, validades e indicadores do mês. */
export function Home() {
  const { hasRole } = useSession();
  const nav = useNavigate();
  const q = useQuery({
    queryKey: ["fps-summary"],
    queryFn: () => api.get<Summary>("/api/v1/fps/summary"),
    refetchInterval: 120_000,
  });
  if (q.isPending) return <Loading />;
  if (q.error) return <ErrorBox error={q.error} />;
  const s = q.data;
  const month = new Date().toLocaleDateString("pt-PT", {
    month: "long",
    year: "numeric",
  });
  return (
    <>
      <div className="between">
        <div>
          <h1>Painel</h1>
          <div className="sub">Situação da frota e das pescas · {month}</div>
        </div>
        {hasRole(...FPS_WRITE) && (
          <Link to="/fishing/new" className="btn pri">
            + Planear pesca
          </Link>
        )}
      </div>
      <div className="grid g4">
        <Kpi
          label="Pescas no mês"
          value={fmtNum(s.month.planned)}
          note={`${s.month.completed} concluídas · ${s.month.cancelled} canceladas`}
        />
        <Kpi
          label="Captura estimada"
          value={`${fmtNum(s.month.estimatedCatchKg / 1000, 1)} t`}
          note="estimativa pelos porões (FPL-020)"
        />
        <Kpi
          label="Dias de mar"
          value={fmtNum(s.month.daysAtSea, 1)}
          note="pescas concluídas"
        />
        <Kpi
          label="CPUE"
          value={
            s.month.cpueKgPerDay
              ? `${fmtNum(s.month.cpueKgPerDay)} kg/dia`
              : "—"
          }
          note="captura por dia de mar"
        />
      </div>
      <div className="row">
        <div className="col" style={{ flex: 1.6 }}>
          <Card
            title="Próximas pescas"
            flush
            actions={
              <Link to="/fishing" className="small">
                Ver calendário →
              </Link>
            }
          >
            {s.upcoming.length === 0 ? (
              <Empty>Sem pescas planeadas.</Empty>
            ) : (
              <table>
                <thead>
                  <tr>
                    <th>Pesca</th>
                    <th>Embarcação</th>
                    <th>Partida</th>
                    <th>Zona</th>
                    <th className="r">Tripulação</th>
                    <th>Estado</th>
                    <th>Risco</th>
                  </tr>
                </thead>
                <tbody>
                  {s.upcoming.map((f) => (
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
                        {fmtDateTime(f.plannedDepartureAt)}
                      </td>
                      <td>{f.area ?? "—"}</td>
                      <td className="r num">{f.crewCount}</td>
                      <td>
                        <Chip kind={FISHING_STATUS[f.status]?.chip}>
                          {FISHING_STATUS[f.status]?.label ?? f.status}
                        </Chip>
                      </td>
                      <td>
                        {f.riskLevel ? (
                          <Chip kind={RISK[f.riskLevel].chip}>
                            {RISK[f.riskLevel].label}
                          </Chip>
                        ) : (
                          <span className="muted small">sem previsão</span>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            )}
          </Card>
        </div>
        <div className="col" style={{ flex: 1 }}>
          <Card title="Frota" flush>
            <table>
              <tbody>
                {s.fleet.map((v) => (
                  <tr
                    key={v.id}
                    className="click"
                    onClick={() =>
                      nav({ to: "/fleet/$id", params: { id: String(v.id) } })
                    }
                  >
                    <td>
                      <b>{v.name}</b>
                      <div className="small muted">
                        Próx. manutenção {fmtDate(v.nextMaintenanceDue)}
                      </div>
                    </td>
                    <td className="r">
                      <Chip kind={vesselChip(v.statusCode)}>{v.status}</Chip>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </Card>
          <Card title="Licenças e certificados a renovar">
            {s.expiringCertificates.length === 0 ? (
              <span className="muted">Nada a renovar nos próximos dias.</span>
            ) : (
              s.expiringCertificates.map((c, i) => (
                <div className="rule" key={i}>
                  <span
                    className="st"
                    style={{
                      background:
                        c.daysLeft <= 7 ? "var(--red-600)" : "var(--amber-600)",
                    }}
                  >
                    !
                  </span>
                  <span>
                    <b>{c.vessel}</b> · {c.type}
                    <div className="small muted">
                      {c.daysLeft < 0
                        ? "caducado"
                        : `expira em ${c.daysLeft} dia(s)`}{" "}
                      · {fmtDate(c.validTo)}
                    </div>
                  </span>
                </div>
              ))
            )}
          </Card>
        </div>
      </div>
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
    <div className="val num">{value}</div>
    <div className="delta muted">{note}</div>
  </div>
);
