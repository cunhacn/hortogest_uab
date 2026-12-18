/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Data.Entities.Fss;

namespace HortoGest.Infrastructure.Data.Entities.Core;

/// <summary>
/// Tipos de documento de identificação — Tipos de documento de identificação (Bilhete de Identidade, Passaporte, Cartão de Residente, Cédula Marítima). Origem: tabela TYPEDOCS do SQLite.
/// </summary>
public partial class IdDocumentType
{
    /// <summary>
    /// Identificador do tipo de documento.
    /// </summary>
    public int IdtId { get; set; }

    /// <summary>
    /// Código curto (ex.: BI, PASS, CR, CM).
    /// </summary>
    public string IdtCode { get; set; } = null!;

    /// <summary>
    /// Designação do documento.
    /// </summary>
    public string IdtName { get; set; } = null!;

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool IdtIsActive { get; set; }

    public virtual ICollection<Buyer> Buyer { get; set; } = new List<Buyer>();

    public virtual ICollection<Employee> Employee { get; set; } = new List<Employee>();

    public virtual ICollection<FishingVisitor> FishingVisitor { get; set; } =
        new List<FishingVisitor>();
}
