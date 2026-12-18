/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useEffect, useState, type ReactNode } from "react";
import { Link, useNavigate, useParams } from "@tanstack/react-router";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, ApiError, qs } from "../../api/client";
import {
  EMS_REGISTER,
  EXP_STATUS,
  ORIGIN,
  DOC_TYPES,
  compressImage,
  uploadReceipt,
  useEmsLookups,
  type ExpenseListItem,
  type ExpenseView,
} from "../../api/ems";
import { fmtDate, fmtMoney, fmtNum } from "../../api/format";
import { useVessels } from "../../api/hooks";
import { useSession } from "../../api/session";
import { daysAgo, today } from "../../api/fss";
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
import { CrumbLabel } from "../../components/Crumbs";

interface Summary {
  toApprove: { count: number; amount: number };
  drafts: number;
  toPay: { count: number; amount: number; overdue: number };
  month: { cost: number; capex: number; opex: number };
  payrollDrafts: number;
  distributionsToApprove: number;
}

/** Despesas (EMS-RF-001/002/003): por aprovar, por pagar, todas; nova despesa com comprovativo. */
export function Expenses() {
  const { hasRole } = useSession();
  const canReadAll = hasRole(
    "ADMIN",
    "MANAGEMENT",
    "FINANCE",
    "ACCOUNTANT",
    "FLEET_MANAGER",
  );
  const [tab, setTab] = useState<"approve" | "pay" | "all" | "mine">(
    canReadAll ? "approve" : "mine",
  );
  const [f, setF] = useState({
    status: "",
    categoryId: "",
    vesselId: "",
    from: daysAgo(90),
    to: today(),
    q: "",
  });
  const [creating, setCreating] = useState(false);
  const nav = useNavigate();
  const lk = useEmsLookups();
  const vessels = useVessels();
  const s = useQuery({
    queryKey: ["ems", "summary"],
    queryFn: () => api.get<Summary>("/api/v1/ems/reports/summary"),
    enabled: canReadAll,
    refetchInterval: 60_000,
  });
  const params =
    tab === "approve"
      ? { toApprove: true }
      : tab === "pay"
        ? { status: "APPROVED" }
        : tab === "mine"
          ? { mine: true, ...f }
          : { ...f };
  const q = useQuery({
    queryKey: ["ems", "expenses", tab, params],
    queryFn: () =>
      api.get<{ items: ExpenseListItem[]; total: number }>(
        `/api/v1/ems/expenses${qs({ ...params, size: 200 })}`,
      ),
  });
  const set = (k: keyof typeof f) => (e: { target: { value: string } }) =>
    setF((x) => ({ ...x, [k]: e.target.value }));
  return (
    <>
      <div className="between">
        <div>
          <h1>Despesas</h1>
          <div className="sub">
            Registo com comprovativo, aprovação por níveis e pagamento
          </div>
        </div>
        <div className="row" style={{ gap: 8 }}>
          <Link to="/m/despesa" className="btn">
            📱 Registo rápido
          </Link>
          {hasRole(...EMS_REGISTER) && (
            <button className="btn pri" onClick={() => setCreating(true)}>
              + Nova despesa
            </button>
          )}
        </div>
      </div>
      {s.data && (
        <div className="grid g4">
          <Kpi
            label="Por aprovar"
            value={String(s.data.toApprove.count)}
            note={fmtMoney(s.data.toApprove.amount)}
          />
          <Kpi
            label="Por pagar"
            value={fmtMoney(s.data.toPay.amount)}
            note={
              <span className={s.data.toPay.overdue ? "down" : ""}>
                {s.data.toPay.count} despesa(s) · {s.data.toPay.overdue}{" "}
                vencida(s)
              </span>
            }
          />
          <Kpi
            label="Custos do mês"
            value={fmtMoney(s.data.month.cost)}
            note={`OPEX ${fmtNum(s.data.month.opex)} · CAPEX ${fmtNum(s.data.month.capex)}`}
          />
          <Kpi
            label="Rascunhos"
            value={String(s.data.drafts)}
            note="inclui sugestões automáticas e recorrentes"
          />
        </div>
      )}
      <Tabs
        value={tab}
        onChange={setTab}
        tabs={
          (canReadAll
            ? [
                ["approve", "Por aprovar por mim"],
                ["pay", "Por pagar"],
                ["all", "Todas"],
                ["mine", "As minhas"],
              ]
            : [["mine", "As minhas"]]) as [typeof tab, string][]
        }
      />
      {(tab === "all" || tab === "mine") && (
        <div className="row" style={{ gap: 8, flexWrap: "wrap" }}>
          <input
            className="input"
            style={{ width: 220 }}
            placeholder="Código, descrição, fornecedor…"
            aria-label="Pesquisar despesas"
            value={f.q}
            onChange={set("q")}
          />
          <select
            className="input"
            style={{ width: 170 }}
            aria-label="Estado"
            value={f.status}
            onChange={set("status")}
          >
            <option value="">Todos os estados</option>
            {Object.entries(EXP_STATUS).map(([k, v]) => (
              <option key={k} value={k}>
                {v.label}
              </option>
            ))}
          </select>
          <select
            className="input"
            style={{ width: 200 }}
            aria-label="Categoria"
            value={f.categoryId}
            onChange={set("categoryId")}
          >
            <option value="">Todas as categorias</option>
            {lk.data?.categories.map((c) => (
              <option key={c.id} value={c.id}>
                {c.name}
              </option>
            ))}
          </select>
          <select
            className="input"
            style={{ width: 160 }}
            aria-label="Embarcação"
            value={f.vesselId}
            onChange={set("vesselId")}
          >
            <option value="">Todas as embarcações</option>
            {vessels.data?.map((v) => (
              <option key={v.id} value={v.id}>
                {v.name}
              </option>
            ))}
          </select>
          <input
            className="input"
            type="date"
            style={{ width: 150 }}
            aria-label="De"
            value={f.from}
            onChange={set("from")}
          />
          <input
            className="input"
            type="date"
            style={{ width: 150 }}
            aria-label="Até"
            value={f.to}
            onChange={set("to")}
          />
        </div>
      )}
      <Card flush>
        {q.error && <ErrorBox error={q.error} />}
        {!q.data ? (
          <Loading />
        ) : q.data.items.length === 0 ? (
          <Empty>
            {tab === "approve"
              ? "Não há despesas à espera da sua aprovação."
              : "Sem despesas."}
          </Empty>
        ) : (
          <ExpenseTable
            rows={q.data.items}
            onOpen={(uid) => nav({ to: "/expenses/$uid", params: { uid } })}
          />
        )}
      </Card>
      {creating && (
        <ExpenseModal
          onClose={() => setCreating(false)}
          onSaved={(uid) => nav({ to: "/expenses/$uid", params: { uid } })}
        />
      )}
    </>
  );
}

export function ExpenseTable({
  rows,
  onOpen,
}: {
  rows: ExpenseListItem[];
  onOpen: (uid: string) => void;
}) {
  const t = today();
  return (
    <table>
      <thead>
        <tr>
          <th>Despesa</th>
          <th>Data</th>
          <th>Descrição</th>
          <th>Categoria</th>
          <th>Embarcação / pesca</th>
          <th>Fornecedor</th>
          <th className="r">Total</th>
          <th>Vence</th>
          <th>Estado</th>
        </tr>
      </thead>
      <tbody>
        {rows.map((e) => (
          <tr key={e.uid} className="click" onClick={() => onOpen(e.uid)}>
            <td className="bold">
              {e.code}
              {!e.hasReceipt && e.status !== "CANCELLED" && (
                <span title="Sem comprovativo"> 📎̸</span>
              )}
            </td>
            <td className="num">{fmtDate(e.date)}</td>
            <td>
              {e.description}
              {e.origin !== "MANUAL" && (
                <div className="small muted">{ORIGIN[e.origin]}</div>
              )}
            </td>
            <td className="small">{e.category}</td>
            <td className="small">
              {e.vessel ?? "—"}
              {e.fishingCode && <div className="muted">{e.fishingCode}</div>}
            </td>
            <td className="small">{e.supplier ?? "—"}</td>
            <td className="r num">
              {fmtMoney(e.grossAmount, e.currency)}
              {e.currency !== "AOA" && (
                <div className="small muted">{fmtMoney(e.amountAoa)}</div>
              )}
              {e.paid > 0 && e.status === "APPROVED" && (
                <div className="small muted">pago {fmtNum(e.paid, 2)}</div>
              )}
            </td>
            <td
              className={`num small${e.status === "APPROVED" && e.dueDate && e.dueDate < t ? " down" : ""}`}
            >
              {e.status === "APPROVED" ? fmtDate(e.dueDate) : ""}
            </td>
            <td>
              <Chip kind={EXP_STATUS[e.status]?.chip}>
                {EXP_STATUS[e.status]?.label}
              </Chip>
              {e.status === "SUBMITTED" && e.levelDone > 0 && (
                <div className="small muted">nível {e.levelDone + 1}</div>
              )}
            </td>
          </tr>
        ))}
      </tbody>
    </table>
  );
}

type FormV = {
  categoryId: string;
  expenseDate: string;
  description: string;
  supplierId: string;
  supplierDocType: string;
  supplierDocNo: string;
  vesselId: string;
  fishingUid: string;
  eventUid: string;
  quantity: string;
  uomCode: string;
  netAmount: string;
  taxAmount: string;
  currency: string;
  costClass: string;
  receiptUid: string;
  remarks: string;
};
const blank = (): FormV => ({
  categoryId: "",
  expenseDate: today(),
  description: "",
  supplierId: "",
  supplierDocType: "FT",
  supplierDocNo: "",
  vesselId: "",
  fishingUid: "",
  eventUid: "",
  quantity: "",
  uomCode: "",
  netAmount: "",
  taxAmount: "0",
  currency: "AOA",
  costClass: "",
  receiptUid: "",
  remarks: "",
});
const toBody = (v: FormV) => ({
  categoryId: Number(v.categoryId),
  expenseDate: v.expenseDate,
  description: v.description,
  supplierId: v.supplierId ? Number(v.supplierId) : null,
  supplierDocType: v.supplierDocType,
  supplierDocNo: v.supplierDocNo || null,
  vesselId: v.vesselId ? Number(v.vesselId) : null,
  fishingUid: v.fishingUid || null,
  eventUid: v.eventUid || null,
  quantity: v.quantity ? Number(v.quantity) : null,
  uomCode: v.uomCode || null,
  netAmount: Number(v.netAmount || 0),
  taxAmount: Number(v.taxAmount || 0),
  currency: v.currency,
  costClass: v.costClass || null,
  receiptUid: v.receiptUid || null,
  remarks: v.remarks || null,
});

/** Formulário de despesa (criar ou corrigir um rascunho/rejeitada). */
export function ExpenseModal({
  onClose,
  onSaved,
  edit,
}: {
  onClose: () => void;
  onSaved?: (uid: string) => void;
  edit?: ExpenseView["expense"];
}) {
  const lk = useEmsLookups();
  const vessels = useVessels();
  const qc = useQueryClient();
  const toast = useToast();
  const [v, setV] = useState<FormV>(() =>
    edit
      ? {
          categoryId: String(edit.categoryId),
          expenseDate: edit.expenseDate,
          description: edit.description,
          supplierId: edit.supplierId ? String(edit.supplierId) : "",
          supplierDocType: edit.supplierDocType,
          supplierDocNo: edit.supplierDocNo ?? "",
          vesselId: edit.vesselId ? String(edit.vesselId) : "",
          fishingUid: edit.fishingUid ?? "",
          eventUid: edit.eventUid ?? "",
          quantity: edit.quantity ? String(edit.quantity) : "",
          uomCode: edit.uomCode ?? "",
          netAmount: String(edit.netAmount),
          taxAmount: String(edit.taxAmount),
          currency: edit.currency,
          costClass: edit.costClass,
          receiptUid: edit.receiptUid ?? "",
          remarks: edit.remarks ?? "",
        }
      : blank(),
  );
  const [submitAfter, setSubmitAfter] = useState(!edit);
  const [uploading, setUploading] = useState(false);
  const [uploadErr, setUploadErr] = useState<unknown>(null);
  const cat = lk.data?.categories.find((c) => String(c.id) === v.categoryId);
  const fishing = useQuery({
    queryKey: ["fishing", "for-expense", v.vesselId],
    enabled: !!v.vesselId,
    queryFn: () =>
      api.get<
        { uid: string; code: string; status: string; vesselId: number }[]
      >(
        `/api/v1/fps/fishing${qs({ vesselId: v.vesselId, from: new Date(Date.now() - 120 * 86_400_000).toISOString(), to: new Date(Date.now() + 7 * 86_400_000).toISOString() })}`,
      ),
  });
  const events = useQuery({
    queryKey: ["events", v.vesselId],
    enabled: !!v.vesselId && cat?.code === "MAINT",
    queryFn: () =>
      api.get<{ uid: string; description: string; status: string }[]>(
        `/api/v1/fps/vessels/${v.vesselId}/events`,
      ),
  });
  const rate = useQuery({
    queryKey: ["ems", "rate", v.currency, v.expenseDate],
    enabled: v.currency !== "AOA",
    retry: false,
    queryFn: () =>
      api.get<{ rate: number }>(
        `/api/v1/ems/lookups/exchange-rate${qs({ currency: v.currency, date: v.expenseDate })}`,
      ),
  });
  const set = (k: keyof FormV) => (e: { target: { value: string } }) =>
    setV((x) => ({ ...x, [k]: e.target.value }));
  useEffect(() => {
    if (cat?.code === "FUEL" && !v.uomCode)
      setV((x) => ({ ...x, uomCode: "LTR" }));
  }, [cat?.code, v.uomCode]);
  const gross = Number(v.netAmount || 0) + Number(v.taxAmount || 0);

  async function onFile(file: File | undefined) {
    if (!file) return;
    setUploading(true);
    setUploadErr(null);
    try {
      const blob = await compressImage(file, lk.data?.receiptMaxKb ?? 300);
      const uid = await uploadReceipt(
        blob,
        file.type.startsWith("image/") ? "comprovativo.jpg" : file.name,
      );
      setV((x) => ({ ...x, receiptUid: uid }));
    } catch (e) {
      setUploadErr(e);
    } finally {
      setUploading(false);
    }
  }

  const m = useMutation({
    mutationFn: async () => {
      let uid = edit?.uid;
      if (edit)
        await api.put(`/api/v1/ems/expenses/${edit.uid}`, toBody(v), {
          ifMatch: edit.rowVersion,
        });
      else
        uid = (
          await api.post<{ uid: string }>("/api/v1/ems/expenses", toBody(v))
        ).uid;
      if (submitAfter) {
        try {
          await api.post(`/api/v1/ems/expenses/${uid}/submit`);
        } catch (e) {
          if (e instanceof ApiError) {
            await qc.invalidateQueries({ queryKey: ["ems"] });
            throw Object.assign(e, { savedUid: uid });
          }
          throw e;
        }
      }
      return uid!;
    },
    onSuccess: async (uid) => {
      await qc.invalidateQueries({ queryKey: ["ems"] });
      toast(
        submitAfter ? "Despesa submetida para aprovação." : "Despesa guardada.",
      );
      onClose();
      onSaved?.(uid);
    },
  });
  const savedUid = (m.error as { savedUid?: string } | null)?.savedUid;
  const vesselFishing = (fishing.data ?? [])
    .filter((f) => String(f.vesselId) === v.vesselId)
    .reverse();
  return (
    <Modal
      wide
      title={edit ? `Corrigir ${edit.code}` : "Nova despesa"}
      onClose={onClose}
      footer={
        <>
          <label
            className="small row"
            style={{ gap: 6, marginRight: "auto", alignItems: "center" }}
          >
            <input
              type="checkbox"
              checked={submitAfter}
              onChange={(e) => setSubmitAfter(e.target.checked)}
            />{" "}
            Submeter para aprovação
          </label>
          <button className="btn" onClick={onClose}>
            Cancelar
          </button>
          <button
            className="btn pri"
            disabled={
              m.isPending ||
              uploading ||
              !v.categoryId ||
              !v.description ||
              !(gross > 0)
            }
            onClick={() => m.mutate()}
          >
            {m.isPending
              ? "A gravar…"
              : submitAfter
                ? "Gravar e submeter"
                : "Gravar rascunho"}
          </button>
        </>
      }
    >
      <div className="form-grid">
        <Field label="Categoria *">
          <select
            className="input"
            value={v.categoryId}
            onChange={(e) =>
              setV({ ...v, categoryId: e.target.value, costClass: "" })
            }
          >
            <option value="">— escolher —</option>
            {lk.data?.categories.map((c) => (
              <option key={c.id} value={c.id}>
                {c.name}
                {c.pgcAccount ? ` (PGC ${c.pgcAccount})` : ""}
              </option>
            ))}
          </select>
        </Field>
        <Field label="Data *">
          <input
            className="input"
            type="date"
            value={v.expenseDate}
            onChange={set("expenseDate")}
          />
        </Field>
        <Field label="Descrição *" full>
          <input
            className="input"
            value={v.description}
            onChange={set("description")}
          />
        </Field>
        <Field label="Fornecedor">
          <select
            className="input"
            value={v.supplierId}
            onChange={(e) => {
              const s = lk.data?.suppliers.find(
                (x) => String(x.id) === e.target.value,
              );
              setV({
                ...v,
                supplierId: e.target.value,
                categoryId:
                  v.categoryId ||
                  (s?.defaultCategoryId ? String(s.defaultCategoryId) : ""),
              });
            }}
          >
            <option value="">— sem fornecedor —</option>
            {lk.data?.suppliers.map((s) => (
              <option key={s.id} value={s.id}>
                {s.name}
                {s.taxId ? ` · NIF ${s.taxId}` : ""}
              </option>
            ))}
          </select>
        </Field>
        <Field label="Documento do fornecedor">
          <div className="row" style={{ gap: 6 }}>
            <select
              className="input"
              style={{ width: 160 }}
              aria-label="Tipo de documento"
              value={v.supplierDocType}
              onChange={set("supplierDocType")}
            >
              {DOC_TYPES.map(([k, l]) => (
                <option key={k} value={k}>
                  {l}
                </option>
              ))}
            </select>
            <input
              className="input"
              aria-label="Número do documento"
              placeholder="N.º"
              value={v.supplierDocNo}
              onChange={set("supplierDocNo")}
            />
          </div>
        </Field>
        <Field label={`Embarcação${cat?.requiresVessel ? " *" : ""}`}>
          <select
            className="input"
            value={v.vesselId}
            onChange={(e) =>
              setV({
                ...v,
                vesselId: e.target.value,
                fishingUid: "",
                eventUid: "",
              })
            }
          >
            <option value="">—</option>
            {vessels.data?.map((x) => (
              <option key={x.id} value={x.id}>
                {x.name}
              </option>
            ))}
          </select>
        </Field>
        <Field label={`Pesca${cat?.requiresFishing ? " *" : ""}`}>
          <select
            className="input"
            value={v.fishingUid}
            disabled={!v.vesselId}
            onChange={set("fishingUid")}
          >
            <option value="">—</option>
            {vesselFishing.map((x) => (
              <option key={x.uid} value={x.uid}>
                {x.code}
              </option>
            ))}
          </select>
        </Field>
        {cat?.code === "MAINT" && (
          <Field label="Evento da embarcação *" full>
            <select
              className="input"
              value={v.eventUid}
              onChange={set("eventUid")}
            >
              <option value="">— escolher —</option>
              {events.data?.map((x) => (
                <option key={x.uid} value={x.uid}>
                  {x.description}
                </option>
              ))}
            </select>
          </Field>
        )}
        <Field label={`Quantidade${cat?.code === "FUEL" ? " (litros) *" : ""}`}>
          <div className="row" style={{ gap: 6 }}>
            <input
              className="input num"
              type="number"
              min="0"
              aria-label="Quantidade"
              value={v.quantity}
              onChange={set("quantity")}
            />
            <select
              className="input"
              style={{ width: 110 }}
              aria-label="Unidade"
              value={v.uomCode}
              onChange={set("uomCode")}
            >
              <option value="">—</option>
              <option value="LTR">litros</option>
              <option value="KGM">kg</option>
              <option value="H87">unidades</option>
            </select>
          </div>
        </Field>
        <Field label="Moeda">
          <select
            className="input"
            value={v.currency}
            onChange={set("currency")}
          >
            {(lk.data?.currencies ?? ["AOA"]).map((c) => (
              <option key={c}>{c}</option>
            ))}
          </select>
        </Field>
        <Field label="Valor sem IVA *">
          <input
            className="input num"
            type="number"
            min="0"
            step="0.01"
            value={v.netAmount}
            onChange={set("netAmount")}
          />
        </Field>
        <Field
          label="IVA"
          hint={
            <button
              type="button"
              className="btn"
              style={{ height: 24, padding: "0 8px" }}
              onClick={() =>
                setV({
                  ...v,
                  taxAmount: (
                    Math.round(Number(v.netAmount || 0) * 14) / 100
                  ).toFixed(2),
                })
              }
            >
              14 %
            </button>
          }
        >
          <input
            className="input num"
            type="number"
            min="0"
            step="0.01"
            value={v.taxAmount}
            onChange={set("taxAmount")}
          />
        </Field>
        <Field label="Classificação">
          <select
            className="input"
            value={v.costClass || cat?.costClass || "OPEX"}
            onChange={set("costClass")}
          >
            <option value="OPEX">OPEX (operacional)</option>
            <option value="CAPEX">CAPEX (investimento)</option>
          </select>
        </Field>
        <Field label="Observações">
          <input
            className="input"
            value={v.remarks}
            onChange={set("remarks")}
          />
        </Field>
      </div>
      <div className="between">
        <div>
          <label className="btn" style={{ cursor: "pointer" }}>
            {uploading
              ? "A comprimir…"
              : v.receiptUid
                ? "✓ Comprovativo anexado — substituir"
                : "📷 Fotografia / PDF do comprovativo"}
            <input
              type="file"
              accept="image/*,application/pdf"
              capture="environment"
              hidden
              aria-label="Comprovativo"
              onChange={(e) => onFile(e.target.files?.[0])}
            />
          </label>
          {cat?.requiresReceipt !== false && !v.receiptUid && (
            <span className="small muted">
              {" "}
              obrigatório para submeter (EMSR-001)
            </span>
          )}
        </div>
        <div className="num" style={{ textAlign: "right" }}>
          <b style={{ fontSize: 17 }}>Total {fmtMoney(gross, v.currency)}</b>
          {v.currency !== "AOA" && (
            <div className="small">
              {rate.data ? (
                `câmbio BNA ${fmtNum(rate.data.rate, 4)} → ${fmtMoney(gross * rate.data.rate)}`
              ) : rate.error ? (
                <span className="down">
                  sem câmbio BNA para a data (EMSR-005)
                </span>
              ) : (
                "…"
              )}
            </div>
          )}
        </div>
      </div>
      <ErrorBox error={uploadErr} />
      {savedUid && (
        <div className="banner a">
          A despesa ficou guardada em rascunho mas não pôde ser submetida:{" "}
          <Link
            to="/expenses/$uid"
            params={{ uid: savedUid }}
            onClick={onClose}
          >
            abrir
          </Link>
          .
        </div>
      )}
      <ErrorBox error={m.error} />
    </Modal>
  );
}

export const Dl = ({ k, children }: { k: string; children: ReactNode }) => (
  <div className="rule">
    <span className="muted" style={{ minWidth: 150 }}>
      {k}
    </span>
    <span style={{ marginLeft: "auto", textAlign: "right" }}>{children}</span>
  </div>
);

/** Ficha da despesa: dados, comprovativo, rasto de aprovações, pagamentos e ações conforme o papel e o estado. */
export function ExpenseDetail() {
  const { uid } = useParams({ strict: false }) as { uid: string };
  const { me, hasRole } = useSession();
  const qc = useQueryClient();
  const toast = useToast();
  const [modal, setModal] = useState<
    "edit" | "reject" | "pay" | "cancel" | "agt" | null
  >(null);
  const q = useQuery({
    queryKey: ["ems", "expense", uid],
    queryFn: () => api.get<ExpenseView>(`/api/v1/ems/expenses/${uid}`),
  });
  const act = useMutation({
    mutationFn: ({ path, body }: { path: string; body?: unknown }) =>
      api.post(`/api/v1/ems/expenses/${uid}/${path}`, body),
    onSuccess: async (_, v) => {
      await qc.invalidateQueries({ queryKey: ["ems"] });
      toast(
        {
          submit: "Submetida para aprovação.",
          approve: "Aprovação registada.",
          reopen: "Voltou a rascunho.",
        }[v.path] ?? "Feito.",
      );
    },
  });
  if (q.isPending) return <Loading />;
  if (q.error) return <ErrorBox error={q.error} />;
  const { expense: e, levels, nextLevel, canDecide, open, paid } = q.data;
  const finance = hasRole("FINANCE", "MANAGEMENT");
  const mine = e.createdBy === me?.id;
  return (
    <>
      <div className="between">
        <div>
          <CrumbLabel label={e.code} />
          <h1>
            {e.code}{" "}
            <Chip kind={EXP_STATUS[e.status]?.chip}>
              {EXP_STATUS[e.status]?.label}
            </Chip>
          </h1>
          <div className="sub">
            {e.description} · {ORIGIN[e.origin]}
            {e.payroll && (
              <>
                {" "}
                · <Link to="/payroll">processamento n.º {e.payroll.runId}</Link>
              </>
            )}
          </div>
        </div>
        <div
          className="row"
          style={{ gap: 8, flexWrap: "wrap", justifyContent: "flex-end" }}
        >
          {(e.status === "DRAFT" || e.status === "REJECTED") &&
            (mine || finance) &&
            e.origin !== "PAYROLL" && (
              <button className="btn" onClick={() => setModal("edit")}>
                Corrigir
              </button>
            )}
          {(e.status === "DRAFT" || e.status === "REJECTED") &&
            (mine || finance) && (
              <button
                className="btn pri"
                disabled={act.isPending}
                onClick={() => act.mutate({ path: "submit" })}
              >
                Submeter
              </button>
            )}
          {e.status === "SUBMITTED" &&
            (e.submittedById === me?.id || finance) && (
              <button
                className="btn"
                onClick={() => act.mutate({ path: "reopen" })}
              >
                Retirar da aprovação
              </button>
            )}
          {canDecide && (
            <>
              <button className="btn danger" onClick={() => setModal("reject")}>
                Rejeitar
              </button>
              <button
                className="btn ok"
                disabled={act.isPending}
                onClick={() => act.mutate({ path: "approve", body: {} })}
              >
                Aprovar (nível {nextLevel?.level})
              </button>
            </>
          )}
          {e.status === "APPROVED" && finance && (
            <button className="btn pri" onClick={() => setModal("pay")}>
              Registar pagamento
            </button>
          )}
          {finance &&
            (e.supplierDocType === "FT" || e.supplierDocType === "FR") &&
            e.supplierDocNo &&
            !e.agtValidation && (
              <button className="btn" onClick={() => setModal("agt")}>
                Validar na AGT
              </button>
            )}
          {!["PAID", "CANCELLED"].includes(e.status) &&
            (finance || (mine && ["DRAFT", "REJECTED"].includes(e.status))) &&
            e.origin !== "PAYROLL" && (
              <button className="btn danger" onClick={() => setModal("cancel")}>
                Anular
              </button>
            )}
        </div>
      </div>
      <ErrorBox error={act.error} />
      {e.status === "REJECTED" && (
        <div className="banner r">
          Rejeitada por {e.approvedBy}: {e.rejectionReason}
        </div>
      )}
      <div className="row" style={{ alignItems: "flex-start" }}>
        <div className="col" style={{ flex: 1.4 }}>
          <Card title="Dados">
            <Dl k="Categoria">
              {e.category}
              {e.pgcAccount && (
                <span className="muted"> · PGC {e.pgcAccount}</span>
              )}
            </Dl>
            <Dl k="Centro de custo">{e.costCenter}</Dl>
            <Dl k="Embarcação / pesca">
              {e.vessel ?? "—"}
              {e.fishingCode && (
                <>
                  {" "}
                  ·{" "}
                  <Link to="/fishing/$uid" params={{ uid: e.fishingUid! }}>
                    {e.fishingCode}
                  </Link>
                </>
              )}
            </Dl>
            {e.eventDescription && <Dl k="Evento">{e.eventDescription}</Dl>}
            {e.certificate && <Dl k="Licença/certificado">{e.certificate}</Dl>}
            <Dl k="Fornecedor">
              {e.supplier ?? "—"}
              {e.supplierTaxId && (
                <span className="muted"> · NIF {e.supplierTaxId}</span>
              )}
            </Dl>
            <Dl k="Documento">
              {DOC_TYPES.find(([k]) => k === e.supplierDocType)?.[1]}{" "}
              {e.supplierDocNo}
            </Dl>
            <Dl k="Data / vencimento">
              {fmtDate(e.expenseDate)} · {fmtDate(e.dueDate)}
            </Dl>
            {e.quantity && (
              <Dl k="Quantidade">
                {fmtNum(e.quantity, 2)}{" "}
                {e.uomCode === "LTR" ? "litros" : e.uomCode}
              </Dl>
            )}
            <Dl k="Base · IVA">
              {fmtMoney(e.netAmount, e.currency)} ·{" "}
              {fmtMoney(e.taxAmount, e.currency)}
            </Dl>
            <Dl k="Total">
              <b>{fmtMoney(e.grossAmount, e.currency)}</b>
              {e.currency !== "AOA" && (
                <span className="muted">
                  {" "}
                  · câmbio {fmtNum(e.exchangeRate, 4)} = {fmtMoney(e.amountAoa)}
                </span>
              )}
            </Dl>
            <Dl k="Custo (sem IVA dedutível)">
              {fmtMoney(q.data.costAoa)} · {e.costClass}
            </Dl>
            {e.agtValidation && (
              <Dl k="Validação AGT">
                {e.agtValidation === "C" ? "Confirmada" : "Rejeitada"} · IVA
                dedutível {fmtNum(e.deductibleTaxPct, 0)} %
              </Dl>
            )}
            {e.remarks && <Dl k="Observações">{e.remarks}</Dl>}
          </Card>
          {e.receiptUid && (
            <Card title="Comprovativo">
              {e.receiptMime?.startsWith("image/") ? (
                <img
                  src={`/api/v1/plt/attachments/${e.receiptUid}`}
                  alt="Comprovativo"
                  style={{ maxWidth: "100%", maxHeight: 420, borderRadius: 8 }}
                />
              ) : (
                <a
                  className="btn"
                  href={`/api/v1/plt/attachments/${e.receiptUid}`}
                  target="_blank"
                  rel="noreferrer"
                >
                  Abrir PDF
                </a>
              )}
            </Card>
          )}
        </div>
        <div className="col" style={{ flex: 1 }}>
          <Card title="Aprovação">
            {levels.map((l) => {
              const d = e.approvals.find(
                (a) => a.round === e.round && a.level === l.level,
              );
              return (
                <div key={l.level} className="rule">
                  <span
                    className="st"
                    style={{
                      background: d
                        ? d.decision === "APPROVED"
                          ? "var(--teal-600)"
                          : "var(--red-600)"
                        : "#C9D3DA",
                    }}
                  >
                    {l.level}
                  </span>
                  <span>
                    {ROLE(l.role)}
                    {d && (
                      <div className="small muted">
                        {d.decision === "APPROVED" ? "aprovou" : "rejeitou"}:{" "}
                        {d.user} · {fmtDate(d.at)}
                        {d.comment ? ` — ${d.comment}` : ""}
                      </div>
                    )}
                  </span>
                </div>
              );
            })}
            {e.submittedBy && (
              <div className="small muted">
                Submetida por {e.submittedBy} em {fmtDate(e.submittedAt)}
                {e.round > 1 ? ` (${e.round}.ª submissão)` : ""}
              </div>
            )}
            {e.approvals.filter((a) => a.round < e.round).length > 0 && (
              <details className="small">
                <summary>Submissões anteriores</summary>
                {e.approvals
                  .filter((a) => a.round < e.round)
                  .map((a, i) => (
                    <div key={i}>
                      {a.round}.ª · nível {a.level} ·{" "}
                      {a.decision === "APPROVED" ? "aprovou" : "rejeitou"}{" "}
                      {a.user}
                      {a.comment ? ` — ${a.comment}` : ""}
                    </div>
                  ))}
              </details>
            )}
          </Card>
          <Card title={`Pagamentos · por pagar ${fmtMoney(open, e.currency)}`}>
            {e.payments.length === 0 ? (
              <Empty>Sem pagamentos.</Empty>
            ) : (
              e.payments.map((p) => (
                <div key={p.uid} className="rule">
                  <span>
                    {fmtDate(p.paidAt)} · {p.method}
                    {p.reference ? ` · ${p.reference}` : ""}
                    <div className="small muted">{p.paidBy}</div>
                  </span>
                  <b className="num" style={{ marginLeft: "auto" }}>
                    {fmtMoney(p.amount, e.currency)}
                  </b>
                </div>
              ))
            )}
            {paid > 0 && (
              <div className="small muted">
                Pago {fmtMoney(paid, e.currency)} de{" "}
                {fmtMoney(e.grossAmount, e.currency)}
              </div>
            )}
          </Card>
        </div>
      </div>
      {modal === "edit" && (
        <ExpenseModal edit={e} onClose={() => setModal(null)} />
      )}
      {modal === "reject" && (
        <ReasonModal
          title="Rejeitar despesa"
          label="Motivo da rejeição *"
          action="Rejeitar"
          onClose={() => setModal(null)}
          run={(r) =>
            api.post(`/api/v1/ems/expenses/${uid}/reject`, { comment: r })
          }
        />
      )}
      {modal === "cancel" && (
        <ReasonModal
          title="Anular despesa"
          label="Motivo da anulação *"
          action="Anular"
          onClose={() => setModal(null)}
          run={(r) =>
            api.post(`/api/v1/ems/expenses/${uid}/cancel`, { reason: r })
          }
        />
      )}
      {modal === "pay" && (
        <PayModal
          uid={uid}
          open={open}
          currency={e.currency}
          onClose={() => setModal(null)}
        />
      )}
      {modal === "agt" && <AgtModal uid={uid} onClose={() => setModal(null)} />}
    </>
  );
}
const ROLE = (r: string) =>
  (
    ({ FINANCE: "Financeiro", MANAGEMENT: "Direção" }) as Record<string, string>
  )[r] ?? r;

function ReasonModal({
  title,
  label,
  action,
  run,
  onClose,
}: {
  title: string;
  label: string;
  action: string;
  run: (reason: string) => Promise<unknown>;
  onClose: () => void;
}) {
  const [r, setR] = useState("");
  const qc = useQueryClient();
  const toast = useToast();
  const m = useMutation({
    mutationFn: () => run(r),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: ["ems"] });
      toast("Registado.");
      onClose();
    },
  });
  return (
    <Modal
      title={title}
      onClose={onClose}
      footer={
        <>
          <button className="btn" onClick={onClose}>
            Voltar
          </button>
          <button
            className="btn danger"
            disabled={r.trim().length < 3 || m.isPending}
            onClick={() => m.mutate()}
          >
            {action}
          </button>
        </>
      }
    >
      <Field label={label} full>
        <textarea
          className="input"
          value={r}
          onChange={(e) => setR(e.target.value)}
        />
      </Field>
      <ErrorBox error={m.error} />
    </Modal>
  );
}

function PayModal({
  uid,
  open,
  currency,
  onClose,
}: {
  uid: string;
  open: number;
  currency: string;
  onClose: () => void;
}) {
  const lk = useEmsLookups();
  const [v, setV] = useState({
    amount: String(open),
    method: "TB",
    bankAccountId: "",
    reference: "",
    paidAt: today(),
  });
  const qc = useQueryClient();
  const toast = useToast();
  const pm = lk.data?.paymentMethods.find((x) => x.code === v.method);
  const m = useMutation({
    mutationFn: () =>
      api.post(`/api/v1/ems/expenses/${uid}/payments`, {
        amount: Number(v.amount),
        method: v.method,
        bankAccountId: v.bankAccountId ? Number(v.bankAccountId) : null,
        reference: v.reference || null,
        paidAt: `${v.paidAt}T12:00:00Z`,
      }),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: ["ems"] });
      toast("Pagamento registado.");
      onClose();
    },
  });
  return (
    <Modal
      title="Registar pagamento"
      onClose={onClose}
      footer={
        <>
          <button className="btn" onClick={onClose}>
            Cancelar
          </button>
          <button
            className="btn pri"
            disabled={!(Number(v.amount) > 0) || m.isPending}
            onClick={() => m.mutate()}
          >
            Registar {fmtMoney(Number(v.amount), currency)}
          </button>
        </>
      }
    >
      <div className="form-grid">
        <Field
          label={`Montante (${currency})`}
          hint={`Por pagar: ${fmtNum(open, 2)}`}
        >
          <input
            className="input num"
            type="number"
            min="0"
            step="0.01"
            value={v.amount}
            onChange={(e) => setV({ ...v, amount: e.target.value })}
          />
        </Field>
        <Field label="Data">
          <input
            className="input"
            type="date"
            value={v.paidAt}
            onChange={(e) => setV({ ...v, paidAt: e.target.value })}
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
        <Field label="Conta debitada">
          <select
            className="input"
            value={v.bankAccountId}
            onChange={(e) => setV({ ...v, bankAccountId: e.target.value })}
          >
            <option value="">—</option>
            {lk.data?.bankAccounts.map((b) => (
              <option key={b.id} value={b.id}>
                {b.bank} · {b.iban}
              </option>
            ))}
          </select>
        </Field>
        <Field label={`Referência${pm?.requiresReference ? " *" : ""}`} full>
          <input
            className="input"
            value={v.reference}
            onChange={(e) => setV({ ...v, reference: e.target.value })}
          />
        </Field>
      </div>
      <ErrorBox error={m.error} />
    </Modal>
  );
}

function AgtModal({ uid, onClose }: { uid: string; onClose: () => void }) {
  const [v, setV] = useState({ action: "C", pct: "100" });
  const qc = useQueryClient();
  const toast = useToast();
  const m = useMutation({
    mutationFn: () =>
      api.post(`/api/v1/ems/expenses/${uid}/agt-validation`, {
        action: v.action,
        deductibleTaxPct: Number(v.pct),
      }),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: ["ems"] });
      toast("Validação registada na AGT.");
      onClose();
    },
  });
  return (
    <Modal
      title="Validar fatura do fornecedor na AGT"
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
            Enviar à AGT
          </button>
        </>
      }
    >
      <div className="small muted">
        Serviço validarDocumento (EMS-RF-010): o adquirente confirma ou rejeita
        a fatura eletrónica emitida pelo fornecedor e indica o IVA dedutível.
      </div>
      <div className="form-grid">
        <Field label="Decisão">
          <select
            className="input"
            value={v.action}
            onChange={(e) => setV({ ...v, action: e.target.value })}
          >
            <option value="C">Confirmar</option>
            <option value="R">Rejeitar</option>
          </select>
        </Field>
        {v.action === "C" && (
          <Field label="IVA dedutível (%)">
            <input
              className="input num"
              type="number"
              min="0"
              max="100"
              value={v.pct}
              onChange={(e) => setV({ ...v, pct: e.target.value })}
            />
          </Field>
        )}
      </div>
      <ErrorBox error={m.error} />
    </Modal>
  );
}
