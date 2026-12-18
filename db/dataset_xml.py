# HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
# Copyright (c) Carlos Cunha 2026
"""Conjuntos de dados portáveis do HortoGest em XML (db/seed/*.xml — ADR-044): dados de referência, demonstração e os
modelos globais do catálogo, carregados em qualquer motor pelo DatasetLoader (.NET).

    <dataset xmlns="urn:hortogest:dataset:1.0" name="reference" description="…" capturedAt="…" base="…">
      <table name="core.country" match="cnt_code">
        <row cnt_code="AO" cnt_name="Angola" null="cnt_note"/>
        <row …><dtp_content><![CDATA[<?xml …]]></dtp_content></row>
      </table>
    </dataset>

Cada coluna é um atributo da linha; textos longos, com mudanças de linha ou com «<»/«&» são um elemento com CDATA; valores
JSON (colunas json) são um elemento com o texto JSON; um valor nulo explícito vai no atributo null (nomes separados por espaço).
Os valores são texto: o carregador converte-os para o tipo de cada coluna.
"""
import decimal
import json
from xml.sax.saxutils import escape, quoteattr

NS = "urn:hortogest:dataset:1.0"


def _text(v):
    if isinstance(v, decimal.Decimal):
        return str(v)
    if isinstance(v, bool):
        return "true" if v else "false"
    if isinstance(v, (int, float)):
        return json.dumps(v)
    return str(v)


def _cdata(s):
    return "<![CDATA[" + s.replace("]]>", "]]]]><![CDATA[>") + "]]>"


def write(path, name, tables, description=None, captured_at=None, base=None):
    """tables: [{"table": "esquema.tabela", "match": [...], "rows": [{coluna: valor}]}]"""
    out = ['<?xml version="1.0" encoding="UTF-8"?>']
    attrs = f' name={quoteattr(name)}'
    if description:
        attrs += f' description={quoteattr(description)}'
    if captured_at:
        attrs += f' capturedAt={quoteattr(captured_at)}'
    if base:
        attrs += f' base={quoteattr(base)}'
    out.append(f'<dataset xmlns="{NS}"{attrs}>')
    for t in tables:
        m = f' match={quoteattr(" ".join(t["match"]))}' if t.get("match") else ""
        out.append(f'  <table name={quoteattr(t["table"])}{m}>')
        for r in t["rows"]:
            a, kids, nulls = [], [], []
            for k, v in r.items():
                if v is None:
                    nulls.append(k)
                elif isinstance(v, (dict, list)):
                    kids.append(f"<{k}>{_cdata(json.dumps(v, ensure_ascii=False, separators=(',', ':')))}</{k}>")
                else:
                    s = _text(v)
                    if "\n" in s or "\r" in s or len(s) > 200 or "<" in s or "&" in s:
                        kids.append(f"<{k}>{_cdata(s)}</{k}>")
                    else:
                        a.append(f"{k}={quoteattr(s)}")
            if nulls:
                a.append(f'null="{" ".join(nulls)}"')
            head = "<row" + ("" if not a else " " + " ".join(a))
            out.append(f"    {head}/>" if not kids else f"    {head}>" + "".join(kids) + "</row>")
        out.append("  </table>")
    out.append("</dataset>")
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(out) + "\n")


def read(path):
    """Lê um conjunto de dados XML: {"dataset", "description", "capturedAt", "base", "tables": [{"table", "match", "rows"}]}
    (os valores ficam em texto, como no ficheiro; None para os nulos explícitos)."""
    import xml.etree.ElementTree as ET
    root = ET.parse(path).getroot()
    q = "{" + NS + "}"
    d = {"dataset": root.get("name"), "description": root.get("description"), "capturedAt": root.get("capturedAt"), "base": root.get("base"), "tables": []}
    for t in root.findall(q + "table"):
        rows = []
        for r in t.findall(q + "row"):
            row = {k: v for k, v in r.attrib.items() if k != "null"}
            for k in (r.get("null") or "").split():
                row[k] = None
            for c in r:
                row[c.tag.replace(q, "")] = c.text or ""
            rows.append(row)
        d["tables"].append({"table": t.get("name"), "match": (t.get("match") or "").split(), "rows": rows})
    return d
