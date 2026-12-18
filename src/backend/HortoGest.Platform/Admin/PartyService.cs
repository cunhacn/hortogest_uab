/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Ownership;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Platform.Admin;

/// <summary>
/// UC-PLT-04 — entidades (pessoas e empresas) partilhadas pelos subsistemas (core.COMPANY) e os seus papéis de
/// armador, operador e sócio, e as contas bancárias (core.BANK_ACCOUNT). Os fornecedores (EMS) são um papel do EMS que referencia a entidade.
/// </summary>
[UseCase("UC-PLT-04")]
[Owns(typeof(Company))]
[OwnsPart(typeof(CompanyOwner), typeof(Company))]
[OwnsPart(typeof(CompanyOperator), typeof(Company))]
[OwnsPart(typeof(CompanyPartner), typeof(Company))]
[Owns(typeof(BankAccount))]
public sealed class PartyService(HortoGestDbContext db) : OwnerService(db)
{
    public async Task<Company> CreateAsync(Company company, CancellationToken ct = default)
    {
        Db.Company.Add(company);
        await SaveAsync(ct);
        return company;
    }

    /// <summary>Conta bancária da entidade (reutiliza a que tiver o mesmo IBAN); devolve o identificador.</summary>
    public async Task<int> BankAccountAsync(
        int companyId,
        int bankId,
        string iban,
        CancellationToken ct = default
    )
    {
        var norm = iban.Replace(" ", "").ToUpperInvariant();
        var a = await Db.BankAccount.FirstOrDefaultAsync(
            x => x.BkaCpyId == companyId && x.BkaIban == norm,
            ct
        );
        if (a is null)
            Db.BankAccount.Add(
                a = new BankAccount
                {
                    BkaCpyId = companyId,
                    BkaBnkId = bankId,
                    BkaIban = norm,
                    BkaIsPrimary = true,
                }
            );
        else
            a.BkaBnkId = bankId;
        await SaveAsync(ct);
        return a.BkaId;
    }

    /// <summary>Altera os dados da entidade (ex.: a partir da ficha do fornecedor, UC-EMS-04).</summary>
    public async Task UpdateAsync(int id, Action<Company> change, CancellationToken ct = default)
    {
        var c = await Db.Company.FindAsync([id], ct)
            ?? throw new HortoGest.Domain.Shared.NotFoundException("Entidade inexistente.");
        change(c);
        await SaveAsync(ct);
    }
}
