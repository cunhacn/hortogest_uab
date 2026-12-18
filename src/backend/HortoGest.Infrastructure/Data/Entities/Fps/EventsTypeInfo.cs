/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Informação dos tipos de eventos — Definição de atributos adicionais por tipo de evento (formulários dinâmicos). Os valores são guardados em VSE_EXTRA_DATA (JSONB) e validados contra esta definição.
/// </summary>
public partial class EventsTypeInfo
{
    /// <summary>
    /// Identificador do atributo.
    /// </summary>
    public int EtiId { get; set; }

    /// <summary>
    /// Tipo de evento.
    /// </summary>
    public int EtiVetId { get; set; }

    /// <summary>
    /// Chave técnica do atributo no JSON (ex.: engine_hours).
    /// </summary>
    public string EtiFieldKey { get; set; } = null!;

    /// <summary>
    /// Rótulo apresentado no formulário.
    /// </summary>
    public string EtiLabelPt { get; set; } = null!;

    /// <summary>
    /// Tipo de dados.
    /// </summary>
    public string EtiDataType { get; set; } = null!;

    /// <summary>
    /// Se é obrigatório.
    /// </summary>
    public bool EtiIsRequired { get; set; }

    /// <summary>
    /// Ordem no formulário.
    /// </summary>
    public short EtiSeq { get; set; }

    /// <summary>
    /// Opções válidas para tipo LIST.
    /// </summary>
    public string? EtiOptions { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool EtiIsActive { get; set; }

    public virtual VesselEventsType EtiVet { get; set; } = null!;
}
