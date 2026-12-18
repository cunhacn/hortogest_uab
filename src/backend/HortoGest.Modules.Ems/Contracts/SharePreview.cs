/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Ems.Contracts;

public sealed record SharePreview(
    int PartnerId,
    string Partner,
    decimal SharePercent,
    decimal Amount,
    int? BankAccountId,
    string? Iban
);
