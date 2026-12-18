/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { api, qs } from "../../api/client";
import { fmtDateTime, fmtMoney } from "../../api/format";
import {
  FSS_CREDIT,
  useOpenLandings,
  useProducts,
  type Product,
} from "../../api/fss";
import { useOptions } from "../../api/hooks";
import { useSession } from "../../api/session";
import { FormModal, opts, type FieldSpec } from "../../components/Form";
import { Card, Chip, Empty, ErrorBox, Loading } from "../../components/ui";

interface Price {
  uid: string;
  productId: number;
  product: string;
  unitPrice: number;
  minUnitPrice: number | null;
  validFrom: string;
  validTo: string | null;
  landingUid: string | null;
  landing: string | null;
}

/** Produtos e preços (FSS-RF-009): tabela de preços por caixa, preço mínimo (FSSR-006) e preços específicos de um lote. */
export function Catalog() {
  const { hasRole } = useSession();
  const canEdit = hasRole(...FSS_CREDIT);
  const products = useProducts();
  const landings = useOpenLandings();
  const uoms = useOptions(
    "UNIT_OF_MEASURE",
    "uom_code",
    (r) => `${r.uom_code} — ${r.uom_name}`,
    () => true,
  );
  const fish = useOptions("FISH", "fsh_id", "fsh_name_pt");
  const taxes = useOptions(
    "TAX_RATE",
    "txr_id",
    (r) =>
      `${r.txr_tax_code} ${r.txr_percentage}% — ${r.txr_description ?? ""}`,
    () => true,
  );
  const exemptions = useOptions(
    "TAX_EXEMPTION_REASON",
    "txe_code",
    (r) => `${r.txe_code} — ${r.txe_description ?? ""}`,
    () => true,
  );
  const [prd, setPrd] = useState<number | null>(null);
  const [edit, setEdit] = useState<Product | "new" | null>(null);
  const [price, setPrice] = useState<number | null>(null);
  const history = useQuery({
    queryKey: ["fss", "prices", prd],
    queryFn: () =>
      api.get<Price[]>(`/api/v1/fss/prices${qs({ productId: prd })}`),
  });
  const prodFields: FieldSpec[] = [
    { key: "code", label: "Código", required: true },
    { key: "name", label: "Designação", required: true },
    {
      key: "fishId",
      label: "Espécie",
      type: "select",
      numeric: true,
      options: fish,
    },
    {
      key: "presentation",
      label: "Apresentação",
      type: "select",
      required: true,
      options: opts([
        ["FRESH_WHOLE", "Fresco inteiro"],
        ["CHILLED", "Refrigerado"],
        ["FROZEN", "Congelado"],
        ["DRIED", "Seco"],
        ["OTHER", "Outro"],
      ]),
    },
    {
      key: "uomCode",
      label: "Unidade de venda",
      type: "select",
      required: true,
      options: uoms,
      hint: "UN/ECE Rec. 20 (BX caixa, KGM quilograma)",
    },
    { key: "nominalWeightKg", label: "Peso nominal (kg)", type: "number" },
    {
      key: "taxRateId",
      label: "Taxa de IVA",
      type: "select",
      numeric: true,
      required: true,
      options: taxes,
      hint: "Peixe fresco: 14 % NOR (a confirmar com a contabilidade)",
    },
    {
      key: "exemptionCode",
      label: "Motivo de isenção",
      type: "select",
      options: exemptions,
      hint: "Obrigatório quando a taxa é ISE",
    },
    { key: "isActive", label: "Ativo", type: "checkbox" },
  ];
  const priceFields: FieldSpec[] = [
    {
      key: "unitPrice",
      label: "Preço de venda por unidade (Kz)",
      type: "number",
      required: true,
    },
    {
      key: "minUnitPrice",
      label: "Preço mínimo (Kz)",
      type: "number",
      hint: "Abaixo deste valor a venda exige PIN de supervisor",
    },
    {
      key: "validFrom",
      label: "Em vigor a partir de",
      type: "datetime",
      hint: "Vazio = imediatamente",
    },
    {
      key: "landingUid",
      label: "Só para o lote",
      type: "select",
      options: (landings.data ?? []).map((l) => ({
        value: l.uid,
        label: `${l.code} · ${l.vessel ?? ""}`,
      })),
      hint: "Vazio = preço geral",
    },
  ];
  return (
    <>
      <div className="between">
        <div>
          <h1>Produtos e preços</h1>
          <div className="sub">
            Tabela de preços por caixa · preço mínimo · preços por lote
          </div>
        </div>
        {canEdit && (
          <button className="btn pri" onClick={() => setEdit("new")}>
            + Novo produto
          </button>
        )}
      </div>
      <Card flush title="Produtos">
        {products.error && <ErrorBox error={products.error} />}
        {!products.data ? (
          <Loading />
        ) : (
          <table>
            <thead>
              <tr>
                <th>Código</th>
                <th>Produto</th>
                <th>Espécie</th>
                <th>Un.</th>
                <th>IVA</th>
                <th className="r">Preço</th>
                <th className="r">Mínimo</th>
                <th>Desde</th>
                <th>Estado</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {products.data.map((p) => (
                <tr
                  key={p.id}
                  className="click"
                  onClick={() => setPrd(p.id)}
                  style={{
                    background: prd === p.id ? "var(--ocean-50)" : undefined,
                  }}
                >
                  <td className="bold">{p.code}</td>
                  <td>{p.name}</td>
                  <td>{p.fish ?? "—"}</td>
                  <td>{p.uomCode}</td>
                  <td>
                    {p.taxCode} {p.taxPercent}%
                  </td>
                  <td className="r num">
                    {p.price ? (
                      fmtMoney(p.price.unitPrice)
                    ) : (
                      <Chip kind="a">sem preço</Chip>
                    )}
                  </td>
                  <td className="r num">
                    {p.price?.minUnitPrice != null
                      ? fmtMoney(p.price.minUnitPrice)
                      : "—"}
                  </td>
                  <td className="small">
                    {p.price ? fmtDateTime(p.price.validFrom) : "—"}
                  </td>
                  <td>
                    {p.isActive ? (
                      <Chip kind="g">Ativo</Chip>
                    ) : (
                      <Chip>Inativo</Chip>
                    )}
                  </td>
                  <td className="r" onClick={(e) => e.stopPropagation()}>
                    {canEdit && (
                      <>
                        <button className="btn" onClick={() => setPrice(p.id)}>
                          Novo preço
                        </button>{" "}
                        <button className="btn" onClick={() => setEdit(p)}>
                          Editar
                        </button>
                      </>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </Card>
      <Card
        flush
        title={
          prd
            ? `Histórico de preços — ${products.data?.find((p) => p.id === prd)?.name}`
            : "Histórico de preços"
        }
      >
        {!history.data ? (
          <Loading />
        ) : history.data.length === 0 ? (
          <Empty>Sem preços.</Empty>
        ) : (
          <table>
            <thead>
              <tr>
                <th>Produto</th>
                <th>Âmbito</th>
                <th className="r">Preço</th>
                <th className="r">Mínimo</th>
                <th>De</th>
                <th>Até</th>
              </tr>
            </thead>
            <tbody>
              {history.data.map((p) => (
                <tr key={p.uid}>
                  <td>{p.product}</td>
                  <td>{p.landing ? `Lote ${p.landing}` : "Geral"}</td>
                  <td className="r num">{fmtMoney(p.unitPrice)}</td>
                  <td className="r num">
                    {p.minUnitPrice != null ? fmtMoney(p.minUnitPrice) : "—"}
                  </td>
                  <td className="num">{fmtDateTime(p.validFrom)}</td>
                  <td className="num">
                    {p.validTo ? (
                      fmtDateTime(p.validTo)
                    ) : (
                      <Chip kind="g">em vigor</Chip>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </Card>
      {edit && (
        <FormModal
          title={edit === "new" ? "Novo produto" : `Editar ${edit.name}`}
          fields={prodFields}
          onClose={() => setEdit(null)}
          invalidate={[["fss", "products"]]}
          initial={
            edit === "new"
              ? { presentation: "FRESH_WHOLE", uomCode: "BX", isActive: true }
              : { ...edit }
          }
          submit={(b) =>
            edit === "new"
              ? api.post("/api/v1/fss/products", b)
              : api.put(`/api/v1/fss/products/${edit.id}`, b)
          }
        />
      )}
      {price !== null && (
        <FormModal
          title={`Novo preço — ${products.data?.find((p) => p.id === price)?.name}`}
          fields={priceFields}
          onClose={() => setPrice(null)}
          invalidate={[
            ["fss", "products"],
            ["fss", "prices"],
          ]}
          success="Preço gravado."
          initial={{}}
          submit={(b) =>
            api.post("/api/v1/fss/prices", { ...b, productId: price })
          }
        />
      )}
    </>
  );
}
