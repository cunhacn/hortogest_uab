/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useEffect, useState } from "react";
import { Link, Outlet, useRouterState } from "@tanstack/react-router";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "../api/client";
import { fmtShort } from "../api/format";
import { FSS_FISCAL, FSS_READ, PRICE_SUPERVISORS } from "../api/fss";
import { EMS_READ, EMS_REGISTER } from "../api/ems";
import { ROLE_LABEL, useSession } from "../api/session";
import { ErrorBox, Field, Modal, useToast } from "./ui";
import { Logo } from "./Logo";
import { applyBrand, storeTenant, type TenantPublic } from "../api/tenant";
import { Breadcrumbs, CrumbProvider, type MenuEntry } from "./Crumbs";

interface Notification {
  id: string;
  type: string;
  severity: string;
  title: string;
  body: string;
  sentAt: string;
  readAt: string | null;
  entity?: string;
  key?: string;
}
interface NotificationList {
  unread: number;
  items: Notification[];
}

type NavItem = {
  to: string;
  label: string;
  ic: string;
  roles?: string[];
  soon?: string;
  badge?: string;
};
const NAV: [string, NavItem[]][] = [
  [
    "Principal",
    [
      { to: "/", label: "Painel", ic: "▦" },
      { to: "/fleet", label: "Frota", ic: "⚓" },
      { to: "/fishing", label: "Pescas", ic: "◷", badge: "pendingFishing" },
      { to: "/staff", label: "Pessoal", ic: "☷" },
    ],
  ],
  [
    "Comercial",
    [
      { to: "/sales", label: "Vendas", ic: "⚖", roles: FSS_READ },
      { to: "/buyers", label: "Compradores", ic: "☺", roles: FSS_READ },
      { to: "/landings", label: "Desembarques", ic: "⛴", roles: FSS_READ },
      { to: "/cash", label: "Caixa", ic: "▤", roles: FSS_READ },
      { to: "/products", label: "Produtos e preços", ic: "≡", roles: FSS_READ },
      { to: "/sales-reports", label: "Relatórios", ic: "◔", roles: FSS_READ },
      { to: "/fiscal", label: "Fiscal (AGT)", ic: "§", roles: FSS_FISCAL },
    ],
  ],
  [
    "Financeiro",
    [
      {
        to: "/expenses",
        label: "Despesas",
        ic: "✉",
        roles: [...EMS_READ, ...EMS_REGISTER],
      },
      { to: "/suppliers", label: "Fornecedores", ic: "⚑", roles: EMS_READ },
      { to: "/payroll", label: "Remunerações", ic: "☰", roles: EMS_READ },
      { to: "/results", label: "Resultados", ic: "◐", roles: EMS_READ },
      { to: "/cost-reports", label: "Custos", ic: "◔", roles: EMS_READ },
      { to: "/ems-config", label: "Configuração", ic: "⚙", roles: EMS_READ },
    ],
  ],
  [
    "Sistema",
    [{ to: "/admin", label: "Administração", ic: "⚙", roles: ["ADMIN"] }],
  ],
];

export function Shell() {
  const { me, hasRole, logout } = useSession();
  const path = useRouterState({ select: (s) => s.location.pathname });
  // item ativo = o de caminho mais longo que é prefixo do endereço (ex.: /fleet/7 ativa «Frota»)
  const match = (to: string) =>
    to === "/" ? path === "/" : path === to || path.startsWith(`${to}/`);
  const [pin, setPin] = useState(false);
  const nav = NAV;
  const score = (i: NavItem) => (match(i.to) ? i.to.length : -1);
  const active = nav
    .flatMap(([, items]) => items)
    .map((i) => ({ to: i.to, s: score(i) }))
    .filter((x) => x.s >= 0)
    .sort((a, b) => b.s - a.s)[0]?.to;
  const isOn = (to: string) => to === active;
  const pending = useQuery({
    queryKey: ["fishing", "pending-count"],
    queryFn: () => api.get<unknown[]>("/api/v1/fps/fishing?status=PENDING"),
    refetchInterval: 60_000,
  });
  // menu colapsável: só ícones no computador (memorizado neste navegador); gaveta no telemóvel
  const [collapsed, setCollapsed] = useState(() => {
    try {
      return localStorage.getItem("hg.nav.collapsed") === "1";
    } catch {
      return false;
    }
  });
  const [drawer, setDrawer] = useState(false);
  useEffect(() => {
    try {
      localStorage.setItem("hg.nav.collapsed", collapsed ? "1" : "0");
    } catch {
      /* sem armazenamento */
    }
  }, [collapsed]);
  useEffect(() => setDrawer(false), [path]);
  useEffect(() => {
    const k = (e: KeyboardEvent) => {
      if ((e.ctrlKey || e.metaKey) && e.key === "\\") {
        e.preventDefault();
        setCollapsed((c) => !c);
      }
    };
    window.addEventListener("keydown", k);
    return () => window.removeEventListener("keydown", k);
  }, []);
  const toggle = () =>
    window.matchMedia("(max-width: 760px)").matches
      ? setDrawer((d) => !d)
      : setCollapsed((c) => !c);
  const menuIndex: MenuEntry[] = nav.flatMap(([sec, items]) =>
    items
      .filter((i) => !i.roles || hasRole(...i.roles))
      .map((i) => ({ to: i.to, label: i.label, section: sec })),
  );

  return (
    <CrumbProvider>
      <div
        className={`app${collapsed ? " collapsed" : ""}${drawer ? " drawer" : ""}`}
      >
        {drawer && (
          <div className="side-back" onClick={() => setDrawer(false)} />
        )}
        <aside className="side" aria-label="Menu principal">
          <div className="brand">
            <Logo src={me?.tenant?.logoUrl} alt="" />
            <span className="lbl">HortoGest</span>
          </div>
          <TenantSwitcher />
          {nav.map(([sec, items]) => {
            const visible = items.filter(
              (i) => !i.roles || hasRole(...i.roles),
            );
            if (!visible.length) return null;
            return (
              <nav className="nav" key={sec}>
                <div className="nav-sec">
                  <span className="lbl">{sec}</span>
                </div>
                {visible.map((i) =>
                  i.soon ? (
                    <a
                      key={i.label}
                      aria-disabled
                      title={`Disponível na entrega ${i.soon}`}
                      style={{ opacity: 0.45, cursor: "default" }}
                    >
                      <span className="ic">{i.ic}</span>
                      {i.label}
                      <span className="badge" style={{ background: "#3B5B6B" }}>
                        {i.soon}
                      </span>
                    </a>
                  ) : (
                    <Link
                      key={i.to + i.label}
                      to={i.to}
                      className={isOn(i.to) ? "on" : ""}
                      title={collapsed ? i.label : undefined}
                      aria-label={collapsed ? i.label : undefined}
                    >
                      <span className="ic">{i.ic}</span>
                      <span className="lbl">{i.label}</span>
                      {i.badge === "pendingFishing" &&
                        (pending.data?.length ?? 0) > 0 && (
                          <span className="badge" title="Pescas pendentes">
                            {pending.data!.length}
                          </span>
                        )}
                    </Link>
                  ),
                )}
              </nav>
            );
          })}
          <button
            className="collapse-btn"
            onClick={() => setCollapsed((c) => !c)}
            aria-label={collapsed ? "Expandir o menu" : "Recolher o menu"}
            title={`${collapsed ? "Expandir" : "Recolher"} o menu (Ctrl+\\)`}
          >
            <span className="ic">{collapsed ? "»" : "«"}</span>
            <span className="lbl">Recolher menu</span>
          </button>
          <div className="foot">
            <span className="lbl">
              {me?.tenant?.name ?? "HortoGest"} · v5.0
            </span>
          </div>
        </aside>
        <div className="main">
          <header className="top">
            <button
              className="menu-btn"
              onClick={toggle}
              aria-label="Menu"
              aria-expanded={drawer || !collapsed}
              title="Mostrar/recolher o menu"
            >
              ☰
            </button>
            <Breadcrumbs menu={menuIndex} />
            <div
              style={{
                marginLeft: "auto",
                display: "flex",
                alignItems: "center",
                gap: 18,
              }}
            >
              <Bell />
              <div className="who">
                <div className="avatar">{initials(me?.displayName ?? "?")}</div>
                <div>
                  <b>{me?.displayName}</b>
                  <div className="small muted">
                    {me?.roles.map((r) => ROLE_LABEL[r] ?? r).join(", ")}
                  </div>
                </div>
                {hasRole(...PRICE_SUPERVISORS) && (
                  <button
                    className="btn"
                    style={{ marginLeft: 8 }}
                    title="PIN usado no POS para autorizar preços abaixo do mínimo"
                    onClick={() => setPin(true)}
                  >
                    PIN POS
                  </button>
                )}
                <button
                  className="btn"
                  style={{ marginLeft: 8 }}
                  onClick={() => logout()}
                >
                  Sair
                </button>
              </div>
            </div>
          </header>
          <main className="content">
            <Outlet />
          </main>
          {pin && <PosPinModal onClose={() => setPin(false)} />}
        </div>
      </div>
    </CrumbProvider>
  );
}

const initials = (n: string) =>
  n
    .split(/\s+/)
    .filter((w) => /^[A-ZÀ-Ý]/.test(w))
    .slice(0, 2)
    .map((w) => w[0])
    .join("") || n[0];

function Bell() {
  const [open, setOpen] = useState(false);
  const qc = useQueryClient();
  const q = useQuery({
    queryKey: ["notifications"],
    queryFn: () => api.get<NotificationList>("/api/v1/plt/notifications"),
    refetchInterval: 60_000,
  });
  const readAll = useMutation({
    mutationFn: () => api.post("/api/v1/plt/notifications/read-all"),
    onSuccess: () => qc.invalidateQueries({ queryKey: ["notifications"] }),
  });
  const read = useMutation({
    mutationFn: (id: string) =>
      api.post(`/api/v1/plt/notifications/${id}/read`),
    onSuccess: () => qc.invalidateQueries({ queryKey: ["notifications"] }),
  });
  const unread = q.data?.unread ?? 0;
  const sev: Record<string, string> = {
    CRITICAL: "r",
    WARNING: "a",
    INFO: "b",
  };
  return (
    <div style={{ position: "relative" }}>
      <button
        className="bell-btn bell"
        aria-label={`Notificações (${unread} por ler)`}
        onClick={() => setOpen((o) => !o)}
      >
        🔔{unread > 0 && <i>{unread}</i>}
      </button>
      {open && (
        <div className="dropdown">
          <div
            className="between"
            style={{
              padding: "10px 14px",
              borderBottom: "1px solid var(--line)",
            }}
          >
            <b>Notificações</b>
            {unread > 0 && (
              <button
                className="btn"
                style={{ height: 28 }}
                onClick={() => readAll.mutate()}
              >
                Marcar todas como lidas
              </button>
            )}
          </div>
          {(q.data?.items ?? []).length === 0 && (
            <div className="empty">Sem notificações.</div>
          )}
          {q.data?.items.map((n) => (
            <div
              key={n.id}
              className={`it${n.readAt ? "" : " unread"}`}
              onClick={() => !n.readAt && read.mutate(n.id)}
            >
              <div className="between">
                <b>{n.title}</b>
                <span className={`chip ${sev[n.severity] ?? "n"}`}>
                  {n.severity === "CRITICAL"
                    ? "crítico"
                    : n.severity === "WARNING"
                      ? "aviso"
                      : "info"}
                </span>
              </div>
              <div className="muted">{n.body}</div>
              <div className="small muted">{fmtShort(n.sentAt)}</div>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}

/** PIN de supervisor para o POS (FSSR-006): 4 a 8 dígitos, guardado como hash PBKDF2 e verificado offline no terminal. */
function PosPinModal({ onClose }: { onClose: () => void }) {
  const [v, setV] = useState({ pin: "", confirm: "" });
  const toast = useToast();
  const st = useQuery({
    queryKey: ["pos-pin"],
    queryFn: () => api.get<{ isSet: boolean }>("/api/v1/plt/me/pos-pin"),
  });
  const qc = useQueryClient();
  const m = useMutation({
    mutationFn: () => api.put("/api/v1/plt/me/pos-pin", { value: v.pin }),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: ["pos-pin"] });
      toast("PIN do POS gravado.");
      onClose();
    },
  });
  const ok = /^\d{4,8}$/.test(v.pin) && v.pin === v.confirm;
  return (
    <Modal
      title="PIN de supervisor (POS)"
      onClose={onClose}
      footer={
        <>
          <button className="btn" onClick={onClose}>
            Cancelar
          </button>
          <button
            className="btn pri"
            disabled={!ok || m.isPending}
            onClick={() => m.mutate()}
          >
            Gravar PIN
          </button>
        </>
      }
    >
      <div className="small muted">
        Usado nos terminais POS para autorizar vendas abaixo do preço mínimo.{" "}
        {st.data?.isSet
          ? "Já tem um PIN definido — o novo substitui-o."
          : "Ainda não tem PIN definido."}{" "}
        Fica disponível no POS após a próxima sincronização.
      </div>
      <div className="form-grid">
        <Field label="Novo PIN (4 a 8 dígitos)">
          <input
            className="input"
            type="password"
            inputMode="numeric"
            autoComplete="new-password"
            value={v.pin}
            onChange={(e) => setV({ ...v, pin: e.target.value })}
          />
        </Field>
        <Field label="Confirmar PIN">
          <input
            className="input"
            type="password"
            inputMode="numeric"
            autoComplete="new-password"
            value={v.confirm}
            onChange={(e) => setV({ ...v, confirm: e.target.value })}
          />
        </Field>
      </div>
      {v.confirm && v.pin !== v.confirm && (
        <div className="small down">Os PIN não coincidem.</div>
      )}
      <ErrorBox error={m.error} />
    </Modal>
  );
}

/**
 * Troca de empresa (PLT-RF-013) para quem pertence a mais do que uma: a sessão é reemitida para a outra empresa sem nova
 * palavra-passe e a página é recarregada (dados em cache são de uma única empresa).
 */
function TenantSwitcher() {
  const { me } = useSession();
  const list = useQuery({
    queryKey: ["auth", "tenants", me?.id],
    enabled: !!me,
    queryFn: () => api.get<TenantPublic[]>("/auth/tenants"),
    staleTime: 5 * 60_000,
  });
  useEffect(() => applyBrand(me?.tenant), [me?.tenant]);
  if (!me?.tenant || (list.data?.length ?? 0) < 2) return null;
  async function change(code: string) {
    await api.post("/auth/switch", { tenant: code, useCookies: true });
    storeTenant(code);
    window.location.assign("/");
  }
  return (
    <label
      className="small"
      style={{ color: "#9CC3D3", padding: "0 8px 10px", display: "block" }}
    >
      Empresa
      <select
        className="tenant-switch"
        aria-label="Empresa"
        value={me.tenant.code}
        onChange={(e) => void change(e.target.value)}
      >
        {list.data!.map((t) => (
          <option key={t.code} value={t.code}>
            {t.name}
          </option>
        ))}
      </select>
    </label>
  );
}
