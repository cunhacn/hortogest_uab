/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Ems.Contracts;

public sealed record PaymentInput(
    decimal Amount,
    string Method,
    int? BankAccountId = null,
    string? Reference = null,
    DateTime? PaidAt = null
);
