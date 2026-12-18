/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Plt;
using HortoGest.Modules.Fss.Agt;
using HortoGest.Modules.Fss.Services;
using HortoGest.Platform.Sync;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fss.Sync;

/// <summary>Pacote de referência do POS: emitente, produtos e preços, lotes com stock, compradores e crédito, séries do dispositivo, supervisores.</summary>
public sealed class PosReference(SeriesService series, SystemParameters par)
    : ISyncReferenceProvider
{
    public string DeviceType => FssModule.Pos;

    public async Task<Dictionary<string, object>> GetAsync(
        HortoGestDbContext db,
        Device device,
        CancellationToken ct
    )
    {
        var now = DateTime.UtcNow;
        var year = SalesDocumentService.LocalDate(now).Year;
        await series.ProvisionDeviceAsync(device.DevId, year, ct);
        var supervisorRoles = (
            await par.TextAsync("FSS_PRICE_SUPERVISOR_ROLES", "MANAGEMENT,FINANCE", ct)
        )
            .Split(',', StringSplitOptions.TrimEntries)
            .ToList();
        var openLandings = await db
            .Landing.AsNoTracking()
            .Where(l => l.StatusView!.Status == "OPEN" && !l.LndIsDeleted)
            .OrderByDescending(l => l.LndLandedAt)
            .Select(l => new
            {
                uid = l.LndUid,
                code = l.LndCode,
                landedAt = l.LndLandedAt,
                vessel = l.LndVsl != null ? l.LndVsl.VslName : null,
                fishingUid = l.LndFisUid,
            })
            .ToListAsync(ct);
        var ids = openLandings.Select(l => (Guid?)l.uid).ToList();
        var balance = await db
            .VwLandingBalance.AsNoTracking()
            .Where(b => ids.Contains(b.LndUid))
            .Select(b => new
            {
                landingUid = b.LndUid,
                productId = b.PrdId,
                landed = b.LandedBoxes,
                remaining = b.RemainingBoxes,
            })
            .ToListAsync(ct);
        var overdueDays = await par.IntAsync("FSS_CREDIT_BLOCK_OVERDUE_DAYS", 15, ct);
        var deviceSeries = await db
            .InvoiceSeries.AsNoTracking()
            .Where(s =>
                s.SerDevId == device.DevId && s.SerSeriesYear == year && s.SerStatus == "ACTIVE"
            )
            .ToListAsync(ct);
        // último documento de cada série (uma consulta por série, pelo índice)
        var lastHashes = new Dictionary<int, string?>();
        var nextNumbers = new Dictionary<int, int>();
        foreach (var s in deviceSeries)
        {
            var last = await db
                .DocumentCertification.AsNoTracking()
                .Where(c => c.DceSerId == s.SerId)
                .OrderByDescending(c => c.DceNumber)
                .Select(c => new { c.DceNumber, c.DceChainHash })
                .FirstOrDefaultAsync(ct);
            lastHashes[s.SerId] = last?.DceChainHash;
            nextNumbers[s.SerId] = (last?.DceNumber ?? s.SerFirstNo - 1) + 1;
        }
        return new Dictionary<string, object>
        {
            ["issuer"] = new
            {
                taxId = await par.TextAsync("FSS_TAXPAYER_TAX_ID", "", ct),
                name = await par.TextAsync("FSS_TAXPAYER_NAME", "Hortomar", ct),
                address = await par.TextAsync("FSS_TAXPAYER_ADDRESS", "Luanda", ct),
                genericTaxId = await par.TextAsync("FSS_GENERIC_CUSTOMER_TAX_ID", "999999999", ct),
                software = $"{AgtService.ProductId} {AgtService.ProductVersion}",
                validationNo = await par.TextAsync("AGT_SOFTWARE_VALIDATION_NO", "", ct),
            },
            ["products"] = await db
                .Product.AsNoTracking()
                .Where(p => p.PrdIsActive)
                .OrderBy(p => p.PrdName)
                .Select(p => new
                {
                    id = p.PrdId,
                    code = p.PrdCode,
                    name = p.PrdName,
                    uomCode = p.PrdUomCode,
                    nominalWeightKg = p.PrdNominalWeightKg,
                    taxRateId = p.PrdTxrId,
                    taxCode = p.PrdTxr.TxrTaxCode,
                    taxPercent = p.PrdTxr.TxrPercentage,
                    exemptionCode = p.PrdTxeCode,
                    prices = p
                        .ProductPrice.Where(x =>
                            !x.PrcIsDeleted && (x.PrcValidTo == null || x.PrcValidTo > now)
                        )
                        .Select(x => new
                        {
                            uid = x.PrcUid,
                            unitPrice = x.PrcUnitPrice,
                            minUnitPrice = x.PrcMinUnitPrice,
                            validFrom = x.PrcValidFrom,
                            landingUid = x.PrcLndUid,
                        })
                        .ToList(),
                })
                .ToListAsync(ct),
            ["landings"] = openLandings,
            ["stock"] = balance,
            ["buyers"] = await Views
                .BuyerCredit(db, overdueDays, b => b.BuyIsActive)
                .ToListAsync(ct),
            ["openItems"] = await db
                .VwOpenItems.AsNoTracking()
                .Select(o => new
                {
                    uid = o.SdcUid,
                    buyerUid = o.BuyUid,
                    documentNo = o.SdcDocumentNo,
                    date = o.SdcDocumentDate,
                    dueDate = o.SdcDueDate,
                    open = o.OpenAmount,
                    daysOverdue = o.DaysOverdue,
                })
                .ToListAsync(ct),
            ["paymentMethods"] = await db
                .PaymentMethod.AsNoTracking()
                .Where(m => m.PmtIsActive)
                .Select(m => new
                {
                    code = m.PmtCode,
                    name = m.PmtName,
                    requiresReference = m.PmtRequiresReference,
                    isCash = m.PmtIsCash,
                })
                .ToListAsync(ct),
            ["series"] = deviceSeries
                .Select(s => new
                {
                    id = s.SerId,
                    code = s.SerCode,
                    docType = s.SerDocType,
                    contingency = s.SerIsContingency,
                    nextNo = nextNumbers[s.SerId],
                    lastNo = s.SerLastNo,
                    lastHash = lastHashes.GetValueOrDefault(s.SerId) ?? "",
                })
                .ToList(),
            ["supervisors"] = await db
                .AppUser.AsNoTracking()
                .Where(u =>
                    u.UsrIsActive
                    && u.UserCredential != null
                    && u.UserCredential.UcrPinHash != null
                    && u.UserRole.Any(r => supervisorRoles.Contains(r.UrsRolCode))
                )
                .Select(u => new
                {
                    id = u.UsrId,
                    username = u.UsrUsername,
                    name = u.UsrDisplayName,
                    pinHash = u.UserCredential!.UcrPinHash,
                })
                .ToListAsync(ct),
            ["parameters"] = await db
                .SystemParameter.AsNoTracking()
                .Where(p => p.ParModule == "FSS" || p.ParModule == "PLT")
                .ToDictionaryAsync(p => p.ParCode, p => p.ParValue, ct),
        };
    }
}
