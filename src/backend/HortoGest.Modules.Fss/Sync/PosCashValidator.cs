/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json.Nodes;
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure;
using HortoGest.Platform.Security;
using HortoGest.Platform.Sync;
using HortoGest.Platform.Sync.Contracts;

namespace HortoGest.Modules.Fss.Sync;

/// <summary>
/// Validação no servidor das sessões de caixa do POS (FSSR-011): ao fechar, o servidor recalcula o esperado e a diferença
/// (o valor do dispositivo é informativo) e avisa o Financeiro se a diferença exceder a tolerância.
/// </summary>
public sealed class PosCashValidator : ISyncMutationValidator
{
    public Task<IReadOnlyList<RuleViolation>> ValidateAsync(
        SyncValidationContext ctx,
        CancellationToken ct
    )
    {
        // sessão do dispositivo e aberta, uma sessão aberta por dispositivo, operador, numerário contado, esperado e diferença
        // recalculados no servidor, justificação e reabertura: regras da gravação (CashSessionRules, CashMovementRules)
        if (ctx.Device.DevDeviceType == FssModule.Pos && ctx.Table == "CASH_MOVEMENT")
            ctx.After["csm_origin_dev_id"] = ctx.Device.DevId.ToString();
        return Task.FromResult<IReadOnlyList<RuleViolation>>([]);
    }

    public async Task AfterApplyAsync(
        SyncValidationContext ctx,
        JsonObject row,
        CancellationToken ct
    )
    {
        // aviso da regra FSSR-011-W (diferença acima da tolerância no fecho): notificação ao Financeiro
        var warn = ctx.Db.Changes.Warnings.Where(w => w.RuleId == "FSSR-011-W").ToList();
        if (ctx.Table == "CASH_SESSION" && warn.Count > 0)
        {
            await Notifications.NotifyRolesAsync(
                ctx.Db,
                [Roles.Finance],
                "SYSTEM",
                "WARNING",
                "Fecho de caixa com diferença acima da tolerância",
                $"{ctx.Device.DevName}: {warn[0].Message}",
                "CASH_SESSION",
                row["css_uid"]!.ToString(),
                null,
                ct
            );
            ctx.Db.Changes.Warnings.Clear();
            await ctx.Db.SaveChangesAsync(ct);
        }
    }
}
