/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Security.Cryptography;

namespace HortoGest.Modules.Fss.Signing;

public sealed record SigningMaterial(RSA Key, short Version, string PublicKeyPem);
