/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, qs } from "../../api/client";
import { EMS_FINANCE, useEmsLookups } from "../../api/ems";
import { fmtMoney } from "../../api/format";
import { useOptions } from "../../api/hooks";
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

interface Supplier {
  id: number;
  companyId: number;
  name: string;
  legalName: string | null;
  taxId: string | null;
  partyType: string;
  phone: string | null;
  email: string | null;
  address: string | null;
  city: string | null;
  defaultCategoryId: number | null;
  defaultCategory: string | null;
  paymentTermDays: number;
  bankAccountId: number | null;
  iban: string | null;
  bankId: number | null;
  isActive: boolean;
  open: number;
  total12m: number;
}

/** Fornecedores (EMS-RF-004): ficha com NIF, prazo de pagamento, categoria habitual e IBAN; saldo em aberto e compras dos últimos 12 meses. */
export function Suppliers() {
  const { hasRole } = useSession();
  const [q, setQ] = useState("");
  const [edit, setEdit] = useState<Supplier | "new" | null>(null);
  const list = useQuery({
    queryKey: ["ems", "suppliers", q],
    queryFn: () => api.get<Supplier[]>(`/api/v1/ems/suppliers${qs({ q })}`),
  });
  const canEdit = hasRole(...EMS_FINANCE);
  return (
    <>
      <div className="between">
        <div>
          <h1>Fornecedores</h1>
          <div className="sub">
            Combustível, gelo, manutenção, comunicações e outros fornecedores da
            frota
          </div>
        </div>
        {canEdit && (
          <button className="btn pri" onClick={() => setEdit("new")}>
            + Novo fornecedor
          </button>
        )}
      </div>
      <input
        className="input"
        style={{ width: 280 }}
        placeholder="Nome ou NIF…"
        aria-label="Pesquisar fornecedores"
        value={q}
        onChange={(e) => setQ(e.target.value)}
      />
      <Card flush>
        {list.error && <ErrorBox error={list.error} />}
        {!list.data ? (
          <Loading />
        ) : list.data.length === 0 ? (
          <Empty>Sem fornecedores.</Empty>
        ) : (
          <table>
            <thead>
              <tr>
                <th>Fornecedor</th>
                <th>NIF</th>
                <th>Categoria habitual</th>
                <th className="r">Prazo</th>
                <th>IBAN</th>
                <th className="r">Por pagar</th>
                <th className="r">Compras 12 meses</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {list.data.map((s) => (
                <tr
                  key={s.id}
                  className={canEdit ? "click" : ""}
                  onClick={() => canEdit && setEdit(s)}
                >
                  <td className="bold">
                    {s.name}
                    {s.city && (
                      <div className="small muted">
                        {s.city}
                        {s.phone ? ` · ${s.phone}` : ""}
                      </div>
                    )}
                  </td>
                  <td className="num">{s.taxId ?? "—"}</td>
                  <td className="small">{s.defaultCategory ?? "—"}</td>
                  <td className="r num">{s.paymentTermDays} dias</td>
                  <td className="num small">{s.iban ?? "—"}</td>
                  <td className={`r num${s.open > 0 ? " bold" : ""}`}>
                    {fmtMoney(s.open)}
                  </td>
                  <td className="r num">{fmtMoney(s.total12m)}</td>
                  <td>{!s.isActive && <Chip>inativo</Chip>}</td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </Card>
      {edit && (
        <SupplierModal
          s={edit === "new" ? null : edit}
          onClose={() => setEdit(null)}
        />
      )}
    </>
  );
}

function SupplierModal({
  s,
  onClose,
}: {
  s: Supplier | null;
  onClose: () => void;
}) {
  const lk = useEmsLookups();
  const banks = useOptions("bank", "bnk_id", "bnk_name");
  const [v, setV] = useState({
    name: s?.name ?? "",
    legalName: s?.legalName ?? "",
    taxId: s?.taxId ?? "",
    partyType: s?.partyType ?? "O",
    phone: s?.phone ?? "",
    email: s?.email ?? "",
    address: s?.address ?? "",
    city: s?.city ?? "Luanda",
    defaultCategoryId: s?.defaultCategoryId ? String(s.defaultCategoryId) : "",
    paymentTermDays: String(s?.paymentTermDays ?? 30),
    bankId: s?.bankId ? String(s.bankId) : "",
    iban: s?.iban ?? "",
    isActive: s?.isActive ?? true,
  });
  const qc = useQueryClient();
  const toast = useToast();
  const set = (k: keyof typeof v) => (e: { target: { value: string } }) =>
    setV((x) => ({ ...x, [k]: e.target.value }));
  const m = useMutation({
    mutationFn: () => {
      const body = {
        ...v,
        legalName: v.legalName || null,
        taxId: v.taxId || null,
        phone: v.phone || null,
        email: v.email || null,
        address: v.address || null,
        city: v.city || null,
        defaultCategoryId: v.defaultCategoryId
          ? Number(v.defaultCategoryId)
          : null,
        paymentTermDays: Number(v.paymentTermDays || 0),
        bankId: v.bankId ? Number(v.bankId) : null,
        iban: v.iban || null,
      };
      return s
        ? api.put(`/api/v1/ems/suppliers/${s.id}`, body)
        : api.post("/api/v1/ems/suppliers", body);
    },
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: ["ems"] });
      toast("Fornecedor gravado.");
      onClose();
    },
  });
  return (
    <Modal
      wide
      title={s ? s.name : "Novo fornecedor"}
      onClose={onClose}
      footer={
        <>
          <button className="btn" onClick={onClose}>
            Cancelar
          </button>
          <button
            className="btn pri"
            disabled={!v.name || m.isPending}
            onClick={() => m.mutate()}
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
        <Field label="Tipo">
          <select
            className="input"
            value={v.partyType}
            onChange={set("partyType")}
          >
            <option value="O">Empresa</option>
            <option value="P">Particular</option>
          </select>
        </Field>
        <Field label="Denominação social">
          <input
            className="input"
            value={v.legalName}
            onChange={set("legalName")}
          />
        </Field>
        <Field label={`NIF${v.partyType === "O" ? " *" : ""}`}>
          <input
            className="input num"
            value={v.taxId}
            onChange={set("taxId")}
          />
        </Field>
        <Field label="Telefone" hint="+244…">
          <input className="input" value={v.phone} onChange={set("phone")} />
        </Field>
        <Field label="Email">
          <input
            className="input"
            type="email"
            value={v.email}
            onChange={set("email")}
          />
        </Field>
        <Field label="Morada">
          <input
            className="input"
            value={v.address}
            onChange={set("address")}
          />
        </Field>
        <Field label="Cidade">
          <input className="input" value={v.city} onChange={set("city")} />
        </Field>
        <Field label="Categoria habitual">
          <select
            className="input"
            value={v.defaultCategoryId}
            onChange={set("defaultCategoryId")}
          >
            <option value="">—</option>
            {lk.data?.categories.map((c) => (
              <option key={c.id} value={c.id}>
                {c.name}
              </option>
            ))}
          </select>
        </Field>
        <Field label="Prazo de pagamento (dias)">
          <input
            className="input num"
            type="number"
            min="0"
            value={v.paymentTermDays}
            onChange={set("paymentTermDays")}
          />
        </Field>
        <Field label="Banco">
          <select className="input" value={v.bankId} onChange={set("bankId")}>
            <option value="">—</option>
            {banks.map((b) => (
              <option key={b.value} value={b.value}>
                {b.label}
              </option>
            ))}
          </select>
        </Field>
        <Field label="IBAN">
          <input
            className="input num"
            placeholder="AO06…"
            value={v.iban}
            onChange={set("iban")}
          />
        </Field>
        <label className="small row" style={{ gap: 6, alignItems: "center" }}>
          <input
            type="checkbox"
            checked={v.isActive}
            onChange={(e) => setV({ ...v, isActive: e.target.checked })}
          />{" "}
          Ativo
        </label>
      </div>
      <ErrorBox error={m.error} />
    </Modal>
  );
}
