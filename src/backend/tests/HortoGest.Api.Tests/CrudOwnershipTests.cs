/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Reflection;
using HortoGest.Api.Tests.Support;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Ownership;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HortoGest.Api.Tests;

/// <summary>
/// Arquitetura CRUD/AD (ADR-052): cada classe de negócio tem um só serviço dono; endpoints e regras não gravam
/// diretamente; e uma gravação fora do dono é recusada em execução.
/// </summary>
[Collection("api")]
public sealed class CrudOwnershipTests(ApiFactory api)
{
    private static readonly Assembly[] Modules =
    [
        typeof(HortoGest.Platform.PlatformModule).Assembly,
        typeof(HortoGest.Modules.Fps.FpsModule).Assembly,
        typeof(HortoGest.Modules.Fss.FssModule).Assembly,
        typeof(HortoGest.Modules.Ems.EmsModule).Assembly,
        typeof(HortoGest.Modules.Emd.EmdModule).Assembly,
    ];

    /// <summary>Classes técnicas, sem caso de uso de negócio: rasto, sincronização, ficheiros e notificações.</summary>
    private static readonly string[] Technical =
    [
        "Attachment",
        "AuditLog",
        "ChangeLog",
        "Notification",
        "OutboxMessage",
        "SigningKey",
        "SaftExport",
    ];

    [Fact]
    public void Every_business_class_has_exactly_one_owner_ADR_052()
    {
        var registry = OwnershipServices.Build(Modules); // dois donos para a mesma classe: exceção
        var entities = typeof(HortoGestDbContext)
            .GetProperties()
            .Where(p =>
                p.PropertyType.IsGenericType
                && p.PropertyType.GetGenericTypeDefinition() == typeof(DbSet<>)
            )
            .Select(p => p.PropertyType.GetGenericArguments()[0])
            .Where(t =>
                !t.Name.StartsWith("Vw")
                && !t.Name.StartsWith("Mv")
                && !t.Name.StartsWith("AspNet")
                && t.Name != "EfMigrationsHistory"
                && !Technical.Contains(t.Name)
            )
            .ToList();
        var orphans = entities
            .Where(t => !registry.IsRestricted(t))
            .Select(t => t.Name)
            .OrderBy(n => n)
            .ToList();
        Assert.True(orphans.Count == 0, "Classes sem dono: " + string.Join(", ", orphans));
        // a tabela dos documentos de venda tem um dono por subtipo
        Assert.Equal(
            ["FR", "FT", "NC", "RC"],
            registry.OwnersOf(typeof(SalesDocument)).Keys.Order().ToArray()
        );
    }

    [Fact]
    public void Endpoints_and_rules_do_not_save_directly_ADR_052()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "HortoGest.slnx")))
            root = root.Parent;
        Assert.NotNull(root);
        var offending = Directory
            .GetDirectories(root!.FullName, "HortoGest.Modules.*")
            .SelectMany(m =>
                new[] { "Endpoints", "Rules" }
                    .Select(d => Path.Combine(m, d))
                    .Where(Directory.Exists)
            )
            .SelectMany(d => Directory.GetFiles(d, "*.cs", SearchOption.AllDirectories))
            .Where(f => File.ReadAllText(f).Contains("SaveChangesAsync("))
            .Select(Path.GetFileName)
            .ToList();
        Assert.True(
            offending.Count == 0,
            "Gravação direta (use o serviço dono): " + string.Join(", ", offending)
        );
    }

    [Fact]
    public async Task Writing_a_class_owned_by_another_service_is_refused_at_runtime_ADR_052()
    {
        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HortoGestDbContext>();
        var expenses =
            scope.ServiceProvider.GetRequiredService<HortoGest.Modules.Ems.Services.ExpenseService>();
        var ex = await Assert.ThrowsAsync<OwnershipViolationException>(() =>
            expenses.AsOwnerAsync(async () =>
            {
                db.Buyer.Add(
                    new Buyer
                    {
                        BuyUid = Guid.CreateVersion7(),
                        BuyCode = "X-OWN",
                        BuyFullName = "Fora do dono",
                        BuySex = 2,
                    }
                );
                return await db.SaveChangesAsync();
            })
        );
        Assert.Contains("Buyer", ex.Message);
        db.ChangeTracker.Clear();
    }
}
