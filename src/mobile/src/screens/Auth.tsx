/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useEffect, useState } from "react";
import { Pressable, ScrollView, Text, View } from "react-native";
import { ApiError, OfflineError, type TenantInfo } from "../core/api";
import type { Services } from "../services";
import { Logo } from "../ui/Logo";
import { Banner, Btn, C, Card, Field, s, useCompact } from "../ui/kit";

const appVersion = "1.0.0";

/** Login online (palavra-passe + 2FA) e registo do dispositivo (PLT-RF-001, PLT-RF-003).
 *  A empresa escolhe-se numa lista (GET /tenant/directory); o servidor vem da configuração da app (services.ts). */
export function LoginScreen({
  svc,
  onDone,
}: {
  svc: Services;
  onDone: (state: "pending" | "ready") => void;
}) {
  const [companies, setCompanies] = useState<TenantInfo[] | null>(null);
  const [listErr, setListErr] = useState<string | null>(null);
  const [company, setCompany] = useState(svc.tenant?.code ?? "");
  const [tenant, setTenant] = useState(svc.tenant);
  const [user, setUser] = useState("");
  const [pass, setPass] = useState("");
  const [code, setCode] = useState("");
  const [needCode, setNeedCode] = useState(false);
  const [busy, setBusy] = useState(false);
  const [err, setErr] = useState<string | null>(null);
  const compact = useCompact();

  async function loadCompanies() {
    setListErr(null);
    try {
      const list = await svc.api.tenantDirectory();
      setCompanies(list);
      if (!company && list.length === 1) setCompany(list[0].code);
    } catch (e) {
      setCompanies([]);
      setListErr(
        e instanceof OfflineError
          ? offlineHelp(svc.apiUrl, e)
          : e instanceof ApiError && e.status === 404
            ? "A lista de empresas está desligada no servidor (HortoGest:Tenancy:PublicDirectory)."
            : (e as Error).message,
      );
    }
  }
  useEffect(() => {
    loadCompanies();
  }, []); // eslint-disable-line react-hooks/exhaustive-deps

  async function submit() {
    setBusy(true);
    setErr(null);
    try {
      // multi-empresa (PLT-RF-013): valida o código e, se mudou, limpa os dados locais da empresa anterior
      if (company.trim().toLowerCase() !== svc.tenant?.code)
        setTenant(await svc.setTenant(company));
      await svc.api.login(
        user.trim(),
        pass,
        needCode ? code.trim() : undefined,
      );
      const me = await svc.api.me();
      if (!me.twoFactorEnabled) {
        setErr(
          "Ative primeiro a verificação em dois passos no backoffice web (PLTR-001).",
        );
        await svc.api.logout();
        return;
      }
      if (
        !me.roles.some((r) =>
          ["MASTER", "FLEET_MANAGER", "MANAGEMENT"].includes(r),
        )
      ) {
        setErr("Esta aplicação é para mestres e gestores de frota.");
        await svc.api.logout();
        return;
      }
      await svc.session.markOnlineAuth(me.username, me.displayName);
      const d = await svc.api.registerDevice({
        name: `Tablet ${me.displayName}`,
        deviceType: "TABLET",
        appVersion,
      });
      onDone(d.status === "ACTIVE" && d.assignedVesselId ? "ready" : "pending");
    } catch (e) {
      if (e instanceof ApiError && e.detail === "RequiresTwoFactor") {
        if (needCode) setErr("Código inválido.");
        setNeedCode(true);
      } else if (e instanceof ApiError) setErr(e.message);
      else if (e instanceof Error && !(e instanceof OfflineError))
        setErr(e.message);
      else if (e instanceof OfflineError) setErr(offlineHelp(svc.apiUrl, e));
      else setErr(String(e));
    } finally {
      setBusy(false);
    }
  }

  return (
    <View style={[s.screen, { flexDirection: compact ? "column" : "row" }]}>
      <View
        style={
          compact
            ? {
                backgroundColor: C.ocean900,
                paddingHorizontal: 20,
                paddingVertical: 18,
              }
            : {
                flex: 1,
                backgroundColor: C.ocean900,
                padding: 40,
                justifyContent: "center",
              }
        }
      >
        <View style={{ flexDirection: "row", alignItems: "center", gap: 12 }}>
          <Logo
            tenant={tenant}
            absolute={(p) => svc.api.absolute(p)}
            size={compact ? 34 : 44}
          />
          <Text
            style={{
              color: "#fff",
              fontSize: compact ? 22 : 30,
              fontWeight: "800",
            }}
          >
            HortoGest Bordo
          </Text>
        </View>
        <Text
          style={{
            color: "#CFE3EC",
            fontSize: compact ? 14 : 17,
            marginTop: compact ? 4 : 12,
          }}
        >
          Registo da pesca a bordo — funciona sem rede e sincroniza quando
          houver ligação.
        </Text>
      </View>
      <ScrollView
        style={{ flex: 1 }}
        contentContainerStyle={{ padding: compact ? 18 : 40, gap: 16 }}
        keyboardShouldPersistTaps="handled"
      >
        <Text style={s.h1}>Iniciar sessão</Text>
        {!needCode ? (
          <>
            <CompanyPicker
              svc={svc}
              companies={companies}
              value={company}
              onChange={(c) => {
                setCompany(c.code);
                setTenant(c);
              }}
            />
            {listErr && (
              <>
                <Banner kind="a" text={listErr} />
                <Btn title="Tentar de novo" onPress={loadCompanies} />
              </>
            )}
            <Field
              label="Utilizador"
              autoCapitalize="none"
              value={user}
              onChangeText={setUser}
            />
            <Field
              label="Palavra-passe"
              secureTextEntry
              value={pass}
              onChangeText={setPass}
            />
          </>
        ) : (
          <Field
            label="Código de verificação (6 dígitos)"
            keyboardType="number-pad"
            value={code}
            onChangeText={setCode}
            maxLength={8}
            autoFocus
          />
        )}
        {err && <Banner kind="r" text={err} />}
        <Btn
          big
          kind="pri"
          title={needCode ? "Verificar" : "Entrar"}
          busy={busy}
          onPress={submit}
          disabled={!user || !pass || !company.trim()}
        />
        <Text style={s.small}>
          Dispositivo {svc.deviceId} · {svc.apiUrl}
        </Text>
      </ScrollView>
    </View>
  );
}

/** Lista das empresas ativas para escolher com um toque (sem escrever o código). */
function CompanyPicker({
  svc,
  companies,
  value,
  onChange,
}: {
  svc: Services;
  companies: TenantInfo[] | null;
  value: string;
  onChange: (c: TenantInfo) => void;
}) {
  return (
    <View style={{ gap: 8 }}>
      <Text style={s.label}>Empresa</Text>
      {companies === null ? (
        <Text style={s.small}>A carregar empresas…</Text>
      ) : companies.length === 0 ? null : (
        companies.map((c) => {
          const on = c.code === value;
          return (
            <Pressable
              key={c.code}
              onPress={() => onChange(c)}
              accessibilityRole="radio"
              accessibilityState={{ selected: on }}
              style={{
                flexDirection: "row",
                alignItems: "center",
                gap: 12,
                padding: 12,
                minHeight: 56,
                borderRadius: 10,
                borderWidth: on ? 2 : 1,
                borderColor: on ? C.ocean900 : "#C9D4DC",
                backgroundColor: on ? "#E6F0F5" : "#fff",
              }}
            >
              <Logo
                tenant={c}
                absolute={(p) => svc.api.absolute(p)}
                size={32}
              />
              <Text
                style={[s.text, { flex: 1, fontWeight: on ? "700" : "400" }]}
              >
                {c.name}
              </Text>
              {c.status !== "ACTIVE" && <Text style={s.small}>suspensa</Text>}
            </Pressable>
          );
        })
      )}
    </View>
  );
}

/** Aguarda aprovação e atribuição de embarcação pelo administrador (PLTR-003). */
export function PendingScreen({
  svc,
  onReady,
  onLogout,
}: {
  svc: Services;
  onReady: () => void;
  onLogout: () => void;
}) {
  const [status, setStatus] = useState("PENDING");
  useEffect(() => {
    let alive = true;
    const tick = async () => {
      try {
        const d = await svc.api.deviceStatus();
        if (!alive) return;
        setStatus(d.status);
        if (d.status === "ACTIVE" && d.assignedVesselId) onReady();
      } catch {
        /* sem rede: tenta de novo */
      }
    };
    tick();
    const t = setInterval(tick, 15_000);
    return () => {
      alive = false;
      clearInterval(t);
    };
  }, [svc, onReady]);
  return (
    <View
      style={[
        s.screen,
        {
          alignItems: "center",
          justifyContent: "center",
          padding: 20,
          gap: 16,
        },
      ]}
    >
      <Text style={s.h1}>
        {status === "BLOCKED"
          ? "Dispositivo bloqueado"
          : "A aguardar aprovação"}
      </Text>
      <Text style={[s.text, { textAlign: "center", maxWidth: 560 }]}>
        {status === "BLOCKED"
          ? "Este dispositivo foi bloqueado pelo administrador e não pode sincronizar."
          : "Peça ao administrador para aprovar este dispositivo e atribuí-lo a uma embarcação em Administração › Dispositivos."}
      </Text>
      <Card>
        <Text style={[s.text, { fontFamily: "monospace" }]}>
          {svc.deviceId}
        </Text>
      </Card>
      <Btn title="Terminar sessão" onPress={onLogout} />
    </View>
  );
}

/** Definição e uso do PIN para a sessão offline (PLTR-002). */
export function PinScreen({
  svc,
  mode,
  onDone,
  onRelogin,
}: {
  svc: Services;
  mode: "set" | "unlock";
  onDone: () => void;
  onRelogin: () => void;
}) {
  const [pin, setPin] = useState("");
  const [pin2, setPin2] = useState("");
  const [err, setErr] = useState<string | null>(null);
  const [name, setName] = useState("");
  useEffect(() => {
    svc.session.user().then((u) => setName(u?.displayName ?? ""));
  }, [svc]);

  async function go() {
    setErr(null);
    if (mode === "set") {
      if (pin !== pin2) return setErr("Os PIN não coincidem.");
      try {
        await svc.session.setPin(pin);
        onDone();
      } catch (e) {
        setErr((e as Error).message);
      }
      return;
    }
    const hours =
      Number(
        (await svc.store.reference<Record<string, string>>("parameters"))
          ?.PLT_OFFLINE_SESSION_HOURS ?? 72,
      ) || 72;
    const r = await svc.session.unlock(pin, hours);
    if (r === "OK") onDone();
    else if (r === "WRONG_PIN") {
      setErr("PIN errado.");
      setPin("");
    } else {
      setErr(
        r === "EXPIRED"
          ? `Passaram mais de ${hours} h sem autenticação online: inicie sessão com rede.`
          : "PIN bloqueado: inicie sessão com rede.",
      );
      setTimeout(onRelogin, 2500);
    }
  }

  return (
    <ScrollView
      style={s.screen}
      contentContainerStyle={{
        flexGrow: 1,
        alignItems: "center",
        justifyContent: "center",
        padding: 16,
      }}
      keyboardShouldPersistTaps="handled"
    >
      <Card style={{ width: "100%", maxWidth: 460 }}>
        <Text style={s.h1}>
          {mode === "set" ? "Definir PIN de bordo" : `Olá, ${name}`}
        </Text>
        <Text style={s.small}>
          {mode === "set"
            ? "O PIN desbloqueia a aplicação sem rede durante a viagem."
            : "Introduza o PIN para continuar."}
        </Text>
        <Field
          label="PIN"
          keyboardType="number-pad"
          secureTextEntry
          maxLength={8}
          value={pin}
          onChangeText={setPin}
          autoFocus
        />
        {mode === "set" && (
          <Field
            label="Repetir PIN"
            keyboardType="number-pad"
            secureTextEntry
            maxLength={8}
            value={pin2}
            onChangeText={setPin2}
          />
        )}
        {err && <Banner kind="r" text={err} />}
        <Btn
          big
          kind="pri"
          title={mode === "set" ? "Guardar PIN" : "Desbloquear"}
          onPress={go}
          disabled={pin.length < 4}
        />
        {mode === "unlock" && (
          <Btn title="Entrar com outro utilizador" onPress={onRelogin} />
        )}
      </Card>
    </ScrollView>
  );
}

/** Mensagem de diagnóstico quando o servidor não responde: mostra o endereço usado e a causa técnica. */
function offlineHelp(url: string, e: OfflineError) {
  const cause =
    e.cause instanceof Error ? e.cause.message : String(e.cause ?? "");
  const cfg =
    " O endereço configura-se em EXPO_PUBLIC_API_URL (no build) ou em expo.extra.apiUrl do app.json.";
  const tips = /localhost|127\.0\.0\.1/.test(url)
    ? 'No tablet, "localhost" é o próprio tablet: configure o IP do computador (ex.: http://192.168.1.10:5080) ou http://10.0.2.2:5080 no emulador.' +
      cfg
    : /^https:/.test(url) && !/hortomar\.ao/.test(url)
      ? "O servidor de desenvolvimento usa http://, não https://." + cfg
      : /hortomar\.ao/.test(url)
        ? "Este é o endereço de produção; em testes configure o endereço do seu computador (ex.: http://192.168.1.10:5080)." +
          cfg
        : "Confirme que a API está a correr com --urls http://0.0.0.0:5080, que a firewall permite a porta 5080 e que o telemóvel está na mesma rede Wi-Fi. Teste abrindo " +
          url +
          "/health no browser do telemóvel.";
  return `Sem ligação a ${url}${cause ? ` (${cause})` : ""}. ${tips}`;
}
