/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useState } from "react";
import { Link } from "@tanstack/react-router";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, qs } from "../../api/client";
import { EMS_FINANCE, EMS_MANAGEMENT, RUN_STATUS } from "../../api/ems";
import { fmtDate, fmtMoney, fmtNum } from "../../api/format";
import { useVessels } from "../../api/hooks";
import { useSession } from "../../api/session";
import { today } from "../../api/fss";
import {
  Card,
  Chip,
  Empty,
  ErrorBox,
  Field,
  Loading,
  Modal,
  Tabs,
  useToast,
} from "../../components/ui";
import { Kpi } from "../fss/Sales";

interface DistItem {
  id: number;
  vesselId: number;
  vessel: string;
  periodStart: string;
  periodEnd: string;
  revenue: number;
  expenses: number;
  result: number;
  retained: number;
  distributable: number;
  status: string;
}
interface Share {
  partnerId: number;
  partner: string;
  sharePercent: number;
  amount: number;
  paidAt?: string | null;
  iban: string | null;
  reference?: string | null;
}
interface Dist extends DistItem {
  remarks: string | null;
  createdBy: string | null;
  approvedBy: string | null;
  approvedAt: string | null;
  shares: Share[];
}
interface Preview {
  vesselId: number;
  vessel: string;
  revenue: number;
  expenses: number;
  result: number;
  retained: number;
  distributable: number;
  maxDistributable: number;
  shares: Share[];
  warnings: string[];
}
interface Trip {
  uid: string;
  code: string;
  vesselId: number;
  date: string;
  revenue: number;
  costs: number;
  margin: number;
  marginPct: number | null;
  catchKg: number | null;
  fuelLitres: number | null;
}

const firstOfMonth = () => `${today().slice(0, 8)}01`;
const prevMonth = () => {
  const d = new Date(`${firstOfMonth()}T00:00:00Z`);
  d.setUTCDate(0);
  return {
    from: `${d.toISOString().slice(0, 8)}01`,
    to: d.toISOString().slice(0, 10),
  };
};

/** Resultados (EMS-RF-009): rentabilidade por pesca e apuramento/distribuição de resultados pelos sócios de cada embarcação. */
export function Results() {
  const [tab, setTab] = useState<"trips" | "dist">("trips");
  const [vesselId, setVesselId] = useState("");
  const vessels = useVessels();
  return (
    <>
      <div>
        <h1>Resultados</h1>
        <div className="sub">
          Margem por pesca e distribuição de resultados pelos sócios (quotas da
          embarcação)
        </div>
      </div>
      <div className="between">
        <Tabs
          value={tab}
          onChange={setTab}
          tabs={[
            ["trips", "Rentabilidade por pesca"],
            ["dist", "Distribuição aos sócios"],
          ]}
        />
        <select
          className="input"
          style={{ width: 200 }}
          aria-label="Embarcação"
          value={vesselId}
          onChange={(e) => setVesselId(e.target.value)}
        >
          <option value="">Todas as embarcações</option>
          {vessels.data?.map((v) => (
            <option key={v.id} value={v.id}>
              {v.name}
            </option>
          ))}
        </select>
      </div>
      {tab === "trips" ? (
        <Trips vesselId={vesselId} />
      ) : (
        <Distributions vesselId={vesselId} />
      )}
    </>
  );
}

function Trips({ vesselId }: { vesselId: string }) {
  const vessels = useVessels();
  const q = useQuery({
    queryKey: ["ems", "trips", vesselId],
    queryFn: () =>
      api.get<Trip[]>(`/api/v1/ems/reports/trips${qs({ vesselId })}`),
  });
  const name = (id: number) =>
    vessels.data?.find((v) => v.id === id)?.name ?? id;
  const tot = (q.data ?? []).reduce(
    (a, t) => ({ rev: a.rev + t.revenue, cost: a.cost + t.costs }),
    { rev: 0, cost: 0 },
  );
  return (
    <>
      {q.data && (
        <div className="grid g3">
          <Kpi
            label="Vendas líquidas"
            value={fmtMoney(tot.rev)}
            note={`${q.data.length} pesca(s)`}
          />
          <Kpi
            label="Custos diretos (sem IVA dedutível)"
            value={fmtMoney(tot.cost)}
          />
          <Kpi
            label="Margem"
            value={fmtMoney(tot.rev - tot.cost)}
            note={
              tot.rev
                ? `${fmtNum(((tot.rev - tot.cost) / tot.rev) * 100, 1)} %`
                : undefined
            }
          />
        </div>
      )}
      <Card flush>
        {q.error && <ErrorBox error={q.error} />}
        {!q.data ? (
          <Loading />
        ) : q.data.length === 0 ? (
          <Empty>Sem pescas concluídas.</Empty>
        ) : (
          <table>
            <thead>
              <tr>
                <th>Pesca</th>
                <th>Embarcação</th>
                <th>Data</th>
                <th className="r">Captura (kg)</th>
                <th className="r">Gasóleo (l)</th>
                <th className="r">Vendas</th>
                <th className="r">Custos</th>
                <th className="r">Margem</th>
                <th className="r">%</th>
              </tr>
            </thead>
            <tbody>
              {q.data.map((t) => (
                <tr key={t.uid}>
                  <td className="bold">
                    <Link to="/fishing/$uid" params={{ uid: t.uid }}>
                      {t.code}
                    </Link>
                  </td>
                  <td>{name(t.vesselId)}</td>
                  <td className="num">{fmtDate(t.date)}</td>
                  <td className="r num">{fmtNum(t.catchKg)}</td>
                  <td className="r num">{fmtNum(t.fuelLitres)}</td>
                  <td className="r num">{fmtNum(t.revenue, 2)}</td>
                  <td className="r num">{fmtNum(t.costs, 2)}</td>
                  <td className={`r num bold${t.margin < 0 ? " down" : ""}`}>
                    {fmtNum(t.margin, 2)}
                  </td>
                  <td className="r num">
                    {t.marginPct === null ? "—" : `${fmtNum(t.marginPct, 1)} %`}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </Card>
    </>
  );
}

function Distributions({ vesselId }: { vesselId: string }) {
  const { hasRole } = useSession();
  const [open, setOpen] = useState<number | null>(null);
  const [creating, setCreating] = useState(false);
  const q = useQuery({
    queryKey: ["ems", "distributions", vesselId],
    queryFn: () =>
      api.get<DistItem[]>(
        `/api/v1/ems/profit-distributions${qs({ vesselId })}`,
      ),
  });
  return (
    <>
      {hasRole(...EMS_FINANCE) && (
        <div className="row" style={{ justifyContent: "flex-end" }}>
          <button className="btn pri" onClick={() => setCreating(true)}>
            + Novo apuramento
          </button>
        </div>
      )}
      <Card flush>
        {q.error && <ErrorBox error={q.error} />}
        {!q.data ? (
          <Loading />
        ) : q.data.length === 0 ? (
          <Empty>Sem apuramentos.</Empty>
        ) : (
          <table>
            <thead>
              <tr>
                <th>Embarcação</th>
                <th>Período</th>
                <th className="r">Receitas</th>
                <th className="r">Despesas</th>
                <th className="r">Resultado</th>
                <th className="r">Retido</th>
                <th className="r">A distribuir</th>
                <th>Estado</th>
              </tr>
            </thead>
            <tbody>
              {q.data.map((d) => (
                <tr key={d.id} className="click" onClick={() => setOpen(d.id)}>
                  <td className="bold">{d.vessel}</td>
                  <td className="num">
                    {fmtDate(d.periodStart)} – {fmtDate(d.periodEnd)}
                  </td>
                  <td className="r num">{fmtNum(d.revenue, 2)}</td>
                  <td className="r num">{fmtNum(d.expenses, 2)}</td>
                  <td className={`r num${d.result < 0 ? " down" : ""}`}>
                    {fmtNum(d.result, 2)}
                  </td>
                  <td className="r num">{fmtNum(d.retained, 2)}</td>
                  <td className="r num bold">{fmtNum(d.distributable, 2)}</td>
                  <td>
                    <Chip kind={RUN_STATUS[d.status]?.chip}>
                      {RUN_STATUS[d.status]?.label}
                    </Chip>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </Card>
      {creating && (
        <NewDistribution
          defaultVessel={vesselId}
          onClose={() => setCreating(false)}
          onSaved={setOpen}
        />
      )}
      {open && <DistributionModal id={open} onClose={() => setOpen(null)} />}
    </>
  );
}

function NewDistribution({
  defaultVessel,
  onClose,
  onSaved,
}: {
  defaultVessel: string;
  onClose: () => void;
  onSaved: (id: number) => void;
}) {
  const vessels = useVessels();
  const pm = prevMonth();
  const [v, setV] = useState({
    vesselId: defaultVessel,
    periodStart: pm.from,
    periodEnd: pm.to,
    retainedAmount: "0",
    distributableAmount: "",
    remarks: "",
  });
  const body = () => ({
    vesselId: Number(v.vesselId),
    periodStart: v.periodStart,
    periodEnd: v.periodEnd,
    retainedAmount: Number(v.retainedAmount || 0),
    distributableAmount: v.distributableAmount
      ? Number(v.distributableAmount)
      : null,
    remarks: v.remarks || null,
  });
  const preview = useMutation({
    mutationFn: () =>
      api.post<Preview>("/api/v1/ems/profit-distributions/preview", body()),
  });
  const qc = useQueryClient();
  const toast = useToast();
  const save = useMutation({
    mutationFn: () =>
      api.post<{ id: number }>("/api/v1/ems/profit-distributions", body()),
    onSuccess: async (r) => {
      await qc.invalidateQueries({ queryKey: ["ems"] });
      toast("Apuramento gravado: aguarda aprovação da Direção.");
      onClose();
      onSaved(r.id);
    },
  });
  const set = (k: keyof typeof v) => (e: { target: { value: string } }) => {
    setV((x) => ({ ...x, [k]: e.target.value }));
    preview.reset();
  };
  const p = preview.data;
  return (
    <Modal
      wide
      title="Apuramento de resultados"
      onClose={onClose}
      footer={
        <>
          <button className="btn" onClick={onClose}>
            Cancelar
          </button>
          <button
            className="btn"
            disabled={!v.vesselId || preview.isPending}
            onClick={() => preview.mutate()}
          >
            Calcular
          </button>
          <button
            className="btn pri"
            disabled={!p || save.isPending}
            onClick={() => save.mutate()}
          >
            Gravar apuramento
          </button>
        </>
      }
    >
      <div className="form-grid">
        <Field label="Embarcação *">
          <select
            className="input"
            value={v.vesselId}
            onChange={set("vesselId")}
          >
            <option value="">— escolher —</option>
            {vessels.data?.map((x) => (
              <option key={x.id} value={x.id}>
                {x.name}
              </option>
            ))}
          </select>
        </Field>
        <Field label="Período">
          <div className="row" style={{ gap: 6 }}>
            <input
              className="input"
              type="date"
              aria-label="Início do período"
              value={v.periodStart}
              onChange={set("periodStart")}
            />
            <input
              className="input"
              type="date"
              aria-label="Fim do período"
              value={v.periodEnd}
              onChange={set("periodEnd")}
            />
          </div>
        </Field>
        <Field label="Retenção (Kz)" hint="reservas, investimentos">
          <input
            className="input num"
            type="number"
            min="0"
            value={v.retainedAmount}
            onChange={set("retainedAmount")}
          />
        </Field>
        <Field
          label="Montante a distribuir (Kz)"
          hint="vazio = todo o resultado após retenção"
        >
          <input
            className="input num"
            type="number"
            min="0"
            value={v.distributableAmount}
            onChange={set("distributableAmount")}
          />
        </Field>
        <Field label="Observações" full>
          <input
            className="input"
            value={v.remarks}
            onChange={set("remarks")}
          />
        </Field>
      </div>
      <ErrorBox error={preview.error ?? save.error} />
      {p && (
        <>
          {p.warnings.map((w) => (
            <div key={w} className="banner a">
              {w}
            </div>
          ))}
          <div className="grid g4">
            <Kpi
              label="Receitas (vendas líquidas)"
              value={fmtMoney(p.revenue)}
            />
            <Kpi label="Despesas (custo)" value={fmtMoney(p.expenses)} />
            <Kpi label="Resultado" value={fmtMoney(p.result)} />
            <Kpi
              label="A distribuir"
              value={fmtMoney(p.distributable)}
              note={`máximo ${fmtMoney(p.maxDistributable)}`}
            />
          </div>
          <SharesTable shares={p.shares} />
        </>
      )}
    </Modal>
  );
}

const SharesTable = ({
  shares,
  pay,
}: {
  shares: Share[];
  pay?: (s: Share) => void;
}) => (
  <table>
    <thead>
      <tr>
        <th>Sócio</th>
        <th className="r">Quota</th>
        <th className="r">Montante</th>
        <th>IBAN</th>
        {pay && <th>Pagamento</th>}
      </tr>
    </thead>
    <tbody>
      {shares.map((s) => (
        <tr key={s.partnerId}>
          <td>{s.partner}</td>
          <td className="r num">{fmtNum(s.sharePercent, 2)} %</td>
          <td className="r num bold">{fmtNum(s.amount, 2)}</td>
          <td className="num small">{s.iban ?? "—"}</td>
          {pay && (
            <td>
              {s.paidAt ? (
                <span className="small">
                  {fmtDate(s.paidAt)}
                  {s.reference ? ` · ${s.reference}` : ""}
                </span>
              ) : s.amount > 0 ? (
                <button
                  className="btn"
                  style={{ height: 28 }}
                  onClick={() => pay(s)}
                >
                  Registar pagamento
                </button>
              ) : (
                "—"
              )}
            </td>
          )}
        </tr>
      ))}
    </tbody>
  </table>
);

function DistributionModal({
  id,
  onClose,
}: {
  id: number;
  onClose: () => void;
}) {
  const { me, hasRole } = useSession();
  const q = useQuery({
    queryKey: ["ems", "distribution", id],
    queryFn: () => api.get<Dist>(`/api/v1/ems/profit-distributions/${id}`),
  });
  const [paying, setPaying] = useState<Share | null>(null);
  const [ref, setRef] = useState({ reference: "" });
  const qc = useQueryClient();
  const toast = useToast();
  const act = useMutation({
    mutationFn: ({ path, body }: { path: string; body?: unknown }) =>
      api.post(`/api/v1/ems/profit-distributions/${id}/${path}`, body),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: ["ems"] });
      toast("Registado.");
      setPaying(null);
    },
  });
  const d = q.data;
  const fin = hasRole(...EMS_FINANCE);
  return (
    <Modal
      wide
      title={
        d
          ? `${d.vessel} · ${fmtDate(d.periodStart)} – ${fmtDate(d.periodEnd)}`
          : "Distribuição"
      }
      onClose={onClose}
      footer={
        d && (
          <>
            {d.status === "DRAFT" && fin && (
              <button
                className="btn danger"
                style={{ marginRight: "auto" }}
                onClick={() => act.mutate({ path: "cancel" })}
              >
                Anular
              </button>
            )}
            {d.status === "DRAFT" && hasRole(...EMS_MANAGEMENT) && (
              <button
                className="btn ok"
                disabled={act.isPending || d.createdBy === me?.id}
                title={
                  d.createdBy === me?.id
                    ? "Aprovada por quem não preparou (EMSR-008)"
                    : ""
                }
                onClick={() => act.mutate({ path: "approve" })}
              >
                Aprovar distribuição
              </button>
            )}
            <button className="btn" onClick={onClose}>
              Fechar
            </button>
          </>
        )
      }
    >
      {!d ? (
        <Loading />
      ) : (
        <>
          <div>
            <Chip kind={RUN_STATUS[d.status]?.chip}>
              {RUN_STATUS[d.status]?.label}
            </Chip>
            {d.approvedBy && (
              <span className="small muted">
                {" "}
                aprovada por {d.approvedBy} em {fmtDate(d.approvedAt)}
              </span>
            )}
            {d.remarks && <span className="small"> · {d.remarks}</span>}
          </div>
          <div className="grid g4">
            <Kpi label="Receitas" value={fmtMoney(d.revenue)} />
            <Kpi label="Despesas" value={fmtMoney(d.expenses)} />
            <Kpi
              label="Resultado"
              value={fmtMoney(d.result)}
              note={`retido ${fmtMoney(d.retained)}`}
            />
            <Kpi label="Distribuído" value={fmtMoney(d.distributable)} />
          </div>
          <SharesTable
            shares={d.shares}
            pay={d.status === "APPROVED" && fin ? setPaying : undefined}
          />
          {paying && (
            <div className="card" style={{ padding: 12 }}>
              <b>
                Pagamento a {paying.partner}: {fmtMoney(paying.amount)}
              </b>
              <div className="form-grid">
                <Field label="Conta do sócio">
                  <input
                    className="input num"
                    readOnly
                    value={paying.iban ?? "— sem IBAN registado —"}
                  />
                </Field>
                <Field label="Referência da transferência">
                  <input
                    className="input"
                    value={ref.reference}
                    onChange={(e) =>
                      setRef({ ...ref, reference: e.target.value })
                    }
                  />
                </Field>
              </div>
              <div
                className="row"
                style={{ justifyContent: "flex-end", gap: 8 }}
              >
                <button className="btn" onClick={() => setPaying(null)}>
                  Cancelar
                </button>
                <button
                  className="btn pri"
                  disabled={act.isPending}
                  onClick={() =>
                    act.mutate({
                      path: `shares.pay?partnerId=${paying.partnerId}`,
                      body: {
                        paidAt: null,
                        bankAccountId: null,
                        reference: ref.reference || null,
                      },
                    })
                  }
                >
                  Confirmar pagamento
                </button>
              </div>
            </div>
          )}
          <ErrorBox error={act.error} />
        </>
      )}
    </Modal>
  );
}
