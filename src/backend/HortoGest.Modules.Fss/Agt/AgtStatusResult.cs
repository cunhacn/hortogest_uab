/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fss.Agt;

/// <summary>Processing = ainda em validação; senão Documents traz o resultado por documento.</summary>
public sealed record AgtStatusResult(
    int HttpStatus,
    bool Processing,
    IReadOnlyList<AgtDocumentStatus> Documents,
    string Raw
);
