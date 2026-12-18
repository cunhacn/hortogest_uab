/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useState } from "react";
import { Link } from "@tanstack/react-router";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, qs } from "../../api/client";
import {
  EMS_FINANCE,
  EMS_MANAGEMENT,
  EXP_STATUS,
  RUN_STATUS,
  useEmsLookups,
} from "../../api/ems";
import { fmtDate, fmtMoney, fmtNum } from "../../api/format";
import { useEmployees } from "../../api/hooks";
import { useSession } from "../../api/session";
import { today } from "../../api/fss";
import { Kpi } from "../fss/Sales";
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

interface RunListItem {
  id: number;
  runType: string;
  periodStart: string;
  periodEnd: string;
  fishingUid: string | null;
  fishingCode: string | null;
  status: string;
  totalGross: number;
  totalNet: number;
  employerInss: number;
  pool: number | null;
  employees: number;
}
interface RunItem {
  id: number;
  employeeId: number;
  number: string;
  name: string;
  category: string;
  basis: number | null;
  gross: number;
  inssEmployee: number;
  inssEmployer: number;
  taxable: number;
  irt: number;
  advances: number;
  net: number;
  expenseUid: string | null;
  expenseStatus: string | null;
}
interface Run extends RunListItem {
  vessel: string | null;
  netRevenue: number | null;
  commonCosts: number | null;
  crewPercent: number | null;
  createdBy: string | null;
  approvedBy: string | null;
  approvedAt: string | null;
  items: RunItem[];
}
interface Candidate {
  uid: string;
  code: string;
  vessel: string;
  returnAt: string;
  revenue: number;
  commonCosts: number;
}
interface Advance {
  uid: string;
  employeeId: number;
  employee: string;
  date: string;
  amount: number;
  reason: string | null;
  settledRunId: number | null;
}

const RUN_TYPE: Record<string, string> = {
  MONTHLY_SALARY: "Salários mensais",
  CATCH_SHARE: "Quinhão da pesca",
};

/** Remunerações (EMS-RF-007/008): salários mensais e quinhão por pesca com INSS e IRT, adiantamentos (vales), aprovação pela Direção e pagamento. */
export function Payroll() {
  const { hasRole } = useSession();
  const [tab, setTab] = useState<"runs" | "advances">("runs");
  const [open, setOpen] = useState<number | null>(null);
  const [create, setCreate] = useState<"monthly" | "share" | null>(null);
  const runs = useQuery({
    queryKey: ["ems", "payroll"],
    queryFn: () => api.get<RunListItem[]>("/api/v1/ems/payroll-runs"),
  });
  const fin = hasRole(...EMS_FINANCE);
  return (
    <>
      <div className="between">
        <div>
          <h1>Remunerações</h1>
          <div className="sub">
            Salários mensais e quinhão das pescas · INSS 3 % + 8 % · IRT (Grupo
            A, OGE 2026)
          </div>
        </div>
        {fin && tab === "runs" && (
          <div className="row" style={{ gap: 8 }}>
            <button className="btn" onClick={() => setCreate("share")}>
              + Quinhão de uma pesca
            </button>
            <button className="btn pri" onClick={() => setCreate("monthly")}>
              + Salários do mês
            </button>
          </div>
        )}
      </div>
      <Tabs
        value={tab}
        onChange={setTab}
        tabs={[
          ["runs", "Processamentos"],
          ["advances", "Adiantamentos (vales)"],
        ]}
      />
      {tab === "runs" ? (
        <Card flush>
          {runs.error && <ErrorBox error={runs.error} />}
          {!runs.data ? (
            <Loading />
          ) : runs.data.length === 0 ? (
            <Empty>Sem processamentos.</Empty>
          ) : (
            <table>
              <thead>
                <tr>
                  <th>N.º</th>
                  <th>Tipo</th>
                  <th>Período / pesca</th>
                  <th className="r">Pessoas</th>
                  <th className="r">Bruto</th>
                  <th className="r">INSS entidade</th>
                  <th className="r">Líquido</th>
                  <th>Estado</th>
                </tr>
              </thead>
              <tbody>
                {runs.data.map((r) => (
                  <tr
                    key={r.id}
                    className="click"
                    onClick={() => setOpen(r.id)}
                  >
                    <td className="bold num">{r.id}</td>
                    <td>{RUN_TYPE[r.runType] ?? r.runType}</td>
                    <td>
                      {r.fishingCode ??
                        `${fmtDate(r.periodStart)} – ${fmtDate(r.periodEnd)}`}
                    </td>
                    <td className="r num">{r.employees}</td>
                    <td className="r num">{fmtMoney(r.totalGross)}</td>
                    <td className="r num">{fmtMoney(r.employerInss)}</td>
                    <td className="r num bold">{fmtMoney(r.totalNet)}</td>
                    <td>
                      <Chip kind={RUN_STATUS[r.status]?.chip}>
                        {RUN_STATUS[r.status]?.label}
                      </Chip>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </Card>
      ) : (
        <Advances canEdit={fin} />
      )}
      {open && <RunModal id={open} onClose={() => setOpen(null)} />}
      {create === "monthly" && (
        <MonthlyModal onClose={() => setCreate(null)} onCreated={setOpen} />
      )}
      {create === "share" && (
        <ShareModal onClose={() => setCreate(null)} onCreated={setOpen} />
      )}
    </>
  );
}

function MonthlyModal({
  onClose,
  onCreated,
}: {
  onClose: () => void;
  onCreated: (id: number) => void;
}) {
  const d = new Date();
  const [v, setV] = useState({
    year: d.getFullYear(),
    month: d.getMonth() + 1,
  });
  const qc = useQueryClient();
  const m = useMutation({
    mutationFn: () =>
      api.post<{ id: number }>("/api/v1/ems/payroll-runs/monthly", v),
    onSuccess: async (r) => {
      await qc.invalidateQueries({ queryKey: ["ems"] });
      onClose();
      onCreated(r.id);
    },
  });
  return (
    <Modal
      title="Processar salários do mês"
      onClose={onClose}
      footer={
        <>
          <button className="btn" onClick={onClose}>
            Cancelar
          </button>
          <button
            className="btn pri"
            disabled={m.isPending}
            onClick={() => m.mutate()}
          >
            Calcular
          </button>
        </>
      }
    >
      <div className="small muted">
        Inclui os empregados com remuneração mensal e salário base; desconta os
        vales em aberto até ao fim do mês.
      </div>
      <div className="form-grid">
        <Field label="Ano">
          <input
            className="input num"
            type="number"
            value={v.year}
            onChange={(e) => setV({ ...v, year: Number(e.target.value) })}
          />
        </Field>
        <Field label="Mês">
          <select
            className="input"
            value={v.month}
            onChange={(e) => setV({ ...v, month: Number(e.target.value) })}
          >
            {[
              "janeiro",
              "fevereiro",
              "março",
              "abril",
              "maio",
              "junho",
              "julho",
              "agosto",
              "setembro",
              "outubro",
              "novembro",
              "dezembro",
            ].map((n, k) => (
              <option key={k} value={k + 1}>
                {n}
              </option>
            ))}
          </select>
        </Field>
      </div>
      <ErrorBox error={m.error} />
    </Modal>
  );
}

function ShareModal({
  onClose,
  onCreated,
}: {
  onClose: () => void;
  onCreated: (id: number) => void;
}) {
  const c = useQuery({
    queryKey: ["ems", "share-candidates"],
    queryFn: () =>
      api.get<Candidate[]>("/api/v1/ems/payroll-runs/catch-share-candidates"),
  });
  const [uid, setUid] = useState("");
  const qc = useQueryClient();
  const toast = useToast();
  const m = useMutation({
    mutationFn: () =>
      api.post<{ id: number; warnings: string[] }>(
        "/api/v1/ems/payroll-runs/catch-share",
        { fishingUid: uid },
      ),
    onSuccess: async (r) => {
      await qc.invalidateQueries({ queryKey: ["ems"] });
      r.warnings.forEach((w) => toast(w));
      onClose();
      onCreated(r.id);
    },
  });
  return (
    <Modal
      wide
      title="Quinhão de uma pesca"
      onClose={onClose}
      footer={
        <>
          <button className="btn" onClick={onClose}>
            Cancelar
          </button>
          <button
            className="btn pri"
            disabled={!uid || m.isPending}
            onClick={() => m.mutate()}
          >
            Calcular quinhão
          </button>
        </>
      }
    >
      <div className="small muted">
        Quinhão = (vendas líquidas da pesca − custos comuns aprovados) ×
        percentagem da tripulação, repartido pelos pontos dos tripulantes
        presentes.
      </div>
      {!c.data ? (
        <Loading />
      ) : c.data.length === 0 ? (
        <Empty>Não há pescas concluídas sem quinhão processado.</Empty>
      ) : (
        <table>
          <thead>
            <tr>
              <th />
              <th>Pesca</th>
              <th>Embarcação</th>
              <th>Regresso</th>
              <th className="r">Vendas líquidas</th>
              <th className="r">Custos comuns</th>
            </tr>
          </thead>
          <tbody>
            {c.data.map((x) => (
              <tr key={x.uid} className="click" onClick={() => setUid(x.uid)}>
                <td>
                  <input
                    type="radio"
                    name="fis"
                    aria-label={x.code}
                    checked={uid === x.uid}
                    onChange={() => setUid(x.uid)}
                  />
                </td>
                <td className="bold">{x.code}</td>
                <td>{x.vessel}</td>
                <td className="num">{fmtDate(x.returnAt)}</td>
                <td className="r num">{fmtMoney(x.revenue)}</td>
                <td className="r num">{fmtMoney(x.commonCosts)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
      <ErrorBox error={m.error} />
    </Modal>
  );
}

function RunModal({ id, onClose }: { id: number; onClose: () => void }) {
  const { me, hasRole } = useSession();
  const lk = useEmsLookups();
  const q = useQuery({
    queryKey: ["ems", "payroll", id],
    queryFn: () => api.get<Run>(`/api/v1/ems/payroll-runs/${id}`),
  });
  const [pay, setPay] = useState({
    method: "TB",
    bankAccountId: "",
    reference: "",
  });
  const [paying, setPaying] = useState(false);
  const qc = useQueryClient();
  const toast = useToast();
  const act = useMutation({
    mutationFn: ({ path, body }: { path: string; body?: unknown }) =>
      api.post<{ warnings?: string[] }>(
        `/api/v1/ems/payroll-runs/${id}/${path}`,
        body,
      ),
    onSuccess: async (r, v) => {
      await qc.invalidateQueries({ queryKey: ["ems"] });
      r?.warnings?.forEach((w) => toast(w));
      toast(
        {
          approve: "Processamento aprovado: despesas criadas.",
          pay: "Pagamentos registados.",
          cancel: "Processamento anulado.",
          recalculate: "Recalculado.",
        }[v.path] ?? "Feito.",
      );
      if (v.path !== "recalculate") setPaying(false);
    },
  });
  const r = q.data;
  const fin = hasRole(...EMS_FINANCE);
  const t = r
    ? r.items.reduce(
        (a, i) => ({
          gross: a.gross + i.gross,
          inss: a.inss + i.inssEmployee,
          er: a.er + i.inssEmployer,
          irt: a.irt + i.irt,
          adv: a.adv + i.advances,
          net: a.net + i.net,
        }),
        { gross: 0, inss: 0, er: 0, irt: 0, adv: 0, net: 0 },
      )
    : null;
  return (
    <Modal
      wide
      title={r ? `${RUN_TYPE[r.runType]} · n.º ${r.id}` : "Processamento"}
      onClose={onClose}
      footer={
        r && (
          <>
            {r.status === "DRAFT" && fin && (
              <>
                <button
                  className="btn danger"
                  style={{ marginRight: "auto" }}
                  onClick={() => act.mutate({ path: "cancel" })}
                >
                  Anular
                </button>
                <button
                  className="btn"
                  onClick={() => act.mutate({ path: "recalculate" })}
                >
                  Recalcular
                </button>
              </>
            )}
            {r.status === "DRAFT" && hasRole(...EMS_MANAGEMENT) && (
              <button
                className="btn ok"
                disabled={act.isPending || r.createdBy === me?.id}
                title={
                  r.createdBy === me?.id
                    ? "Aprovado por quem não preparou (segregação de funções)"
                    : ""
                }
                onClick={() => act.mutate({ path: "approve" })}
              >
                Aprovar
              </button>
            )}
            {r.status === "APPROVED" && fin && (
              <button className="btn pri" onClick={() => setPaying(true)}>
                Pagar todos
              </button>
            )}
            <button className="btn" onClick={onClose}>
              Fechar
            </button>
          </>
        )
      }
    >
      {!r ? (
        <Loading />
      ) : (
        <>
          <div className="between">
            <div>
              <Chip kind={RUN_STATUS[r.status]?.chip}>
                {RUN_STATUS[r.status]?.label}
              </Chip>{" "}
              {r.fishingCode ? (
                <>
                  Pesca{" "}
                  <Link to="/fishing/$uid" params={{ uid: r.fishingUid! }}>
                    {r.fishingCode}
                  </Link>{" "}
                  · {r.vessel}
                </>
              ) : (
                <>
                  {fmtDate(r.periodStart)} – {fmtDate(r.periodEnd)}
                </>
              )}
              {r.approvedBy && (
                <span className="small muted">
                  {" "}
                  · aprovado por {r.approvedBy} em {fmtDate(r.approvedAt)}
                </span>
              )}
            </div>
          </div>
          {r.runType === "CATCH_SHARE" && (
            <div className="grid g4">
              <Kpi label="Vendas líquidas" value={fmtMoney(r.netRevenue)} />
              <Kpi label="Custos comuns" value={fmtMoney(r.commonCosts)} />
              <Kpi
                label="% tripulação"
                value={`${fmtNum(r.crewPercent, 0)} %`}
              />
              <Kpi label="Montante a repartir" value={fmtMoney(r.pool)} />
            </div>
          )}
          <div style={{ overflowX: "auto" }}>
            <table>
              <thead>
                <tr>
                  <th>N.º</th>
                  <th>Nome</th>
                  <th>Categoria</th>
                  <th className="r">
                    {r.runType === "CATCH_SHARE" ? "Pontos" : "Base"}
                  </th>
                  <th className="r">Bruto</th>
                  <th className="r">INSS 3 %</th>
                  <th className="r">IRT</th>
                  <th className="r">Vales</th>
                  <th className="r">Líquido</th>
                  <th className="r">INSS 8 %</th>
                  <th>Despesa</th>
                </tr>
              </thead>
              <tbody>
                {r.items.map((i) => (
                  <tr key={i.id}>
                    <td className="num">{i.number}</td>
                    <td>{i.name}</td>
                    <td className="small">{i.category}</td>
                    <td className="r num">
                      {fmtNum(i.basis, r.runType === "CATCH_SHARE" ? 1 : 2)}
                    </td>
                    <td className="r num">{fmtNum(i.gross, 2)}</td>
                    <td className="r num">{fmtNum(i.inssEmployee, 2)}</td>
                    <td className="r num">{fmtNum(i.irt, 2)}</td>
                    <td className="r num">
                      {i.advances ? fmtNum(i.advances, 2) : "—"}
                    </td>
                    <td className="r num bold">{fmtNum(i.net, 2)}</td>
                    <td className="r num muted">{fmtNum(i.inssEmployer, 2)}</td>
                    <td>
                      {i.expenseUid ? (
                        <Link
                          to="/expenses/$uid"
                          params={{ uid: i.expenseUid }}
                        >
                          <Chip kind={EXP_STATUS[i.expenseStatus!]?.chip}>
                            {EXP_STATUS[i.expenseStatus!]?.label}
                          </Chip>
                        </Link>
                      ) : (
                        "—"
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
              {t && (
                <tfoot>
                  <tr className="bold">
                    <td colSpan={4}>Total</td>
                    <td className="r num">{fmtNum(t.gross, 2)}</td>
                    <td className="r num">{fmtNum(t.inss, 2)}</td>
                    <td className="r num">{fmtNum(t.irt, 2)}</td>
                    <td className="r num">{fmtNum(t.adv, 2)}</td>
                    <td className="r num">{fmtNum(t.net, 2)}</td>
                    <td className="r num">{fmtNum(t.er, 2)}</td>
                    <td />
                  </tr>
                </tfoot>
              )}
            </table>
          </div>
          {paying && (
            <div className="card" style={{ padding: 12 }}>
              <div className="form-grid">
                <Field label="Meio">
                  <select
                    className="input"
                    value={pay.method}
                    onChange={(e) => setPay({ ...pay, method: e.target.value })}
                  >
                    {lk.data?.paymentMethods.map((x) => (
                      <option key={x.code} value={x.code}>
                        {x.name}
                      </option>
                    ))}
                  </select>
                </Field>
                <Field label="Conta debitada">
                  <select
                    className="input"
                    value={pay.bankAccountId}
                    onChange={(e) =>
                      setPay({ ...pay, bankAccountId: e.target.value })
                    }
                  >
                    <option value="">—</option>
                    {lk.data?.bankAccounts.map((b) => (
                      <option key={b.id} value={b.id}>
                        {b.bank} · {b.iban}
                      </option>
                    ))}
                  </select>
                </Field>
                <Field label="Referência (lote de transferências)">
                  <input
                    className="input"
                    value={pay.reference}
                    onChange={(e) =>
                      setPay({ ...pay, reference: e.target.value })
                    }
                  />
                </Field>
              </div>
              <div
                className="row"
                style={{ justifyContent: "flex-end", gap: 8 }}
              >
                <button className="btn" onClick={() => setPaying(false)}>
                  Cancelar
                </button>
                <button
                  className="btn pri"
                  disabled={act.isPending}
                  onClick={() =>
                    act.mutate({
                      path: "pay",
                      body: {
                        method: pay.method,
                        bankAccountId: pay.bankAccountId
                          ? Number(pay.bankAccountId)
                          : null,
                        reference: pay.reference || null,
                      },
                    })
                  }
                >
                  Registar pagamento de {fmtMoney(t?.net)}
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

function Advances({ canEdit }: { canEdit: boolean }) {
  const [onlyOpen, setOnlyOpen] = useState(true);
  const [adding, setAdding] = useState(false);
  const q = useQuery({
    queryKey: ["ems", "advances", onlyOpen],
    queryFn: () =>
      api.get<Advance[]>(
        `/api/v1/ems/advances${qs({ open: onlyOpen || undefined })}`,
      ),
  });
  const qc = useQueryClient();
  const toast = useToast();
  const del = useMutation({
    mutationFn: (uid: string) => api.del(`/api/v1/ems/advances/${uid}`),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: ["ems"] });
      toast("Vale anulado.");
    },
  });
  return (
    <>
      <div className="between">
        <label className="small row" style={{ gap: 6, alignItems: "center" }}>
          <input
            type="checkbox"
            checked={onlyOpen}
            onChange={(e) => setOnlyOpen(e.target.checked)}
          />{" "}
          Só por descontar
        </label>
        {canEdit && (
          <button className="btn pri" onClick={() => setAdding(true)}>
            + Novo vale
          </button>
        )}
      </div>
      <Card flush>
        <ErrorBox error={del.error} />
        {!q.data ? (
          <Loading />
        ) : q.data.length === 0 ? (
          <Empty>Sem adiantamentos.</Empty>
        ) : (
          <table>
            <thead>
              <tr>
                <th>Data</th>
                <th>Empregado</th>
                <th>Motivo</th>
                <th className="r">Montante</th>
                <th>Descontado</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {q.data.map((a) => (
                <tr key={a.uid}>
                  <td className="num">{fmtDate(a.date)}</td>
                  <td>{a.employee}</td>
                  <td className="small">{a.reason ?? "—"}</td>
                  <td className="r num">{fmtMoney(a.amount)}</td>
                  <td>
                    {a.settledRunId ? (
                      <Chip kind="g">processamento {a.settledRunId}</Chip>
                    ) : (
                      <Chip kind="a">em aberto</Chip>
                    )}
                  </td>
                  <td>
                    {canEdit && !a.settledRunId && (
                      <button
                        className="btn danger"
                        style={{ height: 28 }}
                        onClick={() => del.mutate(a.uid)}
                      >
                        Anular
                      </button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </Card>
      {adding && <AdvanceModal onClose={() => setAdding(false)} />}
    </>
  );
}

function AdvanceModal({ onClose }: { onClose: () => void }) {
  const emps = useEmployees();
  const lk = useEmsLookups();
  const [v, setV] = useState({
    employeeId: "",
    date: today(),
    amount: "",
    reason: "",
    method: "NU",
  });
  const qc = useQueryClient();
  const toast = useToast();
  const m = useMutation({
    mutationFn: () =>
      api.post("/api/v1/ems/advances", {
        employeeId: Number(v.employeeId),
        date: v.date,
        amount: Number(v.amount),
        reason: v.reason || null,
        method: v.method,
      }),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: ["ems"] });
      toast("Vale registado: será descontado no próximo processamento.");
      onClose();
    },
  });
  return (
    <Modal
      title="Adiantamento (vale)"
      onClose={onClose}
      footer={
        <>
          <button className="btn" onClick={onClose}>
            Cancelar
          </button>
          <button
            className="btn pri"
            disabled={!v.employeeId || !(Number(v.amount) > 0) || m.isPending}
            onClick={() => m.mutate()}
          >
            Registar
          </button>
        </>
      }
    >
      <div className="form-grid">
        <Field label="Empregado *" full>
          <select
            className="input"
            value={v.employeeId}
            onChange={(e) => setV({ ...v, employeeId: e.target.value })}
          >
            <option value="">— escolher —</option>
            {emps.data?.map((e) => (
              <option key={e.id} value={e.id}>
                {e.number} · {e.fullName}
              </option>
            ))}
          </select>
        </Field>
        <Field label="Data">
          <input
            className="input"
            type="date"
            value={v.date}
            onChange={(e) => setV({ ...v, date: e.target.value })}
          />
        </Field>
        <Field label="Montante (Kz) *">
          <input
            className="input num"
            type="number"
            min="0"
            value={v.amount}
            onChange={(e) => setV({ ...v, amount: e.target.value })}
          />
        </Field>
        <Field label="Meio">
          <select
            className="input"
            value={v.method}
            onChange={(e) => setV({ ...v, method: e.target.value })}
          >
            {lk.data?.paymentMethods.map((x) => (
              <option key={x.code} value={x.code}>
                {x.name}
              </option>
            ))}
          </select>
        </Field>
        <Field label="Motivo">
          <input
            className="input"
            value={v.reason}
            onChange={(e) => setV({ ...v, reason: e.target.value })}
          />
        </Field>
      </div>
      <ErrorBox error={m.error} />
    </Modal>
  );
}
