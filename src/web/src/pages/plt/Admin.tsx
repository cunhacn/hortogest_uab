/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, qs } from "../../api/client";
import { fmtDateTime } from "../../api/format";
import { useVessels, type Row } from "../../api/hooks";
import { ROLE_LABEL } from "../../api/session";
import {
  FormFields,
  FormModal,
  opts,
  toBody,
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

type Tab = "users" | "devices" | "params" | "refs" | "audit";

/** Administração da plataforma (PLT-RF-002..006, 008). */
export function Admin() {
  const [tab, setTab] = useState<Tab>("users");
  return (
    <>
      <div>
        <h1>Administração</h1>
        <div className="sub">
          Utilizadores, dispositivos, parâmetros, tabelas de apoio e auditoria
        </div>
      </div>
      <Tabs
        value={tab}
        onChange={setTab}
        tabs={[
          ["users", "Utilizadores e papéis"],
          ["devices", "Dispositivos"],
          ["params", "Parâmetros"],
          ["refs", "Tabelas de apoio"],
          ["audit", "Auditoria"],
        ]}
      />
      {tab === "users" && <Users />}
      {tab === "devices" && <Devices />}
      {tab === "params" && <Parameters />}
      {tab === "refs" && <Reference />}
      {tab === "audit" && <Audit />}
    </>
  );
}

// ---------------------------------------------------------------------------------- utilizadores
interface UserRow {
  id: string;
  username: string;
  displayName: string;
  email: string;
  phone: string | null;
  employeeId: number | null;
  isActive: boolean;
  twoFactorEnabled: boolean;
  lastLoginAt: string | null;
  rowVersion: number;
  roles: { role: string; vesselId: number | null; validTo: string | null }[];
}

function Users() {
  const toast = useToast();
  const qc = useQueryClient();
  const q = useQuery({
    queryKey: ["users"],
    queryFn: () => api.get<UserRow[]>("/api/v1/plt/users"),
  });
  const roles = useQuery({
    queryKey: ["roles"],
    queryFn: () =>
      api.get<{ code: string; name: string; description: string }[]>(
        "/api/v1/plt/users/roles",
      ),
  });
  const vessels = useVessels();
  const [edit, setEdit] = useState<UserRow | "new" | null>(null);
  const [pwd, setPwd] = useState<UserRow | null>(null);
  const reset2fa = useMutation({
    mutationFn: (id: string) => api.post(`/api/v1/plt/users/${id}/reset-2fa`),
    onSuccess: () => {
      toast("2FA reposto: o utilizador ativa de novo no próximo login.");
      qc.invalidateQueries({ queryKey: ["users"] });
    },
  });
  if (q.isPending) return <Loading />;
  if (q.error) return <ErrorBox error={q.error} />;
  const vname = (id: number | null) =>
    vessels.data?.find((v) => v.id === id)?.name;
  return (
    <Card
      flush
      title={`${q.data.length} utilizadores`}
      actions={
        <button className="btn pri" onClick={() => setEdit("new")}>
          + Novo utilizador
        </button>
      }
    >
      <ErrorBox error={reset2fa.error} />
      <table>
        <thead>
          <tr>
            <th>Utilizador</th>
            <th>Papéis</th>
            <th>2FA</th>
            <th>Último acesso</th>
            <th>Estado</th>
            <th />
          </tr>
        </thead>
        <tbody>
          {q.data.map((u) => (
            <tr key={u.id}>
              <td>
                <b>{u.displayName}</b>
                <div className="small muted">
                  {u.username} · {u.email}
                </div>
              </td>
              <td>
                {u.roles.map((r, i) => (
                  <Chip key={i} kind="b">
                    {ROLE_LABEL[r.role] ?? r.role}
                    {r.vesselId ? ` · ${vname(r.vesselId) ?? r.vesselId}` : ""}
                  </Chip>
                ))}
              </td>
              <td>
                {u.twoFactorEnabled ? (
                  <Chip kind="g">ativo</Chip>
                ) : (
                  <Chip kind="a">por ativar</Chip>
                )}
              </td>
              <td className="num small">{fmtDateTime(u.lastLoginAt)}</td>
              <td>
                {u.isActive ? (
                  <Chip kind="g">ativo</Chip>
                ) : (
                  <Chip>inativo</Chip>
                )}
              </td>
              <td className="r" style={{ whiteSpace: "nowrap" }}>
                <button className="btn" onClick={() => setEdit(u)}>
                  Editar
                </button>{" "}
                <button className="btn" onClick={() => setPwd(u)}>
                  Palavra-passe
                </button>{" "}
                {u.twoFactorEnabled && (
                  <button
                    className="btn danger"
                    onClick={() =>
                      confirm(`Repor o 2FA de ${u.username}?`) &&
                      reset2fa.mutate(u.id)
                    }
                  >
                    Repor 2FA
                  </button>
                )}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
      {edit && (
        <UserModal
          user={edit === "new" ? null : edit}
          roles={roles.data ?? []}
          vessels={(vessels.data ?? []).map((v) => ({
            value: String(v.id),
            label: v.name,
          }))}
          onClose={() => setEdit(null)}
        />
      )}
      {pwd && (
        <FormModal
          title={`Nova palavra-passe — ${pwd.username}`}
          onClose={() => setPwd(null)}
          initial={{}}
          invalidate={[["users"]]}
          success="Palavra-passe alterada e conta desbloqueada."
          fields={[
            {
              key: "value",
              label: "Nova palavra-passe (mín. 10 caracteres)",
              type: "password",
              required: true,
            },
          ]}
          submit={(b) =>
            api.post(`/api/v1/plt/users/${pwd.id}/reset-password`, b)
          }
        />
      )}
    </Card>
  );
}

function UserModal({
  user,
  roles,
  vessels,
  onClose,
}: {
  user: UserRow | null;
  roles: { code: string; name: string; description: string }[];
  vessels: { value: string; label: string }[];
  onClose: () => void;
}) {
  const qc = useQueryClient();
  const toast = useToast();
  const [v, setV] = useState<Values>(user ? { ...user } : { isActive: true });
  const [assign, setAssign] = useState<
    { role: string; vesselId: string; validTo: string }[]
  >(
    user?.roles.map((r) => ({
      role: r.role,
      vesselId: r.vesselId ? String(r.vesselId) : "",
      validTo: r.validTo ?? "",
    })) ?? [{ role: "FLEET_MANAGER", vesselId: "", validTo: "" }],
  );
  const fields: FieldSpec[] = [
    ...(user
      ? []
      : [
          { key: "username", label: "Utilizador", required: true } as FieldSpec,
        ]),
    { key: "displayName", label: "Nome a mostrar", required: true },
    { key: "email", label: "Email", required: true },
    { key: "phone", label: "Telefone" },
    {
      key: "employeeId",
      label: "N.º interno do empregado (opcional)",
      type: "number",
    },
    ...(user
      ? [{ key: "isActive", label: "Ativo", type: "checkbox" } as FieldSpec]
      : [
          {
            key: "password",
            label: "Palavra-passe inicial",
            type: "password",
            required: true,
          } as FieldSpec,
        ]),
  ];
  const m = useMutation({
    mutationFn: () => {
      const body = {
        ...toBody(fields, v),
        roles: assign
          .filter((a) => a.role)
          .map((a) => ({
            role: a.role,
            vesselId: a.vesselId ? Number(a.vesselId) : null,
            validTo: a.validTo || null,
          })),
      };
      return user
        ? api.put(`/api/v1/plt/users/${user.id}`, body, {
            ifMatch: user.rowVersion,
          })
        : api.post("/api/v1/plt/users", body);
    },
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ["users"] });
      toast("Utilizador gravado.");
      onClose();
    },
  });
  return (
    <Modal
      title={user ? `Editar ${user.username}` : "Novo utilizador"}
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
      <FormFields
        fields={fields}
        v={v}
        onChange={(k, val) => setV((s) => ({ ...s, [k]: val }))}
      />
      <h3>Papéis (PLT-RF-002)</h3>
      {assign.map((a, i) => (
        <div key={i} className="row" style={{ gap: 8 }}>
          <select
            className="input"
            aria-label="Papel"
            value={a.role}
            onChange={(e) =>
              setAssign(
                assign.map((x, j) =>
                  j === i ? { ...x, role: e.target.value } : x,
                ),
              )
            }
          >
            {roles.map((r) => (
              <option key={r.code} value={r.code} title={r.description}>
                {r.name}
              </option>
            ))}
          </select>
          <select
            className="input"
            aria-label="Embarcação"
            value={a.vesselId}
            onChange={(e) =>
              setAssign(
                assign.map((x, j) =>
                  j === i ? { ...x, vesselId: e.target.value } : x,
                ),
              )
            }
          >
            <option value="">Todas as embarcações</option>
            {vessels.map((o) => (
              <option key={o.value} value={o.value}>
                {o.label}
              </option>
            ))}
          </select>
          <input
            className="input"
            type="date"
            title="Válido até"
            value={a.validTo}
            onChange={(e) =>
              setAssign(
                assign.map((x, j) =>
                  j === i ? { ...x, validTo: e.target.value } : x,
                ),
              )
            }
          />
          <button
            className="btn danger"
            onClick={() => setAssign(assign.filter((_, j) => j !== i))}
          >
            ×
          </button>
        </div>
      ))}
      <button
        className="btn"
        onClick={() =>
          setAssign([...assign, { role: "MASTER", vesselId: "", validTo: "" }])
        }
      >
        + Papel
      </button>
      {!user && (
        <div className="banner b small">
          O utilizador ativa a verificação em dois passos no primeiro acesso.
        </div>
      )}
      <ErrorBox error={m.error} />
    </Modal>
  );
}

// ---------------------------------------------------------------------------------- dispositivos
interface DeviceRow {
  id: string;
  name: string;
  type: string;
  model: string | null;
  serialNo: string | null;
  status: string;
  assignedVesselId: number | null;
  assignedVesselName: string | null;
  appVersion: string | null;
  lastSyncAt: string | null;
  pendingMutations: number;
}
function Devices() {
  const qc = useQueryClient();
  const toast = useToast();
  const q = useQuery({
    queryKey: ["devices"],
    queryFn: () => api.get<DeviceRow[]>("/api/v1/plt/devices"),
  });
  const vessels = useVessels();
  const [edit, setEdit] = useState<DeviceRow | null>(null);
  const act = useMutation({
    mutationFn: ({ id, a }: { id: string; a: "approve" | "block" }) =>
      api.post(`/api/v1/plt/devices/${id}/${a}`),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ["devices"] });
      toast("Dispositivo atualizado.");
    },
  });
  if (q.isPending) return <Loading />;
  const st: Record<string, string> = {
    PENDING: "a",
    ACTIVE: "g",
    BLOCKED: "r",
    RETIRED: "n",
  };
  return (
    <Card flush title="Dispositivos registados (PLT-RF-003)">
      <ErrorBox error={act.error ?? q.error} />
      {q.data?.length === 0 ? (
        <Empty>
          Sem dispositivos. Os tablets e POS registam-se no primeiro arranque da
          aplicação.
        </Empty>
      ) : (
        <table>
          <thead>
            <tr>
              <th>Dispositivo</th>
              <th>Tipo</th>
              <th>Embarcação / âmbito</th>
              <th>Versão</th>
              <th>Última sincronização</th>
              <th>Estado</th>
              <th />
            </tr>
          </thead>
          <tbody>
            {q.data?.map((d) => (
              <tr key={d.id}>
                <td>
                  <b>{d.name}</b>
                  <div className="small muted">
                    {d.model ?? ""} {d.serialNo ? `· ${d.serialNo}` : ""}
                  </div>
                </td>
                <td>{d.type}</td>
                <td>
                  {d.assignedVesselName ?? (
                    <span className="muted">por atribuir</span>
                  )}
                </td>
                <td>{d.appVersion ?? "—"}</td>
                <td className="num small">{fmtDateTime(d.lastSyncAt)}</td>
                <td>
                  <Chip kind={st[d.status]}>{d.status}</Chip>
                </td>
                <td className="r" style={{ whiteSpace: "nowrap" }}>
                  <button className="btn" onClick={() => setEdit(d)}>
                    Atribuir
                  </button>{" "}
                  {d.status !== "ACTIVE" && (
                    <button
                      className="btn ok"
                      disabled={!d.assignedVesselId}
                      title={
                        d.assignedVesselId
                          ? ""
                          : "Atribua primeiro uma embarcação"
                      }
                      onClick={() => act.mutate({ id: d.id, a: "approve" })}
                    >
                      Aprovar
                    </button>
                  )}{" "}
                  {d.status !== "BLOCKED" && (
                    <button
                      className="btn danger"
                      onClick={() =>
                        confirm(
                          `Bloquear ${d.name}? Deixa de sincronizar e as séries de faturação são fechadas.`,
                        ) && act.mutate({ id: d.id, a: "block" })
                      }
                    >
                      Bloquear
                    </button>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
      {edit && (
        <FormModal
          title={`Atribuir ${edit.name}`}
          onClose={() => setEdit(null)}
          initial={{ name: edit.name, assignedVesselId: edit.assignedVesselId }}
          invalidate={[["devices"]]}
          fields={[
            { key: "name", label: "Nome", required: true },
            {
              key: "assignedVesselId",
              label: "Embarcação",
              type: "select",
              numeric: true,
              options: (vessels.data ?? []).map((v) => ({
                value: String(v.id),
                label: v.name,
              })),
            },
          ]}
          submit={(b) => api.put(`/api/v1/plt/devices/${edit.id}`, b)}
        />
      )}
    </Card>
  );
}

// ---------------------------------------------------------------------------------- parâmetros
interface Param {
  code: string;
  module: string;
  value: string;
  dataType: string;
  unit: string | null;
  description: string;
  rowVersion: number;
}
function Parameters() {
  const q = useQuery({
    queryKey: ["parameters"],
    queryFn: () => api.get<Param[]>("/api/v1/plt/parameters"),
  });
  const [edit, setEdit] = useState<Param | null>(null);
  if (q.isPending) return <Loading />;
  return (
    <Card flush title="Parâmetros do sistema (PLT-RF-005)">
      <table>
        <thead>
          <tr>
            <th>Módulo</th>
            <th>Código</th>
            <th>Descrição</th>
            <th className="r">Valor</th>
            <th />
          </tr>
        </thead>
        <tbody>
          {q.data?.map((p) => (
            <tr key={p.code} className="click" onClick={() => setEdit(p)}>
              <td>
                <Chip kind="b">{p.module}</Chip>
              </td>
              <td className="small" style={{ fontFamily: "monospace" }}>
                {p.code}
              </td>
              <td>{p.description}</td>
              <td className="r num bold">
                {p.value}
                {p.unit && <span className="muted small"> {p.unit}</span>}
              </td>
              <td className="r">
                <button className="btn">Alterar</button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
      {edit && (
        <FormModal
          title={edit.code}
          onClose={() => setEdit(null)}
          initial={{ value: edit.value }}
          invalidate={[["parameters"]]}
          success="Parâmetro alterado (registado na auditoria)."
          fields={[
            {
              key: "value",
              label: `Valor (${edit.dataType})`,
              required: true,
              hint: edit.description,
              type: edit.dataType === "BOOL" ? "select" : "text",
              options: opts([
                ["true", "Sim"],
                ["false", "Não"],
              ]),
            },
          ]}
          submit={(b) =>
            api.put(
              `/api/v1/plt/parameters/${edit.code}`,
              { value: String(b.value) },
              { ifMatch: edit.rowVersion },
            )
          }
        />
      )}
    </Card>
  );
}

// ---------------------------------------------------------------------------------- tabelas de apoio (genérico, a partir dos metadados)
interface RefMeta {
  name: string;
  logical: string;
  description: string;
  editable: boolean;
  pk: string;
  columns: {
    name: string;
    type: string;
    nullable: boolean;
    default: string | null;
    fk: string | null;
    description: string;
    pk: boolean;
  }[];
}
function Reference() {
  const meta = useQuery({
    queryKey: ["ref-meta"],
    queryFn: () => api.get<RefMeta[]>("/api/v1/plt/reference"),
  });
  const [table, setTable] = useState("FISH");
  const rows = useQuery({
    queryKey: ["ref", table],
    queryFn: () => api.get<Row[]>(`/api/v1/plt/reference/${table}`),
  });
  const [edit, setEdit] = useState<Row | "new" | null>(null);
  const qc = useQueryClient();
  const del = useMutation({
    mutationFn: (key: string) =>
      api.del(`/api/v1/plt/reference/${table}/${key}`),
    onSuccess: () => qc.invalidateQueries({ queryKey: ["ref", table] }),
  });
  if (meta.isPending) return <Loading />;
  const t = meta.data?.find((m) => m.name === table);
  const generated = (c: RefMeta["columns"][number]) =>
    c.pk &&
    (c.default?.includes("IDENTITY") ||
      c.type.includes("SERIAL") ||
      c.default?.includes("uuidv7"));
  const cols = (t?.columns ?? []).filter((c) => !c.type.startsWith("GEOMETRY"));
  const fields: FieldSpec[] = cols
    .filter((c) => !generated(c) && !(c.pk && edit !== "new"))
    .map((c) => ({
      key: c.name,
      label: c.description.split(/[.(—]/)[0].slice(0, 60) || c.name,
      required: !c.nullable && !c.default,
      type:
        c.type === "BOOLEAN"
          ? "checkbox"
          : /INT|NUMERIC|SMALLINT|BIGINT/.test(c.type)
            ? "number"
            : c.type === "DATE"
              ? "date"
              : "text",
      hint: c.name,
    }));
  return (
    <div className="row" style={{ alignItems: "flex-start" }}>
      <Card flush title="Tabelas">
        <div style={{ maxHeight: 520, overflow: "auto" }}>
          {meta.data?.map((m) => (
            <div
              key={m.name}
              className={`it`}
              style={{
                padding: "8px 14px",
                cursor: "pointer",
                background: m.name === table ? "var(--ocean-100)" : undefined,
                borderBottom: "1px solid #EEF1F4",
              }}
              onClick={() => setTable(m.name)}
            >
              <b className="small">{m.logical}</b>
              <div className="small muted">
                {m.name}
                {!m.editable && " · só leitura"}
              </div>
            </div>
          ))}
        </div>
      </Card>
      <div style={{ flex: 1, minWidth: 0 }}>
        <Card
          flush
          title={t?.logical ?? table}
          actions={
            t?.editable && (
              <button className="btn pri" onClick={() => setEdit("new")}>
                + Novo registo
              </button>
            )
          }
        >
          <div className="small muted" style={{ padding: "8px 16px" }}>
            {t?.description}
          </div>
          <ErrorBox error={del.error} />
          {rows.isPending ? (
            <Loading />
          ) : (
            <div style={{ overflowX: "auto" }}>
              <table>
                <thead>
                  <tr>
                    {cols.slice(0, 7).map((c) => (
                      <th key={c.name}>{c.name}</th>
                    ))}
                    {t?.editable && <th />}
                  </tr>
                </thead>
                <tbody>
                  {rows.data?.map((r) => (
                    <tr key={String(r[t!.pk])}>
                      {cols.slice(0, 7).map((c) => (
                        <td key={c.name}>
                          {typeof r[c.name] === "boolean"
                            ? r[c.name]
                              ? "✓"
                              : "—"
                            : String(r[c.name] ?? "")}
                        </td>
                      ))}
                      {t?.editable && (
                        <td className="r" style={{ whiteSpace: "nowrap" }}>
                          <button className="btn" onClick={() => setEdit(r)}>
                            Editar
                          </button>{" "}
                          <button
                            className="btn danger"
                            onClick={() =>
                              confirm("Eliminar o registo?") &&
                              del.mutate(String(r[t.pk]))
                            }
                          >
                            ×
                          </button>
                        </td>
                      )}
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </Card>
      </div>
      {edit && t && (
        <FormModal
          title={
            edit === "new" ? `Novo — ${t.logical}` : `Editar — ${t.logical}`
          }
          fields={fields}
          initial={edit === "new" ? {} : edit}
          onClose={() => setEdit(null)}
          invalidate={[["ref", table]]}
          submit={(b) =>
            edit === "new"
              ? api.post(`/api/v1/plt/reference/${table}`, b)
              : api.put(`/api/v1/plt/reference/${table}/${edit[t.pk]}`, b, {
                  ifMatch: edit[`${t.pk.split("_")[0]}_row_version`] as
                    | number
                    | undefined,
                })
          }
        />
      )}
    </div>
  );
}

// ---------------------------------------------------------------------------------- auditoria
interface AuditRow {
  id: number;
  at: string;
  user: string | null;
  deviceId: string | null;
  action: string;
  entity: string;
  key: string;
  oldValues: string | null;
  newValues: string | null;
  ip: string | null;
}
function Audit() {
  const [f, setF] = useState({ entity: "", action: "", page: 1 });
  const q = useQuery({
    queryKey: ["audit", f],
    queryFn: () =>
      api.get<{ items: AuditRow[]; total: number }>(
        `/api/v1/plt/audit${qs({ ...f, size: 50 })}`,
      ),
  });
  const [open, setOpen] = useState<AuditRow | null>(null);
  return (
    <>
      <div className="row" style={{ gap: 8, alignItems: "flex-end" }}>
        <Field label="Entidade">
          <input
            className="input"
            placeholder="ex.: VESSEL"
            value={f.entity}
            onChange={(e) => setF({ ...f, entity: e.target.value, page: 1 })}
          />
        </Field>
        <Field label="Ação">
          <select
            className="input"
            value={f.action}
            onChange={(e) => setF({ ...f, action: e.target.value, page: 1 })}
          >
            <option value="">Todas</option>
            {[
              "CREATE",
              "UPDATE",
              "DELETE",
              "LOGIN",
              "LOGIN_FAILED",
              "ENABLE_2FA",
            ].map((a) => (
              <option key={a}>{a}</option>
            ))}
          </select>
        </Field>
      </div>
      <Card
        flush
        title={`Registo de auditoria (PLT-RF-008) · ${q.data?.total ?? 0} entradas`}
      >
        <ErrorBox error={q.error} />
        {q.isPending ? (
          <Loading />
        ) : (
          <table>
            <thead>
              <tr>
                <th>Data</th>
                <th>Utilizador</th>
                <th>Ação</th>
                <th>Entidade</th>
                <th>Chave</th>
                <th>Origem</th>
              </tr>
            </thead>
            <tbody>
              {q.data?.items.map((a) => (
                <tr key={a.id} className="click" onClick={() => setOpen(a)}>
                  <td className="num small">{fmtDateTime(a.at)}</td>
                  <td>{a.user ?? "sistema"}</td>
                  <td>
                    <Chip
                      kind={
                        a.action.includes("FAIL") || a.action === "DELETE"
                          ? "r"
                          : a.action === "CREATE"
                            ? "g"
                            : "b"
                      }
                    >
                      {a.action}
                    </Chip>
                  </td>
                  <td>{a.entity}</td>
                  <td className="small" style={{ fontFamily: "monospace" }}>
                    {a.key}
                  </td>
                  <td className="small muted">
                    {a.deviceId ? "dispositivo" : (a.ip ?? "")}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
        <div className="between" style={{ padding: 12 }}>
          <button
            className="btn"
            disabled={f.page <= 1}
            onClick={() => setF({ ...f, page: f.page - 1 })}
          >
            ‹ Anterior
          </button>
          <span className="small muted">Página {f.page}</span>
          <button
            className="btn"
            disabled={(q.data?.items.length ?? 0) < 50}
            onClick={() => setF({ ...f, page: f.page + 1 })}
          >
            Seguinte ›
          </button>
        </div>
      </Card>
      {open && (
        <Modal
          title={`${open.action} ${open.entity} ${open.key}`}
          onClose={() => setOpen(null)}
        >
          <div className="grid g2">
            <div>
              <h3>Antes</h3>
              <pre
                className="small"
                style={{
                  whiteSpace: "pre-wrap",
                  background: "var(--red-100)",
                  padding: 8,
                  borderRadius: 6,
                }}
              >
                {pretty(open.oldValues)}
              </pre>
            </div>
            <div>
              <h3>Depois</h3>
              <pre
                className="small"
                style={{
                  whiteSpace: "pre-wrap",
                  background: "var(--teal-100)",
                  padding: 8,
                  borderRadius: 6,
                }}
              >
                {pretty(open.newValues)}
              </pre>
            </div>
          </div>
        </Modal>
      )}
    </>
  );
}
const pretty = (s: string | null) => {
  if (!s) return "—";
  try {
    return JSON.stringify(JSON.parse(s), null, 2);
  } catch {
    return s;
  }
};
