# HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
# Copyright (c) Carlos Cunha 2026
"""Modelo de dados HortoGest (fonte do esquema MySQL): db/model/<esquema>.json, um ficheiro por subsistema.

Cada ficheiro tem "tables" e "views". Uma tabela tem esquema, nome (inglês, MAIÚSCULAS), prefixo único de 3-4 letras,
designação e descrição (português), classe (T transacional, R referência, S sistema), modelo público de origem e as
colunas (sufixo, tipo lógico, descrição, nulo, omissão, FK, CHECK, única, norma pública). As opções audit/active_flag/sync
geram as colunas comuns (auditoria, IS_ACTIVE, IS_DELETED e ORIGIN_DEV_ID). Ver db/README.md.
Convenções:
  * chaves *_ID   -> inteiro (dados mestre / referência criados no backoffice);
  * chaves *_UID  -> UUID v7 (dados transacionais que podem nascer offline num tablet/POS);
  * chaves *_CODE -> códigos de normas públicas (ISO, UN/ECE, FAO, AGT...).
"""
import json
import pathlib

from dataclasses import dataclass, field
from typing import Optional

ROOT = pathlib.Path(__file__).resolve().parent.parent
MODEL = ROOT / "db" / "model"

def doc_type(t: str) -> str:
    """Tipo MySQL legível para o dicionário de dados (chaves inteiras pela tabela de chaves, UUID v7 em CHAR(36))."""
    from dialects import MySql
    extra = {"ID": "INT (chave)", "BIGID": "BIGINT (chave)", "UID": "CHAR(36) (UUID v7)", "UUID": "CHAR(36) (UUID)"}
    return extra.get(t) or MySql().type(t)


@dataclass
class Col:
    name: str            # sufixo, sem prefixo (ex.: "NAME")
    typ: str
    desc: str = ""
    null: bool = False
    default: Optional[str] = None
    fk: Optional[str] = None     # "TABLE.COLUMN" (nome físico completo)
    check: Optional[str] = None  # expressão SQL ({c} = nome da coluna)
    unique: bool = False
    pk: bool = False
    std: Optional[str] = None    # norma / modelo público associado
    validator: Optional[str] = None  # validação por algoritmo feita pela aplicação (imo, iban)
    full: str = ""
    label: str = ""
    values: Optional[list] = None


@dataclass
class Table:
    schema: str
    name: str
    prefix: str
    logical: str
    desc: str
    cols: list
    kind: str = "T"              # T=transacional/factos, R=referência/apoio, S=sistema
    eid: str = ""
    origin: str = "Novo"
    public_model: Optional[str] = None
    audit: bool = True
    active_flag: bool = False
    sync: bool = False
    uniques: list = field(default_factory=list)
    checks: list = field(default_factory=list)
    indexes: list = field(default_factory=list)
    uc: str = ""
    key: str = ""
    package: str = ""
    rules: list = field(default_factory=list)     # [{title, ruleIds, implementation}] — aplicadas pela aplicação (ADR-041)
    source: str = ""

    def finish(self):
        p = self.prefix
        cols = list(self.cols)
        if self.active_flag:
            cols.append(Col("IS_ACTIVE", "BOOL", "Indica se o registo está ativo (desativação lógica para auditoria).", default="TRUE"))
        if self.sync:
            cols.append(Col("IS_DELETED", "BOOL", "Marca de eliminação lógica (tombstone) propagada na sincronização offline.", default="FALSE"))
            cols.append(Col("ORIGIN_DEV_ID", "UUID", "Dispositivo onde o registo foi criado.", null=True, fk="DEVICE.DEV_ID"))
        if self.audit:
            cols += [
                Col("CREATED_AT", "TS", "Data/hora (UTC) de criação do registo.", default="now()"),
                Col("CREATED_BY", "UUID", "Utilizador que criou o registo.", null=True),
                Col("UPDATED_AT", "TS", "Data/hora (UTC) da última alteração.", null=True),
                Col("UPDATED_BY", "UUID", "Utilizador que fez a última alteração.", null=True),
                Col("ROW_VERSION", "INT", "Versão da linha para controlo de concorrência otimista.", default="1"),
            ]
        for col in cols:
            col.full = f"{p}_{col.name}"
        self.cols = cols

    @property
    def pk(self) -> Col:
        for col in self.cols:
            if col.pk:
                return col
        raise ValueError(f"{self.name} sem PK")


@dataclass
class View:
    schema: str
    name: str
    key: str
    label: str
    sql: str
    materialized: bool = False
    with_no_data: bool = False
    comment: Optional[str] = None
    notes: str = ""
    indexes: list = field(default_factory=list)
    package: str = ""




SCHEMA_ORDER = ["core", "plt", "fps", "fss", "ems", "emd", "cat"]


def load():
    """Devolve (tabelas por nome, vistas) lidas de db/model/*.json."""
    tables, views = {}, []
    for s in SCHEMA_ORDER:
        f = MODEL / f"{s}.json"
        if not f.exists():
            continue
        doc = json.loads(f.read_text(encoding="utf-8"))
        for d in doc.get("tables", []):
            cols = [Col(**c) for c in d.pop("cols")]
            for k in ("uniques", "checks", "indexes"):
                d[k] = [tuple(x) if k != "uniques" else x for x in d.get(k, [])]
            t = Table(cols=cols, **d)
            t.package = s
            t.finish()
            if t.name in tables:
                raise SystemExit(f"tabela duplicada {t.name}")
            tables[t.name] = t
        for d in doc.get("views", []):
            v = View(**d)
            v.package = s
            views.append(v)
    return tables, views
