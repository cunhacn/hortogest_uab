/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Platform.Sync;

/// <summary>Permite aos módulos registarem as suas políticas de sincronização no arranque.</summary>
public interface IConfigureSyncRegistry
{
    void Configure(SyncRegistry registry);
}
