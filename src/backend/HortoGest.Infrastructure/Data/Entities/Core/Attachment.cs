/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Core;

/// <summary>
/// Anexos — Metadados de ficheiros (fotografias, comprovativos, certificados, PDF de faturas). O conteúdo binário fica num armazenamento de objetos (S3 compatível) em vez de BLOB na base de dados.
/// </summary>
public partial class Attachment
{
    /// <summary>
    /// Identificador do anexo (UUID v7).
    /// </summary>
    public Guid AttUid { get; set; }

    /// <summary>
    /// Tabela a que o anexo pertence (ex.: VESSEL, EXPENSE).
    /// </summary>
    public string AttEntityName { get; set; } = null!;

    /// <summary>
    /// Chave do registo a que o anexo pertence.
    /// </summary>
    public string AttEntityKey { get; set; } = null!;

    /// <summary>
    /// Categoria (PHOTO, RECEIPT, CERTIFICATE, INVOICE_PDF, SAFT, OTHER).
    /// </summary>
    public string AttCategory { get; set; } = null!;

    /// <summary>
    /// Nome original do ficheiro.
    /// </summary>
    public string AttFileName { get; set; } = null!;

    /// <summary>
    /// Tipo MIME (IANA), ex.: image/jpeg.
    /// </summary>
    public string AttMimeType { get; set; } = null!;

    /// <summary>
    /// Tamanho em bytes.
    /// </summary>
    public long AttSizeBytes { get; set; }

    /// <summary>
    /// Resumo SHA-256 em hexadecimal para integridade e deduplicação.
    /// </summary>
    public string AttSha256 { get; set; } = null!;

    /// <summary>
    /// Chave/caminho no armazenamento de objetos.
    /// </summary>
    public string AttStorageKey { get; set; } = null!;

    /// <summary>
    /// Estado do upload (PENDING enquanto o ficheiro ainda está no dispositivo).
    /// </summary>
    public string AttUploadStatus { get; set; } = null!;

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool AttIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? AttOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime AttCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? AttCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? AttUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? AttUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int AttRowVersion { get; set; }

    public virtual Device? AttOriginDev { get; set; }

    public virtual ICollection<Buyer> Buyer { get; set; } = new List<Buyer>();

    public virtual ICollection<Employee> Employee { get; set; } = new List<Employee>();

    public virtual ICollection<Expense> Expense { get; set; } = new List<Expense>();

    public virtual ICollection<Product> Product { get; set; } = new List<Product>();

    public virtual ICollection<SaftExport> SaftExport { get; set; } = new List<SaftExport>();

    public virtual ICollection<Vessel> Vessel { get; set; } = new List<Vessel>();

    public virtual ICollection<VesselCertificate> VesselCertificate { get; set; } =
        new List<VesselCertificate>();

    public virtual ICollection<VesselPartnersHistory> VesselPartnersHistory { get; set; } =
        new List<VesselPartnersHistory>();
}
