/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Modules.Ems.Contracts;
using HortoGest.Platform.Admin;
using Microsoft.EntityFrameworkCore;
using static HortoGest.Modules.Ems.Services.ExpenseService;

namespace HortoGest.Modules.Ems.Services;

/// <summary>
/// UC-EMS-04 — fornecedores (ems.COMPANY_SUPPLIER, EMS-RF-004). A entidade (core.COMPANY) é criada e alterada pelo
/// <see cref="PartyService"/> (UC-PLT-04), tal como a conta bancária por omissão.
/// </summary>
[UseCase("UC-EMS-04")]
[Owns(typeof(CompanySupplier))]
public sealed class SupplierService(HortoGestDbContext db, PartyService parties) : OwnerService(db)
{
    public async Task<int> CreateAsync(SupplierInput i, CancellationToken ct = default)
    {
        // nome, NIF, telefone e IBAN: regras da gravação (CompanyRules, CompanySupplierRules, BankAccountRules; EMS-RF-004)
        var tax = NullIfBlank(i.TaxId);
        var existing = tax is null
            ? null
            : await Db.Company.AsNoTracking().FirstOrDefaultAsync(c => c.CpyTaxId == tax, ct);
        if (
            existing is not null
            && await Db.CompanySupplier.AnyAsync(x => x.CsuCpyId == existing.CpyId, ct)
        )
            throw Fail("EMS-RF-004", $"Já existe um fornecedor com o NIF {tax}.");
        // a entidade (PartyService) e o fornecedor gravam-se juntos: se o fornecedor for recusado, a entidade não fica
        await using var tx = Db.Database.CurrentTransaction is null
            ? await Db.Database.BeginTransactionAsync(ct)
            : null;
        var cpyId = existing?.CpyId ?? 0;
        if (existing is null)
        {
            var cpy = new Company();
            ApplyCompany(cpy, i);
            cpyId = (await parties.CreateAsync(cpy, ct)).CpyId;
        }
        var s = new CompanySupplier
        {
            CsuCpyId = cpyId,
            CsuDefaultExcId = i.DefaultCategoryId,
            CsuPaymentTermDays = i.PaymentTermDays,
            CsuIsActive = i.IsActive,
        };
        if (i.Iban is { Length: > 0 } iban)
            s.CsuDefaultBkaId = await parties.BankAccountAsync(cpyId, i.BankId ?? 0, iban, ct);
        Db.CompanySupplier.Add(s);
        await SaveAsync(ct);
        if (tx is not null)
            await tx.CommitAsync(ct);
        return s.CsuId;
    }

    public async Task<bool> UpdateAsync(int id, SupplierInput i, CancellationToken ct = default)
    {
        var s = await Db.CompanySupplier.FirstOrDefaultAsync(x => x.CsuId == id, ct);
        if (s is null)
            return false;
        await using var tx = Db.Database.CurrentTransaction is null
            ? await Db.Database.BeginTransactionAsync(ct)
            : null;
        // a entidade e a conta bancária são do PartyService (UC-PLT-04); o fornecedor grava-se depois, só com as suas alterações
        await parties.UpdateAsync(s.CsuCpyId, c => ApplyCompany(c, i), ct);
        int? account = i.Iban is { Length: > 0 } iban
            ? await parties.BankAccountAsync(s.CsuCpyId, i.BankId ?? 0, iban, ct)
            : null;
        s.CsuDefaultExcId = i.DefaultCategoryId;
        s.CsuPaymentTermDays = i.PaymentTermDays;
        s.CsuIsActive = i.IsActive;
        if (account is not null)
            s.CsuDefaultBkaId = account;
        await SaveAsync(ct);
        if (tx is not null)
            await tx.CommitAsync(ct);
        return true;
    }

    private static void ApplyCompany(Company c, SupplierInput i)
    {
        c.CpyName = i.Name.Trim();
        c.CpyLegalName = NullIfBlank(i.LegalName);
        c.CpyTaxId = NullIfBlank(i.TaxId);
        c.CpyPartyType = i.PartyType is 'P' ? 'P' : 'O';
        c.CpyPhone = NullIfBlank(i.Phone);
        c.CpyEmail = NullIfBlank(i.Email);
        c.CpyAddressLine = NullIfBlank(i.Address);
        c.CpyCity = NullIfBlank(i.City);
    }
}
