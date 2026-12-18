/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { api, qs } from "../../api/client";
import { fmtMoney, fmtNum } from "../../api/format";
import { daysAgo, today } from "../../api/fss";
import { Card, Empty, ErrorBox, Loading } from "../../components/ui";
import { Kpi } from "../fss/Sales";

interface CostRow {
  key: string;
  count: number;
  amountAoa: number;
  costAoa: number;
  capex: number;
  opex: number;
}
const GROUPS: [string, string][] = [
  ["category", "Categoria"],
  ["costCenter", "Centro de custo"],
  ["vessel", "Embarcação"],
  ["fishing", "Pesca"],
  ["supplier", "Fornecedor"],
  ["month", "Mês"],
  ["class", "CAPEX / OPEX"],
];

/** Relatórios de custos (EMS-RF-011): despesas aprovadas/pagas agregadas por dimensão e exportação CSV para o contabilista. */
export function CostReports() {
  const [f, setF] = useState({
    from: daysAgo(90),
    to: today(),
    groupBy: "category",
  });
  const q = useQuery({
    queryKey: ["ems", "costs", f],
    queryFn: () => api.get<CostRow[]>(`/api/v1/ems/reports/costs${qs(f)}`),
  });
  const rows = q.data ?? [];
  const tot = rows.reduce(
    (a, r) => ({
      n: a.n + r.count,
      amount: a.amount + r.amountAoa,
      cost: a.cost + r.costAoa,
      capex: a.capex + r.capex,
      opex: a.opex + r.opex,
    }),
    { n: 0, amount: 0, cost: 0, capex: 0, opex: 0 },
  );
  const max = Math.max(1, ...rows.map((r) => r.costAoa));
  return (
    <>
      <div className="between">
        <div>
          <h1>Relatórios de custos</h1>
          <div className="sub">
            Despesas aprovadas e pagas · custo = total em Kz menos o IVA
            dedutível
          </div>
        </div>
        <a
          className="btn"
          href={`/api/v1/ems/reports/export.csv${qs({ from: f.from, to: f.to })}`}
          download
        >
          ⤓ Exportar CSV (contabilidade)
        </a>
      </div>
      <div className="row" style={{ gap: 8, flexWrap: "wrap" }}>
        <input
          className="input"
          type="date"
          style={{ width: 150 }}
          aria-label="De"
          value={f.from}
          onChange={(e) => setF({ ...f, from: e.target.value })}
        />
        <input
          className="input"
          type="date"
          style={{ width: 150 }}
          aria-label="Até"
          value={f.to}
          onChange={(e) => setF({ ...f, to: e.target.value })}
        />
        <select
          className="input"
          style={{ width: 200 }}
          aria-label="Agrupar por"
          value={f.groupBy}
          onChange={(e) => setF({ ...f, groupBy: e.target.value })}
        >
          {GROUPS.map(([k, l]) => (
            <option key={k} value={k}>
              Por {l.toLowerCase()}
            </option>
          ))}
        </select>
      </div>
      <div className="grid g4">
        <Kpi label="Despesas" value={fmtNum(tot.n)} />
        <Kpi label="Total (com IVA)" value={fmtMoney(tot.amount)} />
        <Kpi
          label="Custo"
          value={fmtMoney(tot.cost)}
          note={`IVA dedutível ${fmtMoney(tot.amount - tot.cost)}`}
        />
        <Kpi
          label="CAPEX / OPEX"
          value={fmtMoney(tot.capex)}
          note={`OPEX ${fmtMoney(tot.opex)}`}
        />
      </div>
      <Card flush>
        {q.error && <ErrorBox error={q.error} />}
        {!q.data ? (
          <Loading />
        ) : rows.length === 0 ? (
          <Empty>Sem despesas aprovadas no período.</Empty>
        ) : (
          <table>
            <thead>
              <tr>
                <th>{GROUPS.find(([k]) => k === f.groupBy)?.[1]}</th>
                <th className="r">N.º</th>
                <th className="r">Total</th>
                <th className="r">Custo</th>
                <th style={{ width: "28%" }} />
                <th className="r">CAPEX</th>
                <th className="r">OPEX</th>
              </tr>
            </thead>
            <tbody>
              {rows.map((r) => (
                <tr key={r.key}>
                  <td className="bold">{r.key}</td>
                  <td className="r num">{r.count}</td>
                  <td className="r num">{fmtNum(r.amountAoa, 2)}</td>
                  <td className="r num bold">{fmtNum(r.costAoa, 2)}</td>
                  <td>
                    <div className="bar">
                      <i style={{ width: `${(r.costAoa / max) * 100}%` }} />
                    </div>
                  </td>
                  <td className="r num">{fmtNum(r.capex, 2)}</td>
                  <td className="r num">{fmtNum(r.opex, 2)}</td>
                </tr>
              ))}
            </tbody>
            <tfoot>
              <tr className="bold">
                <td>Total</td>
                <td className="r num">{tot.n}</td>
                <td className="r num">{fmtNum(tot.amount, 2)}</td>
                <td className="r num">{fmtNum(tot.cost, 2)}</td>
                <td />
                <td className="r num">{fmtNum(tot.capex, 2)}</td>
                <td className="r num">{fmtNum(tot.opex, 2)}</td>
              </tr>
            </tfoot>
          </table>
        )}
      </Card>
    </>
  );
}
