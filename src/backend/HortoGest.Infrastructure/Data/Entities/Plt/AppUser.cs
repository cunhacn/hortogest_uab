/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Emd;
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Data.Entities.Fss;

namespace HortoGest.Infrastructure.Data.Entities.Plt;

/// <summary>
/// Utilizadores — Perfil aplicacional do utilizador; credenciais, 2FA (TOTP) e passkeys são geridos pelas tabelas do ASP.NET Core Identity, ligadas 1:1 por USR_ID.
/// </summary>
public partial class AppUser
{
    /// <summary>
    /// Identificador (igual ao Id do utilizador Identity).
    /// </summary>
    public Guid UsrId { get; set; }

    /// <summary>
    /// Nome de utilizador.
    /// </summary>
    public string UsrUsername { get; set; } = null!;

    /// <summary>
    /// Nome a apresentar.
    /// </summary>
    public string UsrDisplayName { get; set; } = null!;

    /// <summary>
    /// Correio eletrónico.
    /// </summary>
    public string UsrEmail { get; set; } = null!;

    /// <summary>
    /// Telefone E.164 (alertas SMS).
    /// </summary>
    public string? UsrPhone { get; set; }

    /// <summary>
    /// Empregado correspondente (se aplicável).
    /// </summary>
    public int? UsrEmpId { get; set; }

    /// <summary>
    /// Idioma/região (BCP 47).
    /// </summary>
    public string UsrLocale { get; set; } = null!;

    /// <summary>
    /// Fuso horário IANA.
    /// </summary>
    public string UsrTimeZone { get; set; } = null!;

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool UsrIsActive { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime UsrCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? UsrCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? UsrUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? UsrUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int UsrRowVersion { get; set; }

    public virtual ICollection<CashSession> CashSessionCssOperatorUsr { get; set; } =
        new List<CashSession>();

    public virtual ICollection<CashSession> CashSessionCssVerifiedByNavigation { get; set; } =
        new List<CashSession>();

    public virtual ICollection<Dashboard> Dashboard { get; set; } = new List<Dashboard>();

    public virtual ICollection<EmployeeAdvance> EmployeeAdvance { get; set; } =
        new List<EmployeeAdvance>();

    public virtual ICollection<ExpenseApproval> ExpenseApproval { get; set; } =
        new List<ExpenseApproval>();

    public virtual ICollection<Expense> ExpenseExpSubmittedByNavigation { get; set; } =
        new List<Expense>();

    public virtual ICollection<ExpensePayment> ExpensePayment { get; set; } =
        new List<ExpensePayment>();

    public virtual ICollection<Notification> Notification { get; set; } = new List<Notification>();

    public virtual ICollection<PayrollRun> PayrollRun { get; set; } = new List<PayrollRun>();

    public virtual ICollection<ProfitDistribution> ProfitDistribution { get; set; } =
        new List<ProfitDistribution>();

    public virtual ICollection<SalesDocument> SalesDocument { get; set; } =
        new List<SalesDocument>();

    public virtual ICollection<SalesDocumentLine> SalesDocumentLine { get; set; } =
        new List<SalesDocumentLine>();

    public virtual ICollection<UserRole> UserRole { get; set; } = new List<UserRole>();

    public virtual Employee? UsrEmp { get; set; }

    public virtual UserCredential? UserCredential { get; set; }
}
