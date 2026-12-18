/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Ems.Contracts;

public sealed record CategoryInput(
    string Code,
    string Name,
    int? ParentId,
    string? PgcAccount,
    string DefaultCostClass,
    bool RequiresVessel,
    bool RequiresFishing,
    bool RequiresReceipt,
    bool IsCommonTripCost,
    bool IsActive = true
);
