/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useState } from "react";
import { Link } from "@tanstack/react-router";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, qs } from "../../api/client";
import { fmtDateTime, fmtMoney } from "../../api/format";
import { AGT_STATUS, CASH_STATUS, DOC_TYPE, FSS_FINANCE } from "../../api/fss";
import { useSession } from "../../api/session";
import {
  Card,
  Chip,
  Empty,
  ErrorBox,
  Field,
  Loading,
  Modal,
  useToast,
} from "../../components/ui";

interface Session {
  uid: string;
  device: string;
  operatorName: string;
  openedAt: string;
  closedAt: string | null;
  openingFloat: number;
  expected: number | null;
  counted: number | null;
  difference: number | null;
  status: string;
  remarks: string | null;
}
interface Summary {
  session: Session & {
    verifiedAt: string | null;
    verifiedBy: string | null;
    landing: string | null;
  };
  expectedNow: number;
  tolerance: number;
  byMethod: { method: string; count: number; amount: number }[];
  movements: {
    uid: string;
    direction: string;
    amount: number;
    reason: string;
    at: string;
  }[];
  documents: {
    uid: string;
    documentNo: string;
    type: string;
    status: string;
    customer: string;
    gross: number;
    agtStatus: string;
    contingency: boolean;
  }[];
}

/** Sessões de caixa dos POS (FSS-RF-010, FSSR-011): abertura, fecho com contagem e conferência pelo Financeiro. */
export function Cash() {
  const [status, setStatus] = useState("");
  const [open, setOpen] = useState<string | null>(null);
  const q = useQuery({
    queryKey: ["fss", "cash", status],
    queryFn: () =>
      api.get<Session[]>(`/api/v1/fss/cash-sessions${qs({ status })}`),
    refetchInterval: 60_000,
  });
  return (
    <>
      <div>
        <h1>Caixa</h1>
        <div className="sub">
          Sessões de caixa dos terminais POS · diferenças acima da tolerância
          exigem justificação (FSSR-011)
        </div>
      </div>
      <Card
        flush
        title="Sessões"
        actions={
          <select
            className="input"
            style={{ width: 220 }}
            aria-label="Estado da sessão"
            value={status}
            onChange={(e) => setStatus(e.target.value)}
          >
            <option value="">Todas</option>
            {Object.entries(CASH_STATUS).map(([k, v]) => (
              <option key={k} value={k}>
                {v.label}
              </option>
            ))}
          </select>
        }
      >
        {q.error && <ErrorBox error={q.error} />}
        {!q.data ? (
          <Loading />
        ) : q.data.length === 0 ? (
          <Empty>Sem sessões de caixa. As sessões são abertas no POS.</Empty>
        ) : (
          <table>
            <thead>
              <tr>
                <th>Terminal</th>
                <th>Operador</th>
                <th>Abertura</th>
                <th>Fecho</th>
                <th className="r">Fundo</th>
                <th className="r">Esperado</th>
                <th className="r">Contado</th>
                <th className="r">Diferença</th>
                <th>Estado</th>
              </tr>
            </thead>
            <tbody>
              {q.data.map((s) => (
                <tr
                  key={s.uid}
                  className="click"
                  onClick={() => setOpen(s.uid)}
                >
                  <td className="bold">{s.device}</td>
                  <td>{s.operatorName}</td>
                  <td className="num">{fmtDateTime(s.openedAt)}</td>
                  <td className="num">{fmtDateTime(s.closedAt)}</td>
                  <td className="r num">{fmtMoney(s.openingFloat)}</td>
                  <td className="r num">{fmtMoney(s.expected)}</td>
                  <td className="r num">{fmtMoney(s.counted)}</td>
                  <td className={`r num${s.difference ? " down" : ""}`}>
                    {s.difference === null ? "—" : fmtMoney(s.difference)}
                  </td>
                  <td>
                    <Chip kind={CASH_STATUS[s.status]?.chip}>
                      {CASH_STATUS[s.status]?.label ?? s.status}
                    </Chip>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </Card>
      {open && <SessionModal uid={open} onClose={() => setOpen(null)} />}
    </>
  );
}

function SessionModal({ uid, onClose }: { uid: string; onClose: () => void }) {
  const { hasRole } = useSession();
  const [remarks, setRemarks] = useState("");
  const qc = useQueryClient();
  const toast = useToast();
  const q = useQuery({
    queryKey: ["fss", "cash", uid],
    queryFn: () => api.get<Summary>(`/api/v1/fss/cash-sessions/${uid}`),
  });
  const verify = useMutation({
    mutationFn: () =>
      api.post(`/api/v1/fss/cash-sessions/${uid}/verify`, {
        remarks: remarks || null,
      }),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: ["fss", "cash"] });
      toast("Caixa conferida.");
      onClose();
    },
  });
  const s = q.data?.session;
  const over =
    s?.difference !== null &&
    s?.difference !== undefined &&
    Math.abs(s.difference) > (q.data?.tolerance ?? 0);
  return (
    <Modal
      title={s ? `Caixa ${s.device} · ${s.operatorName}` : "Caixa"}
      onClose={onClose}
      wide
      footer={
        <>
          <button className="btn" onClick={onClose}>
            Fechar
          </button>
          {s?.status === "CLOSED" && hasRole(...FSS_FINANCE) && (
            <button
              className="btn pri"
              disabled={verify.isPending || (over && remarks.trim().length < 5)}
              onClick={() => verify.mutate()}
            >
              Conferir caixa
            </button>
          )}
        </>
      }
    >
      {!q.data || !s ? (
        <Loading />
      ) : (
        <>
          <div className="grid g3">
            <div>
              <div className="small muted">Fundo inicial</div>
              <b className="num">{fmtMoney(s.openingFloat)}</b>
            </div>
            <div>
              <div className="small muted">
                {s.status === "OPEN" ? "Esperado agora" : "Esperado no fecho"}
              </div>
              <b className="num">
                {fmtMoney(
                  s.status === "OPEN" ? q.data.expectedNow : s.expected,
                )}
              </b>
            </div>
            <div>
              <div className="small muted">Contado / diferença</div>
              <b className={`num${over ? " down" : ""}`}>
                {fmtMoney(s.counted)} /{" "}
                {s.difference === null ? "—" : fmtMoney(s.difference)}
              </b>
            </div>
          </div>
          {s.remarks && (
            <div className="banner a">
              Justificação do operador: {s.remarks}
            </div>
          )}
          {s.verifiedAt && (
            <div className="banner b">
              Conferida por {s.verifiedBy} em {fmtDateTime(s.verifiedAt)}.
            </div>
          )}
          <h3>Recebimentos por meio</h3>
          {q.data.byMethod.length === 0 ? (
            <Empty>Sem recebimentos.</Empty>
          ) : (
            q.data.byMethod.map((m) => (
              <div key={m.method} className="rule">
                <span>
                  {m.method} ({m.count})
                </span>
                <b className="num" style={{ marginLeft: "auto" }}>
                  {fmtMoney(m.amount)}
                </b>
              </div>
            ))
          )}
          {q.data.movements.length > 0 && (
            <>
              <h3>Entradas e saídas de numerário</h3>
              {q.data.movements.map((m) => (
                <div key={m.uid} className="rule">
                  <span>
                    {fmtDateTime(m.at)} · {m.reason}
                  </span>
                  <b
                    className={`num${m.direction === "OUT" ? " down" : ""}`}
                    style={{ marginLeft: "auto" }}
                  >
                    {m.direction === "OUT" ? "−" : "+"}
                    {fmtMoney(m.amount)}
                  </b>
                </div>
              ))}
            </>
          )}
          <h3>Documentos ({q.data.documents.length})</h3>
          <table>
            <tbody>
              {q.data.documents.map((d) => (
                <tr key={d.uid}>
                  <td>
                    <Link
                      to="/sales/$uid"
                      params={{ uid: d.uid }}
                      onClick={onClose}
                    >
                      {d.documentNo}
                    </Link>
                    {d.contingency && " ⚡"}
                    {d.status === "A" && <Chip kind="r">anulado</Chip>}
                  </td>
                  <td className="small">{DOC_TYPE[d.type]}</td>
                  <td>{d.customer}</td>
                  <td className="r num">{fmtMoney(d.gross)}</td>
                  <td>
                    <Chip kind={AGT_STATUS[d.agtStatus]?.chip}>
                      {AGT_STATUS[d.agtStatus]?.label}
                    </Chip>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
          {s.status === "CLOSED" && hasRole(...FSS_FINANCE) && (
            <Field
              label={`Observações da conferência${over ? " * (diferença acima da tolerância)" : ""}`}
              full
            >
              <textarea
                className="input"
                value={remarks}
                onChange={(e) => setRemarks(e.target.value)}
              />
            </Field>
          )}
          <ErrorBox error={verify.error} />
        </>
      )}
    </Modal>
  );
}
