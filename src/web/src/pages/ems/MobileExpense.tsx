/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useCallback, useEffect, useState } from "react";
import { Link } from "@tanstack/react-router";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { api, qs } from "../../api/client";
import {
  blobToDataUrl,
  compressImage,
  enqueue,
  flushQueue,
  readQueue,
  useEmsLookups,
  type QueuedExpense,
} from "../../api/ems";
import { fmtMoney } from "../../api/format";
import { today } from "../../api/fss";
import { useVessels } from "../../api/hooks";
import { useSession } from "../../api/session";

const QUICK = ["FUEL", "ICE", "VICTUALS", "MAINT", "TRANSPORT", "OTHER"];
const ICON: Record<string, string> = {
  FUEL: "⛽",
  ICE: "🧊",
  VICTUALS: "🍞",
  MAINT: "🔧",
  TRANSPORT: "🚚",
  OTHER: "🧾",
};

/**
 * Registo rápido de despesas no telemóvel (EMS-RF-001, EMS-RN-001/004): fotografia do talão comprimida no dispositivo,
 * fila local quando não há rede e envio automático quando a ligação volta (UID gerado no telemóvel → reenvio idempotente).
 */
export function MobileExpense() {
  const { me } = useSession();
  const lk = useEmsLookups();
  const vessels = useVessels();
  const qc = useQueryClient();
  const [v, setV] = useState({
    categoryId: "",
    vesselId: "",
    fishingUid: "",
    amount: "",
    vat: false,
    description: "",
    quantity: "",
  });
  const [photo, setPhoto] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [queue, setQueue] = useState<QueuedExpense[]>(() => readQueue());
  const [online, setOnline] = useState(
    typeof navigator === "undefined" ? true : navigator.onLine,
  );
  const [msg, setMsg] = useState<{
    kind: "ok" | "warn" | "err";
    text: string;
  } | null>(null);
  const fishing = useQuery({
    queryKey: ["fishing", "mobile", v.vesselId],
    enabled: !!v.vesselId && online,
    queryFn: () =>
      api.get<
        { uid: string; code: string; status: string; vesselId: number }[]
      >(
        `/api/v1/fps/fishing${qs({ vesselId: v.vesselId, from: new Date(Date.now() - 30 * 86_400_000).toISOString() })}`,
      ),
  });
  const cats = (lk.data?.categories ?? [])
    .filter((c) => QUICK.includes(c.code))
    .sort((a, b) => QUICK.indexOf(a.code) - QUICK.indexOf(b.code));
  const cat = cats.find((c) => String(c.id) === v.categoryId);

  const flush = useCallback(async () => {
    if (!navigator.onLine || readQueue().length === 0) return;
    const r = await flushQueue();
    setQueue(readQueue());
    if (r.sent || r.failed) await qc.invalidateQueries({ queryKey: ["ems"] });
    if (r.drafts.length)
      setMsg({
        kind: "warn",
        text: `Ficou em rascunho (corrigir na web): ${r.drafts.join(" · ")}`,
      });
    else if (r.sent)
      setMsg({
        kind: "ok",
        text: `${r.sent} despesa(s) enviada(s) para aprovação.`,
      });
  }, [qc]);

  useEffect(() => {
    const on = () => {
      setOnline(true);
      void flush();
    };
    const off = () => setOnline(false);
    window.addEventListener("online", on);
    window.addEventListener("offline", off);
    void flush();
    return () => {
      window.removeEventListener("online", on);
      window.removeEventListener("offline", off);
    };
  }, [flush]);

  async function onPhoto(f: File | undefined) {
    if (!f) return;
    try {
      setPhoto(
        await blobToDataUrl(
          await compressImage(f, lk.data?.receiptMaxKb ?? 300),
        ),
      );
    } catch (e) {
      setMsg({ kind: "err", text: e instanceof Error ? e.message : String(e) });
    }
  }

  async function save() {
    setBusy(true);
    setMsg(null);
    const gross = Number(v.amount);
    const net = v.vat ? Math.round((gross / 1.14) * 100) / 100 : gross;
    const item: QueuedExpense = {
      uid: crypto.randomUUID(),
      submit: true,
      queuedAt: new Date().toISOString(),
      receipt: photo ?? undefined,
      body: {
        categoryId: Number(v.categoryId),
        expenseDate: today(),
        description: v.description || cat?.name,
        vesselId: v.vesselId ? Number(v.vesselId) : null,
        fishingUid: v.fishingUid || null,
        netAmount: net,
        taxAmount: Math.round((gross - net) * 100) / 100,
        supplierDocType: photo ? "VD" : "NONE",
        quantity: v.quantity ? Number(v.quantity) : null,
        uomCode: cat?.code === "FUEL" && v.quantity ? "LTR" : null,
        currency: "AOA",
        origin: "MOBILE",
      },
    };
    enqueue(item);
    setQueue(readQueue());
    setV({ ...v, amount: "", description: "", quantity: "" });
    setPhoto(null);
    if (navigator.onLine) await flush();
    else
      setMsg({
        kind: "warn",
        text: "Sem rede: a despesa fica guardada no telemóvel e é enviada quando a ligação voltar.",
      });
    setBusy(false);
  }

  const ok =
    !!v.categoryId &&
    Number(v.amount) > 0 &&
    (!cat?.requiresVessel || !!v.vesselId) &&
    (!cat?.requiresReceipt || !!photo);
  const vf = (fishing.data ?? [])
    .filter(
      (f) =>
        String(f.vesselId) === v.vesselId &&
        ["IN_PROGRESS", "PENDING", "COMPLETED", "PLANNED"].includes(f.status),
    )
    .reverse()
    .slice(0, 6);
  return (
    <div className="mobile">
      <header className="m-top">
        <b>Nova despesa</b>
        <span className={`chip ${online ? "g" : "a"}`}>
          {online ? "em linha" : "sem rede"}
        </span>
      </header>
      <div className="m-body">
        <div className="small muted">{me?.displayName}</div>
        <div className="m-cats" role="group" aria-label="Categoria">
          {cats.map((c) => (
            <button
              key={c.id}
              type="button"
              className={`m-cat${String(c.id) === v.categoryId ? " on" : ""}`}
              onClick={() => setV({ ...v, categoryId: String(c.id) })}
            >
              <span>{ICON[c.code]}</span>
              {c.name.split(" ")[0]}
            </button>
          ))}
        </div>
        <label className="m-field">
          Valor pago (Kz)
          <input
            className="input num m-amount"
            type="number"
            inputMode="decimal"
            min="0"
            value={v.amount}
            onChange={(e) => setV({ ...v, amount: e.target.value })}
          />
        </label>
        <label
          className="small"
          style={{
            display: "flex",
            flexDirection: "row",
            gap: 8,
            alignItems: "center",
          }}
        >
          <input
            type="checkbox"
            checked={v.vat}
            onChange={(e) => setV({ ...v, vat: e.target.checked })}
          />{" "}
          Inclui IVA 14 %
        </label>
        {cat?.code === "FUEL" && (
          <label className="m-field">
            Litros
            <input
              className="input num"
              type="number"
              inputMode="decimal"
              value={v.quantity}
              onChange={(e) => setV({ ...v, quantity: e.target.value })}
            />
          </label>
        )}
        <label className="m-field">
          Embarcação{cat?.requiresVessel ? " *" : ""}
          <select
            className="input"
            value={v.vesselId}
            onChange={(e) =>
              setV({ ...v, vesselId: e.target.value, fishingUid: "" })
            }
          >
            <option value="">—</option>
            {vessels.data?.map((x) => (
              <option key={x.id} value={x.id}>
                {x.name}
              </option>
            ))}
          </select>
        </label>
        {vf.length > 0 && (
          <label className="m-field">
            Pesca
            <select
              className="input"
              value={v.fishingUid}
              onChange={(e) => setV({ ...v, fishingUid: e.target.value })}
            >
              <option value="">—</option>
              {vf.map((x) => (
                <option key={x.uid} value={x.uid}>
                  {x.code}
                </option>
              ))}
            </select>
          </label>
        )}
        <label className="m-field">
          Descrição
          <input
            className="input"
            value={v.description}
            placeholder={cat?.name}
            onChange={(e) => setV({ ...v, description: e.target.value })}
          />
        </label>
        <label className="btn m-photo">
          {photo ? "✓ Talão fotografado — repetir" : "📷 Fotografar talão"}
          <input
            type="file"
            accept="image/*"
            capture="environment"
            hidden
            aria-label="Fotografia do talão"
            onChange={(e) => onPhoto(e.target.files?.[0])}
          />
        </label>
        {photo && (
          <img
            src={photo}
            alt="Talão"
            style={{ maxHeight: 160, borderRadius: 8, alignSelf: "center" }}
          />
        )}
        <button
          className="btn pri m-send"
          disabled={!ok || busy}
          onClick={save}
        >
          {busy
            ? "A enviar…"
            : online
              ? "Enviar para aprovação"
              : "Guardar no telemóvel"}
        </button>
        {msg && (
          <div
            className={`banner ${msg.kind === "ok" ? "g" : msg.kind === "warn" ? "a" : "r"}`}
          >
            {msg.text}
          </div>
        )}
        {queue.length > 0 && (
          <div className="card" style={{ padding: 12 }}>
            <b>Por enviar ({queue.length})</b>
            {queue.map((q) => (
              <div key={q.uid} className="rule">
                <span>
                  {String(q.body.description ?? "")}
                  {q.error && <div className="small down">{q.error}</div>}
                </span>
                <span className="num" style={{ marginLeft: "auto" }}>
                  {fmtMoney(
                    Number(q.body.netAmount) + Number(q.body.taxAmount),
                  )}
                </span>
              </div>
            ))}
            {online && (
              <button className="btn" onClick={() => void flush()}>
                Tentar enviar agora
              </button>
            )}
          </div>
        )}
        <Link to="/expenses" className="small">
          Ver as minhas despesas
        </Link>
      </div>
    </div>
  );
}
