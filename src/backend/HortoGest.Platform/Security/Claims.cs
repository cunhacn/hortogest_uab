/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Security.Claims;

namespace HortoGest.Platform.Security;

public static class Claims
{
    public const string Mfa = "hg:mfa";
    public const string Vessel = "hg:vsl"; // papel limitado a uma embarcação: "<ROLE>:<vslId>"
    public const string DisplayName = "hg:name";
    public const string Tenant = "hg:tenant"; // código da empresa a que a sessão/token pertence (ADR-020)

    public static string? TenantCode(this ClaimsPrincipal p) => p.FindFirstValue(Tenant);

    public static Guid? UserId(this ClaimsPrincipal p) =>
        Guid.TryParse(p.FindFirstValue(ClaimTypes.NameIdentifier), out var g) ? g : null;

    /// <summary>Verdadeiro se o utilizador tem o papel sem restrição de embarcação ou restrito a esta embarcação.</summary>
    public static bool CanActOnVessel(this ClaimsPrincipal p, int vesselId, params string[] roles)
    {
        foreach (var r in roles)
        {
            if (!p.IsInRole(r))
                continue;
            var scoped = p.FindAll(Vessel)
                .Where(c => c.Value.StartsWith(r + ":", StringComparison.Ordinal))
                .ToList();
            if (scoped.Count == 0 || scoped.Any(c => c.Value == $"{r}:{vesselId}"))
                return true;
        }
        return false;
    }
}
