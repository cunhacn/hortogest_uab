/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using Microsoft.AspNetCore.Identity;

namespace HortoGest.Infrastructure.Identity;

/// <summary>
/// Utilizador do ASP.NET Core Identity (credenciais, 2FA TOTP, bloqueio). O Id é igual a plt.APP_USER.USR_ID (ADR-011).
/// </summary>
public sealed class AppIdentityUser : IdentityUser<Guid>;
