/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "../../api/client";
import { EMS_CONFIG, EMS_FINANCE, ROLE_PT, useEmsLookups } from "../../api/ems";
import { fmtDate, fmtMoney, fmtNum } from "../../api/format";
import { useVessels } from "../../api/hooks";
import { useSession } from "../../api/session";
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

interface Category {
  id: number;
  code: string;
  name: string;
  parentId: number | null;
  pgcAccount: string | null;
  defaultCostClass: string;
  requiresVessel: boolean;
  requiresFishing: boolean;
  requiresReceipt: boolean;
  isCommonTripCost: boolean;
  isActive: boolean;
}
interface CostCenter {
  id: number;
  code: string;
  name: string;
  centerType: string;
  vesselId: number | null;
  vessel: string | null;
  isActive: boolean;
}
interface Rule {
  id: number;
  categoryId: number | null;
  category: string | null;
  minAmountAoa: number;
  maxAmountAoa: number | null;
  approverRole: string;
  approvalLevel: number;
  isActive: boolean;
}
interface Bracket {
  validFrom: string;
  lowerAoa: number;
  upperAoa: number | null;
  fixedAoa: number;
  ratePct: number;
  excessOverAoa: number;
}
interface Recurring {
  id: number;
  name: string;
  categoryId: number;
  category: string;
  costCenterId: number;
  costCenter: string;
  supplierId: number | null;
  supplier: string | null;
  amount: number;
  currency: string;
  frequency: string;
  nextDueDate: string;
  vesselId: number | null;
  description: string | null;
  endDate: string | null;
  isActive: boolean;
  generated: number;
}

type Tab = "categories" | "centers" | "rules" | "irt" | "recurring";
const FREQ: Record<string, string> = {
  MONTHLY: "Mensal",
  QUARTERLY: "Trimestral",
  YEARLY: "Anual",
};

/** Configuração do EMS (EMS-RF-005/006/007): categorias (PGC), centros de custo, regras de aprovação, tabela de IRT e despesas recorrentes. */
export function EmsConfig() {
  const [tab, setTab] = useState<Tab>("categories");
  return (
    <>
      <div>
        <h1>Configuração das despesas</h1>
        <div className="sub">
          Plano de contas (PGC Angola), centros de custo, aprovação, IRT e
          despesas recorrentes
        </div>
      </div>
      <Tabs
        value={tab}
        onChange={setTab}
        tabs={[
          ["categories", "Categorias"],
          ["centers", "Centros de custo"],
          ["rules", "Regras de aprovação"],
          ["irt", "Tabela de IRT"],
          ["recurring", "Recorrentes"],
        ]}
      />
      {tab === "categories" && <Categories />}
      {tab === "centers" && <Centers />}
      {tab === "rules" && <Rules />}
      {tab === "irt" && <Irt />}
      {tab === "recurring" && <RecurringList />}
    </>
  );
}

const Yes = ({ v }: { v: boolean }) => (
  <span className={v ? "" : "muted"}>{v ? "sim" : "—"}</span>
);
function useSave(onDone: () => void) {
  const qc = useQueryClient();
  const toast = useToast();
  return useMutation({
    mutationFn: ({
      url,
      id,
      body,
    }: {
      url: string;
      id?: number;
      body: unknown;
    }) => (id ? api.put(`${url}/${id}`, body) : api.post(url, body)),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: ["ems"] });
      toast("Gravado.");
      onDone();
    },
  });
}

function Categories() {
  const { hasRole } = useSession();
  const [edit, setEdit] = useState<Category | "new" | null>(null);
  const q = useQuery({
    queryKey: ["ems", "cfg", "categories"],
    queryFn: () => api.get<Category[]>("/api/v1/ems/config/categories"),
  });
  const can = hasRole(...EMS_CONFIG);
  return (
    <>
      {can && (
        <div className="row" style={{ justifyContent: "flex-end" }}>
          <button className="btn pri" onClick={() => setEdit("new")}>
            + Categoria
          </button>
        </div>
      )}
      <Card flush>
        {!q.data ? (
          <Loading />
        ) : (
          <table>
            <thead>
              <tr>
                <th>Código</th>
                <th>Nome</th>
                <th>Conta PGC</th>
                <th>Classe</th>
                <th>Embarcação</th>
                <th>Pesca</th>
                <th>Comprovativo</th>
                <th>Custo comum da pesca</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {q.data.map((c) => (
                <tr
                  key={c.id}
                  className={can ? "click" : ""}
                  onClick={() => can && setEdit(c)}
                >
                  <td className="num">{c.code}</td>
                  <td className="bold">{c.name}</td>
                  <td className="num">{c.pgcAccount ?? "—"}</td>
                  <td>{c.defaultCostClass}</td>
                  <td>
                    <Yes v={c.requiresVessel} />
                  </td>
                  <td>
                    <Yes v={c.requiresFishing} />
                  </td>
                  <td>
                    <Yes v={c.requiresReceipt} />
                  </td>
                  <td>
                    <Yes v={c.isCommonTripCost} />
                  </td>
                  <td>{!c.isActive && <Chip>inativa</Chip>}</td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </Card>
      {edit && (
        <CategoryModal
          c={edit === "new" ? null : edit}
          all={q.data ?? []}
          onClose={() => setEdit(null)}
        />
      )}
    </>
  );
}

function CategoryModal({
  c,
  all,
  onClose,
}: {
  c: Category | null;
  all: Category[];
  onClose: () => void;
}) {
  const [v, setV] = useState({
    code: c?.code ?? "",
    name: c?.name ?? "",
    parentId: c?.parentId ? String(c.parentId) : "",
    pgcAccount: c?.pgcAccount ?? "",
    defaultCostClass: c?.defaultCostClass ?? "OPEX",
    requiresVessel: c?.requiresVessel ?? false,
    requiresFishing: c?.requiresFishing ?? false,
    requiresReceipt: c?.requiresReceipt ?? true,
    isCommonTripCost: c?.isCommonTripCost ?? false,
    isActive: c?.isActive ?? true,
  });
  const m = useSave(onClose);
  const chk = (
    k:
      | "requiresVessel"
      | "requiresFishing"
      | "requiresReceipt"
      | "isCommonTripCost"
      | "isActive",
    l: string,
  ) => (
    <label className="small row" style={{ gap: 6, alignItems: "center" }}>
      <input
        type="checkbox"
        checked={v[k]}
        onChange={(e) => setV({ ...v, [k]: e.target.checked })}
      />{" "}
      {l}
    </label>
  );
  return (
    <Modal
      title={c ? c.name : "Nova categoria"}
      onClose={onClose}
      footer={
        <>
          <button className="btn" onClick={onClose}>
            Cancelar
          </button>
          <button
            className="btn pri"
            disabled={!v.code || !v.name || m.isPending}
            onClick={() =>
              m.mutate({
                url: "/api/v1/ems/config/categories",
                id: c?.id,
                body: {
                  ...v,
                  parentId: v.parentId ? Number(v.parentId) : null,
                  pgcAccount: v.pgcAccount || null,
                },
              })
            }
          >
            Gravar
          </button>
        </>
      }
    >
      <div className="form-grid">
        <Field label="Código *">
          <input
            className="input"
            value={v.code}
            onChange={(e) => setV({ ...v, code: e.target.value })}
          />
        </Field>
        <Field label="Nome *">
          <input
            className="input"
            value={v.name}
            onChange={(e) => setV({ ...v, name: e.target.value })}
          />
        </Field>
        <Field label="Conta PGC" hint="ex.: 75.2 (fornecimentos)">
          <input
            className="input num"
            value={v.pgcAccount}
            onChange={(e) => setV({ ...v, pgcAccount: e.target.value })}
          />
        </Field>
        <Field label="Classe">
          <select
            className="input"
            value={v.defaultCostClass}
            onChange={(e) => setV({ ...v, defaultCostClass: e.target.value })}
          >
            <option>OPEX</option>
            <option>CAPEX</option>
          </select>
        </Field>
        <Field label="Categoria-mãe" full>
          <select
            className="input"
            value={v.parentId}
            onChange={(e) => setV({ ...v, parentId: e.target.value })}
          >
            <option value="">—</option>
            {all
              .filter((x) => x.id !== c?.id)
              .map((x) => (
                <option key={x.id} value={x.id}>
                  {x.name}
                </option>
              ))}
          </select>
        </Field>
        {chk("requiresVessel", "Exige embarcação")}
        {chk("requiresFishing", "Exige pesca")}
        {chk("requiresReceipt", "Exige comprovativo")}
        {chk("isCommonTripCost", "Custo comum da pesca (quinhão)")}
        {chk("isActive", "Ativa")}
      </div>
      <ErrorBox error={m.error} />
    </Modal>
  );
}

function Centers() {
  const { hasRole } = useSession();
  const vessels = useVessels();
  const [edit, setEdit] = useState<CostCenter | "new" | null>(null);
  const q = useQuery({
    queryKey: ["ems", "cfg", "centers"],
    queryFn: () => api.get<CostCenter[]>("/api/v1/ems/config/cost-centers"),
  });
  const can = hasRole(...EMS_CONFIG);
  const [v, setV] = useState({
    code: "",
    name: "",
    centerType: "ADMIN",
    vesselId: "",
    isActive: true,
  });
  const m = useSave(() => setEdit(null));
  const open = (c: CostCenter | "new") => {
    setEdit(c);
    setV(
      c === "new"
        ? {
            code: "",
            name: "",
            centerType: "ADMIN",
            vesselId: "",
            isActive: true,
          }
        : {
            code: c.code,
            name: c.name,
            centerType: c.centerType,
            vesselId: c.vesselId ? String(c.vesselId) : "",
            isActive: c.isActive,
          },
    );
  };
  return (
    <>
      <div className="between">
        <span className="small muted">
          Cada embarcação tem um centro de custo criado automaticamente (VSL-n).
        </span>
        {can && (
          <button className="btn pri" onClick={() => open("new")}>
            + Centro de custo
          </button>
        )}
      </div>
      <Card flush>
        {!q.data ? (
          <Loading />
        ) : (
          <table>
            <thead>
              <tr>
                <th>Código</th>
                <th>Nome</th>
                <th>Tipo</th>
                <th>Embarcação</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {q.data.map((c) => (
                <tr
                  key={c.id}
                  className={can ? "click" : ""}
                  onClick={() => can && open(c)}
                >
                  <td className="num">{c.code}</td>
                  <td className="bold">{c.name}</td>
                  <td>{c.centerType}</td>
                  <td>{c.vessel ?? "—"}</td>
                  <td>{!c.isActive && <Chip>inativo</Chip>}</td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </Card>
      {edit && (
        <Modal
          title={edit === "new" ? "Novo centro de custo" : edit.name}
          onClose={() => setEdit(null)}
          footer={
            <>
              <button className="btn" onClick={() => setEdit(null)}>
                Cancelar
              </button>
              <button
                className="btn pri"
                disabled={!v.code || !v.name || m.isPending}
                onClick={() =>
                  m.mutate({
                    url: "/api/v1/ems/config/cost-centers",
                    id: edit === "new" ? undefined : edit.id,
                    body: {
                      ...v,
                      vesselId: v.vesselId ? Number(v.vesselId) : null,
                    },
                  })
                }
              >
                Gravar
              </button>
            </>
          }
        >
          <div className="form-grid">
            <Field label="Código *">
              <input
                className="input"
                value={v.code}
                onChange={(e) => setV({ ...v, code: e.target.value })}
              />
            </Field>
            <Field label="Nome *">
              <input
                className="input"
                value={v.name}
                onChange={(e) => setV({ ...v, name: e.target.value })}
              />
            </Field>
            <Field label="Tipo">
              <select
                className="input"
                value={v.centerType}
                onChange={(e) => setV({ ...v, centerType: e.target.value })}
              >
                <option value="VESSEL">Embarcação</option>
                <option value="ADMIN">Administrativo</option>
                <option value="SALES">Comercial</option>
                <option value="OTHER">Outro</option>
              </select>
            </Field>
            <Field label="Embarcação">
              <select
                className="input"
                value={v.vesselId}
                onChange={(e) => setV({ ...v, vesselId: e.target.value })}
              >
                <option value="">—</option>
                {vessels.data?.map((x) => (
                  <option key={x.id} value={x.id}>
                    {x.name}
                  </option>
                ))}
              </select>
            </Field>
          </div>
          <ErrorBox error={m.error} />
        </Modal>
      )}
    </>
  );
}

function Rules() {
  const { hasRole } = useSession();
  const lk = useEmsLookups();
  const [edit, setEdit] = useState<Rule | "new" | null>(null);
  const q = useQuery({
    queryKey: ["ems", "cfg", "rules"],
    queryFn: () => api.get<Rule[]>("/api/v1/ems/config/approval-rules"),
  });
  const can = hasRole(...EMS_CONFIG);
  const [v, setV] = useState({
    categoryId: "",
    minAmountAoa: "0",
    maxAmountAoa: "",
    approverRole: "FINANCE",
    approvalLevel: "1",
    isActive: true,
  });
  const m = useSave(() => setEdit(null));
  const open = (r: Rule | "new") => {
    setEdit(r);
    setV(
      r === "new"
        ? {
            categoryId: "",
            minAmountAoa: "0",
            maxAmountAoa: "",
            approverRole: "FINANCE",
            approvalLevel: "1",
            isActive: true,
          }
        : {
            categoryId: r.categoryId ? String(r.categoryId) : "",
            minAmountAoa: String(r.minAmountAoa),
            maxAmountAoa: r.maxAmountAoa === null ? "" : String(r.maxAmountAoa),
            approverRole: r.approverRole,
            approvalLevel: String(r.approvalLevel),
            isActive: r.isActive,
          },
    );
  };
  return (
    <>
      <div className="between">
        <span className="small muted">
          Cada nível aplica-se às despesas cujo total em Kz está no intervalo;
          regras de uma categoria prevalecem sobre as gerais. Quem submete nunca
          aprova (EMSR-002) e a mesma pessoa não aprova dois níveis (EMSR-003).
        </span>
        {can && (
          <button className="btn pri" onClick={() => open("new")}>
            + Regra
          </button>
        )}
      </div>
      <Card flush>
        {!q.data ? (
          <Loading />
        ) : (
          <table>
            <thead>
              <tr>
                <th>Nível</th>
                <th>Categoria</th>
                <th className="r">De</th>
                <th className="r">Até</th>
                <th>Aprovador</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {q.data.map((r) => (
                <tr
                  key={r.id}
                  className={can ? "click" : ""}
                  onClick={() => can && open(r)}
                >
                  <td className="num bold">{r.approvalLevel}</td>
                  <td>{r.category ?? "Todas"}</td>
                  <td className="r num">{fmtMoney(r.minAmountAoa)}</td>
                  <td className="r num">
                    {r.maxAmountAoa === null
                      ? "sem limite"
                      : fmtMoney(r.maxAmountAoa)}
                  </td>
                  <td>{ROLE_PT[r.approverRole] ?? r.approverRole}</td>
                  <td>{!r.isActive && <Chip>inativa</Chip>}</td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </Card>
      {edit && (
        <Modal
          title="Regra de aprovação"
          onClose={() => setEdit(null)}
          footer={
            <>
              <button className="btn" onClick={() => setEdit(null)}>
                Cancelar
              </button>
              <button
                className="btn pri"
                disabled={m.isPending}
                onClick={() =>
                  m.mutate({
                    url: "/api/v1/ems/config/approval-rules",
                    id: edit === "new" ? undefined : edit.id,
                    body: {
                      categoryId: v.categoryId ? Number(v.categoryId) : null,
                      minAmountAoa: Number(v.minAmountAoa || 0),
                      maxAmountAoa: v.maxAmountAoa
                        ? Number(v.maxAmountAoa)
                        : null,
                      approverRole: v.approverRole,
                      approvalLevel: Number(v.approvalLevel),
                      isActive: v.isActive,
                    },
                  })
                }
              >
                Gravar
              </button>
            </>
          }
        >
          <div className="form-grid">
            <Field label="Nível">
              <input
                className="input num"
                type="number"
                min="1"
                value={v.approvalLevel}
                onChange={(e) => setV({ ...v, approvalLevel: e.target.value })}
              />
            </Field>
            <Field label="Aprovador">
              <select
                className="input"
                value={v.approverRole}
                onChange={(e) => setV({ ...v, approverRole: e.target.value })}
              >
                {["FINANCE", "MANAGEMENT", "FLEET_MANAGER", "ACCOUNTANT"].map(
                  (r) => (
                    <option key={r} value={r}>
                      {ROLE_PT[r]}
                    </option>
                  ),
                )}
              </select>
            </Field>
            <Field label="Categoria" full>
              <select
                className="input"
                value={v.categoryId}
                onChange={(e) => setV({ ...v, categoryId: e.target.value })}
              >
                <option value="">Todas</option>
                {lk.data?.categories.map((c) => (
                  <option key={c.id} value={c.id}>
                    {c.name}
                  </option>
                ))}
              </select>
            </Field>
            <Field label="Valor mínimo (Kz)">
              <input
                className="input num"
                type="number"
                min="0"
                value={v.minAmountAoa}
                onChange={(e) => setV({ ...v, minAmountAoa: e.target.value })}
              />
            </Field>
            <Field label="Valor máximo (Kz)" hint="vazio = sem limite">
              <input
                className="input num"
                type="number"
                min="0"
                value={v.maxAmountAoa}
                onChange={(e) => setV({ ...v, maxAmountAoa: e.target.value })}
              />
            </Field>
            <label
              className="small row"
              style={{ gap: 6, alignItems: "center" }}
            >
              <input
                type="checkbox"
                checked={v.isActive}
                onChange={(e) => setV({ ...v, isActive: e.target.checked })}
              />{" "}
              Ativa
            </label>
          </div>
          <ErrorBox error={m.error} />
        </Modal>
      )}
    </>
  );
}

function Irt() {
  const { hasRole } = useSession();
  const q = useQuery({
    queryKey: ["ems", "cfg", "irt"],
    queryFn: () => api.get<Bracket[]>("/api/v1/ems/config/irt"),
  });
  const [edit, setEdit] = useState<{
    validFrom: string;
    rows: Bracket[];
  } | null>(null);
  const m = useSave(() => setEdit(null));
  const tables = Object.entries(
    (q.data ?? []).reduce<Record<string, Bracket[]>>(
      (a, b) => ({ ...a, [b.validFrom]: [...(a[b.validFrom] ?? []), b] }),
      {},
    ),
  ).sort(([a], [b]) => b.localeCompare(a));
  const upd = (k: number, f: keyof Bracket, val: string) =>
    setEdit(
      (e) =>
        e && {
          ...e,
          rows: e.rows.map((r, i) =>
            i === k
              ? {
                  ...r,
                  [f]: val === "" ? (f === "upperAoa" ? null : 0) : Number(val),
                }
              : r,
          ),
        },
    );
  return (
    <>
      <div className="between">
        <span className="small muted">
          IRT Grupo A — Lei n.º 14/25 (OGE 2026). IRT = parcela fixa + (matéria
          coletável − excesso) × taxa; matéria coletável = bruto − INSS do
          trabalhador.
        </span>
        {hasRole(...EMS_FINANCE) && tables[0] && (
          <button
            className="btn pri"
            onClick={() =>
              setEdit({
                validFrom: `${new Date().getFullYear() + 1}-01-01`,
                rows: tables[0][1].map((r) => ({ ...r })),
              })
            }
          >
            Nova tabela
          </button>
        )}
      </div>
      {!q.data ? (
        <Loading />
      ) : tables.length === 0 ? (
        <Empty>Sem tabela de IRT.</Empty>
      ) : (
        tables.map(([from, rows], k) => (
          <Card
            key={from}
            title={
              <>
                Em vigor desde {fmtDate(from)}{" "}
                {k === 0 && <Chip kind="g">atual</Chip>}
              </>
            }
            flush
          >
            <table>
              <thead>
                <tr>
                  <th className="r">De</th>
                  <th className="r">Até</th>
                  <th className="r">Parcela fixa</th>
                  <th className="r">Taxa</th>
                  <th className="r">Sobre o excesso de</th>
                </tr>
              </thead>
              <tbody>
                {rows.map((r) => (
                  <tr key={r.lowerAoa}>
                    <td className="r num">{fmtNum(r.lowerAoa, 2)}</td>
                    <td className="r num">
                      {r.upperAoa === null ? "—" : fmtNum(r.upperAoa, 2)}
                    </td>
                    <td className="r num">{fmtNum(r.fixedAoa, 2)}</td>
                    <td className="r num">{fmtNum(r.ratePct, 1)} %</td>
                    <td className="r num">{fmtNum(r.excessOverAoa, 2)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </Card>
        ))
      )}
      {edit && (
        <Modal
          wide
          title="Nova tabela de IRT"
          onClose={() => setEdit(null)}
          footer={
            <>
              <button className="btn" onClick={() => setEdit(null)}>
                Cancelar
              </button>
              <button
                className="btn pri"
                disabled={m.isPending}
                onClick={() =>
                  m.mutate({
                    url: "/api/v1/ems/config/irt",
                    body: { validFrom: edit.validFrom, brackets: edit.rows },
                  })
                }
              >
                Gravar tabela
              </button>
            </>
          }
        >
          <Field label="Em vigor desde">
            <input
              className="input"
              type="date"
              value={edit.validFrom}
              onChange={(e) => setEdit({ ...edit, validFrom: e.target.value })}
            />
          </Field>
          <table>
            <thead>
              <tr>
                <th>De</th>
                <th>Até</th>
                <th>Parcela fixa</th>
                <th>Taxa %</th>
                <th>Excesso de</th>
              </tr>
            </thead>
            <tbody>
              {edit.rows.map((r, k) => (
                <tr key={k}>
                  {(
                    [
                      "lowerAoa",
                      "upperAoa",
                      "fixedAoa",
                      "ratePct",
                      "excessOverAoa",
                    ] as const
                  ).map((f) => (
                    <td key={f}>
                      <input
                        className="input num"
                        type="number"
                        aria-label={`${f} ${k + 1}`}
                        value={r[f] ?? ""}
                        onChange={(e) => upd(k, f, e.target.value)}
                      />
                    </td>
                  ))}
                </tr>
              ))}
            </tbody>
          </table>
          <ErrorBox error={m.error} />
        </Modal>
      )}
    </>
  );
}

function RecurringList() {
  const { hasRole } = useSession();
  const lk = useEmsLookups();
  const vessels = useVessels();
  const q = useQuery({
    queryKey: ["ems", "recurring"],
    queryFn: () => api.get<Recurring[]>("/api/v1/ems/recurring"),
  });
  const [edit, setEdit] = useState<Recurring | "new" | null>(null);
  const blank = {
    name: "",
    categoryId: "",
    costCenterId: "",
    supplierId: "",
    amount: "",
    currency: "AOA",
    frequency: "MONTHLY",
    nextDueDate: "",
    vesselId: "",
    description: "",
    endDate: "",
    isActive: true,
  };
  const [v, setV] = useState(blank);
  const m = useSave(() => setEdit(null));
  const qc = useQueryClient();
  const toast = useToast();
  const run = useMutation({
    mutationFn: () =>
      api.post<{ generated: number; suggested: number }>(
        "/api/v1/ems/recurring/run",
      ),
    onSuccess: async (r) => {
      await qc.invalidateQueries({ queryKey: ["ems"] });
      toast(
        `${r.generated} recorrente(s) e ${r.suggested} sugestão(ões) criadas em rascunho.`,
      );
    },
  });
  const fin = hasRole(...EMS_FINANCE);
  const open = (r: Recurring | "new") => {
    setEdit(r);
    setV(
      r === "new"
        ? blank
        : {
            name: r.name,
            categoryId: String(r.categoryId),
            costCenterId: String(r.costCenterId),
            supplierId: r.supplierId ? String(r.supplierId) : "",
            amount: String(r.amount),
            currency: r.currency,
            frequency: r.frequency,
            nextDueDate: r.nextDueDate,
            vesselId: r.vesselId ? String(r.vesselId) : "",
            description: r.description ?? "",
            endDate: r.endDate ?? "",
            isActive: r.isActive,
          },
    );
  };
  const set = (k: keyof typeof v) => (e: { target: { value: string } }) =>
    setV((x) => ({ ...x, [k]: e.target.value }));
  return (
    <>
      <div className="between">
        <span className="small muted">
          Geradas em rascunho na data prevista (tarefa diária às 06:15) para
          revisão e submissão.
        </span>
        {fin && (
          <div className="row" style={{ gap: 8 }}>
            <button
              className="btn"
              disabled={run.isPending}
              onClick={() => run.mutate()}
            >
              Gerar agora
            </button>
            <button className="btn pri" onClick={() => open("new")}>
              + Recorrente
            </button>
          </div>
        )}
      </div>
      <Card flush>
        {!q.data ? (
          <Loading />
        ) : q.data.length === 0 ? (
          <Empty>Sem despesas recorrentes.</Empty>
        ) : (
          <table>
            <thead>
              <tr>
                <th>Nome</th>
                <th>Categoria</th>
                <th>Fornecedor</th>
                <th>Frequência</th>
                <th className="r">Montante</th>
                <th>Próxima</th>
                <th className="r">Geradas</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {q.data.map((r) => (
                <tr
                  key={r.id}
                  className={fin ? "click" : ""}
                  onClick={() => fin && open(r)}
                >
                  <td className="bold">
                    {r.name}
                    <div className="small muted">{r.costCenter}</div>
                  </td>
                  <td className="small">{r.category}</td>
                  <td className="small">{r.supplier ?? "—"}</td>
                  <td>{FREQ[r.frequency] ?? r.frequency}</td>
                  <td className="r num">{fmtMoney(r.amount, r.currency)}</td>
                  <td className="num">{fmtDate(r.nextDueDate)}</td>
                  <td className="r num">{r.generated}</td>
                  <td>{!r.isActive && <Chip>inativa</Chip>}</td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </Card>
      {edit && (
        <Modal
          wide
          title={edit === "new" ? "Nova despesa recorrente" : edit.name}
          onClose={() => setEdit(null)}
          footer={
            <>
              <button className="btn" onClick={() => setEdit(null)}>
                Cancelar
              </button>
              <button
                className="btn pri"
                disabled={
                  !v.name ||
                  !v.categoryId ||
                  !v.costCenterId ||
                  !v.nextDueDate ||
                  m.isPending
                }
                onClick={() =>
                  m.mutate({
                    url: "/api/v1/ems/recurring",
                    id: edit === "new" ? undefined : edit.id,
                    body: {
                      ...v,
                      categoryId: Number(v.categoryId),
                      costCenterId: Number(v.costCenterId),
                      supplierId: v.supplierId ? Number(v.supplierId) : null,
                      amount: Number(v.amount || 0),
                      vesselId: v.vesselId ? Number(v.vesselId) : null,
                      description: v.description || null,
                      endDate: v.endDate || null,
                    },
                  })
                }
              >
                Gravar
              </button>
            </>
          }
        >
          <div className="form-grid">
            <Field label="Nome *">
              <input className="input" value={v.name} onChange={set("name")} />
            </Field>
            <Field label="Categoria *">
              <select
                className="input"
                value={v.categoryId}
                onChange={set("categoryId")}
              >
                <option value="">—</option>
                {lk.data?.categories.map((c) => (
                  <option key={c.id} value={c.id}>
                    {c.name}
                  </option>
                ))}
              </select>
            </Field>
            <Field label="Centro de custo *">
              <select
                className="input"
                value={v.costCenterId}
                onChange={set("costCenterId")}
              >
                <option value="">—</option>
                {lk.data?.costCenters.map((c) => (
                  <option key={c.id} value={c.id}>
                    {c.code} · {c.name}
                  </option>
                ))}
              </select>
            </Field>
            <Field label="Fornecedor">
              <select
                className="input"
                value={v.supplierId}
                onChange={set("supplierId")}
              >
                <option value="">—</option>
                {lk.data?.suppliers.map((s) => (
                  <option key={s.id} value={s.id}>
                    {s.name}
                  </option>
                ))}
              </select>
            </Field>
            <Field label="Montante *">
              <input
                className="input num"
                type="number"
                min="0"
                value={v.amount}
                onChange={set("amount")}
              />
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
            <Field label="Frequência">
              <select
                className="input"
                value={v.frequency}
                onChange={set("frequency")}
              >
                {Object.entries(FREQ).map(([k, l]) => (
                  <option key={k} value={k}>
                    {l}
                  </option>
                ))}
              </select>
            </Field>
            <Field label="Próxima data *">
              <input
                className="input"
                type="date"
                value={v.nextDueDate}
                onChange={set("nextDueDate")}
              />
            </Field>
            <Field label="Embarcação">
              <select
                className="input"
                value={v.vesselId}
                onChange={set("vesselId")}
              >
                <option value="">—</option>
                {vessels.data?.map((x) => (
                  <option key={x.id} value={x.id}>
                    {x.name}
                  </option>
                ))}
              </select>
            </Field>
            <Field label="Termina em">
              <input
                className="input"
                type="date"
                value={v.endDate}
                onChange={set("endDate")}
              />
            </Field>
            <Field label="Descrição da despesa gerada" full>
              <input
                className="input"
                value={v.description}
                onChange={set("description")}
              />
            </Field>
          </div>
          <ErrorBox error={m.error} />
        </Modal>
      )}
    </>
  );
}
