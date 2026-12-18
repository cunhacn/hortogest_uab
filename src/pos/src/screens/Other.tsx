/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useEffect, useState } from "react";
import { Pressable, ScrollView, Text, View } from "react-native";
import { receiptBytes, receiptModel, receiptText } from "../core/escpos";
import { PosError, type JournalDoc, type RefBuyer } from "../core/pos";
import type { Services } from "../services";
import { Banner, Btn, C, Card, Choice, Chip, Field, KV, s } from "../ui/kit";
import { BuyerPicker } from "./Sell";
import { fmt, kz, num } from "./format";

const STATUS: Record<JournalDoc["status"], { t: string; k: "a" | "g" | "r" }> =
  {
    PENDING: { t: "Por enviar", k: "a" },
    ACCEPTED: { t: "Aceite", k: "g" },
    REJECTED: { t: "Recusado", k: "r" },
  };

/** Talão: pré-visualização (o que sai na impressora) e impressão/2.ª via. */
export function ReceiptScreen({
  svc,
  doc,
  onClose,
}: {
  svc: Services;
  doc: JournalDoc;
  onClose: () => void;
}) {
  const [d, setD] = useState(doc);
  const [msg, setMsg] = useState<{ k: "g" | "r" | "a"; t: string } | null>(
    null,
  );
  const [busy, setBusy] = useState(false);
  const copy = d.printCount === 0 ? "Original" : `${d.printCount + 1}.ª via`;
  const model = receiptModel(d, svc.pos.reference.issuer, copy);
  async function print() {
    setBusy(true);
    setMsg(null);
    try {
      if (!(await svc.printer.available())) {
        setMsg({
          k: "a",
          t: "Impressora indisponível — verifique o papel. O documento está emitido e pode ser reimpresso.",
        });
        return;
      }
      await svc.printer.printRaw(receiptBytes(model, "utf8"));
      await svc.pos.markPrinted(d.uid);
      setD((await svc.pos.doc(d.uid)) ?? d);
      setMsg({ k: "g", t: `${copy} impressa.` });
    } catch (e) {
      setMsg({ k: "r", t: String(e) });
    } finally {
      setBusy(false);
    }
  }
  return (
    <ScrollView contentContainerStyle={s.body}>
      <View style={s.row}>
        <Chip kind={STATUS[d.status].k} text={STATUS[d.status].t} />
        {d.contingency && <Chip kind="a" text="Contingência" />}
      </View>
      <Card style={{ backgroundColor: "#FFFEF8" }}>
        <Text style={s.mono}>{receiptText(model)}</Text>
      </Card>
      {msg && <Banner kind={msg.k} text={msg.t} />}
      <Btn
        big
        kind="pri"
        busy={busy}
        title={
          d.printCount === 0
            ? "Imprimir talão"
            : `Imprimir ${d.printCount + 1}.ª via`
        }
        onPress={print}
      />
      <Btn title="Fechar" onPress={onClose} />
    </ScrollView>
  );
}

/** Documentos emitidos neste POS (diário local), com o estado no servidor. */
export function DocsScreen({
  svc,
  onOpen,
}: {
  svc: Services;
  onOpen: (d: JournalDoc) => void;
}) {
  const [docs, setDocs] = useState<JournalDoc[]>([]);
  useEffect(() => {
    const load = () => svc.pos.journal().then(setDocs);
    load();
    return svc.store.subscribe(load);
  }, [svc]);
  return (
    <ScrollView contentContainerStyle={s.body}>
      {docs.length === 0 && (
        <Text style={s.small}>Ainda não há documentos emitidos neste POS.</Text>
      )}
      {docs.map((d) => (
        <Pressable
          key={d.uid}
          accessibilityRole="button"
          onPress={() => onOpen(d)}
          style={s.tile}
        >
          <View
            style={{ flexDirection: "row", justifyContent: "space-between" }}
          >
            <Text style={{ fontWeight: "800", fontSize: 15 }}>
              {d.documentNo}
            </Text>
            <Text style={{ fontWeight: "800" }}>{kz(d.totals.gross)}</Text>
          </View>
          <View
            style={{
              flexDirection: "row",
              justifyContent: "space-between",
              alignItems: "center",
            }}
          >
            <Text style={s.small}>
              {fmt(d.issuedAt)} · {d.customerName}
            </Text>
            <Chip kind={STATUS[d.status].k} text={STATUS[d.status].t} />
          </View>
        </Pressable>
      ))}
    </ScrollView>
  );
}

/** Recebimento de dívida (FSS-RF-006): recibo RC imputado às faturas mais antigas (FSSR-009). */
export function ReceiveScreen({
  svc,
  online,
  onIssued,
}: {
  svc: Services;
  online: boolean;
  onIssued: (d: JournalDoc) => void;
}) {
  const [buyer, setBuyer] = useState<RefBuyer | null>(null);
  const [items, setItems] = useState<
    { documentUid: string; documentNo: string; open: number; dueDate: Date }[]
  >([]);
  const [amount, setAmount] = useState("");
  const [method, setMethod] = useState("NU");
  const [reference, setRef] = useState("");
  const [err, setErr] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  useEffect(() => {
    if (buyer) svc.pos.openItems(buyer.uid).then(setItems);
    else setItems([]);
  }, [svc, buyer]);
  const total = items.reduce((a, i) => a + i.open, 0) / 100;
  const pm = svc.pos.reference.paymentMethods.find((m) => m.code === method);
  async function go() {
    setBusy(true);
    setErr(null);
    try {
      const d = await svc.pos.receive(
        buyer!.uid,
        num(amount) ?? 0,
        method,
        reference || null,
        { userId: svc.user!.id, userName: svc.user!.name, online },
      );
      setAmount("");
      setRef("");
      setBuyer(null);
      onIssued(d);
    } catch (e) {
      setErr(e instanceof PosError ? e.message : String(e));
    } finally {
      setBusy(false);
    }
  }
  return (
    <ScrollView
      contentContainerStyle={s.body}
      keyboardShouldPersistTaps="handled"
    >
      <BuyerPicker svc={svc} value={buyer} onChange={setBuyer} creditOnly />
      {buyer && (
        <Card title={`Faturas em aberto · ${kz(total)}`}>
          {items.length === 0 && <Text style={s.small}>Sem dívida.</Text>}
          {items.map((i) => (
            <KV
              key={i.documentUid}
              k={`${i.documentNo} · vence ${fmt(i.dueDate.toISOString()).slice(0, 5)}`}
              v={kz(i.open / 100)}
            />
          ))}
        </Card>
      )}
      {buyer && items.length > 0 && (
        <Card>
          <Field
            label="Valor recebido (Kz)"
            keyboardType="decimal-pad"
            value={amount}
            onChangeText={setAmount}
          />
          <Btn
            title={`Tudo: ${kz(total)}`}
            onPress={() => setAmount(String(total))}
          />
          <Choice
            label="Meio"
            value={method}
            onChange={setMethod}
            options={svc.pos.reference.paymentMethods.map((m) => ({
              value: m.code,
              label: m.name,
            }))}
          />
          {pm?.requiresReference && (
            <Field label="Referência" value={reference} onChangeText={setRef} />
          )}
        </Card>
      )}
      {err && <Banner kind="r" text={err} />}
      {buyer && items.length > 0 && (
        <Btn
          big
          kind="pri"
          busy={busy}
          disabled={!num(amount)}
          title={`Emitir recibo · ${kz(num(amount) ?? 0)}`}
          onPress={go}
        />
      )}
    </ScrollView>
  );
}

/** Caixa (FSS-RF-010, FSSR-011): abertura com fundo, saídas/entradas, fecho com contagem. */
export function CashScreen({ svc }: { svc: Services }) {
  const [sum, setSum] =
    useState<Awaited<ReturnType<typeof svc.pos.cashSummary>>>(null);
  const [floatV, setFloat] = useState("");
  const [lot, setLot] = useState<string>(
    svc.pos.reference.landings[0]?.uid ?? "",
  );
  const [mv, setMv] = useState({
    dir: "OUT" as "IN" | "OUT",
    amount: "",
    reason: "",
  });
  const [count, setCount] = useState("");
  const [remarks, setRemarks] = useState("");
  const [msg, setMsg] = useState<{ k: "g" | "r"; t: string } | null>(null);
  const load = () => svc.pos.cashSummary().then(setSum);
  useEffect(() => {
    load();
    return svc.store.subscribe(load);
  }, [svc]);
  const run = async (fn: () => Promise<unknown>, ok: string) => {
    setMsg(null);
    try {
      await fn();
      setMsg({ k: "g", t: ok });
      await load();
    } catch (e) {
      setMsg({ k: "r", t: e instanceof PosError ? e.message : String(e) });
    }
  };
  if (!sum)
    return (
      <ScrollView contentContainerStyle={s.body}>
        <Card title="Abrir caixa">
          <Field
            label="Fundo de caixa (Kz)"
            keyboardType="decimal-pad"
            value={floatV}
            onChangeText={setFloat}
          />
          <Choice
            label="Lote em venda"
            value={lot}
            onChange={setLot}
            options={[
              ...svc.pos.reference.landings.map((l) => ({
                value: l.uid,
                label: l.code,
              })),
              { value: "", label: "Nenhum" },
            ]}
          />
          <Btn
            big
            kind="pri"
            title="Abrir caixa"
            onPress={() =>
              run(
                () =>
                  svc.pos.openCash(
                    {
                      userId: svc.user!.id,
                      userName: svc.user!.name,
                      online: true,
                    },
                    num(floatV) ?? 0,
                    lot || null,
                  ),
                "Caixa aberta.",
              )
            }
          />
        </Card>
        {msg && <Banner kind={msg.k} text={msg.t} />}
      </ScrollView>
    );
  return (
    <ScrollView
      contentContainerStyle={s.body}
      keyboardShouldPersistTaps="handled"
    >
      <Card title="Caixa aberta">
        <KV k="Abertura" v={fmt(sum.session.css_opened_at)} />
        <KV k="Fundo" v={kz(Number(sum.session.css_opening_float))} />
        {sum.byMethod.map((m) => (
          <KV
            key={m.method}
            k={
              svc.pos.reference.paymentMethods.find((x) => x.code === m.method)
                ?.name ?? m.method
            }
            v={kz(m.amount)}
          />
        ))}
        {sum.movements.map((m) => (
          <KV
            key={String(m.csm_uid)}
            k={`${m.csm_direction === "OUT" ? "Saída" : "Entrada"}: ${m.csm_reason}`}
            v={`${m.csm_direction === "OUT" ? "−" : "+"}${kz(Number(m.csm_amount))}`}
          />
        ))}
        <KV k="Numerário esperado" v={kz(sum.expected)} bold />
        <Text style={s.small}>
          {sum.documents.length} documento(s) nesta caixa
        </Text>
      </Card>
      <Card title="Entrada / saída de numerário">
        <Choice
          label="Tipo"
          value={mv.dir}
          onChange={(d) => setMv({ ...mv, dir: d })}
          options={[
            { value: "OUT", label: "Saída" },
            { value: "IN", label: "Entrada" },
          ]}
        />
        <Field
          label="Montante (Kz)"
          keyboardType="decimal-pad"
          value={mv.amount}
          onChangeText={(t) => setMv({ ...mv, amount: t })}
        />
        <Field
          label="Motivo"
          value={mv.reason}
          onChangeText={(t) => setMv({ ...mv, reason: t })}
          placeholder="Ex.: gelo, depósito no banco"
        />
        <Btn
          title="Registar"
          onPress={() =>
            run(async () => {
              await svc.pos.cashMovement(
                mv.dir,
                num(mv.amount) ?? 0,
                mv.reason,
              );
              setMv({ ...mv, amount: "", reason: "" });
            }, "Movimento registado.")
          }
        />
      </Card>
      <Card title="Fechar caixa">
        <Field
          label="Numerário contado (Kz)"
          keyboardType="decimal-pad"
          value={count}
          onChangeText={setCount}
        />
        {num(count) !== null && (
          <KV k="Diferença" v={kz((num(count) ?? 0) - sum.expected)} bold />
        )}
        {num(count) !== null &&
          Math.abs((num(count) ?? 0) - sum.expected) > sum.tolerance && (
            <Field
              label="Justificação (obrigatória)"
              multiline
              value={remarks}
              onChangeText={setRemarks}
            />
          )}
        <Btn
          big
          kind="danger"
          title="Fechar caixa"
          disabled={num(count) === null}
          onPress={() =>
            run(
              () => svc.pos.closeCashSession(num(count) ?? 0, remarks),
              "Caixa fechada. Sincronize para o Financeiro conferir.",
            )
          }
        />
      </Card>
      {msg && <Banner kind={msg.k} text={msg.t} />}
      <Text style={[s.small, { color: C.ink3 }]}>
        Tolerância: {kz(sum.tolerance)} (FSSR-011)
      </Text>
    </ScrollView>
  );
}
