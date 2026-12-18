/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Modules.Fss.Contracts;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fss.Services;

/// <summary>UC-FSS-09b — produtos e preços (fss.PRODUCT, fss.PRODUCT_PRICE; FSS-RF-009).</summary>
[UseCase("UC-FSS-09b")]
[Owns(typeof(Product))]
[Owns(typeof(ProductPrice))]
public sealed class ProductService(HortoGestDbContext db) : OwnerService(db)
{
    public async Task<Product> AddAsync(Product p, CancellationToken ct = default)
    {
        Db.Product.Add(p);
        await SaveAsync(ct);
        return p;
    }

    /// <summary>O novo preço substitui o anterior do mesmo âmbito (geral ou do lote); mínimo até ao preço de venda (ProductPriceRules).</summary>
    public async Task<ProductPrice> SetPriceAsync(PriceInput i, CancellationToken ct = default)
    {
        var from = (i.ValidFrom ?? DateTime.UtcNow).ToUniversalTime();
        foreach (
            var old in await Db
                .ProductPrice.Where(p =>
                    p.PrcPrdId == i.ProductId
                    && p.PrcLndUid == i.LandingUid
                    && !p.PrcIsDeleted
                    && (p.PrcValidTo == null || p.PrcValidTo > from)
                    && p.PrcValidFrom <= from
                )
                .ToListAsync(ct)
        )
            old.PrcValidTo = from;
        var p = new ProductPrice
        {
            PrcUid = Guid.CreateVersion7(),
            PrcPrdId = i.ProductId,
            PrcUnitPrice = i.UnitPrice,
            PrcMinUnitPrice = i.MinUnitPrice,
            PrcValidFrom = from,
            PrcLndUid = i.LandingUid,
        };
        Db.ProductPrice.Add(p);
        await SaveAsync(ct);
        return p;
    }
}
