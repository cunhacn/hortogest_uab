# HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
# Copyright (c) Carlos Cunha 2026
"""Dialeto SQL do gerador de esquema: MySQL 8.4 LTS (mínimo 8.0.16, por causa das restrições CHECK). Tipos, nomes físicos,
valores por omissão, restrições, índices, comentários e as macros do SQL usado nas restrições CHECK, nos filtros dos
índices e nas vistas do modelo (db/model).

Nomes físicos (iguais a HortoGest.Infrastructure.Persistence.PhysicalNaming, C#): o MySQL não tem esquemas dentro de uma
base, por isso o subsistema entra no nome da tabela — fps_vessel, coluna vsl_name (minúsculas).

Macros (expandidas da mais interior para a mais exterior):
  {{true}} {{false}}               literais lógicos (1/0)
  {{today}} {{now}}                data e data/hora correntes em UTC
  {{regex(expr, 'padrão')}}        expressão regular (sensível a maiúsculas)
  {{days(a, b)}}                   dias entre duas datas (b − a, inteiro)
  {{seconds(a, b)}}                segundos entre dois instantes (b − a)
  {{date(x)}}                      data de um instante
  {{month(x)}}                     primeiro dia do mês de x (data)
  {{greatest(a, b)}}               o maior de dois valores
  {{concat(a, b, …)}}              concatenação de texto
  {{bigint(x)}}                    inteiro de 64 bits
  {{floor(x)}}                     parte inteira
Fonte: MySQL 8.4 Reference Manual (https://dev.mysql.com/doc/refman/8.4/en/).
"""
import re

SCHEMAS_TENANT = ("core", "fps", "fss", "ems", "emd", "plt")
SCHEMAS_CATALOG = ("cat", "identity")
ALL_SCHEMAS = SCHEMAS_TENANT + SCHEMAS_CATALOG
QUALIFIED = re.compile(r"\b(" + "|".join(ALL_SCHEMAS) + r")\.([A-Za-z_][A-Za-z0-9_]*)\b")


def split_args(s):
    """Divide os argumentos de uma macro pelas vírgulas de nível 0 (respeita parênteses e textos entre plicas)."""
    out, depth, cur, quote = [], 0, [], False
    i = 0
    while i < len(s):
        ch = s[i]
        if quote:
            cur.append(ch)
            if ch == "'":
                if i + 1 < len(s) and s[i + 1] == "'":
                    cur.append("'")
                    i += 1
                else:
                    quote = False
        elif ch == "'":
            quote = True
            cur.append(ch)
        elif ch == "(":
            depth += 1
            cur.append(ch)
        elif ch == ")":
            depth -= 1
            cur.append(ch)
        elif ch == "," and depth == 0:
            out.append("".join(cur).strip())
            cur = []
        else:
            cur.append(ch)
        i += 1
    if cur or out:
        out.append("".join(cur).strip())
    return out


MACRO = re.compile(r"\{\{([a-z_]+)(?:\((.*?)\))?\}\}", re.S)


class Dialect:
    code = "base"
    label = "SQL"
    schemas = False                 # esquemas reais
    max_ident = 128
    upper = False                   # identificadores em maiúsculas (Oracle)
    partial_index = False           # índices com WHERE
    functional_index = False        # índices sobre expressões
    inline_fk = False               # FK dentro do CREATE TABLE (SQLite)
    nulls_distinct_in_unique = True  # UNIQUE aceita vários NULL
    batch_separator = None          # "GO" no SQL Server
    terminator = ";"

    # ------------------------------------------------------------ nomes
    def table(self, schema, name):
        t = name.lower()
        if self.schemas:
            return f"{schema}.{t}" if schema else t
        n = f"{schema}_{t}" if schema else t
        return n.upper() if self.upper else n

    def column(self, c):
        return c.upper() if self.upper else c.lower()

    def ident(self, n):
        n = n.upper() if self.upper else n.lower()
        return n[: self.max_ident]

    def schema_ddl(self, schema, title):
        return []

    def qualify(self, sql):
        """Troca as referências esquema.tabela do SQL portável pelos nomes físicos do motor."""
        return QUALIFIED.sub(lambda m: self.table(m.group(1), m.group(2)), sql)

    # ------------------------------------------------------------ tipos
    def type(self, t):
        raise NotImplementedError

    def bool_lit(self, b):
        return "TRUE" if b else "FALSE"

    def default(self, d, typ):
        if d is None:
            return None
        u = d.strip()
        if u.lower() == "now()":
            return self.now
        if u.lower() == "uuidv7()":
            return None
        if u.upper() in ("TRUE", "FALSE"):
            return self.bool_lit(u.upper() == "TRUE")
        return u

    # ------------------------------------------------------------ macros
    now = "CURRENT_TIMESTAMP"
    today = "CURRENT_DATE"

    def m_regex(self, e, p):
        raise NotImplementedError

    def m_days(self, a, b):
        raise NotImplementedError

    def m_seconds(self, a, b):
        raise NotImplementedError

    def m_date(self, x):
        return f"CAST({x} AS DATE)"

    def m_month(self, x):
        raise NotImplementedError

    def m_greatest(self, a, b):
        return f"GREATEST({a}, {b})"

    def m_concat(self, *a):
        return "(" + " || ".join(a) + ")"

    def m_bigint(self, x):
        return f"CAST({x} AS BIGINT)"

    def m_floor(self, x):
        return f"FLOOR({x})"

    def expand(self, sql):
        """Expande as macros e qualifica os nomes das tabelas."""
        if sql is None:
            return None
        prev = None
        while prev != sql:
            prev = sql
            # a macro mais interior primeiro (sem {{ dentro dos argumentos)
            m = re.search(r"\{\{([a-z_]+)(?:\(((?:(?!\{\{).)*?)\))?\}\}", sql, re.S)
            if not m:
                break
            name, args = m.group(1), m.group(2)
            if name == "true":
                r = self.bool_lit(True)
            elif name == "false":
                r = self.bool_lit(False)
            elif name == "today":
                r = self.today
            elif name == "now":
                r = self.now
            else:
                fn = getattr(self, "m_" + name, None)
                if fn is None:
                    raise ValueError(f"macro desconhecida {name}")
                r = fn(*split_args(args or ""))
            sql = sql[: m.start()] + r + sql[m.end():]
        return self.qualify(sql)

    # ------------------------------------------------------------ comentários
    def comment_table(self, qn, text):
        return [f"COMMENT ON TABLE {qn} IS {q(text)}"]

    def comment_column(self, qn, col, text):
        return [f"COMMENT ON COLUMN {qn}.{col} IS {q(text)}"]

    def inline_column_comment(self, text):
        return ""

    def table_options(self, text):
        return ""

    # ------------------------------------------------------------ vistas
    def create_view(self, qn, sql):
        return [f"CREATE VIEW {qn} AS\n{sql}"]


def q(s):
    return "'" + s.replace("'", "''") + "'"


class MySql(Dialect):
    code, label = "mysql", "MySQL 8.0.16+ (referência: 8.4 LTS)"
    max_ident, functional_index = 64, True
    now = "(UTC_TIMESTAMP(6))"
    today = "UTC_DATE()"

    def type(self, t):
        m = {"ID": "INT", "BIGID": "BIGINT", "UID": "CHAR(36)", "UUID": "CHAR(36)", "INT": "INT", "SMALLINT": "SMALLINT", "BIGINT": "BIGINT",
             "BOOL": "TINYINT(1)", "DATE": "DATE", "TS": "DATETIME(6)", "TEXT": "LONGTEXT", "JSON": "JSON", "MONEY": "DECIMAL(18,2)",
             "QTY": "DECIMAL(14,3)", "PCT": "DECIMAL(7,4)", "RATE": "DECIMAL(18,8)", "LAT": "DECIMAL(9,6)", "LON": "DECIMAL(9,6)", "BYTES": "LONGBLOB"}
        if t in m:
            return m[t]
        if t.startswith("VC("):
            return "VARCHAR(" + t[3:]
        if t.startswith("CH("):
            return "CHAR(" + t[3:]
        if t.startswith("DEC("):
            return "DECIMAL(" + t[4:]
        raise ValueError(t)

    def default(self, d, typ):
        if d and d.strip().lower() == "now()":
            return "(UTC_TIMESTAMP(6))"
        return super().default(d, typ)

    def m_regex(self, e, p):
        # nos literais do MySQL a barra invertida é um escape: duplica-se para chegar ao motor de expressões regulares
        return f"REGEXP_LIKE({e}, {p.replace(chr(92), chr(92) * 2)}, 'c')"

    def m_days(self, a, b):
        return f"DATEDIFF({b}, {a})"

    def m_seconds(self, a, b):
        return f"(TIMESTAMPDIFF(MICROSECOND, {a}, {b}) / 1000000)"

    def m_date(self, x):
        return f"DATE({x})"

    def m_month(self, x):
        return f"CAST(DATE_FORMAT({x}, '%Y-%m-01') AS DATE)"

    def m_concat(self, *a):
        return "CONCAT(" + ", ".join(a) + ")"

    def m_bigint(self, x):
        return f"CAST({x} AS SIGNED)"

    def comment_table(self, qn, text):
        return []

    def comment_column(self, qn, col, text):
        return []

    def inline_column_comment(self, text):
        return " COMMENT " + q(text[:1024])

    def table_options(self, text):
        return " ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT=" + q(text[:2048])


DIALECTS = [MySql()]
BY_CODE = {d.code: d for d in DIALECTS}
