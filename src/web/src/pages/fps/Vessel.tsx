/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useState, type ReactNode } from "react";
import { useParams } from "@tanstack/react-router";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "../../api/client";
import { fmtDate, fmtDateTime, fmtMoney, fmtNum } from "../../api/format";
import { useOptions, useRef, type Row } from "../../api/hooks";
import { FPS_WRITE, useSession } from "../../api/session";
import {
  FormFields,
  FormModal,
  opts,
  toBody,
  type FieldSpec,
  type Values,
} from "../../components/Form";
import {
  Card,
  Chip,
  Empty,
  ErrorBox,
  Loading,
  Modal,
  Tabs,
  useToast,
} from "../../components/ui";
import { useCompanies, useVesselFields } from "./Fleet";
import { vesselChip } from "../emd/Home";
import { CrumbLabel } from "../../components/Crumbs";

type Tab =
  | "geral"
  | "socios"
  | "equip"
  | "tanques"
  | "licencas"
  | "eventos"
  | "historico";
type Detail = Values & {
  id: number;
  name: string;
  registrationNo: string;
  imoNo: string | null;
  mmsi: string | null;
  registryPort: string | null;
  flagCountry: string;
  vesselType: string;
  mainGear: string | null;
  engineType: string;
  owner: string;
  operator: string | null;
  totalCost: number;
  costCurrency: string;
  lifecycle: { id: number; code: string; name: string };
  status: { id: number; code: string; name: string; allowsFishing: boolean };
  rowVersion: number;
  lastPreventiveMaintenance: string | null;
  isActive: boolean;
};

const STATUS_FIELDS = (
  statuses: { value: string; label: string }[],
): FieldSpec[] => [
  {
    key: "statusId",
    label: "Novo estado",
    type: "select",
    options: statuses,
    required: true,
    numeric: true,
  },
  { key: "reason", label: "Motivo", type: "textarea" },
];

/** Ficha da embarcação (FPS-RF-001): dados, sócios, equipamentos, tanques, licenças, eventos e histórico. */
export function Vessel() {
  const { id } = useParams({ strict: false }) as { id: string };
  const { hasRole } = useSession();
  const canWrite = hasRole(...FPS_WRITE);
  const qc = useQueryClient();
  const toast = useToast();
  const [tab, setTab] = useState<Tab>("geral");
  const [modal, setModal] = useState<
    null | "edit" | "status" | "lifecycle" | "event"
  >(null);
  const q = useQuery({
    queryKey: ["vessel", id],
    queryFn: () => api.get<Detail>(`/api/v1/fps/vessels/${id}`),
  });
  const fields = useVesselFields();
  const statusRef = useRef("VESSEL_STATUS");
  const lifecycles = useOptions(
    "VESSEL_LIFECYCLE",
    "vlc_id",
    "vlc_name_pt",
    () => true,
  );
  const del = useMutation({
    mutationFn: () =>
      api.del<{ deleted: boolean; message?: string }>(
        `/api/v1/fps/vessels/${id}`,
      ),
    onSuccess: (r) => {
      toast(
        r.deleted
          ? "Embarcação eliminada."
          : (r.message ?? "Embarcação inativada."),
      );
      qc.invalidateQueries({ queryKey: ["vessels"] });
      qc.invalidateQueries({ queryKey: ["vessel", id] });
    },
  });

  if (q.isPending) return <Loading />;
  if (q.error) return <ErrorBox error={q.error} />;
  const v = q.data;
  const statuses = (statusRef.data ?? [])
    .filter((s) => s.vss_vlc_id === v.lifecycle.id && s.vss_id !== v.status.id)
    .map((s) => ({ value: String(s.vss_id), label: String(s.vss_name_pt) }));
  const invalidate = [
    ["vessel", id],
    ["vessels"],
    ["fps-summary"],
    ["vessel-history", id],
    ["fishing"],
  ];

  return (
    <>
      <div className="between">
        <div className="row" style={{ alignItems: "center" }}>
          <div
            className="logo"
            style={{
              width: 64,
              height: 64,
              borderRadius: 14,
              background: "linear-gradient(135deg,#1F7A9C,#062F40)",
              color: "#fff",
              display: "grid",
              placeItems: "center",
              fontSize: 28,
            }}
          >
            ⚓
          </div>
          <div>
            <CrumbLabel label={v.name} />
            <h1>
              {v.name}{" "}
              <Chip kind={vesselChip(v.status.code)}>{v.status.name}</Chip>{" "}
              {!v.isActive && <Chip>inativa</Chip>}
            </h1>
            <div className="sub">
              {v.registrationNo}
              {v.imoNo && ` · IMO ${v.imoNo}`}
              {v.mmsi && ` · MMSI ${v.mmsi}`} · Bandeira {v.flagCountry}
              {v.registryPort && ` · Porto de registo ${v.registryPort}`} ·
              Fase: {v.lifecycle.name}
            </div>
          </div>
        </div>
        {canWrite && (
          <div className="row" style={{ gap: 8 }}>
            <button className="btn" onClick={() => setModal("status")}>
              Mudar estado
            </button>
            <button className="btn" onClick={() => setModal("lifecycle")}>
              Mudar fase
            </button>
            <button className="btn" onClick={() => setModal("event")}>
              + Registar evento
            </button>
            <button className="btn pri" onClick={() => setModal("edit")}>
              ✎ Editar
            </button>
          </div>
        )}
      </div>
      <Tabs<Tab>
        value={tab}
        onChange={setTab}
        tabs={[
          ["geral", "Geral"],
          ["socios", "Sócios e quotas"],
          ["equip", "Equipamentos"],
          ["tanques", "Tanques"],
          ["licencas", "Licenças e certificados"],
          ["eventos", "Eventos"],
          ["historico", "Histórico de estados"],
        ]}
      />
      {tab === "geral" && (
        <General
          v={v}
          onDelete={
            canWrite
              ? () =>
                  confirm(
                    "Eliminar a embarcação? Se tiver pescas ou vendas será apenas inativada.",
                  ) && del.mutate()
              : undefined
          }
        />
      )}
      {tab === "socios" && <Partners vesselId={id} />}
      {tab === "equip" && <Equipment vesselId={id} canWrite={canWrite} />}
      {tab === "tanques" && <Tanks vesselId={id} canWrite={canWrite} />}
      {tab === "licencas" && <Certificates vesselId={id} canWrite={canWrite} />}
      {tab === "eventos" && (
        <Events
          vesselId={id}
          canWrite={canWrite}
          onNew={() => setModal("event")}
        />
      )}
      {tab === "historico" && <History vesselId={id} />}

      {modal === "edit" && (
        <FormModal
          title={`Editar ${v.name}`}
          fields={fields}
          initial={v}
          onClose={() => setModal(null)}
          submit={(b) =>
            api.put(`/api/v1/fps/vessels/${id}`, b, { ifMatch: v.rowVersion })
          }
          invalidate={invalidate}
        />
      )}
      {modal === "status" && (
        <FormModal
          title="Mudar estado da embarcação"
          fields={STATUS_FIELDS(statuses)}
          initial={{}}
          onClose={() => setModal(null)}
          extra={
            <div className="banner b small">
              Se o novo estado não permitir pescas, as pescas planeadas passam a
              pendentes (FPL-005); voltam a planeadas quando a embarcação
              regressar a um estado operacional.
            </div>
          }
          submit={async (b) => {
            const r = await api.post<{
              affectedFishing: { fisCode: string; fisStatus: string }[];
            }>(`/api/v1/fps/vessels/${id}/status`, b);
            if (r.affectedFishing.length)
              toast(
                `Pescas afetadas: ${r.affectedFishing.map((f) => `${f.fisCode} → ${f.fisStatus}`).join(", ")}`,
              );
          }}
          invalidate={invalidate}
          success="Estado alterado."
        />
      )}
      {modal === "lifecycle" && (
        <FormModal
          title="Mudar fase do ciclo de vida"
          onClose={() => setModal(null)}
          initial={{}}
          invalidate={invalidate}
          fields={[
            {
              key: "lifecycleId",
              label: "Nova fase",
              type: "select",
              options: lifecycles,
              required: true,
              numeric: true,
            },
            { key: "reason", label: "Motivo", type: "textarea" },
          ]}
          submit={(b) => api.post(`/api/v1/fps/vessels/${id}/lifecycle`, b)}
        />
      )}
      {modal === "event" && (
        <EventModal
          vesselId={id}
          onClose={() => setModal(null)}
          invalidate={invalidate}
        />
      )}
    </>
  );
}

function General({ v, onDelete }: { v: Detail; onDelete?: () => void }) {
  const items: [string, ReactNode][] = [
    ["Tipo", v.vesselType],
    ["Arte principal", v.mainGear ?? "—"],
    ["Casco", String(v.hullMaterial ?? "—")],
    ["Comprimento fora a fora", `${fmtNum(v.lengthOverallM as number, 2)} m`],
    ["Boca", `${fmtNum(v.breadthM as number, 2)} m`],
    ["Pontal", v.depthM ? `${fmtNum(v.depthM as number, 2)} m` : "—"],
    [
      "Arqueação bruta",
      v.grossTonnage ? `${fmtNum(v.grossTonnage as number, 0)} GT` : "—",
    ],
    ["Ano / estaleiro", `${v.yearBuilt ?? "—"} · ${v.builderName ?? "—"}`],
    [
      "Motor",
      `${v.engineType}${v.enginePowerKw ? ` · ${fmtNum(v.enginePowerKw as number, 0)} kW` : ""}`,
    ],
    [
      "Porões",
      v.fishHoldCapacityM3
        ? `${fmtNum(v.fishHoldCapacityM3 as number, 1)} m³`
        : "—",
    ],
    ["Lotação", `${v.crewCapacity ?? "—"} tripulantes`],
    ["Proprietário", v.owner],
    ["Operador", v.operator ?? "—"],
    ["Custo total (FPL-017)", fmtMoney(v.totalCost, v.costCurrency)],
    ["Última manutenção preventiva", fmtDate(v.lastPreventiveMaintenance)],
  ];
  return (
    <div className="row">
      <Card title="Características">
        <div className="grid g3">
          {items.map(([k, val]) => (
            <div key={k}>
              <div className="small muted">{k}</div>
              <div className="bold">{val}</div>
            </div>
          ))}
        </div>
      </Card>
      {onDelete && (
        <div style={{ width: 260 }}>
          <Card title="Zona de risco">
            <p className="small muted" style={{ marginBottom: 10 }}>
              Embarcações com pescas ou vendas não são eliminadas — ficam
              inativas para auditoria (FPS-RF-001.c).
            </p>
            <button className="btn danger" onClick={onDelete}>
              Eliminar / inativar
            </button>
          </Card>
        </div>
      )}
    </div>
  );
}

// ------------------------------------------------------------------------------------------- sócios (FPL-008/009/018)
interface Share {
  partnerId: number;
  name?: string;
  sharePercent: number;
  capitalAmount: number | null;
  capitalCurrency: string | null;
  startDate: string;
}
function Partners({ vesselId }: { vesselId: string }) {
  const { hasRole } = useSession();
  const canEdit = hasRole("MANAGEMENT");
  const qc = useQueryClient();
  const toast = useToast();
  const q = useQuery({
    queryKey: ["partners", vesselId],
    queryFn: () =>
      api.get<{
        active: (Share & { partyType: string; taxId: string | null })[];
        history: {
          id: number;
          partner: string;
          changeType: string;
          effectiveDate: string;
          oldPercent: number;
          newPercent: number;
          remarks: string | null;
        }[];
      }>(`/api/v1/fps/vessels/${vesselId}/partners`),
  });
  const partners = useCompanies("partner");
  const [draft, setDraft] = useState<Share[] | null>(null);
  const save = useMutation({
    mutationFn: (s: Share[]) =>
      api.put(`/api/v1/fps/vessels/${vesselId}/partners`, s),
    onSuccess: () => {
      setDraft(null);
      toast("Quotas gravadas.");
      qc.invalidateQueries({ queryKey: ["partners", vesselId] });
      qc.invalidateQueries({ queryKey: ["vessels"] });
    },
  });
  if (q.isPending) return <Loading />;
  const rows = draft ?? q.data!.active;
  const total = rows.reduce((s, r) => s + Number(r.sharePercent || 0), 0);
  const ok = Math.abs(total - 100) < 0.00005;
  const colors = ["#0B4F6C", "#1F7A9C", "#2BB3C0", "#7FC8D6", "#B9E2EA"];
  const edit = (i: number, p: Partial<Share>) =>
    setDraft(rows.map((r, j) => (i === j ? { ...r, ...p } : r)));
  const available = (partners.data ?? []).filter(
    (p) => !rows.some((r) => r.partnerId === p.partnerId),
  );
  return (
    <div className="row">
      <div style={{ flex: 1.5 }}>
        <Card
          flush
          title="Quotas em vigor"
          actions={
            canEdit &&
            available.length > 0 && (
              <select
                className="input"
                style={{ width: 220 }}
                value=""
                aria-label="Adicionar sócio"
                onChange={(e) =>
                  setDraft([
                    ...rows,
                    {
                      partnerId: Number(e.target.value),
                      name: available.find(
                        (p) => p.partnerId === Number(e.target.value),
                      )?.name,
                      sharePercent: 0,
                      capitalAmount: null,
                      capitalCurrency: "EUR",
                      startDate: new Date().toISOString().slice(0, 10),
                    },
                  ])
                }
              >
                <option value="">+ Adicionar sócio…</option>
                {available.map((p) => (
                  <option key={p.partnerId} value={p.partnerId!}>
                    {p.name}
                  </option>
                ))}
              </select>
            )
          }
        >
          <table>
            <thead>
              <tr>
                <th>Sócio</th>
                <th>Desde</th>
                <th className="r">Capital investido</th>
                <th className="r">Quota</th>
                {canEdit && <th />}
              </tr>
            </thead>
            <tbody>
              {rows.map((r, i) => (
                <tr key={r.partnerId}>
                  <td>
                    <b>{r.name}</b>
                  </td>
                  <td>
                    {canEdit ? (
                      <input
                        className="input"
                        type="date"
                        value={r.startDate}
                        onChange={(e) => edit(i, { startDate: e.target.value })}
                      />
                    ) : (
                      fmtDate(r.startDate)
                    )}
                  </td>
                  <td className="r num">
                    {canEdit ? (
                      <input
                        className="input"
                        type="number"
                        style={{ textAlign: "right" }}
                        value={r.capitalAmount ?? ""}
                        onChange={(e) =>
                          edit(i, {
                            capitalAmount:
                              e.target.value === ""
                                ? null
                                : Number(e.target.value),
                          })
                        }
                      />
                    ) : (
                      fmtMoney(r.capitalAmount, r.capitalCurrency ?? "EUR")
                    )}
                  </td>
                  <td className="r num" style={{ width: 140 }}>
                    {canEdit ? (
                      <input
                        className="input"
                        aria-label={`Quota de ${r.name}`}
                        type="number"
                        step="0.0001"
                        style={{ textAlign: "right" }}
                        value={r.sharePercent}
                        onChange={(e) =>
                          edit(i, { sharePercent: Number(e.target.value) })
                        }
                      />
                    ) : (
                      `${fmtNum(r.sharePercent, 4)} %`
                    )}
                  </td>
                  {canEdit && (
                    <td>
                      <button
                        className="btn danger"
                        title="Retirar sócio"
                        onClick={() => setDraft(rows.filter((_, j) => j !== i))}
                      >
                        ×
                      </button>
                    </td>
                  )}
                </tr>
              ))}
            </tbody>
          </table>
          <div style={{ padding: 16 }} className="col">
            <div className="between">
              <b>Soma das quotas ativas</b>
              <b className={ok ? "up" : "down"} data-testid="share-total">
                {fmtNum(total, 4)} % {ok ? "✓" : "✕"} (FPL-009)
              </b>
            </div>
            <div className="bar" style={{ display: "flex" }}>
              {rows.map((r, i) => (
                <i
                  key={r.partnerId}
                  style={{
                    width: `${Math.min(100, r.sharePercent)}%`,
                    background: colors[i % colors.length],
                  }}
                />
              ))}
            </div>
            <ErrorBox error={save.error} />
            {draft && (
              <div className="between">
                <span className="small muted">
                  As alterações ficam no histórico de quotas (FPL-018).
                </span>
                <div className="row" style={{ gap: 8 }}>
                  <button className="btn" onClick={() => setDraft(null)}>
                    Cancelar
                  </button>
                  <button
                    className="btn pri"
                    disabled={!ok || save.isPending}
                    onClick={() => save.mutate(draft)}
                  >
                    Gravar alterações
                  </button>
                </div>
              </div>
            )}
            {!canEdit && (
              <span className="small muted">
                Só a Direção pode alterar quotas.
              </span>
            )}
          </div>
        </Card>
      </div>
      <div style={{ flex: 1 }}>
        <Card title="Histórico de quotas">
          {q.data!.history.length === 0 && (
            <span className="muted">Sem movimentos.</span>
          )}
          {q.data!.history.map((h) => (
            <div className="rule" key={h.id}>
              <span
                className="st"
                style={{
                  background:
                    h.changeType === "EXIT"
                      ? "var(--red-600)"
                      : "var(--teal-600)",
                }}
              >
                {h.changeType === "EXIT" ? "−" : "+"}
              </span>
              <span>
                <b>
                  {(
                    {
                      ENTRY: "Entrada",
                      EXIT: "Saída",
                      CHANGE: "Alteração",
                      TRANSFER: "Transferência",
                    } as Record<string, string>
                  )[h.changeType] ?? h.changeType}
                </b>{" "}
                {h.partner}: {fmtNum(h.oldPercent, 2)} % →{" "}
                {fmtNum(h.newPercent, 2)} %
                <div className="small muted">
                  {fmtDate(h.effectiveDate)}
                  {h.remarks && ` · ${h.remarks}`}
                </div>
              </span>
            </div>
          ))}
        </Card>
      </div>
    </div>
  );
}

// ------------------------------------------------------------------------------------------- listas editáveis
function SubList({
  title,
  queryKey,
  url,
  columns,
  fields,
  canWrite,
  defaults,
  rowKey = "id",
}: {
  title: string;
  queryKey: unknown[];
  url: string;
  columns: [string, (r: Row) => ReactNode, string?][];
  fields: FieldSpec[];
  canWrite: boolean;
  defaults: Values;
  rowKey?: string;
}) {
  const q = useQuery({ queryKey, queryFn: () => api.get<Row[]>(url) });
  const [edit, setEdit] = useState<Row | "new" | null>(null);
  return (
    <Card
      flush
      title={title}
      actions={
        canWrite && (
          <button className="btn" onClick={() => setEdit("new")}>
            + Adicionar
          </button>
        )
      }
    >
      {q.isPending ? (
        <Loading />
      ) : (q.data ?? []).length === 0 ? (
        <Empty>Sem registos.</Empty>
      ) : (
        <table>
          <thead>
            <tr>
              {columns.map(([h, , cls]) => (
                <th key={h} className={cls}>
                  {h}
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {q.data!.map((r) => (
              <tr
                key={String(r[rowKey])}
                className={canWrite ? "click" : ""}
                onClick={() => canWrite && setEdit(r)}
              >
                {columns.map(([h, f, cls]) => (
                  <td key={h} className={cls}>
                    {f(r)}
                  </td>
                ))}
              </tr>
            ))}
          </tbody>
        </table>
      )}
      {edit && (
        <FormModal
          title={edit === "new" ? `Adicionar — ${title}` : `Editar — ${title}`}
          fields={fields}
          initial={edit === "new" ? defaults : edit}
          onClose={() => setEdit(null)}
          submit={(b) =>
            edit === "new"
              ? api.post(url, b)
              : api.put(`${url}/${edit[rowKey]}`, b)
          }
          invalidate={[queryKey, ["fps-summary"], ["vessels"]]}
        />
      )}
    </Card>
  );
}

const CURRENCIES = opts([
  ["AOA", "AOA"],
  ["EUR", "EUR"],
  ["USD", "USD"],
]);

function Equipment({
  vesselId,
  canWrite,
}: {
  vesselId: string;
  canWrite: boolean;
}) {
  const types = useOptions("VESSEL_EQUIPMENT_TYPE", "vqt_id", "vqt_name");
  const gears = useOptions("FISHING_GEAR_TYPE", "fgt_id", "fgt_name_pt");
  const st: Record<string, string> = {
    OPERATIONAL: "Operacional",
    DAMAGED: "Danificado",
    MISSING: "Em falta",
    REMOVED: "Retirado",
    OTHER: "Outro",
  };
  return (
    <SubList
      title="Equipamentos"
      queryKey={["equipment", vesselId]}
      url={`/api/v1/fps/vessels/${vesselId}/equipment`}
      canWrite={canWrite}
      defaults={{
        status: "OPERATIONAL",
        totalCost: 0,
        currency: "AOA",
        isActive: true,
      }}
      columns={[
        [
          "Equipamento",
          (r) => (
            <>
              <b>{String(r.name)}</b>
              <div className="small muted">{String(r.equipmentType)}</div>
            </>
          ),
        ],
        [
          "Fabricante / modelo",
          (r) => `${r.manufacturer ?? "—"} ${r.model ?? ""}`,
        ],
        ["Instalação", (r) => fmtDate(r.installDate as string)],
        [
          "Custo",
          (r) =>
            fmtMoney(r.totalCost as number, (r.currency as string) ?? "AOA"),
          "r",
        ],
        ["Próx. inspeção", (r) => fmtDate(r.nextInspectionDate as string)],
        [
          "Estado",
          (r) => (
            <Chip kind={r.status === "OPERATIONAL" ? "g" : "a"}>
              {st[r.status as string]}
            </Chip>
          ),
        ],
      ]}
      fields={[
        {
          key: "equipmentTypeId",
          label: "Tipo",
          type: "select",
          options: types,
          required: true,
          numeric: true,
        },
        {
          key: "gearTypeId",
          label: "Arte de pesca (se aplicável)",
          type: "select",
          options: gears,
          numeric: true,
        },
        { key: "name", label: "Designação", required: true },
        { key: "manufacturer", label: "Fabricante" },
        { key: "model", label: "Modelo" },
        { key: "serialNo", label: "N.º de série" },
        { key: "installDate", label: "Data de instalação", type: "date" },
        { key: "nextInspectionDate", label: "Próxima inspeção", type: "date" },
        { key: "totalCost", label: "Custo", type: "number", required: true },
        {
          key: "currency",
          label: "Moeda",
          type: "select",
          options: CURRENCIES,
        },
        {
          key: "status",
          label: "Estado",
          type: "select",
          options: opts(Object.entries(st)),
          required: true,
        },
        { key: "isActive", label: "Ativo", type: "checkbox" },
        { key: "remarks", label: "Observações", type: "textarea" },
      ]}
    />
  );
}

function Tanks({
  vesselId,
  canWrite,
}: {
  vesselId: string;
  canWrite: boolean;
}) {
  const types: Record<string, string> = {
    FISH_HOLD: "Porão de peixe",
    FUEL: "Combustível",
    WATER: "Água",
    OTHER: "Outro",
  };
  const pres: Record<string, string> = {
    NONE: "Nenhuma",
    ICE: "Gelo",
    RSW: "Água do mar refrigerada (RSW)",
    CSW: "Água do mar arrefecida (CSW)",
    FREEZER: "Congelação",
  };
  return (
    <SubList
      title="Tanques e porões"
      queryKey={["tanks", vesselId]}
      url={`/api/v1/fps/vessels/${vesselId}/tanks`}
      canWrite={canWrite}
      defaults={{
        tankType: "FISH_HOLD",
        preservation: "ICE",
        isActive: true,
        kgPerM3: 800,
      }}
      columns={[
        ["Tanque", (r) => <b>{String(r.name)}</b>],
        ["Tipo", (r) => types[r.tankType as string]],
        ["Conservação", (r) => pres[r.preservation as string]],
        ["Volume", (r) => `${fmtNum(r.volumeM3 as number, 2)} m³`, "r"],
        [
          "Densidade de carga",
          (r) => (r.kgPerM3 ? `${fmtNum(r.kgPerM3 as number)} kg/m³` : "—"),
          "r",
        ],
        [
          "Capacidade estimada",
          (r) =>
            r.kgPerM3
              ? `${fmtNum(((r.volumeM3 as number) * (r.kgPerM3 as number)) / 1000, 1)} t`
              : "—",
          "r",
        ],
        ["", (r) => (r.isActive ? "" : <Chip>inativo</Chip>)],
      ]}
      fields={[
        { key: "name", label: "Designação", required: true },
        {
          key: "tankType",
          label: "Tipo",
          type: "select",
          options: opts(Object.entries(types)),
          required: true,
        },
        {
          key: "preservation",
          label: "Conservação",
          type: "select",
          options: opts(Object.entries(pres)),
          required: true,
        },
        { key: "lengthM", label: "Comprimento (m)", type: "number" },
        { key: "widthM", label: "Largura (m)", type: "number" },
        { key: "heightM", label: "Altura (m)", type: "number" },
        {
          key: "volumeM3",
          label: "Volume (m³)",
          type: "number",
          required: true,
        },
        {
          key: "kgPerM3",
          label: "Densidade de carga (kg/m³)",
          type: "number",
          hint: "Usada na estimativa de captura pelo % de enchimento (FPL-020)",
        },
        { key: "isActive", label: "Ativo", type: "checkbox" },
      ]}
    />
  );
}

function Certificates({
  vesselId,
  canWrite,
}: {
  vesselId: string;
  canWrite: boolean;
}) {
  const types = useOptions("CERTIFICATE_TYPE", "cet_id", "cet_name_pt");
  const gears = useOptions("FISHING_GEAR_TYPE", "fgt_id", "fgt_name_pt");
  const st: Record<string, [string, string]> = {
    VALID: ["Válido", "g"],
    RENEWAL_DUE: ["A renovar", "a"],
    EXPIRED: ["Caducado", "r"],
    INACTIVE: ["Inativo", "n"],
  };
  return (
    <SubList
      title="Licenças e certificados"
      queryKey={["certificates", vesselId]}
      url={`/api/v1/fps/vessels/${vesselId}/certificates`}
      canWrite={canWrite}
      defaults={{
        isActive: true,
        validFrom: new Date().toISOString().slice(0, 10),
      }}
      columns={[
        [
          "Documento",
          (r) => (
            <>
              <b>{String(r.type)}</b>
              {r.requiredForFishing ? (
                <span className="small muted"> · obrigatório para pescar</span>
              ) : null}
              <div className="small muted">N.º {String(r.number)}</div>
            </>
          ),
        ],
        ["Emitido por", (r) => String(r.issuedBy ?? "—")],
        [
          "Validade",
          (r) =>
            `${fmtDate(r.validFrom as string)} – ${fmtDate(r.validTo as string)}`,
        ],
        ["Dias", (r) => fmtNum(r.daysLeft as number), "r"],
        [
          "Estado",
          (r) => (
            <Chip kind={st[r.state as string][1]}>
              {st[r.state as string][0]}
            </Chip>
          ),
        ],
      ]}
      fields={[
        {
          key: "typeId",
          label: "Tipo",
          type: "select",
          options: types,
          required: true,
          numeric: true,
        },
        { key: "number", label: "Número", required: true },
        { key: "issuedBy", label: "Entidade emissora" },
        { key: "issueDate", label: "Data de emissão", type: "date" },
        {
          key: "validFrom",
          label: "Válido desde",
          type: "date",
          required: true,
        },
        { key: "validTo", label: "Válido até", type: "date", required: true },
        {
          key: "authorizedGearId",
          label: "Arte autorizada",
          type: "select",
          options: gears,
          numeric: true,
        },
        { key: "authorizedArea", label: "Zona autorizada" },
        { key: "feeAmount", label: "Taxa paga", type: "number" },
        {
          key: "feeCurrency",
          label: "Moeda",
          type: "select",
          options: CURRENCIES,
        },
        { key: "isActive", label: "Ativo", type: "checkbox" },
      ]}
    />
  );
}

// ------------------------------------------------------------------------------------------- eventos (FPS-RF-001.d, FPS-RF-008)
interface EventRow {
  uid: string;
  type: string;
  category: string;
  description: string;
  status: string;
  isPlanned: boolean;
  plannedStart: string | null;
  startAt: string | null;
  endAt: string | null;
  costImpact: number;
  currency: string | null;
  costClass: string;
  maintenance: {
    type: string;
    workOrderNo: string | null;
    nextDueDate: string | null;
    result: string | null;
    supplier: string | null;
    lines: {
      lineNo: number;
      description: string;
      totalCost: number;
      currency: string;
    }[];
  } | null;
}
const EV_ST: Record<string, [string, string]> = {
  PLANNED: ["Planeado", "b"],
  IN_PROGRESS: ["Em curso", "a"],
  DONE: ["Concluído", "g"],
  CANCELLED: ["Cancelado", "n"],
};

function Events({
  vesselId,
  canWrite,
  onNew,
}: {
  vesselId: string;
  canWrite: boolean;
  onNew: () => void;
}) {
  const qc = useQueryClient();
  const toast = useToast();
  const q = useQuery({
    queryKey: ["events", vesselId],
    queryFn: () =>
      api.get<EventRow[]>(`/api/v1/fps/vessels/${vesselId}/events`),
  });
  const [completing, setCompleting] = useState<EventRow | null>(null);
  const act = useMutation({
    mutationFn: ({
      uid,
      action,
    }: {
      uid: string;
      action: "start" | "cancel";
    }) => api.post(`/api/v1/fps/events/${uid}/${action}`),
    onSuccess: () => {
      toast("Evento atualizado.");
      ["events", "vessel", "vessel-history"].forEach((k) =>
        qc.invalidateQueries({ queryKey: [k, vesselId] }),
      );
      qc.invalidateQueries({ queryKey: ["fishing"] });
    },
  });
  return (
    <Card
      flush
      title="Eventos e manutenções"
      actions={
        canWrite && (
          <button className="btn" onClick={onNew}>
            + Registar evento
          </button>
        )
      }
    >
      <ErrorBox error={act.error} />
      {q.isPending ? (
        <Loading />
      ) : q.data!.length === 0 ? (
        <Empty>Sem eventos.</Empty>
      ) : (
        <table>
          <thead>
            <tr>
              <th>Evento</th>
              <th>Período</th>
              <th>Manutenção</th>
              <th className="r">Custo</th>
              <th>Estado</th>
              {canWrite && <th />}
            </tr>
          </thead>
          <tbody>
            {q.data!.map((e) => (
              <tr key={e.uid}>
                <td>
                  <b>{e.description}</b>
                  <div className="small muted">
                    {e.type} · {e.costClass}
                  </div>
                </td>
                <td className="small">
                  {fmtDateTime(e.startAt ?? e.plannedStart)}
                  {e.endAt && <> → {fmtDateTime(e.endAt)}</>}
                </td>
                <td className="small">
                  {e.maintenance ? (
                    <>
                      {e.maintenance.type === "PREVENTIVE"
                        ? "Preventiva"
                        : e.maintenance.type === "CORRECTIVE"
                          ? "Corretiva"
                          : "Preditiva"}
                      {e.maintenance.workOrderNo &&
                        ` · ${e.maintenance.workOrderNo}`}
                      {e.maintenance.supplier && ` · ${e.maintenance.supplier}`}
                      {e.maintenance.nextDueDate && (
                        <div className="muted">
                          Próxima: {fmtDate(e.maintenance.nextDueDate)}
                        </div>
                      )}
                    </>
                  ) : (
                    "—"
                  )}
                </td>
                <td className="r num">
                  {fmtMoney(e.costImpact, e.currency ?? "AOA")}
                </td>
                <td>
                  <Chip kind={EV_ST[e.status][1]}>{EV_ST[e.status][0]}</Chip>
                </td>
                {canWrite && (
                  <td className="r" style={{ whiteSpace: "nowrap" }}>
                    {e.status === "PLANNED" && (
                      <button
                        className="btn"
                        onClick={() =>
                          act.mutate({ uid: e.uid, action: "start" })
                        }
                      >
                        Iniciar
                      </button>
                    )}{" "}
                    {(e.status === "PLANNED" || e.status === "IN_PROGRESS") && (
                      <button
                        className="btn ok"
                        onClick={() => setCompleting(e)}
                      >
                        Concluir
                      </button>
                    )}{" "}
                    {e.status === "PLANNED" && (
                      <button
                        className="btn danger"
                        onClick={() =>
                          act.mutate({ uid: e.uid, action: "cancel" })
                        }
                      >
                        Cancelar
                      </button>
                    )}
                  </td>
                )}
              </tr>
            ))}
          </tbody>
        </table>
      )}
      {completing && (
        <FormModal
          title={`Concluir: ${completing.description}`}
          onClose={() => setCompleting(null)}
          initial={{
            returnToOperational: true,
            costImpact: completing.costImpact,
          }}
          invalidate={[
            ["events", vesselId],
            ["vessel", vesselId],
            ["vessel-history", vesselId],
            ["fishing"],
            ["fps-summary"],
          ]}
          fields={[
            { key: "endAt", label: "Fim", type: "datetime" },
            { key: "costImpact", label: "Custo final", type: "number" },
            ...(completing.maintenance
              ? ([
                  {
                    key: "result",
                    label: "Resultado",
                    type: "select",
                    options: opts([
                      ["OK", "OK"],
                      ["PARTIAL", "Parcial"],
                      ["FAILED", "Falhou"],
                    ]),
                  },
                  {
                    key: "nextDueDate",
                    label: "Próxima manutenção",
                    type: "date",
                  },
                ] as FieldSpec[])
              : []),
            {
              key: "returnToOperational",
              label: "Estado",
              type: "checkbox",
              hint: "Repor a embarcação como Operacional (as pescas pendentes voltam a planeadas)",
            },
          ]}
          submit={(b) =>
            api.post(`/api/v1/fps/events/${completing.uid}/complete`, b)
          }
        />
      )}
    </Card>
  );
}

function EventModal({
  vesselId,
  onClose,
  invalidate,
}: {
  vesselId: string;
  onClose: () => void;
  invalidate: unknown[][];
}) {
  const typesRef = useRef("VESSEL_EVENTS_TYPE");
  const suppliers = (useCompanies().data ?? []).map((c) => ({
    value: String(c.id),
    label: c.name,
  }));
  const ports = useOptions("PORT", "por_id", "por_name");
  const qc = useQueryClient();
  const toast = useToast();
  const [v, setV] = useState<Values>({
    isPlanned: true,
    costImpact: 0,
    currency: "AOA",
  });
  const [m, setM] = useState<Values>({ maintenanceType: "PREVENTIVE" });
  const [lines, setLines] = useState<
    {
      itemType: string;
      description: string;
      quantity: number;
      unitCost: number;
    }[]
  >([]);
  const type = (typesRef.data ?? []).find(
    (t) => String(t.vet_id) === String(v.typeId),
  );
  const needsMaint = !!type?.vet_is_maintenance;
  const fields: FieldSpec[] = [
    {
      key: "typeId",
      label: "Tipo de evento",
      type: "select",
      required: true,
      numeric: true,
      options: (typesRef.data ?? [])
        .filter((t) => t.vet_is_active !== false)
        .map((t) => ({ value: String(t.vet_id), label: String(t.vet_name) })),
    },
    { key: "description", label: "Descrição", required: true },
    {
      key: "isPlanned",
      label: "Planeado",
      type: "checkbox",
      hint: "Evento planeado (fica por iniciar)",
    },
    { key: "plannedStart", label: "Início previsto", type: "datetime" },
    { key: "plannedEnd", label: "Fim previsto", type: "datetime" },
    {
      key: "startAt",
      label: "Início efetivo",
      type: "datetime",
      hint: "Preencha se já começou — altera o estado da embarcação (FPL-019)",
    },
    { key: "endAt", label: "Fim efetivo", type: "datetime" },
    {
      key: "costImpact",
      label: "Custo",
      type: "number",
      hint: needsMaint ? "Se ficar a 0 é a soma das linhas" : undefined,
    },
    { key: "currency", label: "Moeda", type: "select", options: CURRENCIES },
    {
      key: "costClass",
      label: "Classe de custo",
      type: "select",
      options: opts([
        ["OPEX", "OPEX (exploração)"],
        ["CAPEX", "CAPEX (investimento)"],
        ["NONE", "Sem custo"],
      ]),
      hint: "CAPEX na fase de construção soma ao custo da embarcação (FPL-017)",
    },
    { key: "detailedDescription", label: "Detalhe", type: "textarea" },
  ];
  const mFields: FieldSpec[] = [
    {
      key: "maintenanceType",
      label: "Tipo de manutenção",
      type: "select",
      required: true,
      options: opts([
        ["PREVENTIVE", "Preventiva"],
        ["CORRECTIVE", "Corretiva"],
        ["PREDICTIVE", "Preditiva"],
      ]),
    },
    {
      key: "supplierCompanyId",
      label: "Fornecedor / estaleiro",
      type: "select",
      options: suppliers,
      numeric: true,
    },
    {
      key: "locationPortId",
      label: "Local",
      type: "select",
      options: ports,
      numeric: true,
    },
    { key: "workOrderNo", label: "Ordem de trabalho" },
    { key: "engineHours", label: "Horas de motor", type: "number" },
    { key: "nextDueDate", label: "Próxima manutenção", type: "date" },
  ];
  const save = useMutation({
    mutationFn: () => {
      const body = toBody(fields, v);
      if (needsMaint)
        body.maintenance = {
          ...toBody(mFields, m),
          lines: lines.map((l) => ({
            ...l,
            uomCode: "H87",
            currency: (v.currency as string) ?? "AOA",
          })),
        };
      return api.post<{ statusChange: { status: string } | null }>(
        `/api/v1/fps/vessels/${vesselId}/events`,
        body,
      );
    },
    onSuccess: async (r) => {
      await Promise.all(
        invalidate
          .concat([["events", vesselId]])
          .map((k) => qc.invalidateQueries({ queryKey: k })),
      );
      toast(
        r.statusChange
          ? `Evento registado — embarcação passou a ${r.statusChange.status}.`
          : "Evento registado.",
      );
      onClose();
    },
  });
  return (
    <Modal
      title="Registar evento"
      onClose={onClose}
      footer={
        <>
          <button className="btn" onClick={onClose}>
            Cancelar
          </button>
          <button
            className="btn pri"
            disabled={save.isPending}
            onClick={() => save.mutate()}
          >
            Gravar
          </button>
        </>
      }
    >
      <FormFields
        fields={fields}
        v={v}
        onChange={(k, val) => setV((s) => ({ ...s, [k]: val }))}
      />
      {needsMaint && (
        <>
          <h2>Manutenção (FPS-RF-008)</h2>
          <FormFields
            fields={mFields}
            v={m}
            onChange={(k, val) => setM((s) => ({ ...s, [k]: val }))}
          />
          <h3>Peças, materiais e serviços</h3>
          {lines.map((l, i) => (
            <div key={i} className="row" style={{ gap: 8 }}>
              <select
                className="input"
                style={{ width: 130 }}
                value={l.itemType}
                onChange={(e) =>
                  setLines(
                    lines.map((x, j) =>
                      j === i ? { ...x, itemType: e.target.value } : x,
                    ),
                  )
                }
              >
                <option value="PART">Peça</option>
                <option value="MATERIAL">Material</option>
                <option value="LABOUR">Mão de obra</option>
                <option value="SERVICE">Serviço</option>
              </select>
              <input
                className="input"
                placeholder="Descrição"
                value={l.description}
                onChange={(e) =>
                  setLines(
                    lines.map((x, j) =>
                      j === i ? { ...x, description: e.target.value } : x,
                    ),
                  )
                }
              />
              <input
                className="input"
                type="number"
                style={{ width: 80 }}
                title="Quantidade"
                value={l.quantity}
                onChange={(e) =>
                  setLines(
                    lines.map((x, j) =>
                      j === i ? { ...x, quantity: Number(e.target.value) } : x,
                    ),
                  )
                }
              />
              <input
                className="input"
                type="number"
                style={{ width: 120 }}
                title="Custo unitário"
                value={l.unitCost}
                onChange={(e) =>
                  setLines(
                    lines.map((x, j) =>
                      j === i ? { ...x, unitCost: Number(e.target.value) } : x,
                    ),
                  )
                }
              />
              <button
                className="btn danger"
                onClick={() => setLines(lines.filter((_, j) => j !== i))}
              >
                ×
              </button>
            </div>
          ))}
          <div className="between">
            <button
              className="btn"
              onClick={() =>
                setLines([
                  ...lines,
                  {
                    itemType: "PART",
                    description: "",
                    quantity: 1,
                    unitCost: 0,
                  },
                ])
              }
            >
              + Linha
            </button>
            <span className="small muted">
              Total das linhas:{" "}
              {fmtMoney(
                lines.reduce((s, l) => s + l.quantity * l.unitCost, 0),
                (v.currency as string) ?? "AOA",
              )}
            </span>
          </div>
        </>
      )}
      <ErrorBox error={save.error} />
    </Modal>
  );
}

function History({ vesselId }: { vesselId: string }) {
  const q = useQuery({
    queryKey: ["vessel-history", vesselId],
    queryFn: () =>
      api.get<{
        status: {
          at: string;
          from: string | null;
          to: string;
          reason: string | null;
        }[];
        lifecycle: {
          at: string;
          from: string | null;
          to: string;
          reason: string | null;
        }[];
      }>(`/api/v1/fps/vessels/${vesselId}/history`),
  });
  if (q.isPending) return <Loading />;
  const Block = ({
    title,
    rows,
  }: {
    title: string;
    rows: {
      at: string;
      from: string | null;
      to: string;
      reason: string | null;
    }[];
  }) => (
    <Card flush title={title}>
      {rows.length === 0 ? (
        <Empty>Sem alterações registadas.</Empty>
      ) : (
        <table>
          <thead>
            <tr>
              <th>Data</th>
              <th>De</th>
              <th>Para</th>
              <th>Motivo</th>
            </tr>
          </thead>
          <tbody>
            {rows.map((r, i) => (
              <tr key={i}>
                <td className="num">{fmtDateTime(r.at)}</td>
                <td>{r.from ?? "—"}</td>
                <td>
                  <b>{r.to}</b>
                </td>
                <td>{r.reason ?? "—"}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </Card>
  );
  return (
    <div className="grid g2">
      <Block title="Estados (FPS-RF-001.e)" rows={q.data!.status} />
      <Block title="Fases do ciclo de vida" rows={q.data!.lifecycle} />
    </div>
  );
}
