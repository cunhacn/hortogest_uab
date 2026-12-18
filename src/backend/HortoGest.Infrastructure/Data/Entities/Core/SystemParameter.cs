/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Core;

/// <summary>
/// Parâmetros do sistema — Parâmetros configuráveis que substituem os &apos;X horas/dias/meses&apos; das regras de negócio do relatório.
/// </summary>
public partial class SystemParameter
{
    /// <summary>
    /// Código do parâmetro (ex.: FPS_CREW_MIN_REST_HOURS).
    /// </summary>
    public string ParCode { get; set; } = null!;

    /// <summary>
    /// Subsistema (FPS, FSS, EMS, EMD, PLT).
    /// </summary>
    public string ParModule { get; set; } = null!;

    /// <summary>
    /// Valor do parâmetro (texto, convertido segundo DATA_TYPE).
    /// </summary>
    public string ParValue { get; set; } = null!;

    /// <summary>
    /// Tipo de dados do valor.
    /// </summary>
    public string ParDataType { get; set; } = null!;

    /// <summary>
    /// Unidade de medida do valor, quando aplicável.
    /// </summary>
    public string? ParUomCode { get; set; }

    /// <summary>
    /// Descrição do parâmetro e da regra que o usa.
    /// </summary>
    public string ParDescription { get; set; } = null!;

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime ParCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? ParCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? ParUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? ParUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int ParRowVersion { get; set; }

    public virtual UnitOfMeasure? ParUomCodeNavigation { get; set; }
}
