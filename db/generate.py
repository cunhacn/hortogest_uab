# HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
# Copyright (c) Carlos Cunha 2026
"""Gera, a partir do modelo de dados (db/model/*.json), o esquema MySQL 8.4 do HortoGest:

  db/out/mysql/hortogest_schema.sql    DDL da base de uma empresa  (+ .json: a lista de instruções usada pelo aprovisionamento)
  db/out/mysql/hortogest_catalog.sql   DDL da base de catálogo     (+ .json)
  db/out/model.json                    dicionário de dados (API, documentação, ERD)
  db/out/erd_*.dot                     diagramas entidade-relação (Graphviz)

As regras de negócio não são geradas para a base: são aplicadas pela aplicação (ADR-041, ADR-049).
"""
import json
import os
import re
import sys

sys.path.insert(0, os.path.dirname(__file__))
from model import load, doc_type  # noqa: E402
from dialects import DIALECTS, q  # noqa: E402

# cabeçalho dos ficheiros gerados
HEADER = "/*\nHORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA\nCopyright (c) Carlos Cunha 2026\n*/\n"

REGISTRY, VIEWS = load()

SCHEMAS = [
    ("core", "CORE — Dados de referência partilhados"),
    ("fps", "FPS — Fish Planning System"),
    ("fss", "FSS — Fish Sales System"),
    ("ems", "EMS — Expenses Management System"),
    ("emd", "EMD — Executive Management Dashboard"),
    ("plt", "PLT — Plataforma transversal"),
]
CATALOG_SCHEMAS = [("cat", "CAT — Catálogo de empresas (multi-tenant)")]
CAT_NAMES = {s for s, _ in CATALOG_SCHEMAS}

OUT = os.path.join(os.path.dirname(__file__), "out")
os.makedirs(OUT, exist_ok=True)

# ------------------------------------------------------------------ resolução e validação
prefixes = {}
for t in REGISTRY.values():
    if t.prefix in prefixes:
        raise SystemExit(f"Prefixo duplicado {t.prefix}: {t.name} e {prefixes[t.prefix]}")
    prefixes[t.prefix] = t.name


def ref(fk):
    tname, cname = fk.split(".")
    t = REGISTRY.get(tname)
    if not t:
        raise SystemExit(f"FK para tabela inexistente {fk}")
    if cname not in [c.full for c in t.cols]:
        raise SystemExit(f"FK para coluna inexistente {fk}")
    return t, cname


errors = []
for t in REGISTRY.values():
    _ = t.pk
    for col in t.cols:
        if col.fk:
            rt, rc = ref(col.fk)
            if rc != rt.pk.full and not any(c.full == rc and c.unique for c in rt.cols):
                errors.append(f"{t.name}.{col.full} -> {col.fk} não é PK/UNIQUE")
if errors:
    raise SystemExit("\n".join(errors))

BOOL_COLS = {c.full for t in REGISTRY.values() for c in t.cols if c.typ == "BOOL"}
REGEX = re.compile(r"\{\{regex\(")


def col_of(t, name):
    return next((c for c in t.cols if c.full == name), None)


# ------------------------------------------------------------------ DDL relacional
def schema_statements(d, tables, views, schemas):
    st, fks, idx, comments = [], [], [], []
    for s, title in schemas:
        if any(t.schema == s for t in tables):
            st += d.schema_ddl(s, title)
    for t in tables:
        qn = d.table(t.schema, t.name)
        lines, cks = [], []
        for col in t.cols:
            parts = [f"    {d.column(col.full)} {d.type(col.typ)}"]
            df = d.default(col.default, col.typ) if col.typ not in ("ID", "BIGID") else None
            if df is not None:
                parts.append(f"DEFAULT {df}")
            if not col.null or col.pk:
                parts.append("NOT NULL")
            parts.append(d.inline_column_comment(col.desc) if col.desc else "")
            lines.append(" ".join(p for p in parts if p))
            if col.check:
                cks.append((f"CK_{col.full}", col.check.replace("{c}", col.full)))
        lines.append(f"    CONSTRAINT {d.ident('PK_' + t.name)} PRIMARY KEY ({d.column(t.pk.full)})")
        uniques = [([c.full], f"UQ_{t.name}_{c.name}") for c in t.cols if c.unique]
        uniques += [([f"{t.prefix}_{x}" for x in u], f"UQ_{t.name}_{'_'.join(u)}") for u in t.uniques]
        for cols, name in uniques:
            nullable = [c for c in cols if col_of(t, c).null]
            if nullable and not d.nulls_distinct_in_unique:
                idx += unique_with_nulls(d, t, qn, cols, nullable, name)
            else:
                lines.append(f"    CONSTRAINT {d.ident(name)} UNIQUE ({', '.join(d.column(c) for c in cols)})")
        cks += t.checks
        for name, expr in cks:
            lines.append(f"    CONSTRAINT {d.ident(name)} CHECK ({d.expand(lower_cols(d, expr))})")
        if d.inline_fk:
            for col in t.cols:
                if col.fk:
                    rt, rc = ref(col.fk)
                    lines.append(f"    CONSTRAINT {d.ident('FK_' + t.name + '_' + col.name)} FOREIGN KEY ({d.column(col.full)}) REFERENCES {d.table(rt.schema, rt.name)} ({d.column(rc)})")
        st.append(f"CREATE TABLE {qn} (\n" + ",\n".join(lines) + "\n)" + d.table_options(t.logical + " — " + t.desc))
        comments += d.comment_table(qn, t.logical + " — " + t.desc)
        for col in t.cols:
            comments += d.comment_column(qn, d.column(col.full), col.desc)
            if col.fk:
                rt, rc = ref(col.fk)
                if not d.inline_fk:
                    fks.append(f"ALTER TABLE {qn} ADD CONSTRAINT {d.ident('FK_' + t.name + '_' + col.name)} FOREIGN KEY ({d.column(col.full)}) REFERENCES {d.table(rt.schema, rt.name)} ({d.column(rc)})")
                idx.append(f"CREATE INDEX {d.ident('IX_' + t.prefix + '_' + col.name)} ON {qn} ({d.column(col.full)})")
        for name, expr, where in t.indexes:
            idx += index_ddl(d, t, qn, name, expr, where)
    # índices FK repetidos (o mesmo nome gerado por duas colunas) — o primeiro ganha
    seen, idx2 = set(), []
    for i in idx:
        key = re.match(r"CREATE (?:UNIQUE )?INDEX (\S+)", i)
        if key and key.group(1).lower() in seen:
            continue
        if key:
            seen.add(key.group(1).lower())
        idx2.append(i)
    st += fks + idx2
    for v in views:
        st += d.create_view(d.table(v.schema, v.name), d.expand(v.sql))
        if v.comment:
            if d.code == "postgresql":
                comments.append(f"COMMENT ON VIEW {d.table(v.schema, v.name)} IS {q(v.comment)}")
            elif d.code == "oracle":
                comments += d.comment_table(d.table(v.schema, v.name), v.comment)
    return st + [c for c in comments if not c.startswith("--")], [c for c in comments if c.startswith("--")]


def lower_cols(d, expr):
    """Nomes de colunas (PREFIXO_…) para a forma física do motor (fora dos literais de texto)."""
    parts = re.split(r"('(?:[^']|'')*')", expr)
    return "".join(p if p.startswith("'") else re.sub(r"\b[A-Z][A-Z0-9]{1,4}_[A-Z0-9_]+\b", lambda m: d.column(m.group(0)), p) for p in parts)


def unique_with_nulls(d, t, qn, cols, nullable, name):
    """UNIQUE com colunas que admitem NULL (no MySQL vários NULL não colidem)."""
    cc = ", ".join(d.column(c) for c in cols)
    return [f"CREATE UNIQUE INDEX {d.ident(name)} ON {qn} ({cc})"]


def index_ddl(d, t, qn, name, expr, where):
    unique = name.startswith("UX_")
    e = lower_cols(d, expr)
    if "(" in expr:
        e = ", ".join(f"({p.strip()})" if "(" in p else p.strip() for p in split_top(e))
    if where:
        w = d.expand(lower_cols(d, where))
        if unique:
            # índice único funcional com CASE: as linhas fora do filtro ficam com a chave a NULL e não colidem
            parts = [f"(CASE WHEN {w} THEN {p.strip().strip('()') if p.strip().startswith('(') else p.strip()} END)" for p in split_top(lower_cols(d, expr))]
            return [f"CREATE UNIQUE INDEX {d.ident(name)} ON {qn} ({', '.join(parts)})"]
        # índice não único com filtro: índice completo (o MySQL não tem índices parciais)
        return [f"CREATE INDEX {d.ident(name)} ON {qn} ({e})"]
    return [f"CREATE {'UNIQUE ' if unique else ''}INDEX {d.ident(name)} ON {qn} ({e})"]


def split_top(s):
    out, depth, cur = [], 0, []
    for ch in s:
        if ch == "(":
            depth += 1
        elif ch == ")":
            depth -= 1
        if ch == "," and depth == 0:
            out.append("".join(cur)); cur = []
        else:
            cur.append(ch)
    out.append("".join(cur))
    return [x.strip() for x in out]


def render(d, statements, notes, title):
    head = [f"-- {title}", f"-- Motor: {d.label}. Gerado por db/generate.py a partir de db/model — não editar à mão.",
            "-- Nomes físicos e tipos: db/dialects.py (igual a HortoGest.Infrastructure.Persistence.PhysicalNaming).", ""] + notes + [""]
    body = []
    for s in statements:
        if d.batch_separator:
            body.append(s + "\n" + d.batch_separator)
        else:
            body.append(s + ";")
    return "\n".join(head) + "\n\n".join(body) + "\n"


tenant_tables = [t for t in REGISTRY.values() if t.schema not in CAT_NAMES]
catalog_tables = [t for t in REGISTRY.values() if t.schema in CAT_NAMES]
tenant_views = [v for v in VIEWS if v.schema not in CAT_NAMES]
catalog_views = [v for v in VIEWS if v.schema in CAT_NAMES]
summary = []
for d in DIALECTS:
    folder = os.path.join(OUT, d.code)
    os.makedirs(folder, exist_ok=True)
    for kind, tables, views, schemas, title in [("schema", tenant_tables, tenant_views, SCHEMAS, "HortoGest — base de uma empresa"),
                                                 ("catalog", catalog_tables, catalog_views, CATALOG_SCHEMAS, "HortoGest — base de catálogo multi-empresa")]:
        st, notes = schema_statements(d, tables, views, schemas)
        sql = render(d, st, notes, title)
        open(os.path.join(folder, f"hortogest_{kind}.sql"), "w", encoding="utf-8").write(HEADER + sql)
        json.dump({"engine": d.code, "kind": kind, "statements": st}, open(os.path.join(folder, f"hortogest_{kind}.json"), "w", encoding="utf-8"),
                  ensure_ascii=False, indent=0)
        summary.append(f"{d.code}/{kind}: {len(st)} instruções")


# ------------------------------------------------------------------ dicionário (JSON)
model = []
for t in REGISTRY.values():
    model.append({
        "schema": t.schema, "name": t.name, "prefix": t.prefix, "logical": t.logical, "desc": t.desc,
        "kind": t.kind, "eid": t.eid, "origin": t.origin, "public_model": t.public_model, "uc": t.uc,
        "sync": t.sync, "pk": t.pk.full, "key": t.key, "package": t.package,
        "uniques": [[f"{t.prefix}_{x}" for x in u] for u in t.uniques],
        "checks": t.checks,
        "cols": [{
            "name": col.full, "type": doc_type(col.typ), "null": col.null and not col.pk, "default": col.default,
            "fk": col.fk, "desc": col.desc, "check": col.check.replace("{c}", col.full) if col.check else None,
            "unique": col.unique, "pk": col.pk, "std": col.std,
            **({"label": col.label} if col.label else {}), **({"values": col.values} if col.values else {}),
            **({"validator": col.validator} if col.validator else {}),
        } for col in t.cols],
    })
with open(os.path.join(OUT, "model.json"), "w", encoding="utf-8") as fh:
    json.dump(model, fh, ensure_ascii=False, indent=1)

# ------------------------------------------------------------------ ERDs (Graphviz, notação pé-de-galinha)
KIND_COLOR = {"T": ("#E3F4E8", "#2E7D4F"), "R": ("#E4EEF9", "#2F5D8A"), "S": ("#FBE6E4", "#A3392F")}
AUDIT = {"CREATED_AT", "CREATED_BY", "UPDATED_AT", "UPDATED_BY", "ROW_VERSION", "IS_ACTIVE", "IS_DELETED", "ORIGIN_DEV_ID"}


def erd(schema, title, fname, only=None):
    tabs = [t for t in REGISTRY.values() if t.schema == schema and (only is None or t.name in only)]
    names = {t.name for t in tabs}
    ext = set()
    out = ["digraph ERD {", 'graph [rankdir=LR, splines=true, nodesep=0.35, ranksep=0.9, fontname="Inter", fontsize=20, labelloc=t, label="' + title + '", bgcolor=white, pad=0.3];',
           'node [shape=plain, fontname="Inter", fontsize=10];', 'edge [color="#5b6b7a", arrowsize=0.8, fontname="Inter", fontsize=8];']
    for t in tabs:
        bg, fg = KIND_COLOR[t.kind]
        rows = [f'<tr><td bgcolor="{fg}" align="left"><font color="white"><b>{t.name}</b></font></td></tr>',
                f'<tr><td bgcolor="{bg}" align="left"><font point-size="9"><i>{t.logical} ({t.prefix})</i></font></td></tr>']
        for col in t.cols:
            if col.name in AUDIT:
                continue
            if not (col.pk or col.fk):
                continue
            tag = "PK" if col.pk else "FK"
            rows.append(f'<tr><td align="left" port="{col.full}"><font point-size="9">{tag} {col.full}</font></td></tr>')
        out.append(f'"{t.name}" [label=<<table border="1" cellborder="0" cellspacing="0" cellpadding="3" color="{fg}">' + "".join(rows) + "</table>>];")
    for t in tabs:
        for col in t.cols:
            if not col.fk or col.name in AUDIT:
                continue
            rt, rc = ref(col.fk)
            if rt.name not in names:
                if rt.name not in ext:
                    ext.add(rt.name)
                    out.append(f'"{rt.name}" [label=<<table border="1" cellborder="0" cellpadding="3" color="#9aa5b1" bgcolor="#f4f6f8"><tr><td><font point-size="9" color="#5b6b7a">{rt.schema}.{rt.name}</font></td></tr></table>>];')
            head = "none" if False else "tee"
            tail = "crowodot" if col.null else "crowtee"
            out.append(f'"{t.name}" -> "{rt.name}" [dir=both, arrowtail={tail}, arrowhead={head}];')
    out.append("}")
    path = os.path.join(OUT, fname)
    with open(path, "w", encoding="utf-8") as fh:
        fh.write("\n".join(out))
    return path


ERDS = []
FPS_VESSEL = {"VESSEL_TYPE","VESSEL_ENGINE_TYPE","FISHING_GEAR_TYPE","VESSEL_LIFECYCLE","VESSEL_STATUS","COMPANY_OWNER","COMPANY_OPERATOR","COMPANY_PARTNER","VESSEL","VESSEL_PARTNERS","VESSEL_PARTNERS_HISTORY","VESSEL_EQUIPMENT_TYPE","VESSEL_EQUIPMENT","VESSEL_TANKS_DETAILS","CERTIFICATE_TYPE","VESSEL_CERTIFICATE","VESSEL_EVENTS_TYPE","EVENTS_TYPE_INFO","VESSEL_EVENTS","VESSEL_MAINTENANCE_EVENT","VESSEL_MAINTENANCE_EVENT_DETAILS","VESSEL_LIFECYCLE_CHANGE","VESSEL_STATUS_CHANGE","BOATS"}
for s, title in SCHEMAS + CATALOG_SCHEMAS:
    if s == "fps":
        allfps = {t.name for t in REGISTRY.values() if t.schema == "fps"}
        ERDS.append(erd(s, f"{title} — ERD (a) Embarcações, sócios e eventos", "erd_fps_a.dot", FPS_VESSEL))
        ERDS.append(erd(s, f"{title} — ERD (b) Pescas, pessoal, peixe e ambiente", "erd_fps_b.dot", (allfps - FPS_VESSEL) | {"VESSEL", "VESSEL_TANKS_DETAILS", "BOATS"}))
    else:
        ERDS.append(erd(s, f"{title} — Diagrama Entidade-Relação (lógico)", f"erd_{s}.dot"))

print(f"tabelas: {len(REGISTRY)}; colunas: {sum(len(t.cols) for t in REGISTRY.values())}; FKs: {sum(1 for t in REGISTRY.values() for c in t.cols if c.fk)}")
print("\n".join(summary))
for s, _ in SCHEMAS + CATALOG_SCHEMAS:
    print(s, sum(1 for t in REGISTRY.values() if t.schema == s))
