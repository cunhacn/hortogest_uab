/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useCallback, useEffect, useRef, useState } from "react";
import { ActivityIndicator, AppState, ScrollView, Text, View } from "react-native";
import { SafeAreaProvider, SafeAreaView } from "react-native-safe-area-context";
import { StatusBar } from "expo-status-bar";
import type { SyncLogEntry, Row, SyncReport } from "./core/store";
import { LoginScreen, PendingScreen, PinScreen } from "./screens/Auth";
import { fmt } from "./screens/format";
import { HomeScreen } from "./screens/Home";
import { TripScreen } from "./screens/Trip";
import { createServices, type Services } from "./services";
import { Banner, Btn, C, Card, Chip, s, useCompact } from "./ui/kit";
import { Logo } from "./ui/Logo";

type Phase = "boot" | "login" | "pending" | "pin-set" | "locked" | "main";
type View_ = { name: "home" } | { name: "trip"; uid: string } | { name: "sync" };

export default function App() {
  const [svc, setSvc] = useState<Services | null>(null);
  const [phase, setPhase] = useState<Phase>("boot");
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    createServices().then(async (x) => {
      setSvc(x);
      const user = await x.session.user();
      setPhase(user && (await x.session.hasPin()) ? "locked" : "login");
    }, (e) => setError(String(e)));
  }, []);

  const afterOnline = useCallback(async (state: "pending" | "ready") => {
    if (!svc) return;
    if (state === "pending") return setPhase("pending");
    await svc.store.refreshReference(svc.api).catch(() => undefined);
    await svc.store.sync(svc.api);
    setPhase((await svc.session.hasPin()) ? "main" : "pin-set");
  }, [svc]);

  const relogin = useCallback(async () => { await svc?.api.logout(); await svc?.session.clear(); setPhase("login"); }, [svc]);

  let content;
  if (error) content = <Banner kind="r" text={`Falha a iniciar: ${error}`} />;
  else if (!svc || phase === "boot") content = <View style={{ flex: 1, alignItems: "center", justifyContent: "center" }}><ActivityIndicator size="large" color={C.ocean700} /></View>;
  else if (phase === "login") content = <LoginScreen svc={svc} onDone={afterOnline} />;
  else if (phase === "pending") content = <PendingScreen svc={svc} onReady={() => afterOnline("ready")} onLogout={relogin} />;
  else if (phase === "pin-set") content = <PinScreen svc={svc} mode="set" onDone={() => setPhase("main")} onRelogin={relogin} />;
  else if (phase === "locked") content = <PinScreen svc={svc} mode="unlock" onDone={() => setPhase("main")} onRelogin={relogin} />;
  else content = <Main svc={svc} onLock={() => setPhase("locked")} onLogout={relogin} />;

  return (
    <SafeAreaProvider>
      <StatusBar style="light" />
      <SafeAreaView style={[s.screen, { backgroundColor: C.ocean900 }]} edges={["top", "left", "right", "bottom"]}>
        <View style={s.screen}>{content}</View>
      </SafeAreaView>
    </SafeAreaProvider>
  );
}

/** Aplicação principal: cabeçalho com estado da sincronização, lista de pescas, ecrã da pesca, registo de sincronização. */
function Main({ svc, onLock, onLogout }: { svc: Services; onLock: () => void; onLogout: () => void }) {
  const [view, setView] = useState<View_>({ name: "home" });
  const [fishing, setFishing] = useState<Row[]>([]);
  const [vessel, setVessel] = useState("");
  const [pending, setPending] = useState(0);
  const [lastSync, setLastSync] = useState<string | null>(null);
  const [online, setOnline] = useState(false);
  const [syncing, setSyncing] = useState(false);
  const [last, setLast] = useState<SyncReport | null>(null);
  const [unseen, setUnseen] = useState(0);
  const lastPos = useRef(0);
  const compact = useCompact();

  const refresh = useCallback(async () => {
    setFishing(await svc.onboard.fishingList());
    setVessel((await svc.onboard.ref()).vessel?.name ?? "");
    setPending(await svc.store.pendingCount());
    setLastSync(await svc.store.getMeta("lastSyncAt"));
    setUnseen((await svc.store.syncLog(true)).length);
  }, [svc]);

  const sync = useCallback(async () => {
    const isOnline = await svc.online();
    setOnline(isOnline);
    if (!isOnline) return;
    setSyncing(true);
    try { setLast(await svc.store.sync(svc.api)); } finally { setSyncing(false); refresh(); }
  }, [svc, refresh]);

  // sincronização periódica, posição GPS durante a pesca e bloqueio após inatividade em segundo plano
  useEffect(() => {
    refresh();
    sync();
    const unsub = svc.store.subscribe(refresh);
    const timer = setInterval(async () => {
      await sync();
      const current = (await svc.onboard.fishingList()).find((f) => f.fis_status === "IN_PROGRESS");
      const every = (await svc.onboard.positionIntervalMinutes()) * 60_000;
      if (current && Date.now() - lastPos.current >= every) {
        const p = await svc.position();
        if (p) { await svc.onboard.recordPosition({ ...p, fisUid: String(current.fis_uid) }); lastPos.current = Date.now(); }
      }
    }, 60_000);
    let backgroundAt = 0;
    const sub = AppState.addEventListener("change", (st) => {
      if (st === "background") backgroundAt = Date.now();
      if (st === "active") { if (backgroundAt && Date.now() - backgroundAt > 10 * 60_000) onLock(); else sync(); }
    });
    return () => { unsub(); clearInterval(timer); sub.remove(); };
  }, [svc, refresh, sync, onLock]);

  return (
    <View style={s.screen}>
      {compact ? (
        <View style={[s.head, { flexDirection: "column", alignItems: "stretch", gap: 8, paddingHorizontal: 12, paddingVertical: 10 }]}>
          <View style={{ flexDirection: "row", alignItems: "center", gap: 10 }}>
            {view.name !== "home" && <Btn title="‹" onPress={() => setView({ name: "home" })} style={{ paddingHorizontal: 14 }} />}
            <Logo tenant={svc.tenant} absolute={(p) => svc.api.absolute(p)} size={28} />
            <Text style={[s.headT, { flex: 1, fontSize: 18 }]} numberOfLines={1}>{vessel || "HortoGest Bordo"}</Text>
            <Chip kind={online ? "g" : "a"} text={online ? "Com rede" : "Sem rede"} />
          </View>
          <Text style={{ color: "#CFE3EC", fontSize: 12 }}>{pending ? `${pending} por enviar` : "Tudo enviado"} · {lastSync ? `sinc. ${fmt(lastSync)}` : "nunca sincronizado"}</Text>
          <View style={{ flexDirection: "row", gap: 8 }}>
            <Btn title={syncing ? "A sincronizar…" : "Sincronizar"} busy={syncing} onPress={sync} style={{ flex: 1 }} />
            <Btn title={`Registo${unseen ? ` (${unseen})` : ""}`} kind={unseen ? "warn" : "default"} onPress={() => setView({ name: "sync" })} style={{ flex: 1 }} />
            <Btn title="Bloquear" onPress={onLock} style={{ flex: 1 }} />
          </View>
        </View>
      ) : (
        <View style={s.head}>
          {view.name !== "home" && <Btn title="‹ Pescas" onPress={() => setView({ name: "home" })} />}
          <Logo tenant={svc.tenant} absolute={(p) => svc.api.absolute(p)} size={30} />
          <Text style={s.headT}>{vessel || "HortoGest Bordo"}</Text>
          <View style={{ flex: 1 }} />
          <Chip kind={online ? "g" : "a"} text={online ? "Com rede" : "Sem rede"} />
          <Text style={{ color: "#CFE3EC", fontSize: 13 }}>{pending ? `${pending} por enviar` : "Tudo enviado"} · {lastSync ? `sinc. ${fmt(lastSync)}` : "nunca sincronizado"}</Text>
          <Btn title={syncing ? "A sincronizar…" : "Sincronizar"} busy={syncing} onPress={sync} />
          <Btn title={`Registo${unseen ? ` (${unseen})` : ""}`} kind={unseen ? "warn" : "default"} onPress={() => setView({ name: "sync" })} />
          <Btn title="Bloquear" onPress={onLock} />
        </View>
      )}
      {!online && <View style={{ backgroundColor: C.amber100, paddingHorizontal: 18, paddingVertical: 8 }}><Text style={{ color: "#7A5600", fontWeight: "600" }}>Sem rede — os registos ficam guardados no dispositivo e são enviados quando houver ligação.</Text></View>}
      {view.name === "home" && <HomeScreen fishing={fishing} rejected={unseen} onOpen={(uid) => setView({ name: "trip", uid })} />}
      {view.name === "trip" && <TripScreen svc={svc} uid={view.uid} onChanged={() => { refresh(); sync(); }} />}
      {view.name === "sync" && <SyncLogScreen svc={svc} last={last} onLogout={onLogout} />}
    </View>
  );
}

function SyncLogScreen({ svc, last, onLogout }: { svc: Services; last: SyncReport | null; onLogout: () => void }) {
  const [log, setLog] = useState<SyncLogEntry[]>([]);
  useEffect(() => { svc.store.syncLog().then(setLog); svc.store.markLogSeen(); }, [svc]);
  return (
    <ScrollView contentContainerStyle={s.body}>
      {last && <Card title="Última sincronização"><Text style={s.text}>Enviados {last.pushed} · aplicados {last.applied} · conflitos {last.conflicts} · recusados {last.rejected} · recebidos {last.pulled}{last.error ? ` · erro: ${last.error}` : ""}</Text></Card>}
      <Card title="Registos recusados ou em conflito (PLTR-005)">
        {log.length === 0 && <Text style={s.small}>Sem ocorrências.</Text>}
        {log.map((l) => (
          <View key={l.id} style={{ gap: 4, borderBottomColor: "#EEF1F4", borderBottomWidth: 1, paddingBottom: 8 }}>
            <View style={s.row}><Chip kind={l.status === "REJECTED" ? "r" : "a"} text={l.status === "REJECTED" ? "Recusado" : "Conflito"} /><Text style={s.text}>{l.tbl} · {fmt(l.at)}</Text></View>
            {l.detail.violations.map((v, i) => <Text key={i} style={s.text}>{v.ruleId}: {v.message}</Text>)}
            {l.detail.conflicts.length > 0 && <Text style={s.small}>Prevaleceu o valor do escritório em: {l.detail.conflicts.join(", ")}</Text>}
          </View>
        ))}
      </Card>
      <Card title="Dispositivo"><Text style={s.small}>{svc.tenant?.name ?? "—"} · {svc.deviceId} · {svc.apiUrl}</Text><Btn kind="danger" title="Terminar sessão" onPress={onLogout} /></Card>
    </ScrollView>
  );
}
