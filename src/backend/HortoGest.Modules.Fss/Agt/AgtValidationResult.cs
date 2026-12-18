/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fss.Agt;

public sealed record AgtValidationResult(
    int HttpStatus,
    bool Accepted,
    IReadOnlyList<AgtError> Errors,
    string Raw
);
