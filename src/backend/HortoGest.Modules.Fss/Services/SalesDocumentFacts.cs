/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Fss;

namespace HortoGest.Modules.Fss.Services;

/// <summary>
/// Leitura em memória dos factos do documento carregados com ele (certificação e anulação, ADR-FSS-01). Nas consultas
/// LINQ usam-se as navegações (DocumentCertification, StatusView), que o EF traduz.
/// </summary>
public static class SalesDocumentFacts
{
    public static string DocumentNo(this SalesDocument d) =>
        d.DocumentCertification?.DceDocumentNo ?? "";

    public static char DocStatus(this SalesDocument d) =>
        d.DocumentCancellation is null ? 'N' : 'A';

    public static string? Jws(this SalesDocument d) => d.DocumentCertification?.DceJwsSignature;

    public static short? KeyVersion(this SalesDocument d) =>
        d.DocumentCertification?.DceSigningKeyVersion;

    public static bool Contingency(this SalesDocument d) =>
        d.DocumentCertification?.DceIsContingency == true;

    /// <summary>Motivo da anulação (ou da retificação, nas notas).</summary>
    public static string? CancelReason(this SalesDocument d) =>
        d.DocumentCancellation?.DcaReason ?? d.SdcReason;

    /// <summary>Data do estado atual: a da anulação, se existir.</summary>
    public static DateTime StatusDate(this SalesDocument d) =>
        d.DocumentCancellation?.DcaCancelledAt ?? d.SdcSystemEntryAt;
}
