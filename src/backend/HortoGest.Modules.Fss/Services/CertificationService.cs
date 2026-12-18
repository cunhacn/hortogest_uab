/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Fss;
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Ownership;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fss.Services;

/// <summary>
/// UC-FSS-06 — certificação do documento de venda (fss.DOCUMENT_CERTIFICATION, ADR-R2-01, ADR-FSS-01): série, número
/// sem falhas (dado pelo servidor ou, em contingência, pelo POS), hash em cadeia (FSSR-004), assinatura JWS do servidor
/// (FSSR-005) e QR. Incluído em todas as emissões; uma por documento e nunca alterada. A série é bloqueada durante a
/// numeração (SELECT … FOR UPDATE) para que duas emissões em paralelo não usem o mesmo número.
/// </summary>
[UseCase("UC-FSS-06")]
[Owns(typeof(DocumentCertification))]
public sealed class CertificationService(
    HortoGestDbContext db,
    SystemParameters par,
    SeriesService series,
    Signing.ISigningKeyProvider keys
) : OwnerService(db)
{
    public sealed record Request(
        string Type,
        DateTime IssuedAt,
        Guid? DeviceId,
        bool Contingency,
        int? SeriesId,
        int? Number,
        string? ClientChainHash
    );

    /// <summary>
    /// Carrega a chave de assinatura antes de abrir a transação do documento: a primeira utilização regista a chave pública
    /// noutra ligação e não pode esperar pelos bloqueios da transação da emissão.
    /// </summary>
    public Task PrepareAsync(CancellationToken ct = default) =>
        keys.GetAsync(Signing.FileSigningKeyProvider.Taxpayer, ct);

    public async Task<IReadOnlyList<RuleViolation>> CertifyAsync(
        SalesDocument doc,
        Request r,
        CancellationToken ct = default
    )
    {
        await using var tx = Db.Database.CurrentTransaction is null
            ? await Db.Database.BeginTransactionAsync(ct)
            : null;
        var ser = await series.ForIssueAsync(
            r.Type,
            SalesDocumentService.LocalDate(r.IssuedAt).Year,
            r.DeviceId,
            r.Contingency,
            r.SeriesId,
            ct
        );
        await Db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT ser_id FROM fss_invoice_series WHERE ser_id = {ser.SerId} FOR UPDATE",
            ct
        );
        var number = r.Number
            ?? await SeriesService.NextNumberAsync(Db, ser.SerId, ser.SerFirstNo, ct); // sequência: regra FSSR-004
        var documentNo = Invoicing.DocumentNo(r.Type, ser.SerCode, number);
        var generic = await par.TextAsync("FSS_GENERIC_CUSTOMER_TAX_ID", "999999999", ct);
        var signable = DocumentSigning.Signable(
            documentNo,
            await par.TextAsync("FSS_TAXPAYER_TAX_ID", "", ct),
            r.Type,
            doc.SdcDocumentDate,
            doc.SdcCustomerTaxId,
            "AO",
            doc.SdcCustomerName,
            new DocumentTotals(
                SalesDocumentService.Cents(doc.SdcNetTotal),
                SalesDocumentService.Cents(doc.SdcTaxPayable),
                SalesDocumentService.Cents(doc.SdcGrossTotal)
            ),
            generic
        );
        var previous = await Db
            .DocumentCertification.AsNoTracking()
            .Where(c => c.DceSerId == ser.SerId && c.DceNumber == number - 1)
            .Select(c => new { c.DceSdcUid, c.DceChainHash })
            .FirstOrDefaultAsync(ct);
        var hash = DocumentSigning.ChainHash(previous?.DceChainHash ?? "", signable);
        var key = await keys.GetAsync(Signing.FileSigningKeyProvider.Taxpayer, ct);
        var jws = DocumentSigning.SignJws(DocumentSigning.CanonicalJson(signable), key.Key);
        Db.DocumentCertification.Add(
            new DocumentCertification
            {
                DceUid = Guid.CreateVersion7(),
                DceSdcUid = doc.SdcUid,
                DceSerId = ser.SerId,
                DceNumber = number,
                DceDocumentNo = documentNo,
                DceIsContingency = r.Contingency,
                DcePreviousSdcUid = previous?.DceSdcUid,
                DceChainHash = hash,
                DceJwsSignature = jws,
                DceSigningKeyVersion = key.Version,
                DceQrPayload = DocumentSigning.QrPayload(
                    signable,
                    r.Contingency ? hash : jws,
                    r.Contingency
                ),
                DceSignedAt = DateTime.UtcNow,
                DceOriginDevId = r.DeviceId,
            }
        );
        await SaveAsync(ct);
        if (tx is not null)
            await tx.CommitAsync(ct);
        // FSSR-005: a cadeia do dispositivo tem de coincidir com a do servidor (aviso)
        return Invoicing.ChainViolations(r.ClientChainHash, hash, documentNo);
    }
}
