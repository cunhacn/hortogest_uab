/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useState } from "react";
import { useNavigate } from "@tanstack/react-router";
import { useQuery } from "@tanstack/react-query";
import { api } from "../../api/client";
import { daysUntil, fmtDate, fmtNum } from "../../api/format";
import { useOptions, useVessels } from "../../api/hooks";
import { FPS_WRITE, useSession } from "../../api/session";
import {
  FormModal,
  opts,
  type FieldSpec,
  type Values,
} from "../../components/Form";
import { Card, Chip, ErrorBox, Loading } from "../../components/ui";
import { vesselChip } from "../emd/Home";

interface Company {
  id: number;
  name: string;
  ownerId: number | null;
  operatorId: number | null;
  partnerId: number | null;
  partyType: string;
  taxId: string | null;
}
export const useCompanies = (role?: string) =>
  useQuery({
    queryKey: ["companies", role],
    queryFn: () =>
      api.get<Company[]>(`/api/v1/fps/companies${role ? `?role=${role}` : ""}`),
  });

/** Campos da embarcação (FPS-RF-001.a) — identificação segundo o modelo FAO/ISSCFV e IMO. */
export function useVesselFields(): FieldSpec[] {
  const ports = useOptions("PORT", "por_id", "por_name");
  const countries = useOptions(
    "COUNTRY",
    "ctr_code",
    "ctr_name_pt",
    () => true,
  );
  const types = useOptions("VESSEL_TYPE", "vst_id", "vst_name");
  const gears = useOptions("FISHING_GEAR_TYPE", "fgt_id", (r) =>
    `${r.fgt_isscfg_code ?? ""} ${r.fgt_name_pt}`.trim(),
  );
  const engines = useOptions("VESSEL_ENGINE_TYPE", "ven_id", "ven_name");
  const owners = (useCompanies("owner").data ?? []).map((c) => ({
    value: String(c.ownerId),
    label: c.name,
  }));
  const operators = (useCompanies("operator").data ?? []).map((c) => ({
    value: String(c.operatorId),
    label: c.name,
  }));
  return [
    { key: "name", label: "Nome", required: true },
    { key: "registrationNo", label: "Matrícula", required: true },
    {
      key: "imoNo",
      label: "N.º IMO",
      hint: "7 dígitos com dígito de controlo",
    },
    { key: "mmsi", label: "MMSI", hint: "9 dígitos (ITU)" },
    { key: "callsign", label: "Indicativo de chamada" },
    {
      key: "flagCountry",
      label: "Bandeira",
      type: "select",
      options: countries,
      required: true,
    },
    {
      key: "registryPortId",
      label: "Porto de registo",
      type: "select",
      options: ports,
      numeric: true,
    },
    {
      key: "vesselTypeId",
      label: "Tipo (ISSCFV)",
      type: "select",
      options: types,
      required: true,
      numeric: true,
    },
    {
      key: "mainGearId",
      label: "Arte principal (ISSCFG)",
      type: "select",
      options: gears,
      numeric: true,
    },
    {
      key: "hullMaterial",
      label: "Casco",
      type: "select",
      options: opts([
        ["STEEL", "Aço"],
        ["WOOD", "Madeira"],
        ["FIBREGLASS", "Fibra de vidro"],
        ["ALUMINIUM", "Alumínio"],
        ["OTHER", "Outro"],
      ]),
    },
    {
      key: "lengthOverallM",
      label: "Comprimento fora a fora (m)",
      type: "number",
      required: true,
    },
    { key: "breadthM", label: "Boca (m)", type: "number", required: true },
    { key: "depthM", label: "Pontal (m)", type: "number" },
    { key: "grossTonnage", label: "Arqueação bruta (GT)", type: "number" },
    { key: "netTonnage", label: "Arqueação líquida (NT)", type: "number" },
    { key: "yearBuilt", label: "Ano de construção", type: "number" },
    { key: "builderName", label: "Estaleiro" },
    {
      key: "engineTypeId",
      label: "Motor",
      type: "select",
      options: engines,
      required: true,
      numeric: true,
    },
    { key: "enginePowerKw", label: "Potência (kW)", type: "number" },
    {
      key: "fishHoldCapacityM3",
      label: "Capacidade dos porões (m³)",
      type: "number",
    },
    { key: "crewCapacity", label: "Lotação (tripulantes)", type: "number" },
    {
      key: "ownerId",
      label: "Proprietário",
      type: "select",
      options: owners,
      required: true,
      numeric: true,
    },
    {
      key: "operatorId",
      label: "Operador",
      type: "select",
      options: operators,
      numeric: true,
    },
    { key: "totalCost", label: "Custo total", type: "number", required: true },
    {
      key: "costCurrency",
      label: "Moeda",
      type: "select",
      options: opts([
        ["AOA", "Kwanza (AOA)"],
        ["EUR", "Euro (EUR)"],
        ["USD", "Dólar (USD)"],
      ]),
      required: true,
    },
  ];
}

export function Fleet() {
  const { hasRole } = useSession();
  const nav = useNavigate();
  const q = useVessels();
  const fields = useVesselFields();
  const [creating, setCreating] = useState(false);
  const [showInactive, setShowInactive] = useState(false);
  if (q.isPending) return <Loading />;
  if (q.error) return <ErrorBox error={q.error} />;
  const list = q.data.filter((v) => showInactive || v.isActive);
  return (
    <>
      <div className="between">
        <div>
          <h1>Frota</h1>
          <div className="sub">
            {q.data.filter((v) => v.isActive).length} embarcações ativas
          </div>
        </div>
        <div className="row" style={{ alignItems: "center", gap: 12 }}>
          <label className="small">
            <input
              type="checkbox"
              checked={showInactive}
              onChange={(e) => setShowInactive(e.target.checked)}
            />{" "}
            Mostrar inativas
          </label>
          {hasRole(...FPS_WRITE) && (
            <button className="btn pri" onClick={() => setCreating(true)}>
              + Nova embarcação
            </button>
          )}
        </div>
      </div>
      <Card flush>
        <table>
          <thead>
            <tr>
              <th>Embarcação</th>
              <th>Matrícula</th>
              <th>Tipo</th>
              <th className="r">Comp. (m)</th>
              <th>Fase</th>
              <th>Estado</th>
              <th>Licença de pesca</th>
              <th>Sócio maioritário</th>
            </tr>
          </thead>
          <tbody>
            {list.map((v) => {
              const days = v.fishingLicenseValidTo
                ? daysUntil(v.fishingLicenseValidTo)
                : null;
              return (
                <tr
                  key={v.id}
                  className="click"
                  onClick={() =>
                    nav({ to: "/fleet/$id", params: { id: String(v.id) } })
                  }
                >
                  <td>
                    <b>{v.name}</b>
                    {!v.isActive && (
                      <>
                        {" "}
                        <Chip>inativa</Chip>
                      </>
                    )}
                    <div className="small muted">
                      {v.imoNo ? `IMO ${v.imoNo}` : "sem IMO"}
                    </div>
                  </td>
                  <td>{v.registrationNo}</td>
                  <td>{v.type}</td>
                  <td className="r num">{fmtNum(v.lengthOverallM, 1)}</td>
                  <td>{v.lifecycle.name}</td>
                  <td>
                    <Chip kind={vesselChip(v.status.code)}>
                      {v.status.name}
                    </Chip>
                  </td>
                  <td>
                    {v.fishingLicenseValidTo ? (
                      <Chip kind={days! < 0 ? "r" : days! <= 45 ? "a" : "g"}>
                        {fmtDate(v.fishingLicenseValidTo)}
                      </Chip>
                    ) : (
                      <Chip kind="r">em falta</Chip>
                    )}
                  </td>
                  <td>
                    {v.majorityPartner
                      ? `${v.majorityPartner.name} (${fmtNum(v.majorityPartner.percent, 0)} %)`
                      : "—"}
                  </td>
                </tr>
              );
            })}
          </tbody>
        </table>
      </Card>
      {creating && (
        <FormModal
          title="Nova embarcação"
          fields={fields}
          onClose={() => setCreating(false)}
          initial={
            { flagCountry: "AGO", costCurrency: "AOA", totalCost: 0 } as Values
          }
          submit={(b) =>
            api.post<{ id: number }>("/api/v1/fps/vessels", b).then((r) => {
              nav({ to: "/fleet/$id", params: { id: String(r.id) } });
              return r;
            })
          }
          invalidate={[["vessels"], ["fps-summary"]]}
          success="Embarcação criada."
        />
      )}
    </>
  );
}
