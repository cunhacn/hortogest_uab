/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useState } from "react";
import { useNavigate, useParams } from "@tanstack/react-router";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, qs } from "../../api/client";
import { fmtDate, fmtMoney } from "../../api/format";
import {
  FSS_CREDIT,
  FSS_FINANCE,
  FSS_SELL,
  usePaymentMethods,
  type Buyer,
  type DocumentView,
} from "../../api/fss";
import { useOptions } from "../../api/hooks";
import { useSession } from "../../api/session";
import {
  FormModal,
  opts,
  type FieldSpec,
  type Values,
} from "../../components/Form";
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
import { Kpi, SaleModal } from "./Sales";
import { CrumbLabel } from "../../components/Crumbs";

function useBuyerFields(): FieldSpec[] {
  const idTypes = useOptions("ID_DOCUMENT_TYPE", "idt_id", "idt_name");
  return [
    { key: "fullName", label: "Nome completo", required: true, full: true },
    { key: "nickname", label: "Alcunha / nome na praça" },
    {
      key: "sex",
      label: "Sexo",
      type: "select",
      numeric: true,
      options: opts([
        ["2", "Feminino"],
        ["1", "Masculino"],
        ["0", "Não indicado"],
      ]),
    },
    {
      key: "taxId",
      label: "NIF",
      hint: "Obrigatório para crédito, ou documento de identificação (FSSR-012)",
    },
    {
      key: "idDocumentTypeId",
      label: "Documento de identificação",
      type: "select",
      numeric: true,
      options: idTypes,
    },
    { key: "idDocNo", label: "N.º do documento" },
    { key: "phone1", label: "Telefone", hint: "+244…" },
    { key: "phone2", label: "Telefone alternativo" },
    { key: "marketName", label: "Mercado / praça" },
    { key: "isActive", label: "Ativo", type: "checkbox" },
  ];
}

/** Compradores (FSS-RF-001/006/013): peixeiras, empresas e consumidores identificados, com a situação de crédito. */
export function Buyers() {
  const { hasRole } = useSession();
  const [search, setSearch] = useState("");
  const [filter, setFilter] = useState<"" | "credit" | "BLOCKED">("");
  const [edit, setEdit] = useState(false);
  const nav = useNavigate();
  const fields = useBuyerFields();
  const q = useQuery({
    queryKey: ["fss", "buyers", search, filter],
    queryFn: () =>
      api.get<Buyer[]>(
        `/api/v1/fss/buyers${qs({ q: search, credit: filter === "credit" ? true : undefined, status: filter === "BLOCKED" ? "BLOCKED" : undefined })}`,
      ),
  });
  const rows = q.data ?? [];
  const open = rows.reduce((a, b) => a + b.openAmount, 0),
    overdue = rows.reduce((a, b) => a + b.overdueAmount, 0);
  return (
    <>
      <div className="between">
        <div>
          <h1>Compradores</h1>
          <div className="sub">
            Peixeiras, empresas e clientes identificados · crédito e conta
            corrente
          </div>
        </div>
        {hasRole(...FSS_SELL) && (
          <button className="btn pri" onClick={() => setEdit(true)}>
            + Novo comprador
          </button>
        )}
      </div>
      <div className="grid g4">
        <Kpi
          label="Compradores"
          value={String(rows.length)}
          note={`${rows.filter((b) => b.creditAuthorized).length} com crédito autorizado`}
        />
        <Kpi label="Em dívida" value={fmtMoney(open)} />
        <Kpi
          label="Vencido"
          value={fmtMoney(overdue)}
          note={
            <span className={overdue ? "down" : ""}>
              {rows.filter((b) => b.overdueAmount > 0).length} devedor(es) em
              atraso
            </span>
          }
        />
        <Kpi
          label="Bloqueados"
          value={String(
            rows.filter((b) => b.status !== "ACTIVE" || b.blockedByOverdue)
              .length,
          )}
          note="por decisão ou dívida vencida (FSSR-003)"
        />
      </div>
      <Card
        flush
        title="Lista"
        actions={
          <div className="row" style={{ gap: 8 }}>
            <input
              className="input"
              style={{ width: 240 }}
              placeholder="Nome, alcunha, código, NIF, telefone…"
              aria-label="Pesquisar compradores"
              value={search}
              onChange={(e) => setSearch(e.target.value)}
            />
            <select
              className="input"
              style={{ width: 170 }}
              aria-label="Filtro"
              value={filter}
              onChange={(e) => setFilter(e.target.value as typeof filter)}
            >
              <option value="">Todos</option>
              <option value="credit">Com crédito</option>
              <option value="BLOCKED">Bloqueados</option>
            </select>
          </div>
        }
      >
        {q.error && <ErrorBox error={q.error} />}
        {!q.data ? (
          <Loading />
        ) : rows.length === 0 ? (
          <Empty>Sem compradores.</Empty>
        ) : (
          <table>
            <thead>
              <tr>
                <th>Código</th>
                <th>Nome</th>
                <th>NIF / Doc.</th>
                <th>Telefone</th>
                <th>Mercado</th>
                <th className="r">Limite</th>
                <th className="r">Em dívida</th>
                <th className="r">Vencido</th>
                <th className="r">Disponível</th>
                <th>Estado</th>
              </tr>
            </thead>
            <tbody>
              {rows.map((b) => (
                <tr
                  key={b.uid}
                  className="click"
                  onClick={() =>
                    nav({ to: "/buyers/$uid", params: { uid: b.uid } })
                  }
                >
                  <td className="bold">{b.code}</td>
                  <td>
                    {b.fullName}
                    {b.nickname && (
                      <span className="muted"> · {b.nickname}</span>
                    )}
                  </td>
                  <td className="small">{b.taxId ?? b.idDocNo ?? "—"}</td>
                  <td className="small">{b.phone ?? "—"}</td>
                  <td className="small">{b.market ?? "—"}</td>
                  <td className="r num">
                    {b.creditAuthorized ? fmtMoney(b.creditLimit) : "—"}
                  </td>
                  <td className="r num">
                    {b.openAmount ? fmtMoney(b.openAmount) : "—"}
                  </td>
                  <td className={`r num${b.overdueAmount ? " down" : ""}`}>
                    {b.overdueAmount ? fmtMoney(b.overdueAmount) : "—"}
                  </td>
                  <td className="r num">
                    {b.creditAuthorized ? fmtMoney(b.availableCredit) : "—"}
                  </td>
                  <td>
                    <BuyerStatus b={b} />
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </Card>
      {edit && (
        <FormModal
          title="Novo comprador"
          fields={fields}
          initial={{ sex: 2, isActive: true }}
          onClose={() => setEdit(false)}
          invalidate={[["fss", "buyers"]]}
          success="Comprador criado."
          submit={(body) => api.post("/api/v1/fss/buyers", body)}
        />
      )}
    </>
  );
}

const BuyerStatus = ({ b }: { b: Buyer }) =>
  b.status !== "ACTIVE" ? (
    <Chip kind="r">Bloqueado</Chip>
  ) : b.blockedByOverdue ? (
    <Chip kind="r" title="Faturas vencidas há mais dias do que o permitido">
      Bloqueado (vencido)
    </Chip>
  ) : !b.isActive ? (
    <Chip>Inativo</Chip>
  ) : b.creditAuthorized ? (
    <Chip kind="g">Crédito</Chip>
  ) : (
    <Chip kind="b">Pronto pagamento</Chip>
  );

interface Statement {
  movements: {
    uid: string;
    documentNo: string;
    type: string;
    date: string;
    dueDate: string | null;
    debit: number;
    credit: number;
    balance: number;
  }[];
  openItems: {
    uid: string;
    documentNo: string;
    date: string;
    dueDate: string;
    gross: number;
    paid: number;
    credited: number;
    open: number;
    daysOverdue: number;
  }[];
  aging: {
    totalOpen: number;
    notDue: number;
    overdue130: number;
    overdue3160: number;
    overdue6190: number;
    overdue90Plus: number;
  } | null;
}

/** Ficha do comprador: crédito, conta corrente, faturas em aberto (antiguidade) e recebimentos. */
export function BuyerDetail() {
  const { uid } = useParams({ strict: false }) as { uid: string };
  const { hasRole } = useSession();
  const nav = useNavigate();
  const qc = useQueryClient();
  const toast = useToast();
  const [tab, setTab] = useState<"open" | "statement">("open");
  const [modal, setModal] = useState<
    "edit" | "credit" | "receive" | "sale" | null
  >(null);
  const fields = useBuyerFields();
  const q = useQuery({
    queryKey: ["fss", "buyers", uid],
    queryFn: () =>
      api.get<{ buyer: Buyer; extra: Values }>(`/api/v1/fss/buyers/${uid}`),
  });
  const st = useQuery({
    queryKey: ["fss", "buyers", uid, "statement"],
    queryFn: () => api.get<Statement>(`/api/v1/fss/buyers/${uid}/statement`),
  });
  const status = useMutation({
    mutationFn: (s: string) =>
      api.post(`/api/v1/fss/buyers/${uid}/status/${s}`),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: ["fss", "buyers"] });
      toast("Estado alterado.");
    },
  });
  if (q.isPending) return <Loading />;
  if (q.error) return <ErrorBox error={q.error} />;
  const { buyer: b, extra } = q.data;
  const used = b.creditLimit
    ? Math.min(100, (b.openAmount / b.creditLimit) * 100)
    : 0;
  return (
    <>
      <div className="between">
        <div>
          <CrumbLabel label={b.fullName} />
          <h1>
            {b.fullName} <BuyerStatus b={b} />
          </h1>
          <div className="sub">
            {b.code}
            {b.nickname ? ` · ${b.nickname}` : ""}
            {b.market ? ` · ${b.market}` : ""}
            {b.phone ? ` · ${b.phone}` : ""} · NIF {b.taxId ?? "—"}
          </div>
        </div>
        <div className="row" style={{ gap: 8 }}>
          {hasRole(...FSS_SELL) && (
            <button className="btn" onClick={() => setModal("edit")}>
              Editar
            </button>
          )}
          {hasRole(...FSS_CREDIT) && (
            <button className="btn" onClick={() => setModal("credit")}>
              Crédito…
            </button>
          )}
          {hasRole(...FSS_FINANCE) &&
            (b.status === "ACTIVE" ? (
              <button
                className="btn danger"
                onClick={() => status.mutate("BLOCKED")}
              >
                Bloquear
              </button>
            ) : (
              <button className="btn" onClick={() => status.mutate("ACTIVE")}>
                Desbloquear
              </button>
            ))}
          {hasRole(...FSS_SELL) && b.creditAuthorized && (
            <button className="btn" onClick={() => setModal("sale")}>
              Vender a crédito
            </button>
          )}
          {hasRole(...FSS_SELL) && b.openAmount > 0 && (
            <button className="btn pri" onClick={() => setModal("receive")}>
              Receber pagamento
            </button>
          )}
        </div>
      </div>
      <div className="grid g4">
        <div className="card kpi">
          <div className="label">Crédito</div>
          {b.creditAuthorized ? (
            <>
              <div className="val num">{fmtMoney(b.creditLimit)}</div>
              <div className="bar" style={{ marginTop: 8 }}>
                <i
                  style={{
                    width: `${used}%`,
                    background: used > 90 ? "var(--red-600)" : undefined,
                  }}
                />
              </div>
              <div className="delta muted">
                prazo {b.creditTermDays} dias · autorizado por{" "}
                {String(extra.creditAuthorizedBy ?? "—")}
                {extra.creditAuthorizedAt
                  ? ` em ${fmtDate(String(extra.creditAuthorizedAt))}`
                  : ""}
              </div>
            </>
          ) : (
            <div className="val">Sem crédito</div>
          )}
        </div>
        <Kpi label="Em dívida" value={fmtMoney(b.openAmount)} />
        <Kpi
          label="Vencido"
          value={fmtMoney(b.overdueAmount)}
          note={
            b.blockedByOverdue ? (
              <span className="down">
                bloqueado para novas vendas a crédito (FSSR-003)
              </span>
            ) : undefined
          }
        />
        <Kpi label="Disponível" value={fmtMoney(b.availableCredit)} />
      </div>
      {st.data?.aging && st.data.aging.totalOpen > 0 && (
        <Card title="Antiguidade da dívida">
          <div
            className="grid"
            style={{ gridTemplateColumns: "repeat(5, 1fr)" }}
          >
            {(
              [
                ["Não vencido", st.data.aging.notDue],
                ["1–30 dias", st.data.aging.overdue130],
                ["31–60 dias", st.data.aging.overdue3160],
                ["61–90 dias", st.data.aging.overdue6190],
                ["> 90 dias", st.data.aging.overdue90Plus],
              ] as [string, number][]
            ).map(([k, v], i) => (
              <div key={k}>
                <div className="small muted">{k}</div>
                <div className={`bold num${i > 0 && v > 0 ? " down" : ""}`}>
                  {fmtMoney(v)}
                </div>
              </div>
            ))}
          </div>
        </Card>
      )}
      <Tabs
        value={tab}
        onChange={setTab}
        tabs={[
          ["open", `Faturas em aberto (${st.data?.openItems.length ?? 0})`],
          ["statement", "Conta corrente"],
        ]}
      />
      {!st.data ? (
        <Loading />
      ) : tab === "open" ? (
        <Card flush>
          {st.data.openItems.length === 0 ? (
            <Empty>Sem faturas em aberto.</Empty>
          ) : (
            <table>
              <thead>
                <tr>
                  <th>Fatura</th>
                  <th>Data</th>
                  <th>Vencimento</th>
                  <th className="r">Total</th>
                  <th className="r">Pago</th>
                  <th className="r">Creditado</th>
                  <th className="r">Em aberto</th>
                  <th>Atraso</th>
                </tr>
              </thead>
              <tbody>
                {st.data.openItems.map((o) => (
                  <tr
                    key={o.uid}
                    className={`click${o.daysOverdue > 0 ? " bad" : ""}`}
                    onClick={() =>
                      nav({ to: "/sales/$uid", params: { uid: o.uid } })
                    }
                  >
                    <td className="bold">{o.documentNo}</td>
                    <td>{fmtDate(o.date)}</td>
                    <td>{fmtDate(o.dueDate)}</td>
                    <td className="r num">{fmtMoney(o.gross)}</td>
                    <td className="r num">{fmtMoney(o.paid)}</td>
                    <td className="r num">{fmtMoney(o.credited)}</td>
                    <td className="r num bold">{fmtMoney(o.open)}</td>
                    <td>
                      {o.daysOverdue > 0 ? (
                        <Chip kind="r">{o.daysOverdue} dias</Chip>
                      ) : (
                        <Chip kind="g">no prazo</Chip>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </Card>
      ) : (
        <Card flush>
          {st.data.movements.length === 0 ? (
            <Empty>Sem movimentos nos últimos 6 meses.</Empty>
          ) : (
            <table>
              <thead>
                <tr>
                  <th>Data</th>
                  <th>Documento</th>
                  <th>Vencimento</th>
                  <th className="r">Débito</th>
                  <th className="r">Crédito</th>
                  <th className="r">Saldo</th>
                </tr>
              </thead>
              <tbody>
                {st.data.movements.map((m) => (
                  <tr
                    key={m.uid}
                    className="click"
                    onClick={() =>
                      nav({ to: "/sales/$uid", params: { uid: m.uid } })
                    }
                  >
                    <td>{fmtDate(m.date)}</td>
                    <td className="bold">{m.documentNo}</td>
                    <td>{fmtDate(m.dueDate)}</td>
                    <td className="r num">
                      {m.debit ? fmtMoney(m.debit) : ""}
                    </td>
                    <td className="r num">
                      {m.credit ? fmtMoney(m.credit) : ""}
                    </td>
                    <td className="r num bold">{fmtMoney(m.balance)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </Card>
      )}
      {modal === "edit" && (
        <FormModal
          title="Editar comprador"
          fields={fields}
          onClose={() => setModal(null)}
          invalidate={[["fss", "buyers"]]}
          initial={{
            fullName: b.fullName,
            nickname: b.nickname,
            sex: extra.sex,
            taxId: b.taxId,
            idDocumentTypeId: extra.idDocumentTypeId,
            idDocNo: b.idDocNo,
            phone1: b.phone,
            phone2: extra.phone2,
            marketName: b.market,
            isActive: b.isActive,
          }}
          submit={(body) =>
            api.put(`/api/v1/fss/buyers/${uid}`, body, {
              ifMatch: b.rowVersion,
            })
          }
        />
      )}
      {modal === "credit" && (
        <CreditModal b={b} onClose={() => setModal(null)} />
      )}
      {modal === "receive" && (
        <ReceiveModal
          b={b}
          openItems={st.data?.openItems ?? []}
          onClose={() => setModal(null)}
        />
      )}
      {modal === "sale" && (
        <SaleModal
          buyerUid={uid}
          onClose={() => setModal(null)}
          onIssued={(d) => nav({ to: "/sales/$uid", params: { uid: d } })}
        />
      )}
    </>
  );
}

/** Autorização de crédito — exclusiva da Direção (FSS-RF-013, FSSR-012). */
function CreditModal({ b, onClose }: { b: Buyer; onClose: () => void }) {
  const [v, setV] = useState({
    authorized: true,
    limit: String(b.creditLimit || ""),
    termDays: String(b.creditTermDays || 7),
  });
  const qc = useQueryClient();
  const toast = useToast();
  const m = useMutation({
    mutationFn: () =>
      api.post(`/api/v1/fss/buyers/${b.uid}/credit`, {
        authorized: v.authorized,
        limit: Number(v.limit) || 0,
        termDays: Number(v.termDays) || 0,
      }),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: ["fss", "buyers"] });
      toast(v.authorized ? "Crédito autorizado." : "Crédito retirado.");
      onClose();
    },
  });
  return (
    <Modal
      title={`Crédito — ${b.fullName}`}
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
            Gravar
          </button>
        </>
      }
    >
      <label className="row small" style={{ gap: 8, alignItems: "center" }}>
        <input
          type="checkbox"
          checked={v.authorized}
          onChange={(e) => setV({ ...v, authorized: e.target.checked })}
        />{" "}
        Autorizar compras a crédito
      </label>
      {v.authorized && (
        <div className="form-grid">
          <Field label="Limite (Kz)">
            <input
              className="input num"
              type="number"
              min="0"
              value={v.limit}
              onChange={(e) => setV({ ...v, limit: e.target.value })}
            />
          </Field>
          <Field label="Prazo de pagamento (dias)">
            <input
              className="input num"
              type="number"
              min="0"
              value={v.termDays}
              onChange={(e) => setV({ ...v, termDays: e.target.value })}
            />
          </Field>
        </div>
      )}
      {!b.taxId && !b.idDocNo && (
        <div className="banner a">
          O comprador não tem NIF nem documento de identificação — a autorização
          será recusada (FSSR-012).
        </div>
      )}
      <ErrorBox error={m.error} />
    </Modal>
  );
}

/** Recebimento de dívida: emite recibo (RC) com imputação FIFO às faturas mais antigas, ou à escolha (FSS-RF-006, FSSR-009). */
function ReceiveModal({
  b,
  openItems,
  onClose,
}: {
  b: Buyer;
  openItems: Statement["openItems"];
  onClose: () => void;
}) {
  const methods = usePaymentMethods();
  const [uid] = useState(() => crypto.randomUUID());
  const [v, setV] = useState({ amount: "", method: "NU", reference: "" });
  const [manual, setManual] = useState(false);
  const [alloc, setAlloc] = useState<Record<string, string>>({});
  const nav = useNavigate();
  const qc = useQueryClient();
  const toast = useToast();
  const total = openItems.reduce((a, o) => a + o.open, 0);
  const allocations = manual
    ? Object.entries(alloc)
        .filter(([, x]) => Number(x) > 0)
        .map(([documentUid, x]) => ({ documentUid, amount: Number(x) }))
    : null;
  const amount = manual
    ? allocations!.reduce((a, x) => a + x.amount, 0)
    : Number(v.amount) || 0;
  const pm = methods.data?.find((x) => x.code === v.method);
  const m = useMutation({
    mutationFn: () =>
      api.post<DocumentView>("/api/v1/fss/payments", {
        uid,
        buyerUid: b.uid,
        amount,
        method: v.method,
        reference: v.reference || null,
        allocations,
      }),
    onSuccess: async (r) => {
      await qc.invalidateQueries({ queryKey: ["fss"] });
      toast(`${r.document.documentNo} emitido.`);
      onClose();
      nav({ to: "/sales/$uid", params: { uid: r.document.uid } });
    },
  });
  return (
    <Modal
      title={`Receber de ${b.fullName}`}
      onClose={onClose}
      wide
      footer={
        <>
          <span className="small muted" style={{ marginRight: "auto" }}>
            Em dívida: {fmtMoney(total)}
          </span>
          <button className="btn" onClick={onClose}>
            Cancelar
          </button>
          <button
            className="btn pri"
            disabled={amount <= 0 || m.isPending}
            onClick={() => m.mutate()}
          >
            Emitir recibo · {fmtMoney(amount)}
          </button>
        </>
      }
    >
      <div className="form-grid">
        {!manual && (
          <Field label="Montante recebido (Kz)">
            <input
              className="input num"
              type="number"
              min="0"
              max={total}
              value={v.amount}
              onChange={(e) => setV({ ...v, amount: e.target.value })}
            />
          </Field>
        )}
        <Field label="Meio de pagamento">
          <select
            className="input"
            value={v.method}
            onChange={(e) => setV({ ...v, method: e.target.value })}
          >
            {methods.data?.map((x) => (
              <option key={x.code} value={x.code}>
                {x.name}
              </option>
            ))}
          </select>
        </Field>
        <Field
          label={`Referência${pm?.requiresReference ? " *" : ""}`}
          hint="Talão TPA, n.º de transferência…"
        >
          <input
            className="input"
            value={v.reference}
            onChange={(e) => setV({ ...v, reference: e.target.value })}
          />
        </Field>
      </div>
      <label className="row small" style={{ gap: 8, alignItems: "center" }}>
        <input
          type="checkbox"
          checked={manual}
          onChange={(e) => setManual(e.target.checked)}
        />{" "}
        Escolher as faturas a liquidar (por omissão: das mais antigas para as
        mais recentes)
      </label>
      {manual && (
        <table>
          <thead>
            <tr>
              <th>Fatura</th>
              <th>Vencimento</th>
              <th className="r">Em aberto</th>
              <th className="r">A liquidar</th>
            </tr>
          </thead>
          <tbody>
            {openItems.map((o) => (
              <tr key={o.uid}>
                <td>{o.documentNo}</td>
                <td>{fmtDate(o.dueDate)}</td>
                <td className="r num">{fmtMoney(o.open)}</td>
                <td className="r">
                  <input
                    className="input num"
                    style={{ width: 120, textAlign: "right" }}
                    type="number"
                    min="0"
                    max={o.open}
                    aria-label={`Valor a liquidar de ${o.documentNo}`}
                    value={alloc[o.uid] ?? ""}
                    onChange={(e) =>
                      setAlloc({ ...alloc, [o.uid]: e.target.value })
                    }
                  />
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
      <ErrorBox error={m.error} />
    </Modal>
  );
}
