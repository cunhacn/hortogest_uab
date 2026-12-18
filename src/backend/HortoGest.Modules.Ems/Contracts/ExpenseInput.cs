/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Ems.Contracts;

public sealed record ExpenseInput(
    int CategoryId,
    DateOnly ExpenseDate,
    string Description,
    decimal NetAmount,
    decimal TaxAmount = 0,
    int? CostCenterId = null,
    int? VesselId = null,
    Guid? FishingUid = null,
    Guid? EventUid = null,
    int? CertificateId = null,
    int? SupplierId = null,
    string? SupplierDocType = null,
    string? SupplierDocNo = null,
    string? SupplierTaxId = null,
    decimal? Quantity = null,
    string? UomCode = null,
    string? Currency = null,
    decimal? ExchangeRate = null,
    string? CostClass = null,
    Guid? ReceiptUid = null,
    string? Remarks = null,
    Guid? Uid = null,
    string? Origin = null
);
