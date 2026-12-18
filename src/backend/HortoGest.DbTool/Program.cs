/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Persistence;
using HortoGest.Infrastructure.Persistence.Setup;

// HortoGest.DbTool — cria as bases MySQL do HortoGest (catálogo multi-empresa e bases das empresas).
//
//   create-catalog  --cs <ligação ao servidor ou à base> [--db <nome>] [--drop | --if-missing] [--server-version <x.y.z>]
//   create-tenant   --server <ligação ao servidor> --db <nome> [--demo] [--drop] [--server-version <x.y.z>]
//                   [--catalog <ligação ao servidor do catálogo> --catalog-db <nome> --code <código> --name <nome> [--subdomain <s>] [--nif <n>]]
//   register        --catalog <ligação> [--catalog-db <nome>] --db <base> --code <código> --name <nome>
//                   [--subdomain <s>] [--nif <n>] [--server-version <x.y.z>]
//   migrate-catalog --cs <ligação ao servidor ou à base> [--db <nome>]   (migrações db/migrations/catalog ainda não aplicadas;
//                   aplicar antes das migrações das empresas, feitas pela Gestão de Empresas)
//   version         versões do MySQL suportadas
var a = args.ToList();
string? Opt(string n)
{
    var i = a.IndexOf("--" + n);
    return i >= 0 && i + 1 < a.Count ? a[i + 1] : null;
}
bool Flag(string n) => a.Contains("--" + n);
string Req(string n) => Opt(n) ?? throw new ArgumentException($"Falta --{n}.");

try
{
    switch (a.FirstOrDefault())
    {
        case "version":
            Console.WriteLine(
                $"MySQL: mínimo {DatabaseProviders.MinimumServerVersion}, referência {DatabaseProviders.DefaultServerVersion} (8.4 LTS)"
            );
            return 0;
        case "create-catalog":
        {
            var target = Target(Req("cs"), Opt("db"));
            if (
                Flag("if-missing")
                && !Flag("drop")
                && await DatabaseSetup.CatalogExistsAsync(target)
            )
            {
                Console.WriteLine($"catálogo {target} já existe (mantido)");
                return 0;
            }
            await DatabaseSetup.CreateCatalogAsync(target, Flag("drop"), Opt("scripts"));
            Console.WriteLine($"catálogo {target} criado");
            return 0;
        }
        case "create-tenant":
        {
            var target = Target(Req("server"), Req("db"));
            await DatabaseSetup.CreateTenantDatabaseAsync(
                target,
                Flag("demo"),
                Flag("drop"),
                Opt("scripts")
            );
            Console.WriteLine(
                $"base {target} criada{(Flag("demo") ? " com dados de demonstração" : "")}"
            );
            if (Opt("catalog") is { } ccs)
            {
                var catalog = Target(ccs, Opt("catalog-db"));
                var id = await DatabaseSetup.RegisterTenantAsync(
                    catalog,
                    Req("code"),
                    Req("name"),
                    target,
                    Opt("subdomain"),
                    Opt("nif"),
                    Opt("scripts")
                );
                Console.WriteLine($"empresa {Req("code")} (#{id}) registada no catálogo {catalog}");
            }
            return 0;
        }
        case "migrate-catalog":
        {
            var target = Target(Req("cs"), Opt("db"));
            var applied = await DatabaseSetup.MigrateCatalogAsync(target, Opt("scripts"));
            Console.WriteLine(
                applied.Count == 0
                    ? $"catálogo {target} atualizado (nada a aplicar)"
                    : $"catálogo {target}: aplicadas {string.Join(", ", applied)}"
            );
            return 0;
        }
        case "register":
        {
            var catalog = Target(Req("catalog"), Opt("catalog-db"));
            var db = Req("db");
            var id = await DatabaseSetup.RegisterTenantAsync(
                catalog,
                Req("code"),
                Req("name"),
                new DatabaseTarget("", db, Opt("server-version")),
                Opt("subdomain"),
                Opt("nif"),
                Opt("scripts")
            );
            Console.WriteLine(
                $"empresa {Req("code")} (#{id}) → {db} registada no catálogo {catalog}"
            );
            return 0;
        }
        default:
            Console.Error.WriteLine(
                "Uso: HortoGest.DbTool version | create-catalog … | migrate-catalog … | create-tenant … | register … (ver o início de Program.cs)"
            );
            return 2;
    }
}
catch (Exception ex)
{
    Console.Error.WriteLine(Flag("verbose") ? ex.ToString() : string.Join(" → ", Chain(ex)));
    return 1;
}

static IEnumerable<string> Chain(Exception ex)
{
    for (var e = ex; e is not null; e = e.InnerException)
        yield return e.Message;
}

// ligação ao servidor (+ --db) ou já à base
DatabaseTarget Target(string cs, string? db)
{
    var name = db ?? DatabaseProviders.DatabaseOf(cs);
    return new DatabaseTarget(DatabaseProviders.ForDatabase(cs, name), name, Opt("server-version"));
}
