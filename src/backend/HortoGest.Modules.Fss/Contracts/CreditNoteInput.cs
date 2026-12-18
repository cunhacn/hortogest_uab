/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fss.Contracts;

public sealed record CreditNoteInput(Guid Uid, string Reason, IReadOnlyList<CreditNoteLine>? Lines);
