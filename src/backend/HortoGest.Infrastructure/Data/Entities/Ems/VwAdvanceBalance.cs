/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Ems;

/// <summary>
/// Vista ems.vw_advance_balance — Saldo por descontar do adiantamento (ADR-053). Só de leitura.
/// </summary>
public partial class VwAdvanceBalance
{
    /// <summary>Adiantamento.</summary>
    public Guid EadUid { get; set; }

    /// <summary>Empregado.</summary>
    public int EadEmpId { get; set; }

    /// <summary>Valor.</summary>
    public decimal EadAmount { get; set; }

    /// <summary>Descontado.</summary>
    public decimal Deducted { get; set; }

    /// <summary>Por descontar.</summary>
    public decimal Balance { get; set; }

    /// <summary>Linha do processamento que o descontou.</summary>
    public int? SettledPyiId { get; set; }
}
