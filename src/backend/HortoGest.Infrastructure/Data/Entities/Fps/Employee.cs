/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Empregado — Dados do pessoal (tripulação, vendedoras e pessoal de terra), incluindo informação exigida por lei. Funde PERSONNEL do SQLite.
/// </summary>
public partial class Employee
{
    /// <summary>
    /// Identificador do empregado.
    /// </summary>
    public int EmpId { get; set; }

    /// <summary>
    /// Número mecanográfico.
    /// </summary>
    public string EmpNumber { get; set; } = null!;

    /// <summary>
    /// Nome completo.
    /// </summary>
    public string EmpFullName { get; set; } = null!;

    /// <summary>
    /// Nome curto/alcunha usado no dia-a-dia.
    /// </summary>
    public string? EmpShortName { get; set; }

    /// <summary>
    /// Sexo segundo ISO/IEC 5218 (0 desconhecido, 1 masculino, 2 feminino, 9 não aplicável).
    /// </summary>
    public short EmpSex { get; set; }

    /// <summary>
    /// Data de nascimento.
    /// </summary>
    public DateOnly? EmpBirthDate { get; set; }

    /// <summary>
    /// Nacionalidade.
    /// </summary>
    public string EmpNationalityCtrCode { get; set; } = null!;

    /// <summary>
    /// Tipo de documento de identificação.
    /// </summary>
    public int? EmpIdtId { get; set; }

    /// <summary>
    /// Número do documento de identificação.
    /// </summary>
    public string? EmpIdDocNo { get; set; }

    /// <summary>
    /// Validade do documento de identificação.
    /// </summary>
    public DateOnly? EmpIdDocExpiry { get; set; }

    /// <summary>
    /// NIF.
    /// </summary>
    public string? EmpTaxId { get; set; }

    /// <summary>
    /// Número de inscrição no INSS.
    /// </summary>
    public string? EmpSocialSecurityNo { get; set; }

    /// <summary>
    /// Número da cédula marítima (tripulação).
    /// </summary>
    public string? EmpSeafarerBookNo { get; set; }

    /// <summary>
    /// Validade da cédula marítima.
    /// </summary>
    public DateOnly? EmpSeafarerBookExpiry { get; set; }

    /// <summary>
    /// Telefone E.164.
    /// </summary>
    public string? EmpPhone { get; set; }

    /// <summary>
    /// Correio eletrónico.
    /// </summary>
    public string? EmpEmail { get; set; }

    /// <summary>
    /// Morada.
    /// </summary>
    public string? EmpAddress { get; set; }

    /// <summary>
    /// Nome e telefone do contacto de emergência.
    /// </summary>
    public string? EmpEmergencyContact { get; set; }

    /// <summary>
    /// Tipo de empregado.
    /// </summary>
    public int EmpEptId { get; set; }

    /// <summary>
    /// Categoria profissional.
    /// </summary>
    public int EmpEjcId { get; set; }

    /// <summary>
    /// Data de admissão.
    /// </summary>
    public DateOnly EmpHireDate { get; set; }

    /// <summary>
    /// Data de cessação.
    /// </summary>
    public DateOnly? EmpTerminationDate { get; set; }

    /// <summary>
    /// Situação (do SQLite EMPLOYEE_STATUS).
    /// </summary>
    public string EmpStatus { get; set; } = null!;

    /// <summary>
    /// Salário base mensal (assalariados).
    /// </summary>
    public decimal EmpBaseSalary { get; set; }

    /// <summary>
    /// Moeda do salário.
    /// </summary>
    public string EmpSalaryCurCode { get; set; } = null!;

    /// <summary>
    /// Pontos de quinhão individuais (substitui PaymtPerc do SQLite); nulo = valor da categoria.
    /// </summary>
    public decimal? EmpSharePoints { get; set; }

    /// <summary>
    /// Fotografia.
    /// </summary>
    public Guid? EmpPhotoAttUid { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool EmpIsActive { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime EmpCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? EmpCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? EmpUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? EmpUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int EmpRowVersion { get; set; }

    public virtual ICollection<AppUser> AppUser { get; set; } = new List<AppUser>();

    public virtual ICollection<BankAccount> BankAccount { get; set; } = new List<BankAccount>();

    public virtual EmployeeJobCategory EmpEjc { get; set; } = null!;

    public virtual EmployeeType EmpEpt { get; set; } = null!;

    public virtual IdDocumentType? EmpIdt { get; set; }

    public virtual Country EmpNationalityCtrCodeNavigation { get; set; } = null!;

    public virtual Attachment? EmpPhotoAttU { get; set; }

    public virtual Currency EmpSalaryCurCodeNavigation { get; set; } = null!;

    public virtual ICollection<EmployeeAbsence> EmployeeAbsence { get; set; } =
        new List<EmployeeAbsence>();

    public virtual ICollection<EmployeeAdvance> EmployeeAdvance { get; set; } =
        new List<EmployeeAdvance>();

    public virtual ICollection<Fishing> Fishing { get; set; } = new List<Fishing>();

    public virtual ICollection<FishingCrew> FishingCrew { get; set; } = new List<FishingCrew>();

    public virtual ICollection<FishingProductionAllocations> FishingProductionAllocations { get; set; } =
        new List<FishingProductionAllocations>();

    public virtual ICollection<PayrollItem> PayrollItem { get; set; } = new List<PayrollItem>();

    public virtual ICollection<VesselMaintenanceEvent> VesselMaintenanceEvent { get; set; } =
        new List<VesselMaintenanceEvent>();
}
