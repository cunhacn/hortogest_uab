/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Platform.Auth.Contracts;

public sealed record LoginRequest(
    string Username,
    string Password,
    string? TwoFactorCode,
    string? RecoveryCode,
    bool UseCookies = false,
    bool RememberMe = false
);
