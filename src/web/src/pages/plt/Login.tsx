/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useEffect, useState, type FormEvent } from "react";
import QRCode from "qrcode";
import { useQueryClient } from "@tanstack/react-query";
import { api, ApiError } from "../../api/client";
import {
  applyBrand,
  lookupTenant,
  storeTenant,
  useCurrentTenant,
  useTenantDirectory,
} from "../../api/tenant";
import { Logo } from "../../components/Logo";
import { useSession } from "../../api/session";
import { ErrorBox, Field } from "../../components/ui";

/**
 * PLT-RF-001/013: escolha da empresa (se o endereço não a determinar) e autenticação com palavra-passe + TOTP.
 * Com subdomínio (hortomar.hortogest.ao) a empresa é fixa; em localhost/endereço comum escolhe-se no diretório ou
 * pelo código da empresa, que fica memorizado neste navegador.
 */
export function Login() {
  const { refresh } = useSession();
  const qc = useQueryClient();
  const cur = useCurrentTenant();
  const tenant = cur.data?.tenant ?? null;
  const fixed = cur.data?.source === "SUBDOMAIN";
  const [username, setUsername] = useState("");
  const [password, setPassword] = useState("");
  const [code, setCode] = useState("");
  const [useRecovery, setUseRecovery] = useState(false);
  const [needsCode, setNeedsCode] = useState(false);
  const [error, setError] = useState<unknown>(null);
  const [busy, setBusy] = useState(false);
  useEffect(() => applyBrand(tenant), [tenant]);

  async function submit(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      await api.post("/auth/login", {
        username,
        password,
        useCookies: true,
        twoFactorCode: needsCode && !useRecovery ? code : undefined,
        recoveryCode: needsCode && useRecovery ? code : undefined,
      });
      await refresh();
    } catch (err) {
      if (err instanceof ApiError && err.detail === "RequiresTwoFactor") {
        if (needsCode)
          setError(new ApiError(401, "Código inválido ou expirado."));
        setNeedsCode(true);
      } else setError(err);
    } finally {
      setBusy(false);
    }
  }

  async function changeCompany() {
    storeTenant(null);
    setNeedsCode(false);
    setCode("");
    setError(null);
    await qc.invalidateQueries({ queryKey: ["tenant"] });
  }

  return (
    <div className="login-wrap">
      <div className="login-art">
        <div className="brand" style={{ fontSize: 22 }}>
          <Logo src={tenant?.logoUrl} size={34} alt="" />
          HortoGest
        </div>
        <div>
          <h1 style={{ fontSize: 34, color: "#fff", lineHeight: 1.15 }}>
            Gestão da pesca,
            <br />
            do mar à venda.
          </h1>
          <p style={{ marginTop: 14, color: "#CFE3EC", maxWidth: 420 }}>
            Planeamento de pescas, frota, tripulação e condições do mar — com a
            mesma informação no escritório e a bordo, mesmo sem rede.
          </p>
        </div>
        <div className="small" style={{ color: "#9CC3D3" }}>
          {tenant ? tenant.name : "Plataforma multi-empresa"}
        </div>
      </div>
      <div className="login-box">
        {cur.isPending ? (
          <span className="spin" />
        ) : !tenant ? (
          <CompanyPicker directory={!!cur.data?.directory} />
        ) : (
          <form onSubmit={submit} aria-label="Iniciar sessão">
            <div className="tenant-card" data-testid="tenant-card">
              <Logo
                src={tenant.logoUrl}
                size={44}
                alt={`Logótipo ${tenant.name}`}
              />
              <div className="col" style={{ gap: 2 }}>
                <b>{tenant.name}</b>
                <span className="small muted">Empresa</span>
              </div>
              {!fixed && (
                <button
                  type="button"
                  className="btn sm"
                  style={{ marginLeft: "auto" }}
                  onClick={changeCompany}
                >
                  Mudar de empresa
                </button>
              )}
            </div>
            {tenant.status !== "ACTIVE" && (
              <div className="banner r">
                Esta empresa está suspensa. Contacte o suporte do HortoGest.
              </div>
            )}
            <h1>Iniciar sessão</h1>
            <p className="sub">
              {needsCode
                ? "Introduza o código da aplicação autenticadora."
                : "Use as credenciais atribuídas pelo administrador."}
            </p>
            {!needsCode && (
              <>
                <Field label="Utilizador">
                  <input
                    className="input"
                    autoFocus
                    autoComplete="username"
                    value={username}
                    onChange={(e) => setUsername(e.target.value)}
                    required
                  />
                </Field>
                <Field label="Palavra-passe">
                  <input
                    className="input"
                    type="password"
                    autoComplete="current-password"
                    value={password}
                    onChange={(e) => setPassword(e.target.value)}
                    required
                  />
                </Field>
              </>
            )}
            {needsCode && (
              <>
                <Field
                  label={
                    useRecovery
                      ? "Código de recuperação"
                      : "Código de verificação (6 dígitos)"
                  }
                >
                  <input
                    className="input"
                    autoFocus
                    inputMode={useRecovery ? "text" : "numeric"}
                    autoComplete="one-time-code"
                    value={code}
                    onChange={(e) => setCode(e.target.value)}
                    required
                    style={{ letterSpacing: useRecovery ? 1 : 6, fontSize: 18 }}
                  />
                </Field>
                <button
                  type="button"
                  className="btn"
                  onClick={() => {
                    setUseRecovery((r) => !r);
                    setCode("");
                  }}
                >
                  {useRecovery
                    ? "Usar a aplicação autenticadora"
                    : "Perdi o telemóvel — usar código de recuperação"}
                </button>
              </>
            )}
            <ErrorBox error={error} />
            <button
              className="btn pri lg"
              disabled={busy || tenant.status !== "ACTIVE"}
              type="submit"
            >
              {busy ? "A validar…" : needsCode ? "Verificar" : "Entrar"}
            </button>
            <p className="small muted">
              Após 5 tentativas falhadas a conta fica bloqueada durante 15
              minutos.
            </p>
          </form>
        )}
      </div>
    </div>
  );
}

/** Seletor de empresa: diretório (quando o servidor o publica) e/ou código da empresa. */
function CompanyPicker({ directory }: { directory: boolean }) {
  const qc = useQueryClient();
  const list = useTenantDirectory(directory);
  const [code, setCode] = useState("");
  const [error, setError] = useState<unknown>(null);
  const [busy, setBusy] = useState(false);

  async function choose(c: string) {
    setBusy(true);
    setError(null);
    try {
      const t = await lookupTenant(c);
      storeTenant(t.code);
      await qc.invalidateQueries({ queryKey: ["tenant"] });
    } catch (e) {
      setError(e);
    } finally {
      setBusy(false);
    }
  }

  return (
    <div
      className="col tenant-picker"
      style={{ gap: 14, width: "min(420px, 100%)" }}
      aria-label="Escolher empresa"
      role="group"
    >
      <h1>Escolha a empresa</h1>
      <p className="sub">
        Cada empresa tem os seus dados, utilizadores e embarcações. A escolha
        fica memorizada neste navegador.
      </p>
      {directory && (
        <div className="col" style={{ gap: 8 }}>
          {list.isPending && <span className="spin" />}
          {list.data?.map((t) => (
            <button
              key={t.code}
              type="button"
              className="tenant-card btn"
              disabled={busy}
              onClick={() => choose(t.code)}
              aria-label={t.name}
            >
              <Logo src={t.logoUrl} size={36} alt="" />
              <span
                className="col"
                style={{ gap: 2, alignItems: "flex-start" }}
              >
                <b>{t.name}</b>
                <span className="small muted">{t.code}</span>
              </span>
            </button>
          ))}
        </div>
      )}
      <form
        className="col"
        style={{ gap: 10 }}
        onSubmit={(e) => {
          e.preventDefault();
          void choose(code);
        }}
      >
        <Field label="Código da empresa">
          <input
            className="input"
            value={code}
            autoCapitalize="none"
            autoComplete="organization"
            onChange={(e) => setCode(e.target.value)}
            required
            placeholder="ex.: hortomar"
          />
        </Field>
        <ErrorBox error={error} />
        <button
          className="btn pri"
          type="submit"
          disabled={busy || !code.trim()}
        >
          Continuar
        </button>
      </form>
    </div>
  );
}

/** PLTR-001: o 2.º fator tem de ser ativado antes de aceder ao sistema. */
export function TwoFactorSetup() {
  const { refresh, logout, me } = useSession();
  const [setup, setSetup] = useState<{
    sharedKey: string;
    authenticatorUri: string;
  } | null>(null);
  const [qr, setQr] = useState("");
  const [code, setCode] = useState("");
  const [codes, setCodes] = useState<string[] | null>(null);
  const [error, setError] = useState<unknown>(null);

  useEffect(() => {
    api
      .get<{ sharedKey: string; authenticatorUri: string }>("/auth/2fa")
      .then(async (s) => {
        setSetup(s);
        setQr(
          await QRCode.toDataURL(s.authenticatorUri, { margin: 1, width: 200 }),
        );
      }, setError);
  }, []);

  async function enable(e: FormEvent) {
    e.preventDefault();
    setError(null);
    try {
      setCodes(
        (
          await api.post<{ recoveryCodes: string[] }>("/auth/2fa/enable", {
            code,
          })
        ).recoveryCodes,
      );
    } catch (err) {
      setError(err);
    }
  }

  return (
    <div className="login-box" style={{ minHeight: "100vh" }}>
      <div
        className="card"
        style={{
          width: 560,
          display: "flex",
          flexDirection: "column",
          gap: 14,
        }}
      >
        <h1>Ativar verificação em dois passos</h1>
        {!codes && (
          <>
            <p className="sub">
              Olá {me?.displayName}. Por segurança, o HortoGest exige um 2.º
              fator. Leia o código QR com uma aplicação autenticadora (Microsoft
              Authenticator, Google Authenticator, Aegis…).
            </p>
            <div className="row" style={{ alignItems: "center" }}>
              {qr ? (
                <img
                  src={qr}
                  alt="Código QR para a aplicação autenticadora"
                  width={200}
                  height={200}
                />
              ) : (
                <span className="spin" />
              )}
              <div className="col" style={{ gap: 6 }}>
                <span className="small muted">
                  Ou introduza a chave manualmente:
                </span>
                <code
                  data-testid="shared-key"
                  style={{
                    fontSize: 15,
                    wordBreak: "break-all",
                    background: "var(--ocean-50)",
                    padding: 8,
                    borderRadius: 6,
                  }}
                >
                  {setup?.sharedKey}
                </code>
              </div>
            </div>
            <form onSubmit={enable} className="col" style={{ gap: 12 }}>
              <Field label="Código gerado pela aplicação">
                <input
                  className="input"
                  inputMode="numeric"
                  value={code}
                  onChange={(e) => setCode(e.target.value)}
                  required
                  style={{ letterSpacing: 6, fontSize: 18 }}
                />
              </Field>
              <ErrorBox error={error} />
              <div className="between">
                <button type="button" className="btn" onClick={() => logout()}>
                  Sair
                </button>
                <button className="btn pri" type="submit">
                  Ativar
                </button>
              </div>
            </form>
          </>
        )}
        {codes && (
          <>
            <div className="banner b">
              Verificação em dois passos ativa. Guarde estes códigos de
              recuperação num local seguro — cada um só pode ser usado uma vez.
            </div>
            <div
              className="grid g2"
              style={{ fontFamily: "monospace", fontSize: 15 }}
              data-testid="recovery-codes"
            >
              {codes.map((c) => (
                <span key={c}>{c}</span>
              ))}
            </div>
            <button className="btn pri" onClick={() => refresh()}>
              Continuar
            </button>
          </>
        )}
      </div>
    </div>
  );
}
