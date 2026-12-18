/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fps.Contracts;

public sealed record VisitorInput(
    Guid? Uid,
    string FullName,
    int? IdDocumentTypeId,
    string? IdDocNo,
    string Purpose,
    string? Phone
);
