/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useCallback, useEffect, useMemo, useState } from "react";
import { Pressable, ScrollView, Text, View } from "react-native";
import {
  PosError,
  type JournalDoc,
  type RefBuyer,
  type SaleDraft,
  type SaleLineDraft,
} from "../core/pos";
import type { Services } from "../services";
import { Banner, Btn, C, Card, Choice, Field, KV, Stepper, s } from "../ui/kit";
import { kz, num } from "./format";

type Line = SaleLineDraft & { key: number };

/** Venda na doca (FSS-RF-003): lote → produtos → pronto/crédito → pagamento → emitir e imprimir. */
export function SellScreen({
  svc,
  online,
  onIssued,
}: {
  svc: Services;
  online: boolean;
  onIssued: (d: JournalDoc) => void;
}) {
  const ref = svc.pos.reference;
  const [landingUid, setLanding] = useState<string | null>(
    ref.landings[0]?.uid ?? null,
  );
  const [type, setType] = useState<"FR" | "FT">("FR");
  const [lines, setLines] = useState<Line[]>([]);
  const [buyer, setBuyer] = useState<RefBuyer | null>(null);
  const [nif, setNif] = useState("");
  const [name, setName] = useState("");
  const [pay, setPay] = useState({ method: "NU", reference: "" });
  const [supFor, setSupFor] = useState<number | null>(null);
  const [preview, setPreview] = useState<Awaited<
    ReturnType<typeof svc.pos.preview>
  > | null>(null);
  const [remaining, setRemaining] = useState<Record<number, number>>({});
  const [busy, setBusy] = useState(false);
  const [err, setErr] = useState<string | null>(null);
  const ctx = useMemo(
    () => ({ userId: svc.user!.id, userName: svc.user!.name, online }),
    [svc, online],
  );

  const draft = useCallback((): SaleDraft => {
    const d: SaleDraft = {
      docType: type,
      landingUid,
      buyerUid: buyer?.uid ?? null,
      customerTaxId: buyer ? undefined : nif,
      customerName: buyer ? undefined : name,
      lines: lines.filter((l) => l.quantity > 0),
    };
    return d;
  }, [type, landingUid, buyer, nif, name, lines]);

  useEffect(() => {
    let alive = true;
    (async () => {
      const r: Record<number, number> = {};
      if (landingUid)
        for (const p of ref.products)
          r[p.id] = await svc.pos.remaining(landingUid, p.id);
      if (alive) setRemaining(r);
      const d = draft();
      if (d.lines.length === 0) {
        if (alive) setPreview(null);
        return;
      }
      const pv = await svc.pos.preview(d, ctx);
      if (alive) setPreview(pv);
    })();
    return () => {
      alive = false;
    };
  }, [svc, ref, landingUid, draft, ctx]);

  const setQty = (productId: number, q: number) =>
    setLines((ls) => {
      const cur = ls.find((l) => l.productId === productId);
      if (!cur)
        return q > 0
          ? [...ls, { key: Date.now(), productId, quantity: q }]
          : ls;
      return ls
        .map((l) => (l.productId === productId ? { ...l, quantity: q } : l))
        .filter((l) => l.quantity > 0);
    });
  const patch = (productId: number, p: Partial<Line>) =>
    setLines((ls) =>
      ls.map((l) => (l.productId === productId ? { ...l, ...p } : l)),
    );

  async function issue() {
    setBusy(true);
    setErr(null);
    try {
      const d = draft();
      const gross = preview?.totals.grossTotal ?? 0;
      const doc = await svc.pos.sell(
        {
          ...d,
          payments:
            type === "FR"
              ? [
                  {
                    method: pay.method,
                    amount: gross / 100,
                    reference: pay.reference || undefined,
                  },
                ]
              : undefined,
        },
        ctx,
      );
      setLines([]);
      setBuyer(null);
      setNif("");
      setName("");
      setPay({ method: "NU", reference: "" });
      onIssued(doc);
    } catch (e) {
      setErr(e instanceof PosError ? e.message : String(e));
    } finally {
      setBusy(false);
    }
  }

  const methods = ref.paymentMethods;
  const pm = methods.find((m) => m.code === pay.method);
  const v = (preview?.violations ?? []).filter(
    (x) => !x.ruleId.startsWith("FSS-RF-004"),
  );
  return (
    <ScrollView
      contentContainerStyle={s.body}
      keyboardShouldPersistTaps="handled"
    >
      {!online && (
        <Banner
          kind="a"
          text="Sem rede: a venda é numerada na série de contingência e enviada à AGT quando houver ligação."
        />
      )}
      <Choice
        label="Lote"
        value={landingUid ?? ""}
        onChange={(x) => {
          setLanding(x || null);
          setLines([]);
        }}
        options={[
          ...ref.landings.map((l) => ({
            value: l.uid,
            label: `${l.code}${l.vessel ? ` · ${l.vessel}` : ""}`,
          })),
          { value: "", label: "Sem lote" },
        ]}
      />
      <Card title="Produtos">
        {ref.products.map((p) => {
          const price = svc.pos.price(p.id, landingUid);
          const l = lines.find((x) => x.productId === p.id);
          const rem = remaining[p.id];
          return (
            <View
              key={p.id}
              style={[
                s.tile,
                l && { borderColor: C.ocean500, backgroundColor: C.ocean50 },
              ]}
            >
              <View
                style={{
                  flexDirection: "row",
                  justifyContent: "space-between",
                  alignItems: "center",
                }}
              >
                <View style={{ flex: 1 }}>
                  <Text
                    style={{ fontSize: 16, fontWeight: "800", color: C.ink }}
                  >
                    {p.name}
                  </Text>
                  <Text style={s.small}>
                    {price
                      ? `${kz(price.unitPrice)} / ${p.uomCode === "BX" ? "cx" : p.uomCode}`
                      : "sem preço"}
                    {landingUid && rem !== undefined ? ` · restam ${rem}` : ""}
                  </Text>
                </View>
                <Stepper
                  label={`caixas de ${p.name}`}
                  value={l?.quantity ?? 0}
                  onChange={(q) => setQty(p.id, q)}
                />
              </View>
              {l && (
                <View
                  style={{
                    flexDirection: "row",
                    gap: 8,
                    alignItems: "flex-end",
                  }}
                >
                  <Field
                    label="Preço/cx (Kz)"
                    keyboardType="decimal-pad"
                    placeholder={price ? String(price.unitPrice) : ""}
                    value={l.unitPrice === undefined ? "" : String(l.unitPrice)}
                    onChangeText={(t) =>
                      patch(p.id, {
                        unitPrice: num(t) ?? undefined,
                        supervisor: undefined,
                      })
                    }
                    hint={
                      price?.minUnitPrice != null
                        ? `mínimo ${kz(price.minUnitPrice)}`
                        : undefined
                    }
                  />
                  {price?.minUnitPrice != null &&
                    l.unitPrice !== undefined &&
                    l.unitPrice < price.minUnitPrice && (
                      <Btn
                        kind={l.supervisor ? "ok" : "warn"}
                        title={l.supervisor ? "Autorizado" : "Supervisor"}
                        onPress={() => setSupFor(p.id)}
                      />
                    )}
                </View>
              )}
              {supFor === p.id && (
                <SupervisorBox
                  onCancel={() => setSupFor(null)}
                  onOk={(sup) => {
                    patch(p.id, { supervisor: sup });
                    setSupFor(null);
                  }}
                />
              )}
            </View>
          );
        })}
      </Card>
      <Choice
        label="Pagamento"
        value={type}
        onChange={(t) => setType(t)}
        options={[
          { value: "FR", label: "Pronto pagamento (FR)" },
          { value: "FT", label: "A crédito (FT)" },
        ]}
      />
      {type === "FT" ? (
        <BuyerPicker svc={svc} value={buyer} onChange={setBuyer} creditOnly />
      ) : (
        <Card title="Cliente">
          <BuyerPicker svc={svc} value={buyer} onChange={setBuyer} />
          {!buyer && (
            <Field
              label="Nome do cliente (opcional)"
              value={name}
              onChangeText={setName}
              autoCapitalize="words"
              hint="Vazio = consumidor final"
            />
          )}
          {!buyer && (
            <Field
              label="NIF (opcional)"
              keyboardType="number-pad"
              value={nif}
              onChangeText={setNif}
              hint="Vazio = consumidor final"
            />
          )}
          <Choice
            label="Meio"
            value={pay.method}
            onChange={(m) => setPay({ ...pay, method: m })}
            options={methods.map((m) => ({ value: m.code, label: m.name }))}
          />
          {pm?.requiresReference && (
            <Field
              label="Referência (talão TPA / transferência)"
              value={pay.reference}
              onChangeText={(t) => setPay({ ...pay, reference: t })}
            />
          )}
        </Card>
      )}
      {preview && (
        <Card>
          <KV k="Base" v={kz(preview.totals.netTotal / 100)} />
          <KV k="IVA" v={kz(preview.totals.taxPayable / 100)} />
          <KV k="Total" v={kz(preview.totals.grossTotal / 100)} bold />
          {preview.dueDate && (
            <KV
              k="Vencimento"
              v={preview.dueDate.split("-").reverse().join("/")}
            />
          )}
        </Card>
      )}
      {v.map((x, i) => (
        <Banner key={i} kind="r" text={`${x.ruleId}: ${x.message}`} />
      ))}
      {err && <Banner kind="r" text={err} />}
      <Btn
        big
        kind="pri"
        busy={busy}
        disabled={!preview || v.length > 0 || (type === "FT" && !buyer)}
        onPress={issue}
        title={
          preview
            ? `Emitir ${type} · ${kz(preview.totals.grossTotal / 100)}`
            : "Escolha os produtos"
        }
      />
    </ScrollView>
  );
}

function SupervisorBox({
  onOk,
  onCancel,
}: {
  onOk: (s: { username: string; pin: string }) => void;
  onCancel: () => void;
}) {
  const [u, setU] = useState("");
  const [p, setP] = useState("");
  return (
    <View
      style={{
        gap: 8,
        backgroundColor: C.amber100,
        borderRadius: 10,
        padding: 10,
      }}
    >
      <Text style={{ fontWeight: "700", color: "#7A5600" }}>
        FSSR-006 — preço abaixo do mínimo: autorização do supervisor
      </Text>
      <Field
        label="Supervisor"
        autoCapitalize="none"
        value={u}
        onChangeText={setU}
      />
      <Field
        label="PIN do supervisor"
        keyboardType="number-pad"
        secureTextEntry
        maxLength={8}
        value={p}
        onChangeText={setP}
      />
      <View style={s.row}>
        <Btn title="Cancelar" onPress={onCancel} />
        <Btn
          kind="pri"
          title="Autorizar"
          disabled={!u || p.length < 4}
          onPress={() => onOk({ username: u, pin: p })}
        />
      </View>
    </View>
  );
}

/** Procura de comprador por nome, alcunha, código ou telefone; mostra o crédito disponível. */
export function BuyerPicker({
  svc,
  value,
  onChange,
  creditOnly,
}: {
  svc: Services;
  value: RefBuyer | null;
  onChange: (b: RefBuyer | null) => void;
  creditOnly?: boolean;
}) {
  const [q, setQ] = useState("");
  const [credit, setCredit] = useState<{
    open: number;
    available: number;
  } | null>(null);
  useEffect(() => {
    if (value)
      svc.pos
        .buyerCredit(value.uid)
        .then((c) => setCredit(c && { open: c.open, available: c.available }));
    else setCredit(null);
  }, [svc, value]);
  if (value)
    return (
      <View style={[s.tile, { borderColor: C.ocean500 }]}>
        <View style={{ flexDirection: "row", justifyContent: "space-between" }}>
          <View style={{ flex: 1 }}>
            <Text style={{ fontSize: 16, fontWeight: "800" }}>
              {value.fullName}
            </Text>
            <Text style={s.small}>
              {value.code}
              {value.nickname ? ` · ${value.nickname}` : ""}
              {value.market ? ` · ${value.market}` : ""}
            </Text>
          </View>
          <Btn title="Trocar" onPress={() => onChange(null)} />
        </View>
        {credit && value.creditAuthorized && (
          <Text style={s.text}>
            Em dívida {kz(credit.open)} · disponível{" "}
            <Text style={{ fontWeight: "800" }}>{kz(credit.available)}</Text>
          </Text>
        )}
      </View>
    );
  const t = q.trim().toLowerCase();
  const list = svc.pos.reference.buyers
    .filter(
      (b) =>
        b.isActive &&
        (!creditOnly || b.creditAuthorized) &&
        (!t ||
          [b.fullName, b.nickname, b.code, b.phone, b.taxId].some((x) =>
            x?.toLowerCase().includes(t),
          )),
    )
    .slice(0, 8);
  return (
    <View style={{ gap: 8 }}>
      <Field
        label={creditOnly ? "Comprador (com crédito)" : "Comprador (opcional)"}
        value={q}
        onChangeText={setQ}
        placeholder="Nome, alcunha, código ou telefone"
      />
      {(t || creditOnly) &&
        list.map((b) => (
          <Pressable
            key={b.uid}
            accessibilityRole="button"
            onPress={() => onChange(b)}
            style={s.tile}
          >
            <Text style={{ fontWeight: "700", fontSize: 15 }}>
              {b.code} · {b.fullName}
              {b.nickname ? ` (${b.nickname})` : ""}
            </Text>
            {b.creditAuthorized && (
              <Text style={s.small}>
                limite {kz(b.creditLimit)}
                {b.blockedByOverdue || b.status !== "ACTIVE"
                  ? " · BLOQUEADO"
                  : ""}
              </Text>
            )}
          </Pressable>
        ))}
    </View>
  );
}
