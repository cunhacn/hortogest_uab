/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fss;

/// <summary>
/// Recebimentos — Pagamentos recebidos de compradores (numerário, TPA, transferência), ligados ao recibo/fatura-recibo emitido.
/// </summary>
public partial class Payment
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public Guid PayUid { get; set; }

    /// <summary>
    /// Comprador.
    /// </summary>
    public Guid? PayBuyUid { get; set; }

    /// <summary>
    /// Documento de quitação (FR ou RC).
    /// </summary>
    public Guid? PayReceiptSdcUid { get; set; }

    /// <summary>
    /// Data/hora do pagamento.
    /// </summary>
    public DateTime PayPaidAt { get; set; }

    /// <summary>
    /// Montante recebido.
    /// </summary>
    public decimal PayAmount { get; set; }

    /// <summary>
    /// Moeda.
    /// </summary>
    public string PayCurCode { get; set; } = null!;

    /// <summary>
    /// Meio de pagamento.
    /// </summary>
    public int PayPmtId { get; set; }

    /// <summary>
    /// Referência da transação TPA/transferência.
    /// </summary>
    public string? PayTransactionRef { get; set; }

    /// <summary>
    /// Conta da Hortomar onde o valor entra.
    /// </summary>
    public int? PayBkaId { get; set; }

    /// <summary>
    /// Sessão de caixa (pagamentos no POS).
    /// </summary>
    public Guid? PayCssUid { get; set; }

    /// <summary>
    /// Estado.
    /// </summary>
    public string PayStatus { get; set; } = null!;

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool PayIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? PayOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime PayCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? PayCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? PayUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? PayUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int PayRowVersion { get; set; }

    public virtual BankAccount? PayBka { get; set; }

    public virtual Buyer? PayBuyU { get; set; }

    public virtual CashSession? PayCssU { get; set; }

    public virtual Currency PayCurCodeNavigation { get; set; } = null!;

    public virtual Device? PayOriginDev { get; set; }

    public virtual PaymentMethod PayPmt { get; set; } = null!;

    public virtual SalesDocument? PayReceiptSdcU { get; set; }

    public virtual ICollection<PaymentAllocation> PaymentAllocation { get; set; } =
        new List<PaymentAllocation>();
}
