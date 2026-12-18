/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useCallback, useEffect, useState } from "react";
import {
  ActivityIndicator,
  AppState,
  ScrollView,
  Text,
  View,
} from "react-native";
import { SafeAreaProvider, SafeAreaView } from "react-native-safe-area-context";
import { StatusBar } from "expo-status-bar";
import type { SyncLogEntry, SyncReport } from "../../shared/core/store";
import type { JournalDoc } from "./core/pos";
import { LoginScreen, PendingScreen, PinScreen } from "./screens/Auth";
import {
  CashScreen,
  DocsScreen,
  ReceiptScreen,
  ReceiveScreen,
} from "./screens/Other";
import { SellScreen } from "./screens/Sell";
import { fmt } from "./screens/format";
import { createServices, type Services } from "./services";
import { Banner, Btn, C, Card, Chip, TabBar, s } from "./ui/kit";
import { Logo } from "./ui/Logo";

type Phase = "boot" | "login" | "pending" | "pin-set" | "locked" | "main";
type Tab = "sell" | "receive" | "cash" | "docs" | "sync";

export default function App() {
  const [svc, setSvc] = useState<Services | null>(null);
  const [phase, setPhase] = useState<Phase>("boot");
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    createServices().then(
      async (x) => {
        setSvc(x);
        const user = await x.session.user();
        setPhase(
          user && x.user && (await x.session.hasPin()) ? "locked" : "login",
        );
      },
      (e) => setError(String(e)),
    );
  }, []);

  const afterOnline = useCallback(
    async (state: "pending" | "ready") => {
      if (!svc) return;
      if (state === "pending") return setPhase("pending");
      await svc.pos.sync(svc.api);
      setPhase((await svc.session.hasPin()) ? "main" : "pin-set");
    },
    [svc],
  );
  const relogin = useCallback(async () => {
    await svc?.api.logout();
    await svc?.session.clear();
    await svc?.setUser(null);
    setPhase("login");
  }, [svc]);

  let content;
  if (error) content = <Banner kind="r" text={`Falha a iniciar: ${error}`} />;
  else if (!svc || phase === "boot")
    content = (
      <View style={{ flex: 1, alignItems: "center", justifyContent: "center" }}>
        <ActivityIndicator size="large" color={C.ocean700} />
      </View>
    );
  else if (phase === "login")
    content = <LoginScreen svc={svc} onDone={afterOnline} />;
  else if (phase === "pending")
    content = (
      <PendingScreen
        svc={svc}
        onReady={() => afterOnline("ready")}
        onLogout={relogin}
      />
    );
  else if (phase === "pin-set")
    content = (
      <PinScreen
        svc={svc}
        mode="set"
        onDone={() => setPhase("main")}
        onRelogin={relogin}
      />
    );
  else if (phase === "locked")
    content = (
      <PinScreen
        svc={svc}
        mode="unlock"
        onDone={() => setPhase("main")}
        onRelogin={relogin}
      />
    );
  else
    content = (
      <Main svc={svc} onLock={() => setPhase("locked")} onLogout={relogin} />
    );

  return (
    <SafeAreaProvider>
      <StatusBar style="light" />
      <SafeAreaView
        style={[s.screen, { backgroundColor: C.ocean900 }]}
        edges={["top", "bottom"]}
      >
        <View style={s.screen}>{content}</View>
      </SafeAreaView>
    </SafeAreaProvider>
  );
}

/** Aplicação principal: cabeçalho (rede, pendentes), separadores inferiores e talão após emitir. */
function Main({
  svc,
  onLock,
  onLogout,
}: {
  svc: Services;
  onLock: () => void;
  onLogout: () => void;
}) {
  const [tab, setTab] = useState<Tab>("sell");
  const [online, setOnline] = useState(false);
  const [pending, setPending] = useState(0);
  const [syncing, setSyncing] = useState(false);
  const [last, setLast] = useState<SyncReport | null>(null);
  const [receipt, setReceipt] = useState<JournalDoc | null>(null);
  const [hasRef, setHasRef] = useState(false);
  const [cashOpen, setCashOpen] = useState(false);

  const refresh = useCallback(async () => {
    setPending(await svc.store.pendingCount());
    setHasRef(!!(await svc.pos.load()));
    setCashOpen(!!(await svc.pos.currentCash()));
  }, [svc]);
  const sync = useCallback(async () => {
    const on = await svc.online();
    setOnline(on);
    if (!on) return;
    setSyncing(true);
    try {
      setLast(await svc.pos.sync(svc.api));
    } finally {
      setSyncing(false);
      refresh();
    }
  }, [svc, refresh]);

  useEffect(() => {
    refresh();
    sync();
    const unsub = svc.store.subscribe(refresh);
    const timer = setInterval(sync, 60_000);
    let bg = 0;
    const sub = AppState.addEventListener("change", (st) => {
      if (st === "background") bg = Date.now();
      if (st === "active") {
        if (bg && Date.now() - bg > 10 * 60_000) onLock();
        else sync();
      }
    });
    return () => {
      unsub();
      clearInterval(timer);
      sub.remove();
    };
  }, [svc, refresh, sync, onLock]);

  // após emitir: tenta enviar já (com rede o talão sai com a assinatura do servidor) e mostra o talão
  const issued = useCallback(
    async (d: JournalDoc) => {
      if (await svc.online()) {
        setSyncing(true);
        try {
          setLast(await svc.pos.sync(svc.api));
        } finally {
          setSyncing(false);
        }
      }
      setReceipt((await svc.pos.doc(d.uid)) ?? d);
      refresh();
    },
    [svc, refresh],
  );

  const body = !hasRef ? (
    <View style={s.body}>
      <Banner
        kind="a"
        text="Ainda sem dados do servidor (preços, lotes, séries). Ligue-se à rede e sincronize."
      />
      <Btn kind="pri" title="Sincronizar" busy={syncing} onPress={sync} />
    </View>
  ) : receipt ? (
    <ReceiptScreen svc={svc} doc={receipt} onClose={() => setReceipt(null)} />
  ) : tab === "sell" ? (
    cashOpen ? (
      <SellScreen svc={svc} online={online} onIssued={issued} />
    ) : (
      <View style={s.body}>
        <Banner kind="b" text="Abra a caixa para começar a vender." />
        <Btn
          kind="pri"
          title="Ir para a caixa"
          onPress={() => setTab("cash")}
        />
      </View>
    )
  ) : tab === "receive" ? (
    <ReceiveScreen svc={svc} online={online} onIssued={issued} />
  ) : tab === "cash" ? (
    <CashScreen svc={svc} />
  ) : tab === "docs" ? (
    <DocsScreen svc={svc} onOpen={setReceipt} />
  ) : (
    <SyncScreen svc={svc} last={last} onLogout={onLogout} />
  );
  return (
    <View style={s.screen}>
      <View style={s.head}>
        <Logo
          tenant={svc.tenant}
          absolute={(p) => svc.api.absolute(p)}
          size={28}
        />
        <Text style={s.headT}>POS</Text>
        <Text
          style={{ color: "#CFE3EC", fontSize: 12, flex: 1 }}
          numberOfLines={1}
        >
          {svc.user?.name}
        </Text>
        <Chip kind={online ? "g" : "a"} text={online ? "Rede" : "Sem rede"} />
        {pending > 0 && <Chip kind="a" text={`${pending} ↑`} />}
        <Btn title="🔒" onPress={onLock} />
      </View>
      <View style={{ flex: 1 }}>{body}</View>
      <TabBar
        value={tab}
        onChange={(t) => {
          setReceipt(null);
          setTab(t);
        }}
        tabs={[
          ["sell", "⚖", "Vender"],
          ["receive", "⇩", "Receber"],
          ["cash", "▤", "Caixa"],
          ["docs", "≡", "Documentos"],
          ["sync", "⟳", "Sinc."],
        ]}
      />
    </View>
  );
}

function SyncScreen({
  svc,
  last,
  onLogout,
}: {
  svc: Services;
  last: SyncReport | null;
  onLogout: () => void;
}) {
  const [log, setLog] = useState<SyncLogEntry[]>([]);
  const [lastAt, setLastAt] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [rep, setRep] = useState(last);
  useEffect(() => {
    svc.store.syncLog().then(setLog);
    svc.store.getMeta("lastSyncAt").then(setLastAt);
    svc.store.markLogSeen();
  }, [svc, rep]);
  return (
    <ScrollView contentContainerStyle={s.body}>
      <Card title="Sincronização">
        <Text style={s.text}>Última: {lastAt ? fmt(lastAt) : "nunca"}</Text>
        {rep && (
          <Text style={s.small}>
            Enviados {rep.pushed} · aceites {rep.applied} · recusados{" "}
            {rep.rejected} · recebidos {rep.pulled}
            {rep.offline ? " · sem rede" : ""}
            {rep.error ? ` · ${rep.error}` : ""}
          </Text>
        )}
        <Btn
          kind="pri"
          busy={busy}
          title="Sincronizar agora"
          onPress={async () => {
            setBusy(true);
            try {
              setRep(await svc.pos.sync(svc.api));
            } finally {
              setBusy(false);
            }
          }}
        />
      </Card>
      <Card title="Recusados pelo servidor">
        {log.length === 0 && <Text style={s.small}>Sem ocorrências.</Text>}
        {log.map((l) => (
          <View key={l.id} style={{ gap: 2 }}>
            <Text style={s.text}>
              {l.tbl} · {fmt(l.at)}
            </Text>
            {l.detail.violations.map((v, i) => (
              <Text key={i} style={s.small}>
                {v.ruleId}: {v.message}
              </Text>
            ))}
          </View>
        ))}
      </Card>
      <Card title="Dispositivo">
        <Text style={s.mono}>{svc.deviceId}</Text>
        <Text style={s.small}>
          {svc.tenant?.name ?? "—"} · {svc.apiUrl} · impressora:{" "}
          {svc.printer.name}
        </Text>
        <Btn kind="danger" title="Terminar sessão" onPress={onLogout} />
      </Card>
    </ScrollView>
  );
}
