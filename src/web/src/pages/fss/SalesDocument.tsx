/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useEffect, useState } from "react";
import { Link, useParams } from "@tanstack/react-router";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import QRCode from "qrcode";
import { api } from "../../api/client";
import { fmtDate, fmtDateTime, fmtMoney, fmtNum } from "../../api/format";
import {
  AGT_STATUS,
  DOC_TYPE,
  FSS_FINANCE,
  type DocumentView,
} from "../../api/fss";
import { useSession } from "../../api/session";
import {
  Card,
  Chip,
  ErrorBox,
  Field,
  Loading,
  Modal,
  useToast,
} from "../../components/ui";
import { CrumbLabel } from "../../components/Crumbs";

/** Documento fiscal (FSS-RF-004/005/012): visualização A4 imprimível com QR AGT, assinatura, pagamentos, retificações e estado AGT. */
export function SalesDocument() {
  const { uid } = useParams({ strict: false }) as { uid: string };
  const { hasRole } = useSession();
  const qc = useQueryClient();
  const [modal, setModal] = useState<"cancel" | "nc" | null>(null);
  const [copy, setCopy] = useState<string | null>(null);
  const q = useQuery({
    queryKey: ["fss", "document", uid],
    queryFn: () => api.get<DocumentView>(`/api/v1/fss/documents/${uid}`),
  });
  const print = useMutation({
    mutationFn: () =>
      api.post<{ copyLabel: string }>(`/api/v1/fss/documents/${uid}/print`),
    onSuccess: (r) => {
      setCopy(r.copyLabel);
      qc.invalidateQueries({ queryKey: ["fss", "document", uid] });
      setTimeout(() => window.print(), 50);
    },
  });
  if (q.isPending) return <Loading />;
  if (q.error) return <ErrorBox error={q.error} />;
  const { document: d } = q.data;
  const cancelled = d.status === "A";
  const canRectify =
    hasRole(...FSS_FINANCE) &&
    !cancelled &&
    (d.type === "FT" || d.type === "FR");
  return (
    <>
      <div className="between no-print">
        <div>
          <CrumbLabel label={d.documentNo} />
          <h1>
            {d.documentNo} {cancelled && <Chip kind="r">Anulado</Chip>}{" "}
            {d.contingency && <Chip kind="a">Contingência</Chip>}
          </h1>
          <div className="sub">
            {DOC_TYPE[d.type]} · emitido por {d.operatorName} em{" "}
            {fmtDateTime(d.systemEntryAt)}
            {d.deviceId ? " no POS" : " no backoffice"}
          </div>
        </div>
        <div className="row" style={{ gap: 8 }}>
          <button
            className="btn"
            onClick={() => print.mutate()}
            disabled={print.isPending}
          >
            🖨 Imprimir {d.printCount > 0 ? `(${d.printCount + 1}.ª via)` : ""}
          </button>
          {canRectify && (
            <button className="btn" onClick={() => setModal("nc")}>
              Nota de crédito
            </button>
          )}
          {hasRole(...FSS_FINANCE) && !cancelled && (
            <button className="btn danger" onClick={() => setModal("cancel")}>
              Anular
            </button>
          )}
        </div>
      </div>
      <div className="row" style={{ alignItems: "flex-start" }}>
        <div style={{ flex: 1.7 }}>
          <InvoiceA4
            view={q.data}
            copyLabel={
              copy ??
              (d.printCount === 0 ? "Original" : `${d.printCount}.ª via`)
            }
          />
        </div>
        <div className="col no-print" style={{ flex: 1 }}>
          <Card title="Estado">
            <div className="rule">
              <span>AGT</span>
              <span style={{ marginLeft: "auto" }}>
                <Chip kind={AGT_STATUS[d.agtStatus]?.chip}>
                  {AGT_STATUS[d.agtStatus]?.label ?? d.agtStatus}
                </Chip>
              </span>
            </div>
            {d.agt.map((a, i) => (
              <div key={i} className="small muted">
                {fmtDateTime(a.submittedAt)} · {a.result}
                {a.errorCode ? ` · ${a.errorCode} ${a.errorDesc}` : ""}
              </div>
            ))}
            {d.open !== null && d.open !== undefined && d.type === "FT" && (
              <div className="rule">
                <span>Por pagar</span>
                <b className="num" style={{ marginLeft: "auto" }}>
                  {fmtMoney(d.open)}
                </b>
              </div>
            )}
            {d.landingCode && (
              <div className="rule">
                <span>Lote</span>
                <Link
                  style={{ marginLeft: "auto" }}
                  to="/landings/$uid"
                  params={{ uid: d.landingUid! }}
                >
                  {d.landingCode}
                </Link>
              </div>
            )}
            {d.fishingCode && (
              <div className="rule">
                <span>Pesca</span>
                <Link
                  style={{ marginLeft: "auto" }}
                  to="/fishing/$uid"
                  params={{ uid: d.fishingUid! }}
                >
                  {d.fishingCode}
                </Link>
              </div>
            )}
            {d.buyerUid && (
              <div className="rule">
                <span>Comprador</span>
                <Link
                  style={{ marginLeft: "auto" }}
                  to="/buyers/$uid"
                  params={{ uid: d.buyerUid }}
                >
                  {d.buyerCode}
                </Link>
              </div>
            )}
          </Card>
          {d.creditNotes.length > 0 && (
            <Card title="Retificações">
              {d.creditNotes.map((n) => (
                <div key={n.uid} className="rule">
                  <Link to="/sales/$uid" params={{ uid: n.uid }}>
                    {n.documentNo}
                  </Link>
                  <span className="num" style={{ marginLeft: "auto" }}>
                    {fmtMoney(-n.grossTotal)}
                  </span>
                </div>
              ))}
            </Card>
          )}
          {d.payments.length > 0 && (
            <Card title="Pagamentos">
              {d.payments.map((p) => (
                <div key={p.uid}>
                  <div className="rule">
                    <span>
                      {p.methodName}
                      {p.reference ? ` · ${p.reference}` : ""}
                      {p.status === "REVERSED" && (
                        <Chip kind="r">estornado</Chip>
                      )}
                    </span>
                    <b className="num" style={{ marginLeft: "auto" }}>
                      {fmtMoney(p.amount)}
                    </b>
                  </div>
                  {p.allocations.map((a) => (
                    <div
                      key={a.documentUid}
                      className="small muted"
                      style={{ paddingLeft: 12 }}
                    >
                      ↳{" "}
                      <Link to="/sales/$uid" params={{ uid: a.documentUid }}>
                        {a.documentNo}
                      </Link>{" "}
                      {fmtMoney(a.amount)}
                    </div>
                  ))}
                </div>
              ))}
            </Card>
          )}
          <Card title="Integridade">
            <div className="small muted" style={{ wordBreak: "break-all" }}>
              Hash da cadeia: <code>{d.chainHash}</code>
            </div>
            <div className="small muted">
              Assinatura JWS RS256 ·{" "}
              {d.signature ? `${d.signature.length} caracteres` : "—"}
            </div>
          </Card>
        </div>
      </div>
      {modal === "cancel" && (
        <CancelModal
          uid={uid}
          documentNo={d.documentNo}
          onClose={() => setModal(null)}
        />
      )}
      {modal === "nc" && (
        <CreditNoteModal view={q.data} onClose={() => setModal(null)} />
      )}
    </>
  );
}

/** Layout A4 do documento fiscal — campos obrigatórios do Decreto Presidencial 71/25 (Regime Jurídico das Faturas) e especificação técnica da AGT. */
export function InvoiceA4({
  view,
  copyLabel,
}: {
  view: DocumentView;
  copyLabel: string;
}) {
  const { document: d, issuer } = view;
  const [qr, setQr] = useState<string | null>(null);
  useEffect(() => {
    if (d.qr)
      QRCode.toDataURL(d.qr, {
        margin: 0,
        width: 140,
        errorCorrectionLevel: "M",
      }).then(setQr);
  }, [d.qr]);
  const byTax = Object.values(
    d.lines.reduce<
      Record<string, { code: string; pct: number; base: number; tax: number }>
    >((a, l) => {
      const k = `${l.taxCode}${l.taxPercent}`;
      a[k] ??= { code: l.taxCode, pct: l.taxPercent, base: 0, tax: 0 };
      a[k].base += l.netAmount;
      a[k].tax += l.taxAmount;
      return a;
    }, {}),
  );
  return (
    <div className="a4" data-testid="invoice">
      {d.status === "A" && <div className="a4-void">ANULADO</div>}
      <div className="between" style={{ alignItems: "flex-start" }}>
        <div>
          <div
            style={{ fontSize: 20, fontWeight: 800, color: "var(--ocean-700)" }}
          >
            {issuer.name}
          </div>
          <div className="small">{issuer.address}</div>
          <div className="small">NIF {issuer.taxId}</div>
        </div>
        <div style={{ textAlign: "right" }}>
          <div className="small muted">{copyLabel}</div>
          <div style={{ fontSize: 17, fontWeight: 700 }}>
            {DOC_TYPE[d.type]}
          </div>
          <div className="bold">{d.documentNo}</div>
          <div className="small">
            Data {fmtDate(d.date)}
            {d.dueDate ? ` · Vencimento ${fmtDate(d.dueDate)}` : ""}
          </div>
        </div>
      </div>
      <div className="a4-box">
        <div className="small muted">Cliente</div>
        <b>{d.customerName}</b>
        {d.buyerCode && <span className="small muted"> ({d.buyerCode})</span>}
        <div className="small">
          NIF{" "}
          {d.customerTaxId === "999999999"
            ? "Consumidor final"
            : d.customerTaxId}
        </div>
      </div>
      {d.reference && (
        <div className="small">
          Referente a <b>{d.reference.documentNo}</b>
          {d.reason ? ` — Motivo: ${d.reason}` : ""}
        </div>
      )}
      {d.type === "RC" ? (
        <table className="a4-t">
          <thead>
            <tr>
              <th>Documento liquidado</th>
              <th className="r">Valor</th>
            </tr>
          </thead>
          <tbody>
            {d.payments
              .flatMap((p) => p.allocations)
              .map((a) => (
                <tr key={a.documentUid}>
                  <td>{a.documentNo}</td>
                  <td className="r num">{fmtMoney(a.amount)}</td>
                </tr>
              ))}
          </tbody>
        </table>
      ) : (
        <table className="a4-t">
          <thead>
            <tr>
              <th>Cód.</th>
              <th>Descrição</th>
              <th className="r">Qtd.</th>
              <th>Un.</th>
              <th className="r">Preço</th>
              <th className="r">Desc.</th>
              <th className="r">IVA</th>
              <th className="r">Valor</th>
            </tr>
          </thead>
          <tbody>
            {d.lines.map((l) => (
              <tr key={l.uid}>
                <td>{l.productCode}</td>
                <td>
                  {l.description}
                  {l.exemptionCode ? ` (${l.exemptionCode})` : ""}
                </td>
                <td className="r num">{fmtNum(l.quantity, 2)}</td>
                <td>{l.uom}</td>
                <td className="r num">{fmtNum(l.unitPriceBase, 2)}</td>
                <td className="r num">
                  {l.discount ? fmtNum(l.discount, 2) : ""}
                </td>
                <td className="r">{l.taxPercent}%</td>
                <td className="r num">{fmtNum(l.netAmount, 2)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
      <div
        className="between"
        style={{ alignItems: "flex-end", marginTop: 12 }}
      >
        <div>
          {d.type !== "RC" && (
            <table className="a4-t" style={{ width: 300 }}>
              <thead>
                <tr>
                  <th>Imposto</th>
                  <th className="r">Incidência</th>
                  <th className="r">Valor</th>
                </tr>
              </thead>
              <tbody>
                {byTax.map((t) => (
                  <tr key={t.code + t.pct}>
                    <td>
                      IVA {t.code} {t.pct}%
                    </td>
                    <td className="r num">{fmtNum(t.base, 2)}</td>
                    <td className="r num">{fmtNum(t.tax, 2)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
          {d.payments.length > 0 && d.type !== "FT" && (
            <div className="small" style={{ marginTop: 6 }}>
              Pago:{" "}
              {d.payments
                .map(
                  (p) =>
                    `${p.methodName} ${fmtNum(p.amount, 2)}${p.reference ? ` (${p.reference})` : ""}`,
                )
                .join(" · ")}
            </div>
          )}
        </div>
        <table className="a4-tot num">
          <tbody>
            {d.type !== "RC" && (
              <>
                <tr>
                  <td>Total ilíquido</td>
                  <td className="r">{fmtNum(d.netTotal, 2)}</td>
                </tr>
                <tr>
                  <td>Total IVA</td>
                  <td className="r">{fmtNum(d.taxPayable, 2)}</td>
                </tr>
              </>
            )}
            <tr className="bold">
              <td>Total ({d.currency === "AOA" ? "Kz" : d.currency})</td>
              <td className="r">{fmtNum(d.grossTotal, 2)}</td>
            </tr>
          </tbody>
        </table>
      </div>
      <div className="a4-foot">
        {qr && <img src={qr} alt="Código QR AGT" width={100} height={100} />}
        <div className="small">
          <div>
            <b>{view.shortSignature}</b> — Processado por programa validado n.º{" "}
            {issuer.validationNo || "(a atribuir pela AGT)"} · {issuer.software}
          </div>
          {d.contingency && (
            <div>
              Documento emitido em modo de contingência — comunicado à AGT após
              restabelecimento da ligação.
            </div>
          )}
          {d.type === "FT" && (
            <div>
              Os bens/serviços foram colocados à disposição do adquirente na
              data do documento.
            </div>
          )}
          <div className="muted">
            Operador: {d.operatorName} · {fmtDateTime(d.systemEntryAt)}
            {d.fishingCode ? ` · Pesca ${d.fishingCode}` : ""}
            {d.landingCode ? ` · Lote ${d.landingCode}` : ""}
          </div>
        </div>
      </div>
    </div>
  );
}

function CancelModal({
  uid,
  documentNo,
  onClose,
}: {
  uid: string;
  documentNo: string;
  onClose: () => void;
}) {
  const [reason, setReason] = useState("");
  const qc = useQueryClient();
  const toast = useToast();
  const m = useMutation({
    mutationFn: () =>
      api.post(`/api/v1/fss/documents/${uid}/cancel`, { reason }),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: ["fss"] });
      toast(`${documentNo} anulado.`);
      onClose();
    },
  });
  return (
    <Modal
      title={`Anular ${documentNo}`}
      onClose={onClose}
      footer={
        <>
          <button className="btn" onClick={onClose}>
            Voltar
          </button>
          <button
            className="btn danger"
            disabled={reason.trim().length < 5 || m.isPending}
            onClick={() => m.mutate()}
          >
            Anular documento
          </button>
        </>
      }
    >
      <div className="banner a">
        A anulação é comunicada à AGT, devolve o stock ao lote e estorna os
        pagamentos. Use-a só para documentos emitidos por engano; para
        devoluções emita uma nota de crédito.
      </div>
      <Field label="Motivo *" full>
        <textarea
          className="input"
          value={reason}
          onChange={(e) => setReason(e.target.value)}
        />
      </Field>
      <ErrorBox error={m.error} />
    </Modal>
  );
}

function CreditNoteModal({
  view,
  onClose,
}: {
  view: DocumentView;
  onClose: () => void;
}) {
  const d = view.document;
  const [reason, setReason] = useState("");
  const [qty, setQty] = useState<Record<string, string>>({});
  const [uid] = useState(() => crypto.randomUUID());
  const qc = useQueryClient();
  const toast = useToast();
  const lines = d.lines
    .map((l) => ({ lineUid: l.uid, quantity: Number(qty[l.uid] ?? 0) }))
    .filter((l) => l.quantity > 0);
  const total = d.lines.reduce(
    (a, l) =>
      a + Number(qty[l.uid] ?? 0) * l.unitPrice * (1 + l.taxPercent / 100),
    0,
  );
  const m = useMutation({
    mutationFn: () =>
      api.post<DocumentView>(`/api/v1/fss/documents/${d.uid}/credit-note`, {
        uid,
        reason,
        lines,
      }),
    onSuccess: async (v) => {
      await qc.invalidateQueries({ queryKey: ["fss"] });
      toast(`${v.document.documentNo} emitida.`);
      onClose();
    },
  });
  return (
    <Modal
      title={`Nota de crédito sobre ${d.documentNo}`}
      onClose={onClose}
      footer={
        <>
          <button className="btn" onClick={onClose}>
            Cancelar
          </button>
          <button
            className="btn pri"
            disabled={!lines.length || reason.trim().length < 5 || m.isPending}
            onClick={() => m.mutate()}
          >
            Emitir NC · {fmtMoney(total)}
          </button>
        </>
      }
    >
      <table>
        <thead>
          <tr>
            <th>Produto</th>
            <th className="r">Faturado</th>
            <th className="r">A creditar</th>
          </tr>
        </thead>
        <tbody>
          {d.lines.map((l) => (
            <tr key={l.uid}>
              <td>{l.description}</td>
              <td className="r num">{fmtNum(l.quantity, 2)}</td>
              <td className="r">
                <input
                  className="input num"
                  style={{ width: 90, textAlign: "right" }}
                  type="number"
                  min="0"
                  max={l.quantity}
                  step="0.5"
                  aria-label={`Quantidade a creditar de ${l.description}`}
                  value={qty[l.uid] ?? ""}
                  onChange={(e) => setQty({ ...qty, [l.uid]: e.target.value })}
                />
              </td>
            </tr>
          ))}
        </tbody>
      </table>
      <Field label="Motivo *" full>
        <textarea
          className="input"
          placeholder="Ex.: devolução de caixas por falta de qualidade"
          value={reason}
          onChange={(e) => setReason(e.target.value)}
        />
      </Field>
      <div className="small muted">
        O total creditado não pode exceder o valor por regularizar do documento
        (FSSR-008).
      </div>
      <ErrorBox error={m.error} />
    </Modal>
  );
}
