/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fss.Agt;

public sealed record AgtDocumentStatus(
    string DocumentNo,
    bool Valid,
    IReadOnlyList<AgtError> Errors
);
