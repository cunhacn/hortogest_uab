/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Domain.Fss;

/// <summary>Campos cobertos pela assinatura do documento (jwsDocumentSignature), na ordem da especificação AGT.</summary>
public sealed record SignableDocument(
    string DocumentNo,
    string TaxRegistrationNumber,
    string DocumentType,
    string DocumentDate,
    string CustomerTaxID,
    string CustomerCountry,
    string CompanyName,
    SignableTotals DocumentTotals
);
