/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using Xunit;

namespace HortoGest.Tenants.Tests;

[CollectionDefinition("ops")]
public sealed class OpsCollection : ICollectionFixture<OpsFactory>;
