# HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
# Copyright (c) Carlos Cunha 2026
"""Gera construtores parciais das entidades EF com os mesmos valores por defeito da base de dados.

Motivo: o EF Core usa o valor CLR por defeito (false, 0, null) como "sentinela" para decidir se envia
o valor ou deixa a base de dados aplicar o DEFAULT. Para colunas BOOLEAN DEFAULT TRUE isto impediria gravar
`false` em inserções. Ao inicializar as entidades com os defaults do modelo (db/out/model.json) e retirar os
defaults do modelo EF (ver HortoGestDbContext.Partial.cs), o objeto em memória e a base de dados coincidem.
Uso: python3 tools/gen_entity_defaults.py
"""
import json, os, re

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
ENT = os.path.join(ROOT, "src/backend/HortoGest.Infrastructure/Data/Entities")
# pasta e namespace das entidades por esquema (subsistema)
SUB = {"core": "Core", "plt": "Plt", "fps": "Fps", "fss": "Fss", "ems": "Ems", "emd": "Emd", "identity": "Identity"}
OUT = os.path.join(ROOT, "src/backend/HortoGest.Infrastructure/Data/EntityDefaults.g.cs")
model = json.load(open(os.path.join(ROOT, "db/out/model.json"), encoding="utf-8"))


def pascal(s):
    return "".join(p.capitalize() for p in s.lower().split("_"))


def literal(default, cstype):
    d = default.strip()
    if cstype.startswith("bool"):
        return "true" if d.upper() == "TRUE" else "false"
    if cstype.startswith("char"):
        return "'" + d.strip("'") + "'"
    if cstype.startswith("string"):
        return '"' + d.strip("'") + '"'
    if cstype.startswith("decimal"):
        return d + "m"
    if cstype.startswith(("int", "short", "long")):
        return d
    return None


lines = ["// <auto-gerado> por tools/gen_entity_defaults.py — não editar à mão."]
blocks = {}
defaults_index = []
for t in model:
    cls = pascal(t["name"])
    sub = SUB.get(t["schema"], "")
    path = os.path.join(ENT, sub, cls + ".cs")
    if not os.path.exists(path):
        continue
    src = open(path, encoding="utf-8").read()
    assigns = []
    for c in t["cols"]:
        if not c["default"] or "now()" in c["default"] or "uuidv7" in c["default"] or c["name"].endswith("_ROW_VERSION"):
            continue
        prop = pascal(c["name"])
        m = re.search(r"public (\S+) " + prop + r" \{ get; set; \}", src)
        if not m:
            continue
        lit = literal(c["default"], m.group(1))
        if lit is None:
            continue
        assigns.append(f"        {prop} = {lit};")
        defaults_index.append(f'        ("{cls}", "{prop}"),')
    if assigns:
        blocks.setdefault(sub, []).extend([f"    public partial class {cls}", "    {", f"        public {cls}()", "        {", *["    " + a for a in assigns], "        }", "    }", ""])

for sub in sorted(blocks):
    body = blocks[sub][:-1]
    lines += ["", f"namespace HortoGest.Infrastructure.Data.Entities.{sub}", "{", *body, "}"]
lines += ["", "namespace HortoGest.Infrastructure.Data.Entities", "{"]
idx = ["internal static class EntityDefaultsIndex", "{", "    /// <summary>Propriedades cujo DEFAULT é aplicado pelo construtor (o EF não deve usar o DEFAULT da BD).</summary>",
          "    public static readonly (string Entity, string Property)[] Properties =", "    [", *defaults_index, "    ];", "}"]
lines += ["    " + l if l else l for l in idx] + ["}"]
HEADER = "/*\nHORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA\nCopyright (c) Carlos Cunha 2026\n*/\n"
open(OUT, "w", encoding="utf-8").write(HEADER + "\n".join(lines) + "\n")
print("propriedades com default:", len(defaults_index))
