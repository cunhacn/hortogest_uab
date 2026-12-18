/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Infrastructure.Tenancy.Catalog;

/// <summary>
/// Base de catálogo (db/out/mysql/hortogest_catalog.sql). Mapeamento explícito para os nomes físicos em minúsculas
/// (o mesmo estilo do modelo gerado das bases das empresas).
/// </summary>
public sealed class CatalogDbContext(DbContextOptions<CatalogDbContext> options)
    : DbContext(options)
{
    public DbSet<Tenant> Tenant => Set<Tenant>();
    public DbSet<TenantMembership> TenantMembership => Set<TenantMembership>();
    public DbSet<PlatformOperator> PlatformOperator => Set<PlatformOperator>();
    public DbSet<TenantMigration> TenantMigration => Set<TenantMigration>();
    public DbSet<TenantEvent> TenantEvent => Set<TenantEvent>();
    public DbSet<CompanyBranding> CompanyBranding => Set<CompanyBranding>();
    public DbSet<CompanySuspension> CompanySuspension => Set<CompanySuspension>();
    public DbSet<VwTenantStatus> VwTenantStatus => Set<VwTenantStatus>();

    /// <summary>
    /// CATR-001/003 na aplicação (antes o trigger cat.fn_tenant_normalize): código e subdomínio em minúsculas; a base de dados
    /// de uma empresa já aprovisionada não muda.
    /// </summary>
    private void Normalize()
    {
        foreach (
            var e in ChangeTracker
                .Entries<Tenant>()
                .Where(e => e.State is EntityState.Added or EntityState.Modified)
        )
        {
            e.Entity.TntCode = e.Entity.TntCode.ToLowerInvariant();
            e.Entity.TntSubdomain = string.IsNullOrWhiteSpace(e.Entity.TntSubdomain)
                ? null
                : e.Entity.TntSubdomain.Trim().ToLowerInvariant();
            if (
                e.State == EntityState.Modified
                && e.Property(x => x.TntDbName).IsModified
                && e.Property(x => x.TntDbName).OriginalValue != e.Entity.TntDbName
                && e.Property(x => x.TntProvisionedAt).OriginalValue is not null
            )
                throw new HortoGest.Domain.Shared.DomainException([
                    new(
                        "CATR-003",
                        "A base de dados de uma empresa aprovisionada não pode ser alterada."
                    ),
                ]);
        }
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        Normalize();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default
    )
    {
        Normalize();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema("cat");
        b.Entity<Tenant>(e =>
        {
            e.ToTable("tenant").HasKey(x => x.TntId);
            Snake(e);
            e.Property(x => x.TntCreatedAt).ValueGeneratedOnAdd().HasDefaultValueSql("now()");
            e.Property(x => x.TntRowVersion).HasDefaultValue(1);
            e.HasMany(x => x.Members).WithOne(x => x.Tenant).HasForeignKey(x => x.TnmTntId);
            e.HasOne(x => x.Branding)
                .WithOne(x => x.Tenant)
                .HasForeignKey<CompanyBranding>(x => x.TbrTntId);
            e.HasMany(x => x.Suspensions).WithOne(x => x.Tenant).HasForeignKey(x => x.TsuTntId);
            e.HasOne(x => x.StatusView)
                .WithOne()
                .HasForeignKey<VwTenantStatus>(x => x.TntId)
                .OnDelete(DeleteBehavior.ClientNoAction);
        });
        b.Entity<CompanyBranding>(e =>
        {
            e.ToTable("company_branding").HasKey(x => x.TbrId);
            Snake(e);
            e.Property(x => x.TbrCreatedAt).ValueGeneratedOnAdd().HasDefaultValueSql("now()");
            e.Property(x => x.TbrRowVersion).HasDefaultValue(1);
        });
        b.Entity<CompanySuspension>(e =>
        {
            e.ToTable("company_suspension").HasKey(x => x.TsuId);
            Snake(e);
            e.Property(x => x.TsuSuspendedAt).ValueGeneratedOnAdd().HasDefaultValueSql("now()");
            e.Property(x => x.TsuCreatedAt).ValueGeneratedOnAdd().HasDefaultValueSql("now()");
            e.Property(x => x.TsuRowVersion).HasDefaultValue(1);
        });
        b.Entity<VwTenantStatus>(e =>
        {
            e.ToView("vw_tenant_status").HasKey(x => x.TntId);
            Snake(e);
        });
        b.Entity<TenantMembership>(e =>
        {
            e.ToTable("tenant_membership").HasKey(x => x.TnmId);
            Snake(e);
            e.Property(x => x.TnmCreatedAt).ValueGeneratedOnAdd().HasDefaultValueSql("now()");
            e.Property(x => x.TnmRowVersion).HasDefaultValue(1);
        });
        b.Entity<PlatformOperator>(e =>
        {
            e.ToTable("platform_operator").HasKey(x => x.PloUsrId);
            Snake(e);
            e.Property(x => x.PloCreatedAt).ValueGeneratedOnAdd().HasDefaultValueSql("now()");
            e.Property(x => x.PloRowVersion).HasDefaultValue(1);
        });
        b.Entity<TenantMigration>(e =>
        {
            e.ToTable("tenant_migration").HasKey(x => x.TmgId);
            Snake(e);
            e.Property(x => x.TmgAppliedAt).ValueGeneratedOnAdd().HasDefaultValueSql("now()");
        });
        b.Entity<TenantEvent>(e =>
        {
            e.ToTable("tenant_event").HasKey(x => x.TneId);
            Snake(e);
            e.Property(x => x.TneOccurredAt).ValueGeneratedOnAdd().HasDefaultValueSql("now()");
            e.Property(x => x.TneDetails).HasColumnType("json");
        });
        HortoGest.Infrastructure.Persistence.PhysicalModel.Apply(b, "cat.catalog_key_sequence:CKS");
    }

    /// <summary>TntCreatedAt → tnt_created_at (prefixo de 3 letras + sufixo em snake case).</summary>
    private static void Snake<T>(
        Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<T> e
    )
        where T : class
    {
        foreach (
            var p in typeof(T)
                .GetProperties()
                .Where(p =>
                    p.PropertyType.IsValueType
                    || p.PropertyType == typeof(string)
                    || p.PropertyType == typeof(byte[])
                )
        )
            e.Property(p.Name).HasColumnName(ToSnake(p.Name));
    }

    public static string ToSnake(string name)
    {
        var sb = new System.Text.StringBuilder();
        for (var i = 0; i < name.Length; i++)
        {
            var ch = name[i];
            if (char.IsUpper(ch) && i > 0)
                sb.Append('_');
            sb.Append(char.ToLowerInvariant(ch));
        }
        return sb.ToString();
    }
}
