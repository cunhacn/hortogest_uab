/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Platform.Http;

/// <summary>
/// Filtro aplicado a todos os endpoints: converte DomainException, erros de regras na base de dados
/// e conflitos de concorrência otimista em Problem Details.
/// </summary>
public sealed class ErrorTranslationFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next
    )
    {
        try
        {
            return await next(context);
        }
        catch (DomainException ex)
        {
            return Problems.Rules(ex.Violations);
        }
        catch (NotFoundException ex)
        {
            return Results.Problem(statusCode: 404, title: ex.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Problems.Conflict(
                "O registo foi alterado por outro utilizador. Recarregue e tente novamente."
            );
        }
        catch (Exception ex) when (DbErrors.ToViolations(ex) is { } v)
        {
            return Problems.Rules(v);
        }
    }
}
