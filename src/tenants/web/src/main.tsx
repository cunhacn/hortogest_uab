/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import {
  StrictMode,
  useCallback,
  useEffect,
  useState,
  type FormEvent,
} from "react";
import { createRoot } from "react-dom/client";
import QRCode from "qrcode";
import {
  api,
  ApiError,
  fmtDate,
  ROLES,
  STATUS,
  type Me,
  type TenantDetail,
  type TenantRow,
} from "./api";
import {
  Card,
  Chip,
  Empty,
  ErrorBox,
  Field,
  Loading,
  Modal,
  Tabs,
  ToastProvider,
  useForm,
  useToast,
} from "./ui";
import "./mare.css";

/**
 * Gestão de Empresas (ADR-021) — interface dos operadores da plataforma, separada do backoffice das empresas:
 * empresas (criar com o 1.º administrador, editar, suspender/reativar), logótipo, utilizadores por empresa,
 * migrações por empresa e registo de operações.
 */
type View =
  | { name: "list" }
  | { name: "tenant"; id: number }
  | { name: "events" }
  | { name: "operators" };

function App() {
  const [me, setMe] = useState<Me | null | undefined>(undefined);
  const load = useCallback(
    () => api.get<Me>("/ops/auth/me").then(setMe, () => setMe(null)),
    [],
  );
  useEffect(() => {
    void load();
  }, [load]);
  if (me === undefined) return <Loading />;
  if (me === null) return <Login onDone={load} />;
  if (!me.twoFactorEnabled) return <TwoFactor me={me} onDone={load} />;
  return (
    <Shell
      me={me}
      onLogout={async () => {
        await api.post("/ops/auth/logout");
        setMe(null);
      }}
    />
  );
}

function Login({ onDone }: { onDone: () => void }) {
  const [v, setV] = useState({ username: "", password: "", code: "" });
  const [needCode, setNeedCode] = useState(false);
  const [error, setError] = useState<unknown>(null);
  const [busy, setBusy] = useState(false);
  async function submit(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      await api.post("/ops/auth/login", {
        username: v.username,
        password: v.password,
        twoFactorCode: needCode ? v.code : undefined,
      });
      onDone();
    } catch (err) {
      if (err instanceof ApiError && err.detail === "RequiresTwoFactor") {
        if (needCode) setError(new ApiError(401, "Código inválido."));
        setNeedCode(true);
      } else setError(err);
    } finally {
      setBusy(false);
    }
  }
  return (
    <div className="login-wrap">
      <div className="login-art">
        <div className="brand" style={{ fontSize: 22 }}>
          <img
            className="logo-img"
            src="/logo.svg"
            alt=""
            width={34}
            height={34}
          />
          HortoGest
        </div>
        <div>
          <h1 style={{ fontSize: 34, color: "#fff", lineHeight: 1.15 }}>
            Gestão de Empresas
          </h1>
          <p style={{ marginTop: 14, color: "#CFE3EC", maxWidth: 420 }}>
            Aprovisionamento das empresas clientes: base de dados própria,
            logótipo, estado e administradores.
          </p>
        </div>
        <div className="small" style={{ color: "#9CC3D3" }}>
          Acesso restrito aos operadores da plataforma
        </div>
      </div>
      <div className="login-box">
        <form onSubmit={submit} aria-label="Iniciar sessão">
          <h1>Iniciar sessão</h1>
          {!needCode ? (
            <>
              <Field label="Utilizador">
                <input
                  className="input"
                  autoFocus
                  value={v.username}
                  onChange={(e) => setV({ ...v, username: e.target.value })}
                  required
                />
              </Field>
              <Field label="Palavra-passe">
                <input
                  className="input"
                  type="password"
                  value={v.password}
                  onChange={(e) => setV({ ...v, password: e.target.value })}
                  required
                />
              </Field>
            </>
          ) : (
            <Field label="Código de verificação (6 dígitos)">
              <input
                className="input"
                autoFocus
                inputMode="numeric"
                value={v.code}
                onChange={(e) => setV({ ...v, code: e.target.value })}
                required
              />
            </Field>
          )}
          <ErrorBox error={error} />
          <button className="btn pri lg" disabled={busy}>
            {needCode ? "Verificar" : "Entrar"}
          </button>
        </form>
      </div>
    </div>
  );
}

function TwoFactor({ me, onDone }: { me: Me; onDone: () => void }) {
  const [key, setKey] = useState("");
  const [qr, setQr] = useState("");
  const [code, setCode] = useState("");
  const [error, setError] = useState<unknown>(null);
  useEffect(() => {
    api
      .get<{ sharedKey: string; authenticatorUri: string }>("/ops/auth/2fa")
      .then(async (s) => {
        setKey(s.sharedKey);
        setQr(
          await QRCode.toDataURL(s.authenticatorUri, { width: 200, margin: 1 }),
        );
      }, setError);
  }, []);
  async function enable(e: FormEvent) {
    e.preventDefault();
    try {
      await api.post("/ops/auth/2fa/enable", { code });
      onDone();
    } catch (err) {
      setError(err);
    }
  }
  return (
    <div className="login-box" style={{ minHeight: "100vh" }}>
      <form
        className="card"
        style={{
          width: 520,
          display: "flex",
          flexDirection: "column",
          gap: 12,
        }}
        onSubmit={enable}
      >
        <h1>Ativar verificação em dois passos</h1>
        <p className="sub">
          {me.username}: a Gestão de Empresas exige um 2.º fator. Leia o código
          QR com a aplicação autenticadora.
        </p>
        <div className="row" style={{ alignItems: "center" }}>
          {qr && <img src={qr} alt="Código QR" width={200} height={200} />}
          <code data-testid="shared-key">{key}</code>
        </div>
        <Field label="Código gerado pela aplicação">
          <input
            className="input"
            inputMode="numeric"
            value={code}
            onChange={(e) => setCode(e.target.value)}
            required
          />
        </Field>
        <ErrorBox error={error} />
        <button className="btn pri">Ativar</button>
      </form>
    </div>
  );
}

function Shell({ me, onLogout }: { me: Me; onLogout: () => void }) {
  const [view, setView] = useState<View>({ name: "list" });
  const toast = useToast();
  const [busy, setBusy] = useState(false);
  async function migrate() {
    setBusy(true);
    try {
      const r = await api.post<
        { tenant: string; applied: string[]; error: string | null }[]
      >("/ops/api/migrations/apply");
      const n = r.reduce((a, x) => a + x.applied.length, 0);
      const bad = r.filter((x) => x.error);
      toast(
        bad.length
          ? `Falhou em ${bad.map((b) => b.tenant).join(", ")}`
          : n
            ? `${n} migração(ões) aplicada(s)`
            : "Todas as empresas estão atualizadas.",
      );
    } catch (e) {
      toast(e instanceof Error ? e.message : String(e));
    } finally {
      setBusy(false);
    }
  }
  const nav: [View["name"], string, string][] = [
    ["list", "Empresas", "▦"],
    ["events", "Registo de operações", "≡"],
    ...(me.role === "OWNER"
      ? [["operators", "Operadores", "⚙"] as [View["name"], string, string]]
      : []),
  ];
  return (
    <div className="app">
      <aside className="side">
        <div className="brand">
          <img
            className="logo-img"
            src="/logo.svg"
            alt=""
            width={30}
            height={30}
          />
          HortoGest
        </div>
        <nav className="nav">
          <div className="nav-sec">Plataforma</div>
          {nav.map(([n, label, ic]) => (
            <a
              key={n}
              href="#"
              className={
                view.name === n || (n === "list" && view.name === "tenant")
                  ? "on"
                  : ""
              }
              onClick={(e) => {
                e.preventDefault();
                setView({ name: n } as View);
              }}
            >
              <span className="ic">{ic}</span>
              {label}
            </a>
          ))}
        </nav>
        <div className="foot">Gestão de Empresas · v1.0</div>
      </aside>
      <div className="main">
        <header className="top">
          <div className="crumb">
            <b>
              {view.name === "tenant"
                ? "Empresa"
                : nav.find((x) => x[0] === view.name)?.[1]}
            </b>
          </div>
          <div className="who" style={{ marginLeft: "auto" }}>
            {me.role === "OWNER" && (
              <button
                className="btn"
                disabled={busy}
                onClick={migrate}
                title="Aplica db/migrations a cada empresa"
              >
                {busy ? "A aplicar…" : "Aplicar migrações"}
              </button>
            )}
            <div className="avatar">
              {me.username.slice(0, 2).toUpperCase()}
            </div>
            <div>
              <b>{me.username}</b>
              <div className="small muted">
                {
                  {
                    OWNER: "Proprietário",
                    OPERATOR: "Operador",
                    SUPPORT: "Suporte",
                  }[me.role]
                }
              </div>
            </div>
            <button className="btn" onClick={onLogout}>
              Sair
            </button>
          </div>
        </header>
        <main className="content">
          {view.name === "list" && (
            <TenantList
              me={me}
              onOpen={(id) => setView({ name: "tenant", id })}
            />
          )}
          {view.name === "tenant" && (
            <TenantPage
              id={view.id}
              me={me}
              onBack={() => setView({ name: "list" })}
            />
          )}
          {view.name === "events" && <Events />}
          {view.name === "operators" && <Operators />}
        </main>
      </div>
    </div>
  );
}

const canWrite = (me: Me) => me.role !== "SUPPORT";
const logoSrc = (t: { id: number; hasLogo: boolean; logoVersion: unknown }) =>
  t.hasLogo
    ? `/ops/api/tenants/${t.id}/logo?v=${String(t.logoVersion)}`
    : "/logo.svg";

function useData<T>(url: string) {
  const [data, setData] = useState<T | null>(null);
  const [error, setError] = useState<unknown>(null);
  const reload = useCallback(
    () => api.get<T>(url).then(setData, setError),
    [url],
  );
  useEffect(() => {
    void reload();
  }, [reload]);
  return { data, error, reload };
}

function TenantList({ me, onOpen }: { me: Me; onOpen: (id: number) => void }) {
  const list = useData<TenantRow[]>("/ops/api/tenants");
  const [creating, setCreating] = useState(false);
  const [q, setQ] = useState("");
  const rows = (list.data ?? []).filter(
    (t) =>
      !q ||
      `${t.name} ${t.code} ${t.nif ?? ""}`
        .toLowerCase()
        .includes(q.toLowerCase()),
  );
  return (
    <div className="col" style={{ gap: 16 }}>
      <div className="between">
        <div>
          <h1>Empresas</h1>
          <p className="sub">
            Cada empresa tem a sua base de dados, utilizadores, embarcações,
            sócios e vendas.
          </p>
        </div>
        {canWrite(me) && (
          <button className="btn pri" onClick={() => setCreating(true)}>
            + Nova empresa
          </button>
        )}
      </div>
      <div className="grid g4">
        <div className="card kpi">
          <div className="label">Empresas</div>
          <div className="val">{list.data?.length ?? "—"}</div>
        </div>
        <div className="card kpi">
          <div className="label">Ativas</div>
          <div className="val">
            {list.data?.filter((t) => t.status === "ACTIVE").length ?? "—"}
          </div>
        </div>
        <div className="card kpi">
          <div className="label">Suspensas</div>
          <div className="val">
            {list.data?.filter((t) => t.status === "SUSPENDED").length ?? "—"}
          </div>
        </div>
        <div className="card kpi">
          <div className="label">Utilizadores ativos</div>
          <div className="val">
            {list.data?.reduce((a, t) => a + t.users, 0) ?? "—"}
          </div>
        </div>
      </div>
      <Card
        title="Lista"
        flush
        actions={
          <input
            className="input"
            style={{ width: 260 }}
            placeholder="Procurar nome, código, NIF"
            aria-label="Procurar"
            value={q}
            onChange={(e) => setQ(e.target.value)}
          />
        }
      >
        <ErrorBox error={list.error} />
        {!list.data ? (
          <Loading />
        ) : rows.length === 0 ? (
          <Empty>Sem empresas.</Empty>
        ) : (
          <table>
            <thead>
              <tr>
                <th></th>
                <th>Empresa</th>
                <th>Código</th>
                <th>Subdomínio</th>
                <th>Base de dados</th>
                <th>Estado</th>
                <th className="num">Utilizadores</th>
                <th>Último acesso</th>
              </tr>
            </thead>
            <tbody>
              {rows.map((t) => (
                <tr
                  key={t.id}
                  onClick={() => onOpen(t.id)}
                  style={{ cursor: "pointer" }}
                >
                  <td style={{ width: 44 }}>
                    <img
                      src={logoSrc(t)}
                      alt=""
                      width={30}
                      height={30}
                      style={{ objectFit: "contain", borderRadius: 6 }}
                    />
                  </td>
                  <td>
                    <b>{t.name}</b>
                    {t.nif && <div className="small muted">NIF {t.nif}</div>}
                  </td>
                  <td>
                    <code>{t.code}</code>
                  </td>
                  <td>{t.subdomain ?? "—"}</td>
                  <td className="small">
                    <code>{t.dbName}</code>
                  </td>
                  <td>
                    <Chip kind={STATUS[t.status]?.[1]}>
                      {STATUS[t.status]?.[0] ?? t.status}
                    </Chip>
                  </td>
                  <td className="num">
                    {t.users}{" "}
                    <span className="small muted">({t.admins} adm.)</span>
                  </td>
                  <td className="small">{fmtDate(t.lastAccessAt)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </Card>
      {creating && (
        <NewTenant
          onClose={() => setCreating(false)}
          onCreated={(id) => {
            setCreating(false);
            onOpen(id);
          }}
        />
      )}
    </div>
  );
}

function NewTenant({
  onClose,
  onCreated,
}: {
  onClose: () => void;
  onCreated: (id: number) => void;
}) {
  const { v, set } = useForm({
    code: "",
    name: "",
    legalName: "",
    nif: "",
    subdomain: "",
    primaryColor: "#0B4F6C",
    adminUsername: "",
    adminEmail: "",
    adminDisplayName: "",
    adminPassword: "",
    serverVersion: "",
  });
  const [error, setError] = useState<unknown>(null);
  const [busy, setBusy] = useState(false);
  async function save() {
    setBusy(true);
    setError(null);
    try {
      onCreated(
        (
          await api.post<{ id: number }>("/ops/api/tenants", {
            ...v,
            subdomain: v.subdomain || null,
            nif: v.nif || null,
            legalName: v.legalName || null,
            adminPassword: v.adminPassword || null,
            serverVersion: v.serverVersion || null,
          })
        ).id,
      );
    } catch (e) {
      setError(e);
    } finally {
      setBusy(false);
    }
  }
  return (
    <Modal
      title="Nova empresa"
      wide
      onClose={onClose}
      footer={
        <>
          <button className="btn" onClick={onClose}>
            Cancelar
          </button>
          <button
            className="btn pri"
            disabled={
              busy || !v.code || !v.name || !v.adminUsername || !v.adminEmail
            }
            onClick={save}
          >
            {busy ? "A criar a base de dados…" : "Criar empresa"}
          </button>
        </>
      }
    >
      <p className="small muted">
        É criada uma base de dados MySQL própria com o esquema HortoGest e os
        dados de referência (papéis, espécies, unidades, impostos, categorias de
        despesa…), que a empresa pode depois ajustar.
      </p>
      <div className="form-grid">
        <Field label="Nome *">
          <input className="input" value={v.name} onChange={set("name")} />
        </Field>
        <Field label="Código *" hint="minúsculas; usado no login das apps">
          <input
            className="input"
            value={v.code}
            onChange={set("code")}
            placeholder="ex.: namibe-pescas"
          />
        </Field>
        <Field label="Denominação social">
          <input
            className="input"
            value={v.legalName}
            onChange={set("legalName")}
          />
        </Field>
        <Field label="NIF">
          <input className="input" value={v.nif} onChange={set("nif")} />
        </Field>
        <Field label="Subdomínio" hint="opcional — <subdomínio>.hortogest.ao">
          <input
            className="input"
            value={v.subdomain}
            onChange={set("subdomain")}
          />
        </Field>
        <Field label="Cor principal">
          <input
            className="input"
            type="color"
            value={v.primaryColor}
            onChange={set("primaryColor")}
          />
        </Field>
      </div>
      <h3 style={{ marginTop: 12 }}>Base de dados</h3>
      <p className="small muted">
        Uma base MySQL por empresa, no servidor configurado
        (ConnectionStrings:TenantTemplate).
      </p>
      <div className="form-grid">
        <Field label="Versão do servidor MySQL" hint="opcional — omissão 8.4.0">
          <input
            className="input"
            value={v.serverVersion}
            onChange={set("serverVersion")}
          />
        </Field>
      </div>
      <h3 style={{ marginTop: 12 }}>Primeiro administrador</h3>
      <p className="small muted">
        Se o utilizador já existir noutra empresa (mesmo nome e e-mail) é
        associado sem nova palavra-passe.
      </p>
      <div className="form-grid">
        <Field label="Utilizador *">
          <input
            className="input"
            value={v.adminUsername}
            onChange={set("adminUsername")}
          />
        </Field>
        <Field label="E-mail *">
          <input
            className="input"
            type="email"
            value={v.adminEmail}
            onChange={set("adminEmail")}
          />
        </Field>
        <Field label="Nome">
          <input
            className="input"
            value={v.adminDisplayName}
            onChange={set("adminDisplayName")}
          />
        </Field>
        <Field
          label="Palavra-passe inicial"
          hint="10+ caracteres; obrigatória para utilizadores novos"
        >
          <input
            className="input"
            type="password"
            value={v.adminPassword}
            onChange={set("adminPassword")}
          />
        </Field>
      </div>
      <ErrorBox error={error} />
    </Modal>
  );
}

function TenantPage({
  id,
  me,
  onBack,
}: {
  id: number;
  me: Me;
  onBack: () => void;
}) {
  const t = useData<TenantDetail>(`/ops/api/tenants/${id}`);
  const [tab, setTab] = useState<
    "data" | "logo" | "users" | "migrations" | "events"
  >("data");
  const [suspending, setSuspending] = useState(false);
  const toast = useToast();
  if (!t.data) return t.error ? <ErrorBox error={t.error} /> : <Loading />;
  const d = t.data;
  async function resume() {
    await api.post(`/ops/api/tenants/${id}/resume`);
    toast("Empresa reativada.");
    void t.reload();
  }
  return (
    <div className="col" style={{ gap: 16 }}>
      <button
        className="btn sm"
        style={{ alignSelf: "flex-start" }}
        onClick={onBack}
      >
        ‹ Empresas
      </button>
      <div className="between">
        <div className="row" style={{ alignItems: "center", gap: 14 }}>
          <img
            src={logoSrc(d)}
            alt={`Logótipo ${d.name}`}
            width={56}
            height={56}
            style={{
              objectFit: "contain",
              borderRadius: 12,
              background: "#fff",
              border: "1px solid var(--line)",
            }}
          />
          <div>
            <h1>{d.name}</h1>
            <div className="small muted">
              <code>{d.code}</code> · base MySQL <code>{d.dbName}</code>
              {d.subdomain && <> · {d.subdomain}.hortogest.ao</>}
            </div>
          </div>
          <Chip kind={STATUS[d.status]?.[1]}>
            {STATUS[d.status]?.[0] ?? d.status}
          </Chip>
        </div>
        {canWrite(me) &&
          (d.status === "ACTIVE" ? (
            <button className="btn danger" onClick={() => setSuspending(true)}>
              Suspender
            </button>
          ) : d.status === "SUSPENDED" ? (
            <button className="btn pri" onClick={resume}>
              Reativar
            </button>
          ) : null)}
      </div>
      {d.status === "SUSPENDED" && (
        <div className="banner a">
          Suspensa: {d.statusReason}. Os utilizadores não conseguem entrar e as
          apps deixam de sincronizar; os dados mantêm-se.
        </div>
      )}
      {d.status === "FAILED" && (
        <div className="banner r">
          O aprovisionamento falhou: {d.statusReason}
        </div>
      )}
      <Tabs
        value={tab}
        onChange={setTab}
        tabs={[
          ["data", "Dados"],
          ["logo", "Logótipo"],
          ["users", `Utilizadores (${d.members.length})`],
          ["migrations", "Migrações"],
          ["events", "Registo"],
        ]}
      />
      {tab === "data" && <TenantForm d={d} me={me} onSaved={t.reload} />}
      {tab === "logo" && <LogoCard d={d} me={me} onSaved={t.reload} />}
      {tab === "users" && <Users d={d} me={me} onChanged={t.reload} />}
      {tab === "migrations" && (
        <Card title="Migrações aplicadas" flush>
          {d.migrations.length === 0 ? (
            <Empty>Nenhuma.</Empty>
          ) : (
            <table>
              <thead>
                <tr>
                  <th>Ficheiro</th>
                  <th>Aplicada em</th>
                </tr>
              </thead>
              <tbody>
                {d.migrations.map((m) => (
                  <tr key={m.name}>
                    <td>
                      <code>{m.name}</code>
                    </td>
                    <td>{fmtDate(m.appliedAt)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </Card>
      )}
      {tab === "events" && <EventTable rows={d.events} />}
      {suspending && (
        <Suspend
          id={id}
          name={d.name}
          onClose={() => setSuspending(false)}
          onDone={() => {
            setSuspending(false);
            void t.reload();
          }}
        />
      )}
    </div>
  );
}

function TenantForm({
  d,
  me,
  onSaved,
}: {
  d: TenantDetail;
  me: Me;
  onSaved: () => void;
}) {
  const { v, set } = useForm({
    name: d.name,
    legalName: d.legalName ?? "",
    nif: d.nif ?? "",
    subdomain: d.subdomain ?? "",
    primaryColor: d.primaryColor ?? "#0B4F6C",
  });
  const [error, setError] = useState<unknown>(null);
  const toast = useToast();
  async function save() {
    setError(null);
    try {
      await api.put(`/ops/api/tenants/${d.id}`, {
        ...v,
        legalName: v.legalName || null,
        nif: v.nif || null,
        subdomain: v.subdomain || null,
      });
      toast("Dados gravados.");
      onSaved();
    } catch (e) {
      setError(e);
    }
  }
  return (
    <Card title="Dados da empresa">
      <div className="form-grid">
        <Field label="Nome">
          <input
            className="input"
            value={v.name}
            onChange={set("name")}
            disabled={!canWrite(me)}
          />
        </Field>
        <Field label="Denominação social">
          <input
            className="input"
            value={v.legalName}
            onChange={set("legalName")}
            disabled={!canWrite(me)}
          />
        </Field>
        <Field label="NIF">
          <input
            className="input"
            value={v.nif}
            onChange={set("nif")}
            disabled={!canWrite(me)}
          />
        </Field>
        <Field label="Subdomínio">
          <input
            className="input"
            value={v.subdomain}
            onChange={set("subdomain")}
            disabled={!canWrite(me)}
          />
        </Field>
        <Field label="Cor principal">
          <input
            className="input"
            type="color"
            value={v.primaryColor}
            onChange={set("primaryColor")}
            disabled={!canWrite(me)}
          />
        </Field>
        <Field label="Criada / aprovisionada">
          <span className="small">
            {fmtDate(d.createdAt)} / {fmtDate(d.provisionedAt)}
          </span>
        </Field>
      </div>
      <ErrorBox error={error} />
      {canWrite(me) && (
        <div className="between" style={{ marginTop: 12 }}>
          <span />
          <button className="btn pri" onClick={save}>
            Gravar
          </button>
        </div>
      )}
    </Card>
  );
}

function LogoCard({
  d,
  me,
  onSaved,
}: {
  d: TenantDetail;
  me: Me;
  onSaved: () => void;
}) {
  const [error, setError] = useState<unknown>(null);
  const toast = useToast();
  async function upload(f: File | undefined) {
    if (!f) return;
    setError(null);
    const form = new FormData();
    form.append("file", f);
    try {
      await api.put(`/ops/api/tenants/${d.id}/logo`, form);
      toast("Logótipo atualizado.");
      onSaved();
    } catch (e) {
      setError(e);
    }
  }
  async function remove() {
    await api.del(`/ops/api/tenants/${d.id}/logo`);
    toast("Logótipo removido — usa-se o do produto.");
    onSaved();
  }
  return (
    <Card title="Logótipo">
      <div className="row" style={{ gap: 24, alignItems: "center" }}>
        <img
          src={logoSrc(d)}
          alt="Pré-visualização do logótipo"
          width={128}
          height={128}
          style={{
            objectFit: "contain",
            borderRadius: 16,
            border: "1px solid var(--line)",
            background: "#fff",
          }}
        />
        <div className="col" style={{ gap: 8 }}>
          <p className="small muted">
            PNG, SVG, JPEG ou WebP até 512 KB (quadrado, ≥ 256 px). Aparece no
            ecrã de entrada, no menu do backoffice e nas apps de bordo e POS da
            empresa. SVG com scripts é recusado.
          </p>
          {canWrite(me) && (
            <div className="row" style={{ gap: 8 }}>
              <label className="btn pri">
                Carregar logótipo
                <input
                  type="file"
                  hidden
                  accept="image/png,image/svg+xml,image/jpeg,image/webp"
                  aria-label="Ficheiro do logótipo"
                  onChange={(e) => void upload(e.target.files?.[0])}
                />
              </label>
              {d.hasLogo && (
                <button className="btn" onClick={remove}>
                  Remover
                </button>
              )}
            </div>
          )}
          <ErrorBox error={error} />
        </div>
      </div>
    </Card>
  );
}

function Users({
  d,
  me,
  onChanged,
}: {
  d: TenantDetail;
  me: Me;
  onChanged: () => void;
}) {
  const [adding, setAdding] = useState(false);
  const [reset, setReset] = useState<string | null>(null);
  const toast = useToast();
  async function membership(uid: string, active: boolean) {
    await api.post(
      `/ops/api/tenants/${d.id}/users/${uid}/${active ? "resume" : "suspend"}`,
    );
    onChanged();
  }
  async function reset2fa(uid: string) {
    await api.post(`/ops/api/users/${uid}/reset-2fa`);
    toast("2FA reposto: o utilizador volta a ativá-lo no próximo acesso.");
    onChanged();
  }
  return (
    <Card
      title="Utilizadores com acesso"
      flush
      actions={
        canWrite(me) && (
          <button className="btn pri" onClick={() => setAdding(true)}>
            + Adicionar utilizador
          </button>
        )
      }
    >
      <p className="small muted" style={{ padding: "0 14px" }}>
        Papéis e embarcações gerem-se no backoffice da empresa (Administração ›
        Utilizadores). Credenciais e 2FA são globais: valem para todas as
        empresas do utilizador.
      </p>
      {d.members.length === 0 ? (
        <Empty>Sem utilizadores.</Empty>
      ) : (
        <table>
          <thead>
            <tr>
              <th>Utilizador</th>
              <th>E-mail</th>
              <th>Acesso</th>
              <th>2FA</th>
              <th className="num">Empresas</th>
              <th>Último acesso</th>
              <th></th>
            </tr>
          </thead>
          <tbody>
            {d.members.map((m) => (
              <tr key={m.userId}>
                <td>
                  <b>{m.username}</b>{" "}
                  {m.isAdmin && <Chip kind="b">Administrador</Chip>}
                </td>
                <td>{m.email}</td>
                <td>
                  <Chip kind={m.status === "ACTIVE" ? "g" : "a"}>
                    {m.status === "ACTIVE" ? "Ativo" : "Suspenso"}
                  </Chip>
                </td>
                <td>
                  {m.twoFactorEnabled ? (
                    "✓"
                  ) : (
                    <span className="muted">por ativar</span>
                  )}
                </td>
                <td className="num">{m.companies}</td>
                <td className="small">{fmtDate(m.lastAccessAt)}</td>
                <td style={{ whiteSpace: "nowrap" }}>
                  {canWrite(me) && (
                    <>
                      <button
                        className="btn sm"
                        onClick={() =>
                          void membership(m.userId, m.status !== "ACTIVE")
                        }
                      >
                        {m.status === "ACTIVE"
                          ? "Suspender acesso"
                          : "Reativar acesso"}
                      </button>{" "}
                      <button
                        className="btn sm"
                        onClick={() => setReset(m.userId)}
                      >
                        Palavra-passe
                      </button>{" "}
                      {m.twoFactorEnabled && (
                        <button
                          className="btn sm"
                          onClick={() => void reset2fa(m.userId)}
                        >
                          Repor 2FA
                        </button>
                      )}
                    </>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
      {adding && (
        <AddUser
          tenantId={d.id}
          onClose={() => setAdding(false)}
          onDone={() => {
            setAdding(false);
            onChanged();
          }}
        />
      )}
      {reset && <ResetPassword uid={reset} onClose={() => setReset(null)} />}
    </Card>
  );
}

function AddUser({
  tenantId,
  onClose,
  onDone,
}: {
  tenantId: number;
  onClose: () => void;
  onDone: () => void;
}) {
  const { v, set } = useForm({
    username: "",
    email: "",
    displayName: "",
    password: "",
    admin: true,
  });
  const [roles, setRoles] = useState<string[]>([]);
  const [error, setError] = useState<unknown>(null);
  async function save() {
    setError(null);
    try {
      await api.post(`/ops/api/tenants/${tenantId}/users`, {
        ...v,
        password: v.password || null,
        roles,
      });
      onDone();
    } catch (e) {
      setError(e);
    }
  }
  return (
    <Modal
      title="Adicionar utilizador à empresa"
      onClose={onClose}
      footer={
        <>
          <button className="btn" onClick={onClose}>
            Cancelar
          </button>
          <button
            className="btn pri"
            onClick={save}
            disabled={!v.username || !v.email}
          >
            Adicionar
          </button>
        </>
      }
    >
      <div className="form-grid">
        <Field label="Utilizador *">
          <input
            className="input"
            value={v.username}
            onChange={set("username")}
          />
        </Field>
        <Field label="E-mail *">
          <input
            className="input"
            type="email"
            value={v.email}
            onChange={set("email")}
          />
        </Field>
        <Field label="Nome">
          <input
            className="input"
            value={v.displayName}
            onChange={set("displayName")}
          />
        </Field>
        <Field label="Palavra-passe inicial" hint="só para utilizadores novos">
          <input
            className="input"
            type="password"
            value={v.password}
            onChange={set("password")}
          />
        </Field>
      </div>
      <label
        className="small"
        style={{ display: "flex", gap: 8, alignItems: "center", marginTop: 8 }}
      >
        <input type="checkbox" checked={v.admin} onChange={set("admin")} />{" "}
        Administrador da empresa
      </label>
      <div className="small muted" style={{ marginTop: 8 }}>
        Outros papéis:
      </div>
      <div className="row" style={{ flexWrap: "wrap", gap: 10 }}>
        {ROLES.filter(([r]) => r !== "ADMIN").map(([r, l]) => (
          <label
            key={r}
            className="small"
            style={{ display: "flex", gap: 6, alignItems: "center" }}
          >
            <input
              type="checkbox"
              checked={roles.includes(r)}
              onChange={(e) =>
                setRoles(
                  e.target.checked
                    ? [...roles, r]
                    : roles.filter((x) => x !== r),
                )
              }
            />
            {l}
          </label>
        ))}
      </div>
      <ErrorBox error={error} />
    </Modal>
  );
}

function ResetPassword({ uid, onClose }: { uid: string; onClose: () => void }) {
  const [p, setP] = useState("");
  const [error, setError] = useState<unknown>(null);
  const toast = useToast();
  async function save() {
    try {
      await api.post(`/ops/api/users/${uid}/reset-password`, { password: p });
      toast("Palavra-passe reposta.");
      onClose();
    } catch (e) {
      setError(e);
    }
  }
  return (
    <Modal
      title="Repor palavra-passe"
      onClose={onClose}
      footer={
        <>
          <button className="btn" onClick={onClose}>
            Cancelar
          </button>
          <button className="btn pri" disabled={p.length < 10} onClick={save}>
            Repor
          </button>
        </>
      }
    >
      <p className="small muted">
        A palavra-passe é global: vale para todas as empresas a que o utilizador
        pertence.
      </p>
      <Field label="Nova palavra-passe">
        <input
          className="input"
          type="password"
          value={p}
          onChange={(e) => setP(e.target.value)}
        />
      </Field>
      <ErrorBox error={error} />
    </Modal>
  );
}

function Suspend({
  id,
  name,
  onClose,
  onDone,
}: {
  id: number;
  name: string;
  onClose: () => void;
  onDone: () => void;
}) {
  const [reason, setReason] = useState("");
  const [error, setError] = useState<unknown>(null);
  async function go() {
    try {
      await api.post(`/ops/api/tenants/${id}/suspend`, { reason });
      onDone();
    } catch (e) {
      setError(e);
    }
  }
  return (
    <Modal
      title={`Suspender ${name}`}
      onClose={onClose}
      footer={
        <>
          <button className="btn" onClick={onClose}>
            Cancelar
          </button>
          <button className="btn danger" disabled={!reason.trim()} onClick={go}>
            Suspender
          </button>
        </>
      }
    >
      <p className="small muted">
        Ninguém consegue entrar nem sincronizar enquanto a empresa estiver
        suspensa. Os dados não são apagados.
      </p>
      <Field label="Motivo *">
        <input
          className="input"
          value={reason}
          onChange={(e) => setReason(e.target.value)}
        />
      </Field>
      <ErrorBox error={error} />
    </Modal>
  );
}

function EventTable({
  rows,
}: {
  rows: {
    at: string;
    action: string;
    userId: string | null;
    details: string | null;
    tenantId?: number | null;
  }[];
}) {
  return (
    <Card title="Registo de operações" flush>
      {rows.length === 0 ? (
        <Empty>Sem registos.</Empty>
      ) : (
        <table>
          <thead>
            <tr>
              <th>Data</th>
              <th>Operação</th>
              <th>Detalhes</th>
            </tr>
          </thead>
          <tbody>
            {rows.map((e, i) => (
              <tr key={i}>
                <td className="small">{fmtDate(e.at)}</td>
                <td>
                  <code>{e.action}</code>
                  {e.tenantId ? (
                    <span className="small muted"> · empresa {e.tenantId}</span>
                  ) : null}
                </td>
                <td className="small">
                  <code>{e.details}</code>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </Card>
  );
}

function Events() {
  const ev =
    useData<
      {
        at: string;
        tenantId: number | null;
        action: string;
        userId: string | null;
        details: string | null;
      }[]
    >("/ops/api/events");
  return ev.data ? <EventTable rows={ev.data} /> : <Loading />;
}

function Operators() {
  const ops =
    useData<
      {
        userId: string;
        username: string;
        email: string;
        role: string;
        isActive: boolean;
        twoFactorEnabled: boolean;
      }[]
    >("/ops/api/operators");
  const { v, set } = useForm({
    username: "",
    email: "",
    password: "",
    role: "OPERATOR",
  });
  const [error, setError] = useState<unknown>(null);
  async function add() {
    setError(null);
    try {
      await api.post("/ops/api/operators", v);
      void ops.reload();
    } catch (e) {
      setError(e);
    }
  }
  return (
    <div className="col" style={{ gap: 16 }}>
      <Card title="Operadores da plataforma" flush>
        {!ops.data ? (
          <Loading />
        ) : (
          <table>
            <thead>
              <tr>
                <th>Utilizador</th>
                <th>E-mail</th>
                <th>Papel</th>
                <th>2FA</th>
              </tr>
            </thead>
            <tbody>
              {ops.data.map((o) => (
                <tr key={o.userId}>
                  <td>
                    <b>{o.username}</b>
                  </td>
                  <td>{o.email}</td>
                  <td>{o.role}</td>
                  <td>{o.twoFactorEnabled ? "✓" : "por ativar"}</td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </Card>
      <Card title="Novo operador">
        <div className="form-grid">
          <Field label="Utilizador">
            <input
              className="input"
              value={v.username}
              onChange={set("username")}
            />
          </Field>
          <Field label="E-mail">
            <input className="input" value={v.email} onChange={set("email")} />
          </Field>
          <Field label="Palavra-passe">
            <input
              className="input"
              type="password"
              value={v.password}
              onChange={set("password")}
            />
          </Field>
          <Field label="Papel">
            <select className="input" value={v.role} onChange={set("role")}>
              <option value="OWNER">Proprietário</option>
              <option value="OPERATOR">Operador</option>
              <option value="SUPPORT">Suporte (só leitura)</option>
            </select>
          </Field>
        </div>
        <ErrorBox error={error} />
        <div className="between" style={{ marginTop: 12 }}>
          <span />
          <button
            className="btn pri"
            onClick={add}
            disabled={!v.username || !v.email}
          >
            Adicionar
          </button>
        </div>
      </Card>
    </div>
  );
}

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <ToastProvider>
      <App />
    </ToastProvider>
  </StrictMode>,
);
