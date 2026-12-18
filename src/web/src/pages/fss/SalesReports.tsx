/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { api, qs } from "../../api/client";
import { fmtDateTime, fmtMoney, fmtNum } from "../../api/format";
import { daysAgo, today } from "../../api/fss";
import {
  Card,
  Empty,
  ErrorBox,
  Field,
  Loading,
  Tabs,
} from "../../components/ui";
import { Kpi } from "./Sales";

type Group = "day" | "buyer" | "product" | "fishing" | "terms";
interface SalesRow {
  key: string;
  quantity: number;
  net: number;
  tax: number;
  gross: number;
}
interface Aging {
  buyUid: string;
  buyCode: string;
  buyFullName: string;
  buyCreditLimit: number;
  totalOpen: number;
  notDue: number;
  overdue130: number;
  overdue3160: number;
  overdue6190: number;
  overdue90Plus: number;
  availableCredit: number;
}
interface Balance {
  cashSales: number;
  creditSales: number;
  creditNotes: number;
  receipts: number;
  cashOut: number;
  receivablesAtEnd: number;
  boxesSold: number;
}
interface Journal {
  entries: {
    at: string;
    direction: string;
    description: string;
    method: string;
    amount: number;
  }[];
  totals: { method: string; inflow: number; outflow: number }[];
}

/** Relatórios de vendas (FSS-RF-007): vendas agrupadas, antiguidade de saldos, diário de caixa e balanço do período. */
export function SalesReports() {
  const [tab, setTab] = useState<"sales" | "aging" | "journal">("sales");
  const [from, setFrom] = useState(daysAgo(30));
  const [to, setTo] = useState(today());
  const [group, setGroup] = useState<Group>("day");
  const [day, setDay] = useState(today());
  const bal = useQuery({
    queryKey: ["fss", "balance", from, to],
    queryFn: () =>
      api.get<Balance>(`/api/v1/fss/reports/balance${qs({ from, to })}`),
  });
  const sales = useQuery({
    queryKey: ["fss", "sales-report", from, to, group],
    queryFn: () =>
      api.get<SalesRow[]>(
        `/api/v1/fss/reports/sales${qs({ from, to, groupBy: group })}`,
      ),
    enabled: tab === "sales",
  });
  const aging = useQuery({
    queryKey: ["fss", "aging"],
    queryFn: () => api.get<Aging[]>("/api/v1/fss/reports/aging"),
    enabled: tab === "aging",
  });
  const journal = useQuery({
    queryKey: ["fss", "journal", day],
    queryFn: () =>
      api.get<Journal>(`/api/v1/fss/reports/cash-journal${qs({ date: day })}`),
    enabled: tab === "journal",
  });
  const max = Math.max(1, ...(sales.data ?? []).map((r) => r.gross));
  const sum = (sales.data ?? []).reduce(
    (a, r) => ({
      q: a.q + r.quantity,
      n: a.n + r.net,
      t: a.t + r.tax,
      g: a.g + r.gross,
    }),
    { q: 0, n: 0, t: 0, g: 0 },
  );
  return (
    <>
      <div className="between">
        <div>
          <h1>Relatórios de vendas</h1>
          <div className="sub">Vendas, dívidas e caixa</div>
        </div>
        <div className="row" style={{ gap: 8, alignItems: "flex-end" }}>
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
        </div>
      </div>
      {bal.data && (
        <div className="grid g4">
          <Kpi
            label="Faturado"
            value={fmtMoney(
              bal.data.cashSales + bal.data.creditSales - bal.data.creditNotes,
            )}
            note={`pronto ${fmtMoney(bal.data.cashSales)} · crédito ${fmtMoney(bal.data.creditSales)}`}
          />
          <Kpi
            label="Notas de crédito"
            value={fmtMoney(bal.data.creditNotes)}
          />
          <Kpi
            label="Recebido de dívidas"
            value={fmtMoney(bal.data.receipts)}
            note={`saídas de caixa ${fmtMoney(bal.data.cashOut)}`}
          />
          <Kpi
            label="Caixas vendidas"
            value={fmtNum(bal.data.boxesSold)}
            note={`em dívida hoje ${fmtMoney(bal.data.receivablesAtEnd)}`}
          />
        </div>
      )}
      <Tabs
        value={tab}
        onChange={setTab}
        tabs={[
          ["sales", "Vendas"],
          ["aging", "Antiguidade de saldos"],
          ["journal", "Diário de caixa"],
        ]}
      />
      {tab === "sales" && (
        <Card
          flush
          title="Vendas"
          actions={
            <select
              className="input"
              style={{ width: 180 }}
              aria-label="Agrupar por"
              value={group}
              onChange={(e) => setGroup(e.target.value as Group)}
            >
              <option value="day">Por dia</option>
              <option value="buyer">Por comprador</option>
              <option value="product">Por produto</option>
              <option value="fishing">Por pesca</option>
              <option value="terms">Pronto / crédito</option>
            </select>
          }
        >
          {sales.error && <ErrorBox error={sales.error} />}
          {!sales.data ? (
            <Loading />
          ) : sales.data.length === 0 ? (
            <Empty>Sem vendas no período.</Empty>
          ) : (
            <table data-testid="sales-report">
              <thead>
                <tr>
                  <th>
                    {
                      {
                        day: "Dia",
                        buyer: "Comprador",
                        product: "Produto",
                        fishing: "Pesca",
                        terms: "Condição",
                      }[group]
                    }
                  </th>
                  <th className="r">Quantidade</th>
                  <th className="r">Base</th>
                  <th className="r">IVA</th>
                  <th className="r">Total</th>
                  <th style={{ width: "25%" }} />
                </tr>
              </thead>
              <tbody>
                {sales.data.map((r) => (
                  <tr key={r.key}>
                    <td className="bold">{r.key}</td>
                    <td className="r num">{fmtNum(r.quantity, 1)}</td>
                    <td className="r num">{fmtMoney(r.net)}</td>
                    <td className="r num">{fmtMoney(r.tax)}</td>
                    <td className="r num bold">{fmtMoney(r.gross)}</td>
                    <td>
                      <div className="bar">
                        <i
                          style={{
                            width: `${(Math.max(0, r.gross) / max) * 100}%`,
                          }}
                        />
                      </div>
                    </td>
                  </tr>
                ))}
                <tr className="bold">
                  <td>Total</td>
                  <td className="r num">{fmtNum(sum.q, 1)}</td>
                  <td className="r num">{fmtMoney(sum.n)}</td>
                  <td className="r num">{fmtMoney(sum.t)}</td>
                  <td className="r num">{fmtMoney(sum.g)}</td>
                  <td />
                </tr>
              </tbody>
            </table>
          )}
        </Card>
      )}
      {tab === "aging" && (
        <Card flush title="Antiguidade de saldos (dívida por comprador)">
          {!aging.data ? (
            <Loading />
          ) : aging.data.length === 0 ? (
            <Empty>Sem dívidas.</Empty>
          ) : (
            <table>
              <thead>
                <tr>
                  <th>Comprador</th>
                  <th className="r">Limite</th>
                  <th className="r">Não vencido</th>
                  <th className="r">1–30</th>
                  <th className="r">31–60</th>
                  <th className="r">61–90</th>
                  <th className="r">&gt; 90</th>
                  <th className="r">Total</th>
                </tr>
              </thead>
              <tbody>
                {aging.data.map((a) => (
                  <tr key={a.buyUid}>
                    <td>
                      <b>{a.buyCode}</b> {a.buyFullName}
                    </td>
                    <td className="r num">{fmtMoney(a.buyCreditLimit)}</td>
                    <td className="r num">{fmtMoney(a.notDue)}</td>
                    {[
                      a.overdue130,
                      a.overdue3160,
                      a.overdue6190,
                      a.overdue90Plus,
                    ].map((v, i) => (
                      <td key={i} className={`r num${v ? " down" : ""}`}>
                        {v ? fmtMoney(v) : "—"}
                      </td>
                    ))}
                    <td className="r num bold">{fmtMoney(a.totalOpen)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </Card>
      )}
      {tab === "journal" && (
        <Card
          flush
          title="Diário de caixa"
          actions={
            <input
              className="input"
              type="date"
              aria-label="Dia"
              value={day}
              onChange={(e) => setDay(e.target.value)}
            />
          }
        >
          {!journal.data ? (
            <Loading />
          ) : journal.data.entries.length === 0 ? (
            <Empty>Sem movimentos no dia.</Empty>
          ) : (
            <>
              <table>
                <thead>
                  <tr>
                    <th>Hora</th>
                    <th>Descrição</th>
                    <th>Meio</th>
                    <th className="r">Entrada</th>
                    <th className="r">Saída</th>
                  </tr>
                </thead>
                <tbody>
                  {journal.data.entries.map((e, i) => (
                    <tr key={i}>
                      <td className="num">{fmtDateTime(e.at)}</td>
                      <td>{e.description}</td>
                      <td>{e.method}</td>
                      <td className="r num">
                        {e.direction === "IN" ? fmtMoney(e.amount) : ""}
                      </td>
                      <td className="r num down">
                        {e.direction === "OUT" ? fmtMoney(e.amount) : ""}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
              <div style={{ padding: "10px 14px" }}>
                {journal.data.totals.map((t) => (
                  <div key={t.method} className="rule">
                    <span>{t.method}</span>
                    <span className="num" style={{ marginLeft: "auto" }}>
                      +{fmtMoney(t.inflow)} / −{fmtMoney(t.outflow)} ={" "}
                      <b>{fmtMoney(t.inflow - t.outflow)}</b>
                    </span>
                  </div>
                ))}
              </div>
            </>
          )}
        </Card>
      )}
    </>
  );
}
