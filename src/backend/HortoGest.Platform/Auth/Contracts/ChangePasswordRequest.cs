/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Platform.Auth.Contracts;

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);
