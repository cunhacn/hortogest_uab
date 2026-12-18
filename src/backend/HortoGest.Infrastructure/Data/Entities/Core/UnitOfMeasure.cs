/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Emd;
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Data.Entities.Fss;

namespace HortoGest.Infrastructure.Data.Entities.Core;

/// <summary>
/// Unidades de medida — Unidades de medida usadas em vendas, despesas, combustível e distâncias.
/// </summary>
public partial class UnitOfMeasure
{
    /// <summary>
    /// Código UN/ECE Rec. 20 (ex.: KGM quilograma, LTR litro, NMI milha náutica, HUR hora, BX caixa, H87 unidade).
    /// </summary>
    public string UomCode { get; set; } = null!;

    /// <summary>
    /// Nome da unidade em português.
    /// </summary>
    public string UomName { get; set; } = null!;

    /// <summary>
    /// Símbolo de apresentação (ex.: kg, L, NM).
    /// </summary>
    public string? UomSymbol { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool UomIsActive { get; set; }

    public virtual ICollection<Expense> Expense { get; set; } = new List<Expense>();

    public virtual ICollection<KpiDefinition> KpiDefinition { get; set; } =
        new List<KpiDefinition>();

    public virtual ICollection<Product> Product { get; set; } = new List<Product>();

    public virtual ICollection<SalesDocumentLine> SalesDocumentLine { get; set; } =
        new List<SalesDocumentLine>();

    public virtual ICollection<SystemParameter> SystemParameter { get; set; } =
        new List<SystemParameter>();

    public virtual ICollection<VesselMaintenanceEventDetails> VesselMaintenanceEventDetails { get; set; } =
        new List<VesselMaintenanceEventDetails>();
}
