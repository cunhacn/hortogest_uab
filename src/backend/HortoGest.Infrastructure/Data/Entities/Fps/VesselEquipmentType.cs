/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Tipo de equipamento — Tipos de equipamento por categoria (pesca, navegação, segurança, comunicação, propulsão, refrigeração).
/// </summary>
public partial class VesselEquipmentType
{
    /// <summary>
    /// Identificador do tipo.
    /// </summary>
    public int VqtId { get; set; }

    /// <summary>
    /// Designação (ex.: Sonar, GPS, Rádio VHF, Jangada salva-vidas).
    /// </summary>
    public string VqtName { get; set; } = null!;

    /// <summary>
    /// Categoria.
    /// </summary>
    public string VqtCategory { get; set; } = null!;

    /// <summary>
    /// Se o equipamento tem inspeções periódicas obrigatórias (ex.: meios de salvação).
    /// </summary>
    public bool VqtRequiresInspection { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool VqtIsActive { get; set; }

    public virtual ICollection<VesselEquipment> VesselEquipment { get; set; } =
        new List<VesselEquipment>();
}
