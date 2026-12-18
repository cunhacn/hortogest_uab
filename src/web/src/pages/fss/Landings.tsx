/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useState } from "react";
import { Link, useNavigate, useParams } from "@tanstack/react-router";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, qs } from "../../api/client";
import {
  fmtDate,
  fmtDateTime,
  fmtMoney,
  fmtNum,
  fromLocalInput,
  toLocalInput,
} from "../../api/format";
import {
  FSS_FINANCE,
  FSS_SELL,
  LANDING_STATUS,
  MOVEMENT_TYPE,
  useProducts,
  type Landing,
} from "../../api/fss";
import { useEmployees, useOptions, useVessels } from "../../api/hooks";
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
import type { FishingListItem } from "../fps/FishingList";
import { CrumbLabel } from "../../components/Crumbs";

/** Desembarques e stock por lote (FSS-RF-008/014): o que chegou à doca, o que saiu e a reconciliação com a pesca. */
export function Landings() {
  const { hasRole } = useSession();
  const [status, setStatus] = useState("");
  const [creating, setCreating] = useState(false);
  const nav = useNavigate();
  const q = useQuery({
    queryKey: ["fss", "landings", status],
    queryFn: () => api.get<Landing[]>(`/api/v1/fss/landings${qs({ status })}`),
  });
  return (
    <>
      <div className="between">
        <div>
          <h1>Desembarques</h1>
          <div className="sub">
            Lotes em venda na doca · caixas desembarcadas, vendidas e saídas ·
            reconciliação com a pesca
          </div>
        </div>
        {hasRole(...FSS_SELL) && (
          <button className="btn pri" onClick={() => setCreating(true)}>
            + Registar desembarque
          </button>
        )}
      </div>
      <Card
        flush
        title="Lotes"
        actions={
          <select
            className="input"
            style={{ width: 180 }}
            aria-label="Estado do lote"
            value={status}
            onChange={(e) => setStatus(e.target.value)}
          >
            <option value="">Todos</option>
            {Object.entries(LANDING_STATUS).map(([k, v]) => (
              <option key={k} value={k}>
                {v.label}
              </option>
            ))}
          </select>
        }
      >
        {q.error && <ErrorBox error={q.error} />}
        {!q.data ? (
          <Loading />
        ) : q.data.length === 0 ? (
          <Empty>Sem desembarques.</Empty>
        ) : (
          <table>
            <thead>
              <tr>
                <th>Lote</th>
                <th>Desembarque</th>
                <th>Embarcação</th>
                <th>Porto</th>
                <th>Pesca</th>
                <th className="r">Caixas</th>
                <th className="r">Vendidas</th>
                <th className="r">Outras saídas</th>
                <th className="r">Por vender</th>
                <th className="r">Vendas</th>
                <th>Estado</th>
              </tr>
            </thead>
            <tbody>
              {q.data.map((l) => {
                const rem = l.landedBoxes - l.soldBoxes - l.otherBoxes;
                const late =
                  l.status !== "RECONCILED" &&
                  Date.now() - new Date(l.landedAt).getTime() > 3 * 86_400_000;
                return (
                  <tr
                    key={l.uid}
                    className="click"
                    onClick={() =>
                      nav({ to: "/landings/$uid", params: { uid: l.uid } })
                    }
                  >
                    <td className="bold">{l.code}</td>
                    <td className="num">{fmtDateTime(l.landedAt)}</td>
                    <td>{l.vessel ?? "—"}</td>
                    <td>{l.port}</td>
                    <td>{l.fishingCode ?? "—"}</td>
                    <td className="r num">{fmtNum(l.landedBoxes)}</td>
                    <td className="r num">{fmtNum(l.soldBoxes)}</td>
                    <td className="r num">{fmtNum(l.otherBoxes)}</td>
                    <td className={`r num bold${rem < 0 ? " down" : ""}`}>
                      {fmtNum(rem)}
                    </td>
                    <td className="r num">{fmtMoney(l.salesTotal)}</td>
                    <td>
                      <Chip kind={LANDING_STATUS[l.status]?.chip}>
                        {LANDING_STATUS[l.status]?.label}
                      </Chip>
                      {late && (
                        <Chip
                          kind="a"
                          title="Mais de 3 dias sem reconciliação (FSS_RECONCILE_MAX_DAYS)"
                        >
                          atrasado
                        </Chip>
                      )}
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        )}
      </Card>
      {creating && (
        <NewLandingModal
          onClose={() => setCreating(false)}
          onCreated={(uid) => nav({ to: "/landings/$uid", params: { uid } })}
        />
      )}
    </>
  );
}

function NewLandingModal({
  onClose,
  onCreated,
}: {
  onClose: () => void;
  onCreated: (uid: string) => void;
}) {
  const vessels = useVessels();
  const ports = useOptions("PORT", "por_id", "por_name");
  const products = useProducts();
  const [v, setV] = useState({
    vesselId: "",
    portId: "",
    landedAt: toLocalInput(new Date()),
    remarks: "",
  });
  const [items, setItems] = useState<Record<number, string>>({});
  const qc = useQueryClient();
  const toast = useToast();
  const m = useMutation({
    mutationFn: () =>
      api.post<{ uid: string; code: string }>("/api/v1/fss/landings", {
        vesselId: v.vesselId ? Number(v.vesselId) : null,
        portId: Number(v.portId),
        landedAt: fromLocalInput(v.landedAt),
        remarks: v.remarks || null,
        items: Object.entries(items)
          .filter(([, b]) => Number(b) > 0)
          .map(([productId, boxes]) => ({
            productId: Number(productId),
            boxes: Number(boxes),
          })),
      }),
    onSuccess: async (r) => {
      await qc.invalidateQueries({ queryKey: ["fss"] });
      toast(`Lote ${r.code} criado.`);
      onClose();
      onCreated(r.uid);
    },
  });
  return (
    <Modal
      title="Registar desembarque"
      onClose={onClose}
      footer={
        <>
          <button className="btn" onClick={onClose}>
            Cancelar
          </button>
          <button
            className="btn pri"
            disabled={!v.portId || m.isPending}
            onClick={() => m.mutate()}
          >
            Criar lote
          </button>
        </>
      }
    >
      <div className="banner b">
        Os desembarques das pescas concluídas no tablet são criados
        automaticamente com a estimativa de bordo; registe aqui só desembarques
        de terceiros ou correções.
      </div>
      <div className="form-grid">
        <Field label="Embarcação">
          <select
            className="input"
            value={v.vesselId}
            onChange={(e) => setV({ ...v, vesselId: e.target.value })}
          >
            <option value="">— terceiros —</option>
            {vessels.data?.map((x) => (
              <option key={x.id} value={x.id}>
                {x.name}
              </option>
            ))}
          </select>
        </Field>
        <Field label="Porto *">
          <select
            className="input"
            value={v.portId}
            onChange={(e) => setV({ ...v, portId: e.target.value })}
          >
            <option value="">— escolher —</option>
            {ports.map((p) => (
              <option key={p.value} value={p.value}>
                {p.label}
              </option>
            ))}
          </select>
        </Field>
        <Field label="Data/hora do desembarque">
          <input
            className="input"
            type="datetime-local"
            value={v.landedAt}
            onChange={(e) => setV({ ...v, landedAt: e.target.value })}
          />
        </Field>
        <Field label="Observações">
          <input
            className="input"
            value={v.remarks}
            onChange={(e) => setV({ ...v, remarks: e.target.value })}
          />
        </Field>
      </div>
      <table>
        <thead>
          <tr>
            <th>Produto</th>
            <th className="r">Caixas</th>
          </tr>
        </thead>
        <tbody>
          {products.data
            ?.filter((p) => p.isActive)
            .map((p) => (
              <tr key={p.id}>
                <td>{p.name}</td>
                <td className="r">
                  <input
                    className="input num"
                    style={{ width: 100, textAlign: "right" }}
                    type="number"
                    min="0"
                    aria-label={`Caixas de ${p.name}`}
                    value={items[p.id] ?? ""}
                    onChange={(e) =>
                      setItems({ ...items, [p.id]: e.target.value })
                    }
                  />
                </td>
              </tr>
            ))}
        </tbody>
      </table>
      <ErrorBox error={m.error} />
    </Modal>
  );
}

interface LandingDetail {
  landing: {
    uid: string;
    code: string;
    status: string;
    landedAt: string;
    closedAt: string | null;
    remarks: string | null;
    vesselId: number | null;
    vessel: string | null;
    portId: number;
    port: string;
    fishingUid: string | null;
    fishingCode: string | null;
    rowVersion: number;
  };
  items: {
    uid: string;
    productId: number;
    product: string;
    boxes: number;
    weightKg: number | null;
    grade: string | null;
  }[];
  balance: {
    productId: number;
    product: string;
    landed: number;
    sold: number;
    crewShare: number;
    supportBoats: number;
    other: number;
    remaining: number;
  }[];
  movements: {
    uid: string;
    type: string;
    product: string;
    boxes: number;
    reason: string | null;
    at: string;
    employee: string | null;
  }[];
  sales: {
    uid: string;
    documentNo: string;
    type: string;
    status: string;
    customer: string;
    grossTotal: number;
    at: string;
  }[];
  estimate: { fish: string; boxes: number; kg: number }[] | null;
  // fechos e reaberturas do lote (LOT_CLOSURE, ADR-FSS-02)
  closures: {
    uid: string;
    closedAt: string;
    reopenedAt: string | null;
    reopenReason: string | null;
    reopenedBy: string | null;
  }[];
}

export function LandingDetailPage() {
  const { uid } = useParams({ strict: false }) as { uid: string };
  const { hasRole } = useSession();
  const qc = useQueryClient();
  const toast = useToast();
  const [modal, setModal] = useState<
    "items" | "move" | "reconcile" | "reopen" | null
  >(null);
  const q = useQuery({
    queryKey: ["fss", "landings", uid],
    queryFn: () => api.get<LandingDetail>(`/api/v1/fss/landings/${uid}`),
  });
  const close = useMutation({
    mutationFn: () => api.post(`/api/v1/fss/landings/${uid}/close`),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: ["fss"] });
      toast("Lote fechado para vendas.");
    },
  });
  if (q.isPending) return <Loading />;
  if (q.error) return <ErrorBox error={q.error} />;
  const { landing: l, balance, movements, sales, estimate, closures } = q.data;
  const reopenings = (closures ?? [])
    .filter((c) => c.reopenedAt)
    .map(
      (c) =>
        `[${fmtDateTime(c.reopenedAt!)} reaberto (fechado) por ${c.reopenedBy ?? "—"}: ${c.reopenReason ?? ""}]`,
    );
  const t = balance.reduce(
    (a, b) => ({
      landed: a.landed + b.landed,
      sold: a.sold + b.sold,
      crew: a.crew + b.crewShare,
      sb: a.sb + b.supportBoats,
      other: a.other + b.other,
      rem: a.rem + b.remaining,
    }),
    { landed: 0, sold: 0, crew: 0, sb: 0, other: 0, rem: 0 },
  );
  const revenue = sales
    .filter((s) => s.status === "N" && s.type !== "RC")
    .reduce((a, s) => a + (s.type === "NC" ? -s.grossTotal : s.grossTotal), 0);
  const editable = l.status === "OPEN" && hasRole(...FSS_SELL);
  // FSSR-014: só fecha com toda a produção vendida ou abatida (por vender = 0 em todos os produtos)
  const unbalanced = balance.filter((b) => b.remaining !== 0);
  return (
    <>
      <div className="between">
        <div>
          <CrumbLabel label={`Lote ${l.code}`} />
          <h1>
            Lote {l.code}{" "}
            <Chip kind={LANDING_STATUS[l.status]?.chip}>
              {LANDING_STATUS[l.status]?.label}
            </Chip>
          </h1>
          <div className="sub">
            {l.vessel ?? "Terceiros"} · {l.port} · desembarcado{" "}
            {fmtDateTime(l.landedAt)}
            {l.fishingCode && (
              <>
                {" "}
                · pesca{" "}
                <Link to="/fishing/$uid" params={{ uid: l.fishingUid! }}>
                  {l.fishingCode}
                </Link>
              </>
            )}
          </div>
        </div>
        <div className="row" style={{ gap: 8 }}>
          {editable && (
            <button className="btn" onClick={() => setModal("items")}>
              Corrigir quantidades
            </button>
          )}
          {editable && (
            <button className="btn" onClick={() => setModal("move")}>
              + Saída (quinhão, perda…)
            </button>
          )}
          {editable && (
            <button
              className="btn"
              disabled={unbalanced.length > 0 || close.isPending}
              title={
                unbalanced.length > 0
                  ? "Há caixas por vender ou abater (FSSR-014)"
                  : undefined
              }
              onClick={() => close.mutate()}
            >
              Fechar lote
            </button>
          )}
          {l.status !== "RECONCILED" && hasRole(...FSS_FINANCE) && (
            <button className="btn pri" onClick={() => setModal("reconcile")}>
              Reconciliar com a pesca
            </button>
          )}
          {l.status !== "OPEN" && hasRole(...FSS_FINANCE) && (
            <button className="btn" onClick={() => setModal("reopen")}>
              Reabrir lote
            </button>
          )}
        </div>
      </div>
      {l.status === "OPEN" && unbalanced.length > 0 && (
        <div className="banner a">
          Para fechar o lote, toda a produção tem de estar vendida ou abatida
          (quinhão, barcos de apoio, perda, doação ou ajuste) — FSSR-014:{" "}
          {unbalanced
            .map(
              (b) =>
                `${b.product} ${b.remaining > 0 ? `${fmtNum(b.remaining, 1)} cx por vender` : `${fmtNum(-b.remaining, 1)} cx a mais`}`,
            )
            .join(" · ")}
        </div>
      )}
      {l.status !== "OPEN" && (
        <div className="banner b">
          Lote {l.status === "RECONCILED" ? "reconciliado" : "fechado"}
          {l.closedAt ? ` em ${fmtDateTime(l.closedAt)}` : ""}: sem vendas nem
          saídas.{" "}
          {hasRole(...FSS_FINANCE)
            ? "Para corrigir, reabra o lote (fica registado o motivo)."
            : "Para corrigir, peça ao Financeiro que o reabra."}
        </div>
      )}
      {l.remarks && (
        <div className="small muted" style={{ whiteSpace: "pre-line" }}>
          {l.remarks}
        </div>
      )}
      {reopenings.length > 0 && (
        <div className="small muted" style={{ whiteSpace: "pre-line" }}>
          {reopenings.join("\n")}
        </div>
      )}
      <ErrorBox error={close.error} />
      <div className="row" style={{ alignItems: "flex-start" }}>
        <div className="col" style={{ flex: 2 }}>
          <Card flush title="Balanço do lote (caixas)">
            <table data-testid="landing-balance">
              <thead>
                <tr>
                  <th>Produto</th>
                  <th className="r">Desembarcadas</th>
                  <th className="r">Vendidas</th>
                  <th className="r">Quinhão</th>
                  <th className="r">Barcos de apoio</th>
                  <th className="r">Outras</th>
                  <th className="r">Por vender</th>
                </tr>
              </thead>
              <tbody>
                {balance.map((b) => (
                  <tr key={b.productId}>
                    <td>{b.product}</td>
                    <td className="r num">{fmtNum(b.landed, 1)}</td>
                    <td className="r num">{fmtNum(b.sold, 1)}</td>
                    <td className="r num">{fmtNum(b.crewShare, 1)}</td>
                    <td className="r num">{fmtNum(b.supportBoats, 1)}</td>
                    <td className="r num">{fmtNum(b.other, 1)}</td>
                    <td
                      className={`r num bold${b.remaining !== 0 ? " warn" : ""}`}
                    >
                      {fmtNum(b.remaining, 1)}
                    </td>
                  </tr>
                ))}
                <tr className="bold">
                  <td>Total</td>
                  <td className="r num">{fmtNum(t.landed, 1)}</td>
                  <td className="r num">{fmtNum(t.sold, 1)}</td>
                  <td className="r num">{fmtNum(t.crew, 1)}</td>
                  <td className="r num">{fmtNum(t.sb, 1)}</td>
                  <td className="r num">{fmtNum(t.other, 1)}</td>
                  <td className="r num">{fmtNum(t.rem, 1)}</td>
                </tr>
              </tbody>
            </table>
          </Card>
          <Card flush title={`Vendas do lote · ${fmtMoney(revenue)}`}>
            {sales.length === 0 ? (
              <Empty>Sem vendas.</Empty>
            ) : (
              <table>
                <thead>
                  <tr>
                    <th>Documento</th>
                    <th>Data</th>
                    <th>Cliente</th>
                    <th className="r">Total</th>
                  </tr>
                </thead>
                <tbody>
                  {sales.map((s) => (
                    <tr key={s.uid} className={s.status === "A" ? "muted" : ""}>
                      <td>
                        <Link to="/sales/$uid" params={{ uid: s.uid }}>
                          {s.documentNo}
                        </Link>
                        {s.status === "A" && <Chip kind="r">anulado</Chip>}
                      </td>
                      <td className="num">{fmtDateTime(s.at)}</td>
                      <td>{s.customer}</td>
                      <td className="r num">
                        {fmtMoney(
                          s.type === "NC" ? -s.grossTotal : s.grossTotal,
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
          {estimate && (
            <Card title="Estimativa de bordo">
              {estimate.map((e) => (
                <div key={e.fish} className="rule">
                  <span>{e.fish}</span>
                  <span className="num" style={{ marginLeft: "auto" }}>
                    {fmtNum(e.boxes)} cx · {fmtNum(e.kg)} kg
                  </span>
                </div>
              ))}
              <div className="small muted">
                Registada pelo mestre nos porões (FPL-020); as quantidades do
                lote são as contadas na doca.
              </div>
            </Card>
          )}
          <Card title="Outras saídas">
            {movements.length === 0 ? (
              <Empty>Sem saídas.</Empty>
            ) : (
              movements.map((m) => (
                <div key={m.uid} className="rule">
                  <div>
                    <b>{MOVEMENT_TYPE[m.type] ?? m.type}</b> · {m.product}
                    <div className="small muted">
                      {fmtDateTime(m.at)}
                      {m.employee ? ` · ${m.employee}` : ""}
                      {m.reason ? ` · ${m.reason}` : ""}
                    </div>
                  </div>
                  <b className="num" style={{ marginLeft: "auto" }}>
                    {fmtNum(m.boxes, 1)}
                  </b>
                </div>
              ))
            )}
          </Card>
        </div>
      </div>
      {modal === "items" && (
        <ItemsModal d={q.data} onClose={() => setModal(null)} />
      )}
      {modal === "move" && (
        <MoveModal d={q.data} onClose={() => setModal(null)} />
      )}
      {modal === "reconcile" && (
        <ReconcileModal
          d={q.data}
          remaining={t.rem}
          onClose={() => setModal(null)}
        />
      )}
      {modal === "reopen" && (
        <ReopenModal
          uid={l.uid}
          code={l.code}
          reconciled={l.status === "RECONCILED"}
          onClose={() => setModal(null)}
        />
      )}
    </>
  );
}

/** FSSR-015: reabrir um lote fechado ou reconciliado, com motivo (fica nas observações, na auditoria e é notificado). */
function ReopenModal({
  uid,
  code,
  reconciled,
  onClose,
}: {
  uid: string;
  code: string;
  reconciled: boolean;
  onClose: () => void;
}) {
  const [reason, setReason] = useState("");
  const qc = useQueryClient();
  const toast = useToast();
  const m = useMutation({
    mutationFn: () =>
      api.post(`/api/v1/fss/landings/${uid}/reopen`, { reason }),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: ["fss"] });
      toast(`Lote ${code} reaberto.`);
      onClose();
    },
  });
  return (
    <Modal
      title={`Reabrir o lote ${code}`}
      onClose={onClose}
      footer={
        <>
          <button className="btn" onClick={onClose}>
            Cancelar
          </button>
          <button
            className="btn pri"
            disabled={reason.trim().length < 5 || m.isPending}
            onClick={() => m.mutate()}
          >
            Reabrir
          </button>
        </>
      }
    >
      <div className="small muted">
        O lote volta a aceitar vendas, saídas e correções de quantidades
        {reconciled
          ? "; a reconciliação com a pesca tem de ser feita de novo"
          : ""}
        . Não é possível reabrir se o quinhão da pesca ou a distribuição de
        resultados do período já estiverem aprovados.
      </div>
      <Field label="Motivo *" full>
        <textarea
          className="input"
          value={reason}
          onChange={(e) => setReason(e.target.value)}
          placeholder="Ex.: venda registada no lote errado, perda lançada por engano"
        />
      </Field>
      <ErrorBox error={m.error} />
    </Modal>
  );
}

function ItemsModal({ d, onClose }: { d: LandingDetail; onClose: () => void }) {
  const products = useProducts();
  const [items, setItems] = useState<Record<number, string>>(
    Object.fromEntries(d.items.map((i) => [i.productId, String(i.boxes)])),
  );
  const qc = useQueryClient();
  const toast = useToast();
  const m = useMutation({
    mutationFn: () =>
      api.put(
        `/api/v1/fss/landings/${d.landing.uid}/items`,
        Object.entries(items)
          .filter(([, b]) => b !== "")
          .map(([productId, boxes]) => ({
            productId: Number(productId),
            boxes: Number(boxes),
          })),
      ),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: ["fss", "landings"] });
      toast("Quantidades gravadas.");
      onClose();
    },
  });
  return (
    <Modal
      title={`Caixas desembarcadas — ${d.landing.code}`}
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
      <table>
        <thead>
          <tr>
            <th>Produto</th>
            <th className="r">Caixas</th>
          </tr>
        </thead>
        <tbody>
          {products.data
            ?.filter((p) => p.isActive || items[p.id])
            .map((p) => (
              <tr key={p.id}>
                <td>{p.name}</td>
                <td className="r">
                  <input
                    className="input num"
                    style={{ width: 100, textAlign: "right" }}
                    type="number"
                    min="0"
                    aria-label={`Caixas de ${p.name}`}
                    value={items[p.id] ?? ""}
                    onChange={(e) =>
                      setItems({ ...items, [p.id]: e.target.value })
                    }
                  />
                </td>
              </tr>
            ))}
        </tbody>
      </table>
      <div className="small muted">
        Não é possível reduzir abaixo do que já saiu do lote (FSSR-007).
      </div>
      <ErrorBox error={m.error} />
    </Modal>
  );
}

function MoveModal({ d, onClose }: { d: LandingDetail; onClose: () => void }) {
  const crew = useEmployees(true);
  const [v, setV] = useState({
    productId: String(d.balance[0]?.productId ?? ""),
    type: "CREW_SHARE",
    boxes: "",
    reason: "",
    employeeId: "",
  });
  const qc = useQueryClient();
  const toast = useToast();
  const rem =
    d.balance.find((b) => String(b.productId) === v.productId)?.remaining ?? 0;
  const m = useMutation({
    mutationFn: () =>
      api.post(`/api/v1/fss/landings/${d.landing.uid}/movements`, {
        productId: Number(v.productId),
        type: v.type,
        boxes: Number(v.boxes),
        reason: v.reason || null,
        employeeId: v.employeeId ? Number(v.employeeId) : null,
      }),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: ["fss", "landings"] });
      toast("Saída registada.");
      onClose();
    },
  });
  return (
    <Modal
      title="Registar saída do lote"
      onClose={onClose}
      footer={
        <>
          <button className="btn" onClick={onClose}>
            Cancelar
          </button>
          <button
            className="btn pri"
            disabled={!Number(v.boxes) || m.isPending}
            onClick={() => m.mutate()}
          >
            Registar
          </button>
        </>
      }
    >
      <div className="form-grid">
        <Field label="Tipo">
          <select
            className="input"
            value={v.type}
            onChange={(e) => setV({ ...v, type: e.target.value })}
          >
            {[
              "CREW_SHARE",
              "SUPPORT_BOAT",
              "DONATION",
              "LOSS",
              "ADJUSTMENT",
            ].map((k) => (
              <option key={k} value={k}>
                {MOVEMENT_TYPE[k]}
              </option>
            ))}
          </select>
        </Field>
        <Field label="Produto">
          <select
            className="input"
            value={v.productId}
            onChange={(e) => setV({ ...v, productId: e.target.value })}
          >
            {d.balance.map((b) => (
              <option key={b.productId} value={b.productId}>
                {b.product}
              </option>
            ))}
          </select>
        </Field>
        <Field
          label="Caixas"
          hint={`Por vender: ${fmtNum(rem, 1)}${v.type === "ADJUSTMENT" ? " · ajuste pode ser negativo" : ""}`}
        >
          <input
            className="input num"
            type="number"
            step="0.5"
            value={v.boxes}
            onChange={(e) => setV({ ...v, boxes: e.target.value })}
          />
        </Field>
        {v.type === "CREW_SHARE" && (
          <Field label="Tripulante">
            <select
              className="input"
              value={v.employeeId}
              onChange={(e) => setV({ ...v, employeeId: e.target.value })}
            >
              <option value="">— tripulação (geral) —</option>
              {crew.data?.map((c) => (
                <option key={c.id} value={c.id}>
                  {c.fullName}
                </option>
              ))}
            </select>
          </Field>
        )}
        <Field
          label={`Motivo${v.type === "LOSS" || v.type === "ADJUSTMENT" ? " *" : ""}`}
          full
        >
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

/** Reconciliação lote ↔ pesca (FSS-RF-014): exige o lote a zero e associa as vendas à pesca para o apuramento (R4). */
function ReconcileModal({
  d,
  remaining,
  onClose,
}: {
  d: LandingDetail;
  remaining: number;
  onClose: () => void;
}) {
  const fishing = useQuery({
    queryKey: ["fishing", "completed", d.landing.vesselId],
    queryFn: () =>
      api.get<FishingListItem[]>(`/api/v1/fps/fishing?status=COMPLETED`),
  });
  const options = (fishing.data ?? [])
    .filter((f) => !d.landing.vesselId || f.vesselId === d.landing.vesselId)
    .reverse();
  const [fis, setFis] = useState(d.landing.fishingUid ?? "");
  const qc = useQueryClient();
  const toast = useToast();
  const m = useMutation({
    mutationFn: () =>
      api.post<{ revenueNet: number }>(
        `/api/v1/fss/landings/${d.landing.uid}/reconcile`,
        { fishingUid: fis },
      ),
    onSuccess: async (r) => {
      await qc.invalidateQueries({ queryKey: ["fss"] });
      toast(`Lote reconciliado · receita líquida ${fmtMoney(r.revenueNet)}.`);
      onClose();
    },
  });
  return (
    <Modal
      title={`Reconciliar ${d.landing.code}`}
      onClose={onClose}
      footer={
        <>
          <button className="btn" onClick={onClose}>
            Cancelar
          </button>
          <button
            className="btn pri"
            disabled={!fis || m.isPending}
            onClick={() => m.mutate()}
          >
            Reconciliar
          </button>
        </>
      }
    >
      {remaining !== 0 && (
        <div className="banner a">
          Ainda há {fmtNum(remaining, 1)} caixa(s) por vender ou justificar.
          Registe as perdas, ofertas ou ajustes antes de reconciliar.
        </div>
      )}
      <Field label="Pesca de origem" full>
        <select
          className="input"
          value={fis}
          onChange={(e) => setFis(e.target.value)}
        >
          <option value="">— escolher —</option>
          {options.map((f) => (
            <option key={f.uid} value={f.uid}>
              {f.code} · {f.vessel} · regresso {fmtDate(f.actualReturnAt)}
            </option>
          ))}
        </select>
      </Field>
      <div className="small muted">
        Depois de reconciliado, o lote fica fechado e todas as vendas passam a
        contar para o resultado da pesca escolhida.
      </div>
      <ErrorBox error={m.error} />
    </Modal>
  );
}
