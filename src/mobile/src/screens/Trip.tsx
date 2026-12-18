/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useCallback, useEffect, useState } from "react";
import { Pressable, ScrollView, Text, View } from "react-native";
import { RulesError, type Reference } from "../core/onboard";
import type { RuleViolation } from "../core/rules";
import type { Row } from "../core/store";
import type { Services } from "../services";
import {
  Banner,
  Btn,
  C,
  Card,
  Chip,
  Choice,
  Field,
  Toggle,
  s,
} from "../ui/kit";
import { fmt, fmtN, num, STATUS } from "./format";

type Tab = "lances" | "tripulacao" | "leituras" | "ocorrencia" | "fim";

/** Ecrã da pesca a bordo: início (presenças), lances, leituras, ocorrências e finalização. */
export function TripScreen({
  svc,
  uid,
  onChanged,
}: {
  svc: Services;
  uid: string;
  onChanged: () => void;
}) {
  const [f, setF] = useState<Row | null>(null);
  const [ref, setRef] = useState<Reference | null>(null);
  const [crew, setCrew] = useState<Row[]>([]);
  const [ops, setOps] = useState<Row[]>([]);
  const [details, setDetails] = useState<Row[]>([]);
  const [tab, setTab] = useState<Tab>("lances");
  const load = useCallback(async () => {
    setF(await svc.store.get("FISHING", uid));
    setRef(await svc.onboard.ref());
    setCrew(await svc.onboard.crew(uid));
    setOps(await svc.onboard.operations(uid));
    setDetails(await svc.onboard.details(uid));
  }, [svc, uid]);
  useEffect(() => {
    load();
    return svc.store.subscribe(load);
  }, [svc, load]);
  if (!f || !ref) return null;
  const st = STATUS[String(f.fis_status)];
  const done = () => {
    load();
    onChanged();
  };

  return (
    <ScrollView contentContainerStyle={s.body}>
      <View style={[s.row, { alignItems: "center" }]}>
        <Text style={s.h1}>{String(f.fis_code)}</Text>
        <Chip kind={st?.chip} text={st?.label ?? String(f.fis_status)} />
        {f.fis_risk_level === "RED" && (
          <Chip kind="r" text="Risco meteorológico vermelho" />
        )}
      </View>
      <Text style={s.small}>
        Planeada {fmt(f.fis_planned_departure_at)} →{" "}
        {fmt(f.fis_planned_return_at)}
        {f.fis_actual_departure_at
          ? ` · partiu ${fmt(f.fis_actual_departure_at)}`
          : ""}
        {f.fis_actual_return_at
          ? ` · regressou ${fmt(f.fis_actual_return_at)}`
          : ""}
      </Text>
      {f.fis_status === "PLANNED" && (
        <StartPanel svc={svc} f={f} crew={crew} ref={ref} onDone={done} />
      )}
      {f.fis_status === "PENDING" && (
        <Banner
          kind="a"
          text={String(
            f.fis_pending_reason ??
              "Pesca pendente: a embarcação não está disponível (FPL-005).",
          )}
        />
      )}
      {f.fis_status === "IN_PROGRESS" && (
        <>
          <Choice<Tab>
            label=""
            value={tab}
            onChange={setTab}
            options={[
              { value: "lances", label: `Lances (${ops.length})` },
              {
                value: "tripulacao",
                label: `Tripulação (${crew.filter((c) => c.fsc_present === true).length})`,
              },
              { value: "leituras", label: "Leituras" },
              { value: "ocorrencia", label: "Avaria / incidente" },
              { value: "fim", label: "Finalizar pesca" },
            ]}
          />
          {tab === "lances" && (
            <HaulPanel svc={svc} f={f} ref={ref} ops={ops} onDone={done} />
          )}
          {tab === "tripulacao" && <CrewList crew={crew} ref={ref} />}
          {tab === "leituras" && (
            <ReadingPanel svc={svc} f={f} details={details} onDone={done} />
          )}
          {tab === "ocorrencia" && (
            <EventPanel svc={svc} f={f} ref={ref} onDone={done} />
          )}
          {tab === "fim" && (
            <FinishPanel svc={svc} f={f} ref={ref} onDone={done} />
          )}
        </>
      )}
      {(f.fis_status === "COMPLETED" || f.fis_status === "CANCELLED") && (
        <>
          <Summary ops={ops} details={details} crew={crew} />
          <CrewList crew={crew} ref={ref} />
        </>
      )}
      {f.fis_status === "PENDING" && <CrewList crew={crew} ref={ref} />}
    </ScrollView>
  );
}

function Violations({ v }: { v: RuleViolation[] }) {
  if (!v.length) return null;
  return (
    <View style={{ gap: 6 }}>
      {v.map((x, i) => (
        <Banner key={i} kind="r" text={`${x.ruleId} · ${x.message}`} />
      ))}
    </View>
  );
}
const errOf = (e: unknown): RuleViolation[] =>
  e instanceof RulesError
    ? e.violations
    : [{ ruleId: "ERRO", message: e instanceof Error ? e.message : String(e) }];

// ---------------------------------------------------------------------------------- início
function StartPanel({
  svc,
  f,
  crew,
  ref,
  onDone,
}: {
  svc: Services;
  f: Row;
  crew: Row[];
  ref: Reference;
  onDone: () => void;
}) {
  const [pres, setPres] = useState<Record<number, boolean | null>>(() =>
    Object.fromEntries(
      crew.map((c) => [
        Number(c.fsc_emp_id),
        (c.fsc_present as boolean | null) ?? null,
      ]),
    ),
  );
  const [fuel, setFuel] = useState("");
  const [hours, setHours] = useState("");
  const [auth, setAuth] = useState("");
  const [v, setV] = useState<RuleViolation[]>([]);
  const [crewErr, setCrewErr] = useState<RuleViolation[]>([]);
  const [adding, setAdding] = useState(false);
  const [q, setQ] = useState("");
  const names = new Map(ref.employees.map((e) => [e.id, e]));
  const cats = new Map(ref.jobCategories.map((c) => [c.id, c.name]));
  // quando a escala muda (acrescentar/remover), mantém as presenças já marcadas e acrescenta as novas por verificar
  useEffect(() => {
    setPres((p) =>
      Object.fromEntries(
        crew.map((c) => [
          Number(c.fsc_emp_id),
          p[Number(c.fsc_emp_id)] ?? (c.fsc_present as boolean | null) ?? null,
        ]),
      ),
    );
  }, [crew]);
  useEffect(() => {
    svc.onboard.checkStart(f, pres, auth).then(setV);
  }, [svc, f, pres, auth]);
  const inCrew = new Set(crew.map((c) => Number(c.fsc_emp_id)));
  const candidates = ref.employees.filter(
    (e) =>
      !inCrew.has(e.id) &&
      (!q || e.name.toLowerCase().includes(q.toLowerCase())),
  );
  async function add(e: Reference["employees"][number]) {
    try {
      await svc.onboard.addCrew(String(f.fis_uid), e.id, e.jobCategoryId);
      setCrewErr([]);
      setQ("");
      setAdding(false);
      onDone();
    } catch (err) {
      setCrewErr(errOf(err));
    }
  }
  async function remove(c: Row) {
    try {
      await svc.onboard.removeCrew(String(f.fis_uid), String(c.fsc_uid));
      setCrewErr([]);
      onDone();
    } catch (err) {
      setCrewErr(errOf(err));
    }
  }
  async function start() {
    try {
      const p = await svc.position();
      await svc.onboard.startFishing(String(f.fis_uid), {
        presences: Object.fromEntries(
          Object.entries(pres).map(([k, x]) => [k, x === true]),
        ),
        fuelLitres: num(fuel) ?? NaN,
        engineHours: num(hours) ?? undefined,
        authorization: auth || undefined,
        lat: p?.lat,
        lon: p?.lon,
      });
      onDone();
    } catch (e) {
      setV(errOf(e));
    }
  }
  return (
    <View style={{ gap: 16 }}>
      <Card
        title={`Tripulação e presenças (${Object.values(pres).filter((x) => x === true).length} de ${crew.length} · lotação ${ref.vessel?.crewCapacity ?? "—"})`}
        right={
          <View style={{ flexDirection: "row", gap: 8, flexWrap: "wrap" }}>
            {crew.length > 0 && (
              <Btn
                title="Todos presentes"
                onPress={() =>
                  setPres(
                    Object.fromEntries(
                      crew.map((c) => [Number(c.fsc_emp_id), true]),
                    ),
                  )
                }
              />
            )}
            <Btn
              kind="pri"
              title={adding ? "Fechar" : "+ Tripulante"}
              onPress={() => setAdding(!adding)}
            />
          </View>
        }
      >
        {crew.length === 0 && (
          <Banner
            kind="a"
            text="Ainda não há tripulantes escalados para esta pesca. Use “+ Tripulante” para os acrescentar."
          />
        )}
        {crew.map((c) => {
          const e = names.get(Number(c.fsc_emp_id));
          const sub = [
            cats.get(Number(c.fsc_ejc_id)),
            c.fsc_is_planned === false ? "acrescentado a bordo" : null,
          ]
            .filter(Boolean)
            .join(" · ");
          return (
            <View
              key={String(c.fsc_uid)}
              style={{ flexDirection: "row", alignItems: "center", gap: 8 }}
            >
              <View style={{ flex: 1 }}>
                <Toggle
                  label={e?.name ?? `Empregado ${String(c.fsc_emp_id)}`}
                  sub={sub || undefined}
                  value={pres[Number(c.fsc_emp_id)]}
                  onChange={(x) =>
                    setPres({ ...pres, [Number(c.fsc_emp_id)]: x })
                  }
                />
              </View>
              <Btn
                kind="danger"
                title="✕"
                onPress={() => remove(c)}
                style={{ paddingHorizontal: 14 }}
              />
            </View>
          );
        })}
        <Violations v={crewErr} />
      </Card>
      {adding && (
        <Card title="Acrescentar tripulante">
          <Field
            label="Procurar"
            value={q}
            onChangeText={setQ}
            placeholder="Nome do tripulante"
            autoCapitalize="none"
          />
          {candidates.length === 0 && (
            <Text style={s.small}>
              {ref.employees.length === inCrew.size
                ? "Todos os tripulantes ativos já estão na escala."
                : "Nenhum tripulante corresponde à pesquisa."}
            </Text>
          )}
          {candidates.slice(0, 30).map((e) => (
            <Pressable
              key={e.id}
              accessibilityRole="button"
              accessibilityLabel={`Acrescentar ${e.name}`}
              onPress={() => add(e)}
              style={({ pressed }) => [
                {
                  flexDirection: "row",
                  alignItems: "center",
                  gap: 10,
                  paddingVertical: 10,
                  borderBottomColor: "#EEF1F4",
                  borderBottomWidth: 1,
                  opacity: pressed ? 0.6 : 1,
                },
              ]}
            >
              <View style={{ flex: 1 }}>
                <Text style={s.text}>{e.name}</Text>
                <Text style={s.small}>
                  {cats.get(e.jobCategoryId) ?? ""}
                  {e.canBeMaster ? " · pode ser mestre" : ""}
                </Text>
              </View>
              <Text
                style={{ color: C.ocean700, fontWeight: "700", fontSize: 15 }}
              >
                + Acrescentar
              </Text>
            </Pressable>
          ))}
          <Text style={s.small}>
            As regras de repouso, ausências e estado do empregado
            (FPL-003/004/012) são confirmadas pelo escritório na sincronização;
            se forem violadas, a alteração aparece no Registo.
          </Text>
        </Card>
      )}
      <Card title="Partida">
        <View style={s.row}>
          <Field
            label="Gasóleo a bordo (L) *"
            keyboardType="decimal-pad"
            value={fuel}
            onChangeText={setFuel}
          />
          <Field
            label="Horas de motor"
            keyboardType="decimal-pad"
            value={hours}
            onChangeText={setHours}
          />
        </View>
        {f.fis_risk_level === "RED" && (
          <Field
            label="Autorização do gestor (FPL-015) *"
            multiline
            value={auth}
            onChangeText={setAuth}
            placeholder="Quem autorizou, como e porquê"
          />
        )}
      </Card>
      <Violations v={v} />
      <Btn
        big
        kind="ok"
        title="Iniciar pesca"
        onPress={start}
        disabled={v.length > 0 || num(fuel) === null}
      />
    </View>
  );
}

// ---------------------------------------------------------------------------------- lances
function HaulPanel({
  svc,
  f,
  ref,
  ops,
  onDone,
}: {
  svc: Services;
  f: Row;
  ref: Reference;
  ops: Row[];
  onDone: () => void;
}) {
  const [gear, setGear] = useState<number | null>(
    ref.vessel?.mainGearId ?? ref.gearTypes[0]?.id ?? null,
  );
  const [fish, setFish] = useState<number | null>(
    Number(f.fis_target_fsh_id) || null,
  );
  const [start, setStart] = useState<Date | null>(null);
  const [kg, setKg] = useState("");
  const [v, setV] = useState<RuleViolation[]>([]);
  const fishName = new Map(ref.fish.map((x) => [x.id, x.name]));
  async function save() {
    try {
      const p = await svc.position();
      await svc.onboard.addHaul(String(f.fis_uid), {
        gearId: gear!,
        areaId: Number(f.fis_planned_fia_id) || null,
        startAt: start ?? new Date(),
        endAt: new Date(),
        fishId: fish,
        catchKg: num(kg) ?? 0,
        lat: p?.lat,
        lon: p?.lon,
      });
      setStart(null);
      setKg("");
      setV([]);
      onDone();
    } catch (e) {
      setV(errOf(e));
    }
  }
  return (
    <View style={{ gap: 16 }}>
      <Card
        title={
          start
            ? `Lance em curso desde ${fmt(start.toISOString())}`
            : "Novo lance"
        }
      >
        <Choice
          label="Arte"
          value={gear}
          onChange={setGear}
          options={ref.gearTypes.map((g) => ({ value: g.id, label: g.name }))}
        />
        <Choice
          label="Espécie principal"
          value={fish}
          onChange={setFish}
          options={ref.fish
            .slice(0, 12)
            .map((x) => ({ value: x.id, label: x.name }))}
        />
        {!start ? (
          <Btn
            big
            kind="pri"
            title="Largar a rede (início do lance)"
            onPress={() => setStart(new Date())}
          />
        ) : (
          <>
            <Field
              label="Captura estimada (kg)"
              keyboardType="decimal-pad"
              value={kg}
              onChangeText={setKg}
            />
            <View style={s.row}>
              <Btn
                big
                kind="ok"
                title="Recolher (fim do lance)"
                onPress={save}
                disabled={!gear}
              />
              <Btn title="Cancelar" onPress={() => setStart(null)} />
            </View>
          </>
        )}
        <Violations v={v} />
      </Card>
      <Card title="Lances registados">
        {ops.length === 0 && <Text style={s.small}>Ainda sem lances.</Text>}
        {ops.map((o) => (
          <Text key={String(o.fop_uid)} style={s.text}>
            #{String(o.fop_seq_no)} · {fmt(o.fop_start_at)}–
            {fmt(o.fop_end_at).slice(6)} ·{" "}
            {fishName.get(Number(o.fop_main_fsh_id)) ?? "—"} ·{" "}
            {fmtN(Number(o.fop_estimated_catch_kg))} kg
          </Text>
        ))}
      </Card>
    </View>
  );
}

// ---------------------------------------------------------------------------------- leituras
function ReadingPanel({
  svc,
  f,
  details,
  onDone,
}: {
  svc: Services;
  f: Row;
  details: Row[];
  onDone: () => void;
}) {
  const [fuel, setFuel] = useState("");
  const [bf, setBf] = useState<number | null>(null);
  const [rem, setRem] = useState("");
  async function save() {
    const p = await svc.position();
    await svc.onboard.addReading(String(f.fis_uid), {
      fuelLitres: num(fuel),
      beaufort: bf,
      remarks: rem || undefined,
      lat: p?.lat,
      lon: p?.lon,
    });
    setFuel("");
    setBf(null);
    setRem("");
    onDone();
  }
  return (
    <View style={{ gap: 16 }}>
      <Card title="Nova leitura">
        <Field
          label="Gasóleo (L)"
          keyboardType="decimal-pad"
          value={fuel}
          onChangeText={setFuel}
        />
        <Choice
          label="Vento observado (Beaufort)"
          value={bf}
          onChange={setBf}
          options={[0, 1, 2, 3, 4, 5, 6, 7, 8].map((n) => ({
            value: n,
            label: `F${n}`,
          }))}
        />
        <Field label="Observações" value={rem} onChangeText={setRem} />
        <Btn
          big
          kind="pri"
          title="Registar leitura"
          onPress={save}
          disabled={!fuel && bf === null && !rem}
        />
      </Card>
      <Card title="Diário de bordo">
        {details.map((d) => (
          <Text key={String(d.fsd_uid)} style={s.text}>
            {fmt(d.fsd_recorded_at)} · {String(d.fsd_phase)}
            {d.fsd_fuel_level_l != null
              ? ` · ${fmtN(Number(d.fsd_fuel_level_l))} L`
              : ""}
            {d.fsd_obs_beaufort != null
              ? ` · F${String(d.fsd_obs_beaufort)}`
              : ""}
            {d.fsd_remarks ? ` · ${String(d.fsd_remarks)}` : ""}
          </Text>
        ))}
      </Card>
    </View>
  );
}

// ---------------------------------------------------------------------------------- ocorrências
function EventPanel({
  svc,
  f,
  ref,
  onDone,
}: {
  svc: Services;
  f: Row;
  ref: Reference;
  onDone: () => void;
}) {
  const [type, setType] = useState<number | null>(
    ref.eventTypes[0]?.id ?? null,
  );
  const [desc, setDesc] = useState("");
  const [v, setV] = useState<RuleViolation[]>([]);
  const [ok, setOk] = useState(false);
  async function save() {
    try {
      const p = await svc.position();
      await svc.onboard.reportEvent({
        typeId: type!,
        description: desc,
        fisUid: String(f.fis_uid),
        lat: p?.lat,
        lon: p?.lon,
      });
      setDesc("");
      setV([]);
      setOk(true);
      onDone();
    } catch (e) {
      setV(errOf(e));
    }
  }
  return (
    <Card title="Registar avaria ou incidente">
      <Banner
        kind="a"
        text="Uma avaria altera o estado da embarcação no escritório (FPL-019) e as pescas seguintes ficam pendentes."
      />
      <Choice
        label="Tipo"
        value={type}
        onChange={setType}
        options={ref.eventTypes.map((t) => ({ value: t.id, label: t.name }))}
      />
      <Field
        label="Descrição *"
        multiline
        value={desc}
        onChangeText={setDesc}
      />
      <Violations v={v} />
      {ok && (
        <Banner
          kind="g"
          text="Ocorrência registada; será enviada na próxima sincronização."
        />
      )}
      <Btn
        big
        kind="warn"
        title="Registar ocorrência"
        onPress={save}
        disabled={!type || !desc.trim()}
      />
    </Card>
  );
}

// ---------------------------------------------------------------------------------- finalização
function FinishPanel({
  svc,
  f,
  ref,
  onDone,
}: {
  svc: Services;
  f: Row;
  ref: Reference;
  onDone: () => void;
}) {
  const defFish = Number(f.fis_target_fsh_id) || ref.fish[0]?.id;
  const [fill, setFill] = useState<Record<number, string>>({});
  const [fishOf, setFishOf] = useState<Record<number, number>>({});
  const [fuel, setFuel] = useState("");
  const [log, setLog] = useState("");
  const [port, setPort] = useState<number | null>(
    Number(f.fis_departure_por_id) || ref.ports[0]?.id || null,
  );
  const [boats, setBoats] = useState<Row[]>([]);
  const [boatBoxes, setBoatBoxes] = useState<Record<string, string>>({});
  const [est, setEst] = useState<
    { tankId: number; weightKg: number; boxes: number }[]
  >([]);
  const [v, setV] = useState<RuleViolation[]>([]);
  useEffect(() => {
    svc.onboard.boats(String(f.fis_uid)).then((b) => {
      setBoats(b);
      setBoatBoxes(
        Object.fromEntries(
          b.map((x) => [String(x.fsb_uid), String(x.fsb_agreed_boxes ?? "")]),
        ),
      );
    });
  }, [svc, f]);
  const tanks = ref.tanks
    .filter((t) => fill[t.id] !== undefined && fill[t.id] !== "")
    .map((t) => ({
      tankId: t.id,
      fishId: fishOf[t.id] ?? defFish,
      fillPercent: num(fill[t.id]) ?? 0,
    }));
  useEffect(() => {
    svc.onboard
      .estimate(tanks)
      .then(setEst)
      .catch(() => setEst([]));
  }, [svc, JSON.stringify(tanks)]); // eslint-disable-line react-hooks/exhaustive-deps
  const total = est.reduce((a, e) => a + e.weightKg, 0);
  async function finish() {
    try {
      await svc.onboard.finishFishing(String(f.fis_uid), {
        tanks,
        fuelLitres: num(fuel),
        logNm: num(log),
        landingPortId: port!,
        boatBoxes: Object.fromEntries(
          Object.entries(boatBoxes).map(([k, x]) => [k, num(x) ?? 0]),
        ),
      });
      onDone();
    } catch (e) {
      setV(errOf(e));
    }
  }
  return (
    <View style={{ gap: 16 }}>
      <Card title="Porões — % de enchimento (FPL-020)">
        {ref.tanks.map((t) => {
          const e = est.find((x) => x.tankId === t.id);
          return (
            <View
              key={t.id}
              style={{
                gap: 8,
                borderBottomColor: "#EEF1F4",
                borderBottomWidth: 1,
                paddingBottom: 10,
              }}
            >
              <View style={[s.row, { alignItems: "flex-end" }]}>
                <View style={{ flexGrow: 1, flexBasis: 160, maxWidth: 260 }}>
                  <Text style={s.h2}>{t.name}</Text>
                  <Text style={s.small}>
                    {fmtN(t.volumeM3, 1)} m³ · {t.preservation}
                  </Text>
                </View>
                <Choice
                  label=""
                  value={num(fill[t.id] ?? "")}
                  onChange={(x) => setFill({ ...fill, [t.id]: String(x) })}
                  options={[0, 25, 50, 75, 100].map((p) => ({
                    value: p,
                    label: `${p}%`,
                  }))}
                />
                <Field
                  label="%"
                  keyboardType="decimal-pad"
                  value={fill[t.id] ?? ""}
                  onChangeText={(x) => setFill({ ...fill, [t.id]: x })}
                  style={{ width: 90 }}
                />
              </View>
              <Choice
                label="Espécie"
                value={fishOf[t.id] ?? defFish}
                onChange={(x) => setFishOf({ ...fishOf, [t.id]: x })}
                options={ref.fish
                  .slice(0, 8)
                  .map((x) => ({ value: x.id, label: x.name }))}
              />
              {e && (
                <Text
                  style={[s.text, { color: C.ocean700, fontWeight: "700" }]}
                >
                  ≈ {fmtN(e.weightKg)} kg · {fmtN(e.boxes, 0)} caixas
                </Text>
              )}
            </View>
          );
        })}
        <Banner
          kind="b"
          text={`Total estimado: ${fmtN(total / 1000, 2)} t — o peso real é apurado na descarga.`}
        />
      </Card>
      {boats.length > 0 && (
        <Card title="Pagamento aos barcos de apoio (caixas)">
          <View style={s.row}>
            {boats.map((b) => (
              <Field
                key={String(b.fsb_uid)}
                label={
                  ref.boats.find((x) => x.id === Number(b.fsb_bts_id))?.name ??
                  "Barco"
                }
                keyboardType="decimal-pad"
                value={boatBoxes[String(b.fsb_uid)] ?? ""}
                onChangeText={(x) =>
                  setBoatBoxes({ ...boatBoxes, [String(b.fsb_uid)]: x })
                }
              />
            ))}
          </View>
        </Card>
      )}
      <Card title="Chegada">
        <View style={s.row}>
          <Field
            label="Gasóleo restante (L) *"
            keyboardType="decimal-pad"
            value={fuel}
            onChangeText={setFuel}
          />
          <Field
            label="Distância (NM)"
            keyboardType="decimal-pad"
            value={log}
            onChangeText={setLog}
          />
        </View>
        <Choice
          label="Porto de descarga"
          value={port}
          onChange={setPort}
          options={ref.ports.map((p) => ({ value: p.id, label: p.name }))}
        />
      </Card>
      <Violations v={v} />
      <Btn
        big
        kind="ok"
        title="Finalizar pesca"
        onPress={finish}
        disabled={num(fuel) === null || !port}
      />
    </View>
  );
}

/** Manifesto da pesca: presentes, faltas e acrescentados a bordo. */
function CrewList({ crew, ref }: { crew: Row[]; ref: Reference }) {
  const names = new Map(ref.employees.map((e) => [e.id, e.name]));
  const cats = new Map(ref.jobCategories.map((c) => [c.id, c.name]));
  const label = (c: Row) =>
    c.fsc_present === true
      ? "Presente"
      : c.fsc_present === false
        ? "Faltou"
        : "Por confirmar";
  return (
    <Card
      title={`Tripulação (${crew.filter((c) => c.fsc_present === true).length} a bordo de ${crew.length} escalados)`}
    >
      {crew.length === 0 && (
        <Text style={s.small}>Sem tripulantes escalados.</Text>
      )}
      {crew.map((c) => (
        <View
          key={String(c.fsc_uid)}
          style={{
            flexDirection: "row",
            alignItems: "center",
            gap: 10,
            paddingVertical: 6,
            borderBottomColor: "#EEF1F4",
            borderBottomWidth: 1,
          }}
        >
          <View style={{ flex: 1 }}>
            <Text style={s.text}>
              {names.get(Number(c.fsc_emp_id)) ??
                `Empregado ${String(c.fsc_emp_id)}`}
            </Text>
            <Text style={s.small}>
              {cats.get(Number(c.fsc_ejc_id)) ?? ""}
              {c.fsc_absence_reason ? ` · ${String(c.fsc_absence_reason)}` : ""}
            </Text>
          </View>
          <Chip
            kind={
              c.fsc_present === true ? "g" : c.fsc_present === false ? "r" : "n"
            }
            text={label(c)}
          />
        </View>
      ))}
    </Card>
  );
}

function Summary({
  ops,
  details,
  crew,
}: {
  ops: Row[];
  details: Row[];
  crew: Row[];
}) {
  const catchKg = ops.reduce(
    (a, o) => a + Number(o.fop_estimated_catch_kg ?? 0),
    0,
  );
  const dep = details.find((d) => d.fsd_phase === "DEPARTURE"),
    arr = details.find((d) => d.fsd_phase === "ARRIVAL");
  return (
    <Card title="Resumo">
      <Text style={s.text}>
        {crew.filter((c) => c.fsc_present === true).length} tripulantes ·{" "}
        {ops.length} lances · {fmtN(catchKg)} kg estimados nos lances
      </Text>
      {dep && arr && (
        <Text style={s.text}>
          Consumo:{" "}
          {fmtN(Number(dep.fsd_fuel_level_l) - Number(arr.fsd_fuel_level_l))} L
        </Text>
      )}
    </Card>
  );
}
