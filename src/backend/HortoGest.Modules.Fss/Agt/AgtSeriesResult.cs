/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fss.Agt;

public sealed record AgtSeriesResult(int HttpStatus, bool Accepted, string? Message, string Raw);
