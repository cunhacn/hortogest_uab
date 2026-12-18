/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fps.Contracts;

public sealed record CompanyInput(
    char PartyType,
    string Name,
    string? LegalName,
    string? TaxId,
    string Country,
    string? Subdivision,
    string? Address,
    string? City,
    string? Phone,
    string? Email,
    bool AsOwner,
    bool AsPartner,
    bool AsOperator,
    string? RepresentativeName,
    DateOnly? OperatorStart
);
