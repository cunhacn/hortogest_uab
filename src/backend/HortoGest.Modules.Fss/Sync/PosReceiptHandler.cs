/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json;
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Plt;
using HortoGest.Modules.Fss.Contracts;
using HortoGest.Modules.Fss.Services;
using HortoGest.Platform.Data;
using HortoGest.Platform.Sync;
using HortoGest.Platform.Sync.Contracts;

namespace HortoGest.Modules.Fss.Sync;

/// <summary>Recibo de dívida emitido no POS (FSS-RF-006).</summary>
public sealed class PosReceiptHandler(
    ReceiptService docs,
    HortoGestDbContext db,
    GenericRows rows,
    TableCatalog catalog,
    IRequestContext req
) : ISyncCommandHandler
{
    public string DeviceType => FssModule.Pos;
    public string Table => "PAYMENT";

    public async Task<MutationResult> HandleAsync(
        Device device,
        SyncMutation m,
        CancellationToken ct
    )
    {
        if (m.Op != 'I')
            return new(
                m.MutationUid,
                "REJECTED",
                null,
                null,
                [
                    new(
                        "PLT-RF-007",
                        "Protocolo de sincronização: os recebimentos chegam só por comando de emissão (inserção)."
                    ),
                ],
                []
            );
        var r = m.Changed.Deserialize<ReceiptRequest>(HortoGest.Platform.Http.Json.Web)! with
        {
            Uid = Guid.Parse(m.Key),
            IssuedAt = m.Changed["issuedAt"]?.GetValue<DateTime>() ?? m.ClientAt,
        };
        var user = req.UserId ?? throw new UnauthorizedAccessException();
        var roles = await FssModule.RolesOfAsync(db, user, ct);
        if (!Allowed.Sell(roles))
            return new(
                m.MutationUid,
                "REJECTED",
                null,
                null,
                [new("PLT-403", "Utilizador sem permissão para receber.")],
                []
            );
        await docs.ReceiveAsync(r, new IssueContext(user, device, roles), ct);
        var row = await rows.GetAsync(catalog.Get("SALES_DOCUMENT"), m.Key, ct);
        // a mutação é de PAYMENT mas devolve o recibo: numeração, cadeia e assinatura da certificação (protocolo v1, ADR-054)
        if (row is not null)
            await new SalesDocumentRowDecorator().DecorateAsync(db, [row], ct);
        return new(m.MutationUid, "APPLIED", row?["sdc_row_version"]?.GetValue<int>(), row, [], []);
    }
}
