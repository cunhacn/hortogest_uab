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

/// <summary>Documento emitido no POS (online ou em contingência) enviado pela sincronização (FSS-RN-003), entregue ao serviço do subtipo (ADR-PLT-05).</summary>
public sealed class PosDocumentHandler(
    DocumentIssueRouter docs,
    HortoGestDbContext db,
    GenericRows rows,
    TableCatalog catalog,
    IRequestContext req
) : ISyncCommandHandler
{
    public string DeviceType => FssModule.Pos;
    public string Table => "SALES_DOCUMENT";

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
                        "Protocolo de sincronização: os documentos fiscais chegam só por comando de emissão (inserção)."
                    ),
                ],
                []
            );
        var r = m.Changed.Deserialize<IssueRequest>(HortoGest.Platform.Http.Json.Web)! with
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
                [new("PLT-403", "Utilizador sem permissão para vender.")],
                []
            );
        await docs.IssueAsync(r, new IssueContext(user, device, roles), ct);
        var row = await rows.GetAsync(catalog.Get("SALES_DOCUMENT"), m.Key, ct);
        return new(m.MutationUid, "APPLIED", row?["sdc_row_version"]?.GetValue<int>(), row, [], []);
    }
}
