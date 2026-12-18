# HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
# Copyright (c) Carlos Cunha 2026
"""v5.1 — atualiza uma única vez o modelo EF Core (database-first) da base das empresas ao modelo CRUD/AD: retira as
propriedades, navegações e configurações das colunas e tabelas que saíram e gera, no estilo do scaffolding, as entidades
das tabelas novas. As vistas de estado derivado são mapeadas à mão (HortoGestDbContext.Views.cs).

    python3 tools/v5_1/crudad_ef.py <pasta do modelo v5.0 (db/model)>
"""
import json, pathlib, re, sys
ROOT = pathlib.Path(__file__).resolve().parents[2]
DATA = ROOT / "src/backend/HortoGest.Infrastructure/Data"
CTX = DATA / "HortoGestDbContext.cs"
SUB = {"core": "Core", "plt": "Plt", "fps": "Fps", "fss": "Fss", "ems": "Ems", "emd": "Emd"}
HEAD = "﻿/*\nHORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA\nCopyright (c) Carlos Cunha 2026\n*/\n"

def load(folder):
    T = {}
    for p in pathlib.Path(folder).glob("*.json"):
        if p.stem == "cat": continue
        for t in json.loads(p.read_text())["tables"]: T[t["name"]] = t
    return T
OLD, NEW = load(sys.argv[1]), load(ROOT / "db" / "model")
pascal = lambda s: "".join(p.capitalize() for p in s.lower().split("_"))
cls = pascal
def full_cols(t):
    cols = list(t["cols"]); p = t["prefix"]
    if t.get("active_flag"): cols.append(dict(name="IS_ACTIVE", typ="BOOL", desc="Indica se o registo está ativo (desativação lógica para auditoria).", default="TRUE"))
    if t.get("sync"):
        cols.append(dict(name="IS_DELETED", typ="BOOL", desc="Marca de eliminação lógica (tombstone) propagada na sincronização offline.", default="FALSE"))
        cols.append(dict(name="ORIGIN_DEV_ID", typ="UUID", desc="Dispositivo onde o registo foi criado.", null=True, fk="DEVICE.DEV_ID"))
    if t.get("audit", True):
        cols += [dict(name="CREATED_AT", typ="TS", desc="Data/hora (UTC) de criação do registo.", default="now()"),
                 dict(name="CREATED_BY", typ="UUID", desc="Utilizador que criou o registo.", null=True),
                 dict(name="UPDATED_AT", typ="TS", desc="Data/hora (UTC) da última alteração.", null=True),
                 dict(name="UPDATED_BY", typ="UUID", desc="Utilizador que fez a última alteração.", null=True),
                 dict(name="ROW_VERSION", typ="INT", desc="Versão da linha para controlo de concorrência otimista.", default="1")]
    return [dict(c, full=f"{p}_{c['name']}") for c in cols]

ctx = CTX.read_text()
blocks = {m.group(1): m for m in re.finditer(r"        modelBuilder\.Entity<(\w+)>\(entity =>\n        \{\n(.*?)\n        \}\);\n", ctx, re.S)}
def entity_file(name):
    hits = list((DATA / "Entities").rglob(f"{name}.cs"))
    return hits[0] if hits else None
def remove_members(name, members):
    f = entity_file(name)
    if not f or not members: return
    s = f.read_text()
    for m in members:
        s2 = re.sub(r"(\n    /// <summary>\n(?:    ///.*\n)*?    /// </summary>)?\n    public [^\n]*? " + m + r" \{ get; set; \}[^\n]*\n", "\n", s)
        s = s2
    s = re.sub(r"\n\n\n+", "\n\n", s).replace("\n\n}", "\n}")
    f.write_text(s)
def statements(body):
    return re.split(r"(?<=;)\n", body)
def principal_of(dep_class, nav):
    s = entity_file(dep_class).read_text()
    return re.search(r"public virtual (\w+)\?? " + nav + r" \{", s).group(1)

# ---------------------------------------------------------------- 1. colunas e tabelas retiradas
removed_tables = [n for n in OLD if n not in NEW]
dropped = {n: [pascal(f"{OLD[n]['prefix']}_{c['name']}") for c in OLD[n]["cols"] if c["name"] not in {x["name"] for x in NEW[n]["cols"]}] for n in OLD if n in NEW}
dropped = {n: v for n, v in dropped.items() if v}
navs_to_remove = {}
for n, props in dropped.items():
    c = cls(n); b = blocks[c]; body = b.group(2)
    keep = []
    for st in statements(body):
        if any(re.search(rf"\b[ed]\.{p}\b", st) for p in props):
            if m := re.search(r"HasOne\(d => d\.(\w+)\)\.With(?:Many|One)\(p => p\.(\w+)\)", st):
                navs_to_remove.setdefault(c, []).append(m.group(1))
                navs_to_remove.setdefault(principal_of(c, m.group(1)), []).append(m.group(2))
            continue
        keep.append(st)
    newbody = "\n".join(keep)
    newbody = re.sub(r"\n\n\n+", "\n\n", newbody)
    ctx = ctx.replace(b.group(0), b.group(0).replace(body, newbody))
    navs_to_remove.setdefault(c, []).extend(props)
for n in removed_tables:
    c = cls(n); b = blocks[c]
    for m in re.finditer(r"HasOne\(d => d\.(\w+)\)\.With(?:Many|One)\(p => p\.(\w+)\)", b.group(2)):
        navs_to_remove.setdefault(principal_of(c, m.group(1)), []).append(m.group(2))
    ctx = ctx.replace(b.group(0), "")
    ctx = re.sub(rf"    public virtual DbSet<{c}> {c} {{ get; set; }}\n\n", "", ctx)
    entity_file(c).unlink()
for c, members in navs_to_remove.items():
    if c in [cls(n) for n in removed_tables]: continue
    remove_members(c, members)

# ---------------------------------------------------------------- 2. tabelas novas
def cstype(c):
    t = c["typ"]; null = c.get("null") and not c.get("pk")
    base = {"UID": "Guid", "UUID": "Guid", "INT": "int", "ID": "int", "SMALLINT": "short", "BIGINT": "long", "BIGID": "long", "TS": "DateTime",
            "DATE": "DateOnly", "BOOL": "bool", "JSON": "string", "TEXT": "string", "BYTES": "byte[]"}.get(t)
    if base is None:
        if t.startswith(("VC(", "CH(")): base = "string"
        else: base = "decimal"
    if base in ("string", "byte[]"): return base + ("?" if null else ""), (" = null!;" if not null else "")
    return base + ("?" if null else ""), ""
def precision(t):
    if t == "MONEY": return (18, 2)
    if t == "PCT": return (5, 2)
    if t == "RATE": return (18, 6)
    if t == "QTY": return (14, 3)
    m = re.match(r"DEC\((\d+),(\d+)\)", t)
    return (int(m.group(1)), int(m.group(2))) if m else None
INVERSE = {  # (tabela, coluna FK) → navegação no principal (None = sem navegação inversa)
    ("FISHING_DEPARTURE", "FIS_UID"): "FishingDeparture", ("FISHING_COMPLETION", "FIS_UID"): "FishingCompletion",
    ("FISHING_CANCELLATION", "FIS_UID"): "FishingCancellation", ("DEPARTURE_ATTENDANCE", "FDP_UID"): "DepartureAttendance",
    ("DOCUMENT_CERTIFICATION", "SDC_UID"): "DocumentCertification", ("DOCUMENT_CANCELLATION", "SDC_UID"): "DocumentCancellation",
    ("PRINT_RECORD", "SDC_UID"): "PrintRecord", ("BUYER_CREDIT", "BUY_UID"): "BuyerCredit", ("LOT_CLOSURE", "LND_UID"): "LotClosure",
    ("LOT_CLOSURE_ITEM", "LND_UID"): "LotClosureItem", ("LOT_RECONCILIATION", "LND_UID"): "LotReconciliation",
    ("PAYROLL_ADVANCE_DEDUCTION", "PYI_ID"): "PayrollAdvanceDeduction", ("PAYROLL_ADVANCE_DEDUCTION", "EAD_UID"): "PayrollAdvanceDeduction",
    ("SUPPLIER_INVOICE_CHECK", "EXP_UID"): "SupplierInvoiceCheck", ("USER_CREDENTIAL", "USR_ID"): "UserCredential",
    ("DEVICE_APPROVAL", "DEV_ID"): "DeviceApproval", ("KPI_ALERT", "KPT_ID"): "KpiAlert",
}
created = [n for n in NEW if n not in OLD]
inverse_add = {}
cfg_blocks = []
for n in created:
    t = NEW[n]; c = cls(n); sch = t["schema"]; ns = SUB[sch]; cols = full_cols(t)
    pkc = next(x for x in cols if x.get("pk"))
    usings, members, cfg, rels = set(), [], [], []
    cfg.append(f'            entity.HasKey(e => e.{pascal(pkc["full"])}).HasName("pk_{n.lower()}");')
    cfg.append("")
    desc = (t["logical"] + " — " + t["desc"]).replace('"', '\\"')
    cfg.append(f'            entity.ToTable("{n.lower()}", "{sch}", tb => tb.HasComment("{desc}"));')
    cfg.append("")
    idx = []
    for x in cols:
        if x.get("fk"): idx.append(f'            entity.HasIndex(e => e.{pascal(x["full"])}, "ix_{t["prefix"].lower()}_{x["name"].lower()}");')
        if x.get("unique"): idx.append(f'            entity.HasIndex(e => e.{pascal(x["full"])}, "uq_{n.lower()}_{x["name"].lower()}").IsUnique();')
    for u in t.get("uniques", []):
        idx.append(f'            entity.HasIndex(e => new {{ {", ".join("e." + pascal(t["prefix"] + "_" + y) for y in u)} }}, "uq_{n.lower()}_{"_".join(u).lower()}").IsUnique();')
    cfg += [i + "\n" for i in idx]
    props = []
    for x in cols:
        p = pascal(x["full"]); ty, init = cstype(x)
        members.append(f"    /// <summary>\n    /// {x['desc']}\n    /// </summary>\n    public {ty} {p} {{ get; set; }}{init}\n")
        pr = [f"            entity.Property(e => e.{p})"]
        if x["typ"].startswith(("VC(", "CH(")): pr.append(f"                .HasMaxLength({int(re.search(r'(\d+)', x['typ']).group(1))})")
        if x["typ"].startswith("CH("): pr.append("                .IsFixedLength()")
        if (pp := precision(x["typ"])): pr.append(f"                .HasPrecision({pp[0]}, {pp[1]})")
        d = x.get("default")
        if d == "now()": pr.append('                .HasDefaultValueSql("now()")')
        elif d == "uuidv7()": pr.append('                .HasDefaultValueSql("uuidv7()")')
        pr.append(f'                .HasComment("{x["desc"].replace(chr(34), chr(92) + chr(34))}")')
        if x["typ"] == "JSON": pr.append('                .HasColumnType("json")')
        pr.append(f'                .HasColumnName("{x["full"].lower()}");')
        props.append((p, "\n".join(pr)))
    cfg += [s for _, s in sorted(props)]
    cfg.append("")
    for x in cols:
        if not x.get("fk"): continue
        rt, rc = x["fk"].split(".")
        p = pascal(x["full"]); nav = p[:-2] if p.endswith(("Id", "Uid")) else p + "Navigation"
        if rt not in NEW: raise SystemExit(f"FK desconhecida {x['fk']}")
        target = cls(rt); tns = SUB[NEW[rt]["schema"]]
        if tns != ns: usings.add(f"HortoGest.Infrastructure.Data.Entities.{tns}")
        nullable = x.get("null")
        members.append(f"    public virtual {target}{'?' if nullable else ''} {nav} {{ get; set; }}{'' if nullable else ' = null!;'}\n")
        inv = INVERSE.get((n, x["name"]))
        one = x.get("unique") and inv
        if inv:
            inverse_add.setdefault(target, []).append((c, inv, bool(one), ns))
        with_ = (f"WithOne(p => p.{inv})" if one else f"WithMany(p => p.{inv})") if inv else ("WithOne()" if x.get("unique") else "WithMany()")
        fk = f"HasForeignKey<{c}>(d => d.{p})" if x.get("unique") else f"HasForeignKey(d => d.{p})"
        rel = [f"            entity.HasOne(d => d.{nav}).{with_}", f"                .{fk}"]
        if not nullable: rel.append("                .OnDelete(DeleteBehavior.ClientSetNull)")
        rel.append(f'                .HasConstraintName("fk_{n.lower()}_{x["name"].lower()}");')
        rels.append("\n".join(rel))
    cfg += [r + "\n" for r in rels]
    body = "\n".join(cfg).rstrip("\n")
    cfg_blocks.append((c, f"        modelBuilder.Entity<{c}>(entity =>\n        {{\n{body}\n        }});\n"))
    u = "".join(f"using {x};\n" for x in sorted(usings | {"System", "System.Collections.Generic"}))
    folder = DATA / "Entities" / ns
    (folder / f"{c}.cs").write_text(HEAD + u + f"\nnamespace HortoGest.Infrastructure.Data.Entities.{ns};\n\n/// <summary>\n/// {t['logical']} — {t['desc']}\n/// </summary>\npublic partial class {c}\n{{\n" + "\n".join(members) + "}\n")
# navegações inversas nos principais
for target, items in inverse_add.items():
    f = entity_file(target); s = f.read_text()
    add = ""
    for dep, inv, one, dns in items:
        if f" {inv} {{" in s: continue
        add += (f"\n    public virtual {dep}? {inv} {{ get; set; }}\n" if one else f"\n    public virtual ICollection<{dep}> {inv} {{ get; set; }} = new List<{dep}>();\n")
        tns = f.parent.name
        if dns != tns and f"using HortoGest.Infrastructure.Data.Entities.{dns};" not in s:
            s = s.replace("\nnamespace ", f"using HortoGest.Infrastructure.Data.Entities.{dns};\n\nnamespace ", 1).replace(";\n\nusing", ";\nusing")
    s = s.rstrip().rstrip("}").rstrip() + "\n" + add + "}\n"
    f.write_text(s)
# DbSet e blocos de configuração, por ordem alfabética
for c, block in cfg_blocks:
    names = sorted(re.findall(r"    public virtual DbSet<(\w+)> \w+ \{ get; set; \}", ctx) + [c])
    i = names.index(c)
    if i + 1 < len(names):
        nxt = names[i + 1]
        ctx = ctx.replace(f"    public virtual DbSet<{nxt}> {nxt} {{ get; set; }}", f"    public virtual DbSet<{c}> {c} {{ get; set; }}\n\n    public virtual DbSet<{nxt}> {nxt} {{ get; set; }}", 1)
    entity_names = re.findall(r"        modelBuilder\.Entity<(\w+)>\(entity =>", ctx)
    after = sorted(entity_names + [c])
    j = after.index(c)
    nxt = after[j + 1] if j + 1 < len(after) else None
    marker = f"        modelBuilder.Entity<{nxt}>(entity =>" if nxt else "        OnModelCreatingPartial(modelBuilder);"
    ctx = ctx.replace(marker, block + "\n" + marker, 1)
for n in ["StockMovement", "FishingStatusChange"]:
    ctx = ctx.replace(f"    public virtual DbSet<{n}> {n} {{ get; set; }}\n\n", "")
CTX.write_text(ctx)
print("retiradas:", sum(len(v) for v in dropped.values()), "colunas,", removed_tables, "| novas:", created)
