/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Emd;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Modules.Emd.Contracts;

namespace HortoGest.Modules.Emd.Services;

/// <summary>UC-EMD-04a — catálogo de indicadores (emd.KPI_DEFINITION): criar, alterar e ativar/desativar.</summary>
[UseCase("UC-EMD-04a")]
[Owns(typeof(KpiDefinition))]
public sealed class KpiDefinitionService(HortoGestDbContext db) : OwnerService(db)
{
    public async Task SaveAsync(string code, KpiDefinitionInput i, CancellationToken ct = default)
    {
        var v = new List<RuleViolation>();
        if (string.IsNullOrWhiteSpace(code) || code.Length > 30)
            v.Add(new("EMD-RF-004", "Código do indicador inválido."));
        if (string.IsNullOrWhiteSpace(i.Name))
            v.Add(new("EMD-RF-004", "Indique o nome do indicador."));
        if (i.Direction is not ("UP" or "DOWN" or "TARGET"))
            v.Add(new("EMD-RF-004", "Sentido inválido (UP, DOWN ou TARGET)."));
        if (i.IndicatorType is not ("LEADING" or "LAGGING"))
            v.Add(new("EMD-RF-004", "Tipo inválido (LEADING ou LAGGING)."));
        DomainException.ThrowIfAny(v);
        var k = await Db.KpiDefinition.FindAsync([code.ToUpperInvariant()], ct);
        if (k is null)
            Db.KpiDefinition.Add(k = new KpiDefinition { KpiCode = code.ToUpperInvariant() });
        k.KpiName = i.Name.Trim();
        k.KpiDescription = i.Description?.Trim() ?? "";
        k.KpiFormula = i.Formula?.Trim() ?? "";
        k.KpiUnitLabel = i.UnitLabel;
        k.KpiUomCode = i.UomCode;
        k.KpiPerspective = i.Perspective;
        k.KpiIndicatorType = i.IndicatorType;
        k.KpiDirection = i.Direction;
        k.KpiSourceView = i.SourceView;
        k.KpiIsActive = i.IsActive;
        await SaveAsync(ct);
    }
}
