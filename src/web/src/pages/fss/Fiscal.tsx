/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useState } from "react";
import { Link } from "@tanstack/react-router";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "../../api/client";
import { fmtDateTime, fmtNum } from "../../api/format";
import { AGT_STATUS, DOC_TYPE, daysAgo, today } from "../../api/fss";
import {
  Card,
  Chip,
  Empty,
  ErrorBox,
  Field,
  Loading,
  Modal,
  Tabs,
  useToast,
} from "../../components/ui";

interface Series {
  id: number;
  code: string;
  docType: string;
  year: number;
  establishment: string;
  deviceId: string | null;
  device: string | null;
  contingency: boolean;
  firstNo: number;
  lastNo: number | null;
  nextNo: number;
  status: string;
  issued: number;
}
interface AgtState {
  mode: string;
  documents: { status: string; count: number }[];
  pendingContingency: number;
  submissions: {
    uid: string;
    requestId: string | null;
    submittedAt: string;
    count: number;
    status: string;
    http: number | null;
  }[];
  rejected: { uid: string; documentNo: string; error: string | null }[];
}

/** Fiscal (FSS-RF-011/015): séries AGT por posto, envio e estado na AGT, exportação SAF-T (AO). */
export function Fiscal() {
  const [tab, setTab] = useState<"agt" | "series" | "saft">("agt");
  return (
    <>
      <div>
        <h1>Fiscal</h1>
        <div className="sub">
          Faturação eletrónica AGT · séries · SAF-T (AO)
        </div>
      </div>
      <Tabs
        value={tab}
        onChange={setTab}
        tabs={[
          ["agt", "Estado AGT"],
          ["series", "Séries"],
          ["saft", "SAF-T (AO)"],
        ]}
      />
      {tab === "agt" && <AgtTab />}
      {tab === "series" && <SeriesTab />}
      {tab === "saft" && <SaftTab />}
    </>
  );
}

function AgtTab() {
  const qc = useQueryClient();
  const toast = useToast();
  const q = useQuery({
    queryKey: ["fss", "agt"],
    queryFn: () => api.get<AgtState>("/api/v1/fss/agt"),
    refetchInterval: 30_000,
  });
  const run = useMutation({
    mutationFn: () =>
      api.post<{ sent: number; batches: number; errors: number }>(
        "/api/v1/fss/agt/run",
      ),
    onSuccess: async (r) => {
      await qc.invalidateQueries({ queryKey: ["fss"] });
      toast(`${r.sent} documento(s) enviados em ${r.batches} lote(s).`);
    },
  });
  if (!q.data) return q.error ? <ErrorBox error={q.error} /> : <Loading />;
  const count = (s: string) =>
    q.data.documents.find((d) => d.status === s)?.count ?? 0;
  return (
    <>
      {q.data.mode === "SIMULATOR" && (
        <div className="banner a">
          Modo <b>simulador</b>: os documentos são validados localmente segundo
          a especificação da AGT. Para produção configure
          HortoGest:Agt:Mode=HTTP e as credenciais de homologação.
        </div>
      )}
      <div className="grid g4">
        {["PENDING", "SENT", "VALID", "INVALID"].map((s) => (
          <div key={s} className="card kpi">
            <div className="label">{AGT_STATUS[s].label}</div>
            <div
              className={`val num${s === "INVALID" && count(s) ? " down" : ""}`}
            >
              {fmtNum(count(s))}
            </div>
            {s === "PENDING" && (
              <div className="delta muted">
                {q.data.pendingContingency} em contingência
              </div>
            )}
          </div>
        ))}
      </div>
      <div className="between">
        <span className="small muted">
          O envio automático corre a cada 2 minutos (lotes de até 30
          documentos).
        </span>
        <button
          className="btn pri"
          disabled={run.isPending}
          onClick={() => run.mutate()}
        >
          {run.isPending ? "A enviar…" : "Enviar agora"}
        </button>
      </div>
      <ErrorBox error={run.error} />
      {q.data.rejected.length > 0 && (
        <Card flush title="Documentos rejeitados">
          <table>
            <thead>
              <tr>
                <th>Documento</th>
                <th>Erro AGT</th>
              </tr>
            </thead>
            <tbody>
              {q.data.rejected.map((r) => (
                <tr key={r.uid}>
                  <td>
                    <Link to="/sales/$uid" params={{ uid: r.uid }}>
                      {r.documentNo}
                    </Link>
                  </td>
                  <td className="down">{r.error}</td>
                </tr>
              ))}
            </tbody>
          </table>
          <div className="small muted" style={{ padding: "10px 14px" }}>
            Corrija com nota de crédito e nova fatura (ou anulação) — o
            documento original não pode ser alterado.
          </div>
        </Card>
      )}
      <Card flush title="Últimos envios">
        {q.data.submissions.length === 0 ? (
          <Empty>Sem envios.</Empty>
        ) : (
          <table>
            <thead>
              <tr>
                <th>Enviado</th>
                <th>Pedido AGT</th>
                <th className="r">Documentos</th>
                <th>Resultado</th>
                <th>HTTP</th>
              </tr>
            </thead>
            <tbody>
              {q.data.submissions.map((s) => (
                <tr key={s.uid}>
                  <td className="num">{fmtDateTime(s.submittedAt)}</td>
                  <td className="small">{s.requestId ?? "—"}</td>
                  <td className="r num">{s.count}</td>
                  <td>{s.status}</td>
                  <td>{s.http ?? "—"}</td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </Card>
    </>
  );
}

function SeriesTab() {
  const [req, setReq] = useState(false);
  const qc = useQueryClient();
  const toast = useToast();
  const q = useQuery({
    queryKey: ["fss", "series"],
    queryFn: () => api.get<Series[]>("/api/v1/fss/series"),
  });
  const close = useMutation({
    mutationFn: (id: number) => api.post(`/api/v1/fss/series/${id}/close`),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: ["fss", "series"] });
      toast("Série fechada.");
    },
  });
  return (
    <Card
      flush
      title="Séries de faturação"
      actions={
        <button className="btn pri" onClick={() => setReq(true)}>
          + Solicitar série
        </button>
      }
    >
      {!q.data ? (
        <Loading />
      ) : (
        <table>
          <thead>
            <tr>
              <th>Série</th>
              <th>Tipo</th>
              <th>Ano</th>
              <th>Posto</th>
              <th>Contingência</th>
              <th className="r">Intervalo</th>
              <th className="r">Próximo</th>
              <th className="r">Emitidos</th>
              <th>Estado</th>
              <th />
            </tr>
          </thead>
          <tbody>
            {q.data.map((s) => (
              <tr key={s.id}>
                <td className="bold">{s.code}</td>
                <td>
                  {s.docType} — {DOC_TYPE[s.docType]}
                </td>
                <td>{s.year}</td>
                <td>{s.device ?? `Sede (${s.establishment})`}</td>
                <td>{s.contingency ? <Chip kind="a">sim</Chip> : "—"}</td>
                <td className="r num">
                  {s.firstNo}–{s.lastNo ?? "∞"}
                </td>
                <td className="r num">{s.nextNo}</td>
                <td className="r num">{s.issued}</td>
                <td>
                  <Chip
                    kind={
                      s.status === "ACTIVE"
                        ? "g"
                        : s.status === "REQUESTED"
                          ? "a"
                          : "n"
                    }
                  >
                    {s.status}
                  </Chip>
                </td>
                <td>
                  {s.status === "ACTIVE" && (
                    <button className="btn" onClick={() => close.mutate(s.id)}>
                      Fechar
                    </button>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
      {req && <SeriesModal onClose={() => setReq(false)} />}
    </Card>
  );
}

function SeriesModal({ onClose }: { onClose: () => void }) {
  const [v, setV] = useState({
    docType: "FT",
    year: String(new Date().getFullYear()),
    deviceId: "",
    contingency: false,
  });
  const devices = useQuery({
    queryKey: ["devices"],
    queryFn: () =>
      api.get<{ id: string; name: string; type: string }[]>(
        "/api/v1/plt/devices",
      ),
  });
  const qc = useQueryClient();
  const toast = useToast();
  const m = useMutation({
    mutationFn: () =>
      api.post<{ code: string; status: string }>("/api/v1/fss/series", {
        ...v,
        year: Number(v.year),
        deviceId: v.deviceId || null,
      }),
    onSuccess: async (r) => {
      await qc.invalidateQueries({ queryKey: ["fss", "series"] });
      toast(`Série ${r.code}: ${r.status}.`);
      onClose();
    },
  });
  return (
    <Modal
      title="Solicitar série à AGT"
      onClose={onClose}
      footer={
        <>
          <button className="btn" onClick={onClose}>
            Cancelar
          </button>
          <button
            className="btn pri"
            disabled={m.isPending}
            onClick={() => m.mutate()}
          >
            Solicitar
          </button>
        </>
      }
    >
      <div className="form-grid">
        <Field label="Tipo de documento">
          <select
            className="input"
            value={v.docType}
            onChange={(e) => setV({ ...v, docType: e.target.value })}
          >
            {Object.entries(DOC_TYPE).map(([k, x]) => (
              <option key={k} value={k}>
                {k} — {x}
              </option>
            ))}
          </select>
        </Field>
        <Field label="Ano">
          <input
            className="input num"
            type="number"
            value={v.year}
            onChange={(e) => setV({ ...v, year: e.target.value })}
          />
        </Field>
        <Field label="Posto (POS)">
          <select
            className="input"
            value={v.deviceId}
            onChange={(e) => setV({ ...v, deviceId: e.target.value })}
          >
            <option value="">Sede (backoffice)</option>
            {devices.data
              ?.filter((d) => d.type === "POS")
              .map((d) => (
                <option key={d.id} value={d.id}>
                  {d.name}
                </option>
              ))}
          </select>
        </Field>
        <Field label="Contingência">
          <label
            className="small row"
            style={{ gap: 8, height: 38, alignItems: "center" }}
          >
            <input
              type="checkbox"
              checked={v.contingency}
              onChange={(e) => setV({ ...v, contingency: e.target.checked })}
            />{" "}
            Série para emissão sem rede
          </label>
        </Field>
      </div>
      <div className="small muted">
        As séries dos POS são criadas automaticamente na primeira sincronização
        (blocos de 500 números).
      </div>
      <ErrorBox error={m.error} />
    </Modal>
  );
}

function SaftTab() {
  const [from, setFrom] = useState(daysAgo(new Date().getDate() - 1));
  const [to, setTo] = useState(today());
  return (
    <Card title="Exportar SAF-T (AO) — faturação">
      <div className="row" style={{ alignItems: "flex-end" }}>
        <Field label="De">
          <input
            className="input"
            type="date"
            value={from}
            onChange={(e) => setFrom(e.target.value)}
          />
        </Field>
        <Field label="Até">
          <input
            className="input"
            type="date"
            value={to}
            onChange={(e) => setTo(e.target.value)}
          />
        </Field>
        <a
          className="btn pri"
          href={`/api/v1/fss/saft?from=${from}&to=${to}`}
          download
        >
          ⬇ Gerar ficheiro XML
        </a>
      </div>
      <div className="small muted" style={{ marginTop: 10 }}>
        Estrutura SAF-T (AO) 1.01 (namespace
        urn:OECD:StandardAuditFile-Tax:AO_1.01_01): Header, MasterFiles
        (clientes, produtos, taxas) e SourceDocuments (SalesInvoices e
        Payments). Cada exportação fica arquivada com hash para auditoria.
      </div>
    </Card>
  );
}
