/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, qs } from "../../api/client";
import { daysUntil, fmtDate, fmtNum } from "../../api/format";
import { useOptions, type Employee } from "../../api/hooks";
import { FPS_WRITE, useSession } from "../../api/session";
import {
  FormModal,
  opts,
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

const ABSENCE: Record<string, string> = {
  VACATION: "Férias",
  SICK_LEAVE: "Baixa médica",
  JUSTIFIED: "Falta justificada",
  UNJUSTIFIED: "Falta injustificada",
  OTHER: "Outro",
};
const STATUS: Record<string, [string, string]> = {
  ACTIVE: ["Ativo", "g"],
  ON_LEAVE: ["De licença", "a"],
  SUSPENDED: ["Suspenso", "a"],
  TERMINATED: ["Cessado", "n"],
};

/** Pessoal (FPS-RF-003, FPS-RF-010): ficha, ausências e atividade no mar. */
export function Staff() {
  const { hasRole } = useSession();
  const canWrite = hasRole(...FPS_WRITE);
  const [tab, setTab] = useState<"list" | "activity">("list");
  const [status, setStatus] = useState("ACTIVE");
  const [search, setSearch] = useState("");
  const [edit, setEdit] = useState<Values | "new" | null>(null);
  const [absences, setAbsences] = useState<Employee | null>(null);
  const q = useQuery({
    queryKey: ["employees", "all", status, search],
    queryFn: () =>
      api.get<Employee[]>(`/api/v1/fps/employees${qs({ status, q: search })}`),
  });
  const fields = useEmployeeFields();
  const openEdit = async (id: number) =>
    setEdit(await api.get<Values>(`/api/v1/fps/employees/${id}`));
  return (
    <>
      <div className="between">
        <div>
          <h1>Pessoal</h1>
          <div className="sub">Tripulação e pessoal de terra</div>
        </div>
        {canWrite && (
          <button className="btn pri" onClick={() => setEdit("new")}>
            + Novo empregado
          </button>
        )}
      </div>
      <Tabs
        value={tab}
        onChange={setTab}
        tabs={[
          ["list", "Empregados"],
          ["activity", "Atividade no mar"],
        ]}
      />
      {tab === "list" && (
        <>
          <div className="row" style={{ gap: 8 }}>
            <input
              className="input"
              style={{ width: 280 }}
              placeholder="Pesquisar por nome ou número…"
              value={search}
              onChange={(e) => setSearch(e.target.value)}
            />
            <select
              className="input"
              style={{ width: 180 }}
              value={status}
              onChange={(e) => setStatus(e.target.value)}
              aria-label="Estado"
            >
              <option value="">Todos</option>
              {Object.entries(STATUS).map(([k, [l]]) => (
                <option key={k} value={k}>
                  {l}
                </option>
              ))}
            </select>
          </div>
          {q.isPending ? (
            <Loading />
          ) : q.error ? (
            <ErrorBox error={q.error} />
          ) : (
            <Card flush>
              <table>
                <thead>
                  <tr>
                    <th>N.º</th>
                    <th>Nome</th>
                    <th>Função</th>
                    <th>Tipo</th>
                    <th>Cédula marítima</th>
                    <th className="r">Pontos</th>
                    <th>Estado</th>
                    <th />
                  </tr>
                </thead>
                <tbody>
                  {q.data.map((e) => {
                    const book = e.seafarerBookExpiry
                      ? daysUntil(e.seafarerBookExpiry)
                      : null;
                    return (
                      <tr
                        key={e.id}
                        className={canWrite ? "click" : ""}
                        onClick={() => canWrite && openEdit(e.id)}
                      >
                        <td>{e.number}</td>
                        <td>
                          <b>{e.fullName}</b>
                          {e.phone && (
                            <div className="small muted">{e.phone}</div>
                          )}
                        </td>
                        <td>{e.jobCategory}</td>
                        <td>{e.employeeType}</td>
                        <td>
                          {!e.isCrew ? (
                            <span className="muted">n/a</span>
                          ) : book === null ? (
                            <Chip kind="r">em falta</Chip>
                          ) : (
                            <Chip
                              kind={book < 0 ? "r" : book <= 30 ? "a" : "g"}
                            >
                              {fmtDate(e.seafarerBookExpiry)}
                            </Chip>
                          )}
                        </td>
                        <td className="r num">{fmtNum(e.sharePoints, 1)}</td>
                        <td>
                          <Chip kind={STATUS[e.status][1]}>
                            {STATUS[e.status][0]}
                          </Chip>
                          {e.currentAbsence && (
                            <>
                              {" "}
                              <Chip kind="a">{ABSENCE[e.currentAbsence]}</Chip>
                            </>
                          )}
                        </td>
                        <td className="r">
                          <button
                            className="btn"
                            onClick={(ev) => {
                              ev.stopPropagation();
                              setAbsences(e);
                            }}
                          >
                            Ausências
                          </button>
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </Card>
          )}
        </>
      )}
      {tab === "activity" && <Activity />}
      {edit && (
        <FormModal
          title={
            edit === "new"
              ? "Novo empregado"
              : `Editar ${String(edit.fullName)}`
          }
          fields={fields}
          onClose={() => setEdit(null)}
          initial={
            edit === "new"
              ? {
                  sex: "1",
                  nationality: "AGO",
                  status: "ACTIVE",
                  baseSalary: 0,
                  salaryCurrency: "AOA",
                  hireDate: new Date().toISOString().slice(0, 10),
                }
              : { ...edit, sex: String(edit.sex) }
          }
          submit={(b) =>
            edit === "new"
              ? api.post("/api/v1/fps/employees", b)
              : api.put(`/api/v1/fps/employees/${edit.id}`, b, {
                  ifMatch: edit.rowVersion as number,
                })
          }
          invalidate={[["employees"]]}
        />
      )}
      {absences && (
        <AbsencesModal
          emp={absences}
          canWrite={canWrite}
          onClose={() => setAbsences(null)}
        />
      )}
    </>
  );
}

function useEmployeeFields(): FieldSpec[] {
  const types = useOptions("EMPLOYEE_TYPE", "ept_id", "ept_name");
  const cats = useOptions("EMPLOYEE_JOB_CATEGORY", "ejc_id", "ejc_name");
  const docs = useOptions("ID_DOCUMENT_TYPE", "idt_id", "idt_name");
  const countries = useOptions(
    "COUNTRY",
    "ctr_code",
    "ctr_name_pt",
    () => true,
  );
  return [
    { key: "number", label: "N.º mecanográfico", required: true },
    { key: "fullName", label: "Nome completo", required: true },
    { key: "shortName", label: "Nome curto / alcunha" },
    {
      key: "sex",
      label: "Sexo (ISO 5218)",
      type: "select",
      required: true,
      numeric: true,
      options: opts([
        ["1", "Masculino"],
        ["2", "Feminino"],
        ["0", "Não indicado"],
      ]),
    },
    { key: "birthDate", label: "Data de nascimento", type: "date" },
    {
      key: "nationality",
      label: "Nacionalidade",
      type: "select",
      options: countries,
      required: true,
    },
    {
      key: "idDocumentTypeId",
      label: "Documento de identificação",
      type: "select",
      options: docs,
      numeric: true,
    },
    { key: "idDocNo", label: "N.º do documento" },
    { key: "idDocExpiry", label: "Validade do documento", type: "date" },
    { key: "taxId", label: "NIF" },
    { key: "socialSecurityNo", label: "N.º Segurança Social (INSS)" },
    { key: "seafarerBookNo", label: "Cédula marítima n.º" },
    {
      key: "seafarerBookExpiry",
      label: "Validade da cédula (FPL-021)",
      type: "date",
    },
    { key: "phone", label: "Telefone", hint: "Formato internacional: +244…" },
    { key: "email", label: "Email" },
    { key: "address", label: "Morada", full: true },
    { key: "emergencyContact", label: "Contacto de emergência", full: true },
    {
      key: "employeeTypeId",
      label: "Tipo de vínculo",
      type: "select",
      options: types,
      required: true,
      numeric: true,
    },
    {
      key: "jobCategoryId",
      label: "Função",
      type: "select",
      options: cats,
      required: true,
      numeric: true,
    },
    {
      key: "hireDate",
      label: "Data de admissão",
      type: "date",
      required: true,
    },
    { key: "terminationDate", label: "Data de cessação", type: "date" },
    {
      key: "status",
      label: "Estado",
      type: "select",
      required: true,
      options: opts(Object.entries(STATUS).map(([k, [l]]) => [k, l])),
    },
    {
      key: "baseSalary",
      label: "Salário base",
      type: "number",
      required: true,
    },
    {
      key: "salaryCurrency",
      label: "Moeda",
      type: "select",
      options: opts([
        ["AOA", "AOA"],
        ["EUR", "EUR"],
        ["USD", "USD"],
      ]),
      required: true,
    },
    {
      key: "sharePoints",
      label: "Pontos na partilha (vazio = da função)",
      type: "number",
    },
  ];
}

function AbsencesModal({
  emp,
  canWrite,
  onClose,
}: {
  emp: Employee;
  canWrite: boolean;
  onClose: () => void;
}) {
  const qc = useQueryClient();
  const toast = useToast();
  const key = ["absences", emp.id];
  const q = useQuery({
    queryKey: key,
    queryFn: () =>
      api.get<
        {
          uid: string;
          type: string;
          startDate: string;
          endDate: string;
          remarks: string | null;
        }[]
      >(`/api/v1/fps/employees/${emp.id}/absences`),
  });
  const [adding, setAdding] = useState(false);
  const del = useMutation({
    mutationFn: (uid: string) =>
      api.del(`/api/v1/fps/employees/${emp.id}/absences/${uid}`),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: key });
      qc.invalidateQueries({ queryKey: ["employees"] });
    },
  });
  if (adding)
    return (
      <FormModal
        title={`Nova ausência — ${emp.fullName}`}
        onClose={() => setAdding(false)}
        initial={{ absenceType: "VACATION" }}
        invalidate={[key, ["employees"]]}
        fields={[
          {
            key: "absenceType",
            label: "Tipo",
            type: "select",
            required: true,
            options: opts(Object.entries(ABSENCE)),
          },
          { key: "startDate", label: "Início", type: "date", required: true },
          { key: "endDate", label: "Fim", type: "date", required: true },
          { key: "remarks", label: "Observações", type: "textarea" },
        ]}
        submit={async (b) => {
          const r = await api.post<{
            warnings: { ruleId: string; message: string }[];
          }>(`/api/v1/fps/employees/${emp.id}/absences`, b);
          if (r.warnings.length)
            toast(
              `${r.warnings[0].ruleId}: ${r.warnings.map((w) => w.message).join(" ")}`,
            );
        }}
      />
    );
  return (
    <Modal
      title={`Ausências — ${emp.fullName}`}
      onClose={onClose}
      footer={
        <button className="btn" onClick={onClose}>
          Fechar
        </button>
      }
    >
      <>
        {q.isPending ? (
          <Loading />
        ) : q.data!.length === 0 ? (
          <Empty>Sem ausências registadas.</Empty>
        ) : (
          <table>
            <thead>
              <tr>
                <th>Tipo</th>
                <th>Período</th>
                <th>Obs.</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {q.data!.map((a) => (
                <tr key={a.uid}>
                  <td>{ABSENCE[a.type]}</td>
                  <td>
                    {fmtDate(a.startDate)} – {fmtDate(a.endDate)}
                  </td>
                  <td>{a.remarks ?? ""}</td>
                  <td>
                    {canWrite && (
                      <button
                        className="btn danger"
                        onClick={() => del.mutate(a.uid)}
                      >
                        ×
                      </button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
        {canWrite && (
          <button className="btn" onClick={() => setAdding(true)}>
            + Registar ausência
          </button>
        )}
        <ErrorBox error={del.error} />
      </>
    </Modal>
  );
}

function Activity() {
  const q = useQuery({
    queryKey: ["crew-activity"],
    queryFn: () =>
      api.get<
        {
          employeeId: number;
          fullName: string;
          month: string;
          trips: number;
          hoursAtSea: number;
          daysAtSea: number;
        }[]
      >("/api/v1/fps/employees/activity"),
  });
  if (q.isPending) return <Loading />;
  if (q.error) return <ErrorBox error={q.error} />;
  const months = [...new Set(q.data.map((r) => r.month))].sort().slice(-6);
  const people = [...new Set(q.data.map((r) => r.fullName))];
  return (
    <Card flush title="Pescas e dias de mar por tripulante (FPS-RF-005.c)">
      <table>
        <thead>
          <tr>
            <th>Tripulante</th>
            {months.map((m) => (
              <th key={m} className="r">
                {new Date(m).toLocaleDateString("pt-PT", {
                  month: "short",
                  year: "2-digit",
                })}
              </th>
            ))}
            <th className="r">Total</th>
          </tr>
        </thead>
        <tbody>
          {people.map((p) => {
            const rows = q.data.filter((r) => r.fullName === p);
            return (
              <tr key={p}>
                <td>
                  <b>{p}</b>
                </td>
                {months.map((m) => {
                  const r = rows.find((x) => x.month === m);
                  return (
                    <td key={m} className="r num">
                      {r
                        ? `${r.trips} · ${fmtNum(r.hoursAtSea / 24, 1)} d`
                        : "—"}
                    </td>
                  );
                })}
                <td className="r num bold">
                  {rows.reduce((s, r) => s + r.trips, 0)} pescas
                </td>
              </tr>
            );
          })}
        </tbody>
      </table>
    </Card>
  );
}
