/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useQuery } from "@tanstack/react-query";
import { api } from "./client";

export type Row = Record<string, unknown>;

/** Tabela de apoio (snake_case, tal como na base de dados) — cache longa porque muda raramente. */
export function useRef(table: string) {
  return useQuery({
    queryKey: ["ref", table],
    queryFn: () => api.get<Row[]>(`/api/v1/plt/reference/${table}`),
    staleTime: 10 * 60_000,
  });
}

/** Opções de <select> a partir de uma tabela de apoio. */
export function useOptions(
  table: string,
  value: string,
  label: string | ((r: Row) => string),
  filter?: (r: Row) => boolean
) {
  const q = useRef(table);
  return (q.data ?? [])
    .filter((r) =>
      filter ? filter(r) : r[`${value.split("_")[0]}_is_active`] !== false
    )
    .map((r) => ({
      value: String(r[value]),
      label: typeof label === "function" ? label(r) : String(r[label] ?? ""),
    }))
    .sort((a, b) => a.label.localeCompare(b.label, "pt"));
}

export interface VesselListItem {
  id: number;
  name: string;
  registrationNo: string;
  imoNo: string | null;
  isActive: boolean;
  type: string;
  lengthOverallM: number;
  lifecycle: { id: number; code: string; name: string };
  status: { id: number; code: string; name: string; allowsFishing: boolean };
  fishingLicenseValidTo: string | null;
  majorityPartner: { name: string; percent: number } | null;
}
export const useVessels = () =>
  useQuery({
    queryKey: ["vessels"],
    queryFn: () => api.get<VesselListItem[]>("/api/v1/fps/vessels"),
  });

export interface Employee {
  id: number;
  number: string;
  fullName: string;
  shortName: string | null;
  status: string;
  jobCategoryId: number;
  jobCategory: string;
  isCrew: boolean;
  canBeMaster: boolean;
  employeeType: string;
  phone: string | null;
  seafarerBookExpiry: string | null;
  sharePoints: number;
  currentAbsence: string | null;
}
export const useEmployees = (crewOnly = false) =>
  useQuery({
    queryKey: ["employees", crewOnly],
    queryFn: () =>
      api.get<Employee[]>(
        `/api/v1/fps/employees?status=ACTIVE${crewOnly ? "&crewOnly=true" : ""}`
      ),
  });
