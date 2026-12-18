/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useEffect, useMemo, useState, type ReactNode } from "react";
import { Link, useNavigate } from "@tanstack/react-router";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, qs } from "../../api/client";
import { fmtDate, fmtDateTime, fmtMoney, fmtNum } from "../../api/format";
import {
  AGT_STATUS,
  DOC_TYPE,
  FSS_SELL,
  PRICE_SUPERVISORS,
  belowMinimum,
  creditAfter,
  daysAgo,
  draftTotals,
  lineTotals,
  today,
  useBuyers,
  useOpenLandings,
  usePaymentMethods,
  useProducts,
  type DocumentListItem,
  type DocumentView,
} from "../../api/fss";
import { useSession } from "../../api/session";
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

interface Summary {
  today: { count: number; total: number; cash: number; credit: number };
  month: { total: number; received: number };
  receivables: { open: number; overdue: number; debtors: number };
  openLandings: number;
  unreconciled: number;
  agtPending: number;
  agtRejected: number;
  openCashSessions: number;
  closedToVerify: number;
}

/** Vendas (FSS-RF-002/003/007): indicadores do dia, lista de documentos emitidos e nova venda no backoffice. */
export function Sales() {
  const { hasRole } = useSession();
  const [f, setF] = useState({
    type: "",
    status: "",
    agt: "",
    from: daysAgo(30),
    to: today(),
    q: "",
  });
  const [page, setPage] = useState(1);
  const [creating, setCreating] = useState(false);
  const nav = useNavigate();
  const s = useQuery({
    queryKey: ["fss", "summary"],
    queryFn: () => api.get<Summary>("/api/v1/fss/reports/summary"),
    refetchInterval: 60_000,
  });
  const q = useQuery({
    queryKey: ["fss", "documents", f, page],
    queryFn: () =>
      api.get<{ items: DocumentListItem[]; total: number }>(
        `/api/v1/fss/documents${qs({ ...f, page, size: 50 })}`,
      ),
  });
  const set = (k: keyof typeof f) => (e: { target: { value: string } }) => {
    setF((x) => ({ ...x, [k]: e.target.value }));
    setPage(1);
  };
  return (
    <>
      <div className="between">
        <div>
          <h1>Vendas</h1>
          <div className="sub">
            Faturação certificada AGT · documentos emitidos na doca (POS) e no
            backoffice
          </div>
        </div>
        {hasRole(...FSS_SELL) && (
          <button className="btn pri" onClick={() => setCreating(true)}>
            + Nova venda
          </button>
        )}
      </div>
      {s.data && (
        <div className="grid g4">
          <Kpi
            label="Vendas de hoje"
            value={fmtMoney(s.data.today.total)}
            note={`${s.data.today.count} documento(s) · pronto ${fmtNum(s.data.today.cash)} · crédito ${fmtNum(s.data.today.credit)}`}
          />
          <Kpi
            label="Vendas do mês"
            value={fmtMoney(s.data.month.total)}
            note={`recebido ${fmtMoney(s.data.month.received)}`}
          />
          <Kpi
            label="Em dívida"
            value={fmtMoney(s.data.receivables.open)}
            note={
              <span className={s.data.receivables.overdue > 0 ? "down" : ""}>
                vencido {fmtMoney(s.data.receivables.overdue)} ·{" "}
                {s.data.receivables.debtors} devedor(es)
              </span>
            }
          />
          <Kpi
            label="AGT"
            value={`${s.data.agtPending} por validar`}
            note={
              <span className={s.data.agtRejected ? "down" : ""}>
                {s.data.agtRejected} rejeitado(s) · {s.data.closedToVerify}{" "}
                caixa(s) por conferir
              </span>
            }
          />
        </div>
      )}
      {s.data && s.data.unreconciled > 0 && (
        <div className="banner a">
          ⚠ {s.data.unreconciled} desembarque(s) com mais de 3 dias por
          reconciliar com a pesca (FSS-RF-014).{" "}
          <Link to="/landings">Ver desembarques →</Link>
        </div>
      )}
      <Card
        flush
        title="Documentos"
        actions={
          <div className="row" style={{ gap: 8 }}>
            <input
              className="input"
              style={{ width: 200 }}
              placeholder="N.º ou cliente…"
              aria-label="Pesquisar documentos"
              value={f.q}
              onChange={set("q")}
            />
            <select
              className="input"
              style={{ width: 150 }}
              aria-label="Tipo de documento"
              value={f.type}
              onChange={set("type")}
            >
              <option value="">Todos os tipos</option>
              {Object.entries(DOC_TYPE).map(([k, v]) => (
                <option key={k} value={k}>
                  {k} — {v}
                </option>
              ))}
            </select>
            <select
              className="input"
              style={{ width: 130 }}
              aria-label="Estado"
              value={f.status}
              onChange={set("status")}
            >
              <option value="">Todos</option>
              <option value="N">Normais</option>
              <option value="A">Anulados</option>
            </select>
            <select
              className="input"
              style={{ width: 140 }}
              aria-label="Estado AGT"
              value={f.agt}
              onChange={set("agt")}
            >
              <option value="">AGT: todos</option>
              {Object.entries(AGT_STATUS).map(([k, v]) => (
                <option key={k} value={k}>
                  {v.label}
                </option>
              ))}
            </select>
            <input
              className="input"
              type="date"
              style={{ width: 140 }}
              aria-label="De"
              value={f.from}
              onChange={set("from")}
            />
            <input
              className="input"
              type="date"
              style={{ width: 140 }}
              aria-label="Até"
              value={f.to}
              onChange={set("to")}
            />
          </div>
        }
      >
        {q.error && <ErrorBox error={q.error} />}
        {!q.data ? (
          <Loading />
        ) : q.data.items.length === 0 ? (
          <Empty>Sem documentos no período.</Empty>
        ) : (
          <>
            <DocumentTable
              rows={q.data.items}
              onOpen={(uid) => nav({ to: "/sales/$uid", params: { uid } })}
            />
            <div className="between" style={{ padding: "10px 14px" }}>
              <span className="small muted">{q.data.total} documento(s)</span>
              <div className="row" style={{ gap: 6 }}>
                <button
                  className="btn"
                  disabled={page === 1}
                  onClick={() => setPage(page - 1)}
                >
                  ‹
                </button>
                <span className="small" style={{ alignSelf: "center" }}>
                  Página {page} de {Math.max(1, Math.ceil(q.data.total / 50))}
                </span>
                <button
                  className="btn"
                  disabled={page * 50 >= q.data.total}
                  onClick={() => setPage(page + 1)}
                >
                  ›
                </button>
              </div>
            </div>
          </>
        )}
      </Card>
      {creating && (
        <SaleModal
          onClose={() => setCreating(false)}
          onIssued={(uid) => nav({ to: "/sales/$uid", params: { uid } })}
        />
      )}
    </>
  );
}

export const Kpi = ({
  label,
  value,
  note,
}: {
  label: string;
  value: string;
  note?: ReactNode;
}) => (
  <div className="card kpi">
    <div className="label">{label}</div>
    <div className="val num">{value}</div>
    {note && <div className="delta muted">{note}</div>}
  </div>
);

export function DocumentTable({
  rows,
  onOpen,
}: {
  rows: DocumentListItem[];
  onOpen: (uid: string) => void;
}) {
  return (
    <table>
      <thead>
        <tr>
          <th>Documento</th>
          <th>Data</th>
          <th>Cliente</th>
          <th>Lote</th>
          <th>Condição</th>
          <th className="r">Total</th>
          <th>AGT</th>
          <th>Operador</th>
        </tr>
      </thead>
      <tbody>
        {rows.map((d) => (
          <tr
            key={d.uid}
            className={`click${d.status === "A" ? " muted" : ""}`}
            onClick={() => onOpen(d.uid)}
          >
            <td className="bold">
              {d.documentNo}
              {d.contingency && (
                <span title="Emitido em contingência (sem rede)"> ⚡</span>
              )}
              {d.status === "A" && <Chip kind="r">anulado</Chip>}
            </td>
            <td className="num">{fmtDateTime(d.at)}</td>
            <td>{d.customer}</td>
            <td>{d.landing ?? "—"}</td>
            <td>
              {d.type === "FT" ? (
                <>Crédito · vence {fmtDate(d.dueDate)}</>
              ) : d.type === "RC" ? (
                "Recebimento"
              ) : d.type === "NC" ? (
                "Retificação"
              ) : (
                "Pronto pagamento"
              )}
            </td>
            <td
              className="r num"
              style={{
                textDecoration: d.status === "A" ? "line-through" : undefined,
              }}
            >
              {fmtMoney(d.type === "NC" ? -d.grossTotal : d.grossTotal)}
            </td>
            <td>
              <Chip kind={AGT_STATUS[d.agtStatus]?.chip}>
                {AGT_STATUS[d.agtStatus]?.label ?? d.agtStatus}
              </Chip>
            </td>
            <td className="small">{d.operatorName}</td>
          </tr>
        ))}
      </tbody>
    </table>
  );
}

type Line = { productId: string; quantity: string; unitPrice: string };
type Pay = { method: string; amount: string; reference: string };

/** Nova venda no backoffice (FSS-RF-003): FR a pronto pagamento ou FT a crédito; preço abaixo do mínimo exige PIN de supervisor (FSSR-006). */
export function SaleModal({
  onClose,
  onIssued,
  buyerUid,
}: {
  onClose: () => void;
  onIssued: (uid: string) => void;
  buyerUid?: string;
}) {
  const { hasRole } = useSession();
  const qc = useQueryClient();
  const toast = useToast();
  const landings = useOpenLandings();
  const buyers = useBuyers();
  const methods = usePaymentMethods();
  const [uid] = useState(() => crypto.randomUUID());
  const [type, setType] = useState<"FR" | "FT">(buyerUid ? "FT" : "FR");
  const [landingUid, setLanding] = useState("");
  const [buyer, setBuyer] = useState(buyerUid ?? "");
  const [nif, setNif] = useState("");
  const [name, setName] = useState("");
  const [lines, setLines] = useState<Line[]>([
    { productId: "", quantity: "1", unitPrice: "" },
  ]);
  const [pays, setPays] = useState<Pay[]>([
    { method: "NU", amount: "", reference: "" },
  ]);
  const [sup, setSup] = useState({ user: "", pin: "" });
  const products = useProducts(landingUid || undefined);
  const firstLot = landings.data?.[0]?.uid;
  useEffect(() => {
    if (firstLot) setLanding((cur) => cur || firstLot);
  }, [firstLot]);

  const prod = (id: string) => products.data?.find((p) => String(p.id) === id);
  const draft = lines.flatMap((l) => {
    const p = prod(l.productId);
    if (!p || !(Number(l.quantity) > 0)) return [];
    return [
      {
        productId: p.id,
        quantity: Number(l.quantity),
        unitPrice:
          l.unitPrice === "" ? (p.price?.unitPrice ?? 0) : Number(l.unitPrice),
        taxPercent: p.taxPercent,
        taxCode: p.taxCode,
        min: p.price?.minUnitPrice,
      },
    ];
  });
  const totals = draftTotals(draft);
  const needsSupervisor =
    draft.some((l) => belowMinimum(l.unitPrice, l.min)) &&
    !hasRole(...PRICE_SUPERVISORS);
  const b = buyers.data?.find((x) => x.uid === buyer);
  const credit = type === "FT" && b ? creditAfter(b, totals.gross) : null;
  const paid = pays.reduce((a, p) => a + (Number(p.amount) || 0), 0);
  const effectivePays =
    type === "FR"
      ? pays.length === 1 && !pays[0].amount
        ? [{ ...pays[0], amount: String(totals.gross) }]
        : pays
      : [];

  const m = useMutation({
    mutationFn: () =>
      api.post<DocumentView>("/api/v1/fss/documents", {
        uid,
        docType: type,
        landingUid: landingUid || null,
        buyerUid: buyer || null,
        customerTaxId: !buyer && nif ? nif : null,
        customerName: !buyer && name ? name : null,
        lines: draft.map((l) => ({
          productId: l.productId,
          quantity: l.quantity,
          unitPrice: l.unitPrice,
          supervisorUsername: needsSupervisor ? sup.user : null,
          supervisorPin: needsSupervisor ? sup.pin : null,
        })),
        payments:
          type === "FR"
            ? effectivePays.map((p) => ({
                method: p.method,
                amount: Number(p.amount),
                reference: p.reference || null,
              }))
            : null,
      }),
    onSuccess: async (v) => {
      await qc.invalidateQueries({ queryKey: ["fss"] });
      toast(`${v.document.documentNo} emitido.`);
      onClose();
      onIssued(v.document.uid);
    },
  });
  const upd = <T,>(
    arr: T[],
    set: (v: T[]) => void,
    i: number,
    patch: Partial<T>,
  ) => set(arr.map((x, j) => (j === i ? { ...x, ...patch } : x)));
  const sellable = useMemo(
    () => (products.data ?? []).filter((p) => p.isActive && p.price),
    [products.data],
  );

  return (
    <Modal
      title="Nova venda"
      onClose={onClose}
      wide
      footer={
        <>
          <span className="muted small" style={{ marginRight: "auto" }}>
            O documento é numerado e assinado no servidor e enviado à AGT.
          </span>
          <button className="btn" onClick={onClose}>
            Cancelar
          </button>
          <button
            className="btn pri"
            disabled={
              m.isPending ||
              draft.length === 0 ||
              (type === "FT" && !buyer) ||
              (credit !== null && !credit.ok)
            }
            onClick={() => m.mutate()}
          >
            {m.isPending
              ? "A emitir…"
              : `Emitir ${type} · ${fmtMoney(totals.gross)}`}
          </button>
        </>
      }
    >
      <div className="form-grid">
        <Field label="Documento">
          <select
            className="input"
            value={type}
            onChange={(e) => setType(e.target.value as "FR" | "FT")}
          >
            <option value="FR">FR — Fatura-recibo (pronto pagamento)</option>
            <option value="FT">FT — Fatura (crédito)</option>
          </select>
        </Field>
        <Field label="Lote (desembarque)">
          <select
            className="input"
            value={landingUid}
            onChange={(e) => setLanding(e.target.value)}
          >
            <option value="">— sem lote —</option>
            {landings.data?.map((l) => (
              <option key={l.uid} value={l.uid}>
                {l.code} · {l.vessel ?? "—"} · {fmtDate(l.landedAt)}
              </option>
            ))}
          </select>
        </Field>
        <Field label={type === "FT" ? "Comprador *" : "Comprador"} full>
          <select
            className="input"
            value={buyer}
            onChange={(e) => setBuyer(e.target.value)}
          >
            <option value="">
              {type === "FT"
                ? "— escolher —"
                : "Consumidor final / indicar NIF"}
            </option>
            {buyers.data
              ?.filter(
                (x) => x.isActive && (type === "FR" || x.creditAuthorized),
              )
              .map((x) => (
                <option key={x.uid} value={x.uid}>
                  {x.code} · {x.fullName}
                  {x.nickname ? ` (${x.nickname})` : ""}
                </option>
              ))}
          </select>
        </Field>
        {!buyer && type === "FR" && (
          <>
            <Field
              label="NIF do cliente"
              hint="Vazio = consumidor final (999999999)"
            >
              <input
                className="input"
                value={nif}
                onChange={(e) => setNif(e.target.value)}
              />
            </Field>
            <Field label="Nome do cliente">
              <input
                className="input"
                value={name}
                onChange={(e) => setName(e.target.value)}
              />
            </Field>
          </>
        )}
      </div>
      {b && type === "FT" && (
        <div className={`banner ${credit?.ok ? "b" : "r"}`}>
          Crédito: limite {fmtMoney(b.creditLimit)} · em dívida{" "}
          {fmtMoney(b.openAmount)} · disponível{" "}
          <b>{fmtMoney(b.availableCredit)}</b> · prazo {b.creditTermDays} dias
          {credit && !credit.ok && (
            <b>
              {" "}
              — {credit.rule}: {credit.message}
            </b>
          )}
        </div>
      )}
      <table>
        <thead>
          <tr>
            <th>Produto</th>
            <th className="r">Caixas</th>
            <th className="r">Preço/cx</th>
            <th className="r">IVA</th>
            <th className="r">Total</th>
            <th />
          </tr>
        </thead>
        <tbody>
          {lines.map((l, i) => {
            const p = prod(l.productId);
            const price =
              l.unitPrice === ""
                ? (p?.price?.unitPrice ?? 0)
                : Number(l.unitPrice);
            const t = p
              ? lineTotals({
                  productId: p.id,
                  quantity: Number(l.quantity) || 0,
                  unitPrice: price,
                  taxPercent: p.taxPercent,
                  taxCode: p.taxCode,
                })
              : null;
            const low = p && belowMinimum(price, p.price?.minUnitPrice);
            return (
              <tr key={i}>
                <td>
                  <select
                    className="input"
                    aria-label={`Produto da linha ${i + 1}`}
                    value={l.productId}
                    onChange={(e) =>
                      upd(lines, setLines, i, {
                        productId: e.target.value,
                        unitPrice: "",
                      })
                    }
                  >
                    <option value="">— produto —</option>
                    {sellable.map((x) => (
                      <option key={x.id} value={x.id}>
                        {x.name}
                      </option>
                    ))}
                  </select>
                </td>
                <td className="r">
                  <input
                    className="input num"
                    style={{ width: 80, textAlign: "right" }}
                    type="number"
                    min="0"
                    step="0.5"
                    aria-label={`Caixas da linha ${i + 1}`}
                    value={l.quantity}
                    onChange={(e) =>
                      upd(lines, setLines, i, { quantity: e.target.value })
                    }
                  />
                </td>
                <td className="r">
                  <input
                    className={`input num${low ? " err" : ""}`}
                    style={{ width: 110, textAlign: "right" }}
                    type="number"
                    min="0"
                    aria-label={`Preço da linha ${i + 1}`}
                    placeholder={p?.price ? String(p.price.unitPrice) : ""}
                    value={l.unitPrice}
                    onChange={(e) =>
                      upd(lines, setLines, i, { unitPrice: e.target.value })
                    }
                  />
                  {p?.price?.minUnitPrice != null && (
                    <div className={`small ${low ? "down" : "muted"}`}>
                      mín. {fmtNum(p.price.minUnitPrice)}
                    </div>
                  )}
                </td>
                <td className="r small">
                  {p ? `${p.taxCode} ${p.taxPercent}%` : ""}
                </td>
                <td className="r num">{t ? fmtMoney(t.gross) : "—"}</td>
                <td>
                  {lines.length > 1 && (
                    <button
                      className="x"
                      aria-label="Remover linha"
                      onClick={() => setLines(lines.filter((_, j) => j !== i))}
                    >
                      ×
                    </button>
                  )}
                </td>
              </tr>
            );
          })}
        </tbody>
      </table>
      <div className="between">
        <button
          className="btn"
          onClick={() =>
            setLines([
              ...lines,
              { productId: "", quantity: "1", unitPrice: "" },
            ])
          }
        >
          + Linha
        </button>
        <div className="num" style={{ textAlign: "right" }}>
          Base {fmtMoney(totals.net)} · IVA {fmtMoney(totals.tax)}
          <br />
          <b style={{ fontSize: 18 }}>Total {fmtMoney(totals.gross)}</b>
        </div>
      </div>
      {needsSupervisor && (
        <div
          className="banner a"
          style={{ flexDirection: "column", alignItems: "stretch" }}
        >
          <b>FSSR-006 — preço abaixo do mínimo: autorização do supervisor</b>
          <div className="form-grid">
            <Field label="Supervisor (utilizador)">
              <input
                className="input"
                value={sup.user}
                onChange={(e) => setSup({ ...sup, user: e.target.value })}
              />
            </Field>
            <Field label="PIN do supervisor">
              <input
                className="input"
                type="password"
                inputMode="numeric"
                autoComplete="off"
                value={sup.pin}
                onChange={(e) => setSup({ ...sup, pin: e.target.value })}
              />
            </Field>
          </div>
        </div>
      )}
      {type === "FR" && (
        <div>
          <h3 style={{ marginBottom: 6 }}>Pagamento</h3>
          {pays.map((p, i) => {
            const pm = methods.data?.find((x) => x.code === p.method);
            return (
              <div className="row" key={i} style={{ gap: 8, marginBottom: 6 }}>
                <select
                  className="input"
                  aria-label={`Meio de pagamento ${i + 1}`}
                  value={p.method}
                  onChange={(e) =>
                    upd(pays, setPays, i, { method: e.target.value })
                  }
                >
                  {methods.data?.map((x) => (
                    <option key={x.code} value={x.code}>
                      {x.name}
                    </option>
                  ))}
                </select>
                <input
                  className="input num"
                  type="number"
                  aria-label={`Montante ${i + 1}`}
                  placeholder={
                    pays.length === 1 ? String(totals.gross) : "Montante"
                  }
                  value={p.amount}
                  onChange={(e) =>
                    upd(pays, setPays, i, { amount: e.target.value })
                  }
                />
                <input
                  className="input"
                  aria-label={`Referência ${i + 1}`}
                  placeholder={
                    pm?.requiresReference
                      ? "Referência (obrigatória)"
                      : "Referência"
                  }
                  value={p.reference}
                  onChange={(e) =>
                    upd(pays, setPays, i, { reference: e.target.value })
                  }
                />
                {pays.length > 1 && (
                  <button
                    className="x"
                    aria-label="Remover pagamento"
                    onClick={() => setPays(pays.filter((_, j) => j !== i))}
                  >
                    ×
                  </button>
                )}
              </div>
            );
          })}
          <div className="between small">
            <button
              className="btn"
              onClick={() =>
                setPays([...pays, { method: "CD", amount: "", reference: "" }])
              }
            >
              + Dividir pagamento
            </button>
            {pays.length > 1 && (
              <span
                className={
                  Math.abs(paid - totals.gross) > 0.005 ? "down" : "up"
                }
              >
                Pago {fmtMoney(paid)} de {fmtMoney(totals.gross)}
              </span>
            )}
          </div>
        </div>
      )}
      <ErrorBox error={m.error} />
    </Modal>
  );
}
