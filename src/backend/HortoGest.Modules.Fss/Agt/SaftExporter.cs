/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Modules.Fss.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace HortoGest.Modules.Fss.Agt;

/// <summary>
/// Exportação SAF-T (AO) de faturação (FSS-RF-015): Header, MasterFiles (clientes, produtos, tabela de impostos) e
/// SourceDocuments (SalesInvoices com FT/FR/NC/ND e Payments com RC). Estrutura segundo o modelo SAF-T (AO) 1.01;
/// a validação final é feita com o XSD oficial da AGT antes da certificação.
/// </summary>
public sealed class SaftExporter(HortoGestDbContext db, SystemParameters par, IConfiguration config)
{
    public static readonly XNamespace Ns = "urn:OECD:StandardAuditFile-Tax:AO_1.01_01";

    private static string D(decimal v) => v.ToString("0.00", CultureInfo.InvariantCulture);

    private static string Q(decimal v) => v.ToString("0.###", CultureInfo.InvariantCulture);

    private static XElement E(string name, object? content) => new(Ns + name, content);

    public async Task<(byte[] Content, string FileName, int ExportId)> ExportAsync(
        DateOnly from,
        DateOnly to,
        Guid? userId,
        CancellationToken ct = default
    )
    {
        if (to < from)
            throw new DomainException([new("FSS-RF-015", "Período inválido.")]);
        var docs = await db
            .SalesDocument.AsNoTracking()
            .Where(d => d.SdcDocumentDate >= from && d.SdcDocumentDate <= to)
            .Include(d => d.SalesDocumentLine)
                .ThenInclude(l => l.SdlTxr)
            .Include(d => d.SdcBuyU)
            .Include(d => d.Payment)
                .ThenInclude(p => p.PayPmt)
            .Include(d => d.Payment)
                .ThenInclude(p => p.PaymentAllocation)
            .Include(d => d.DocumentCertification)
            .Include(d => d.DocumentCancellation)
            .OrderBy(d => d.SdcDocType)
            .ThenBy(d => d.DocumentCertification!.DceSerId)
            .ThenBy(d => d.DocumentCertification!.DceNumber)
            .AsSplitQuery()
            .ToListAsync(ct);
        // faturas imputadas nos recibos: lidas à parte
        var allocated = docs.SelectMany(d => d.Payment)
            .SelectMany(p => p.PaymentAllocation)
            .Select(a => a.PalSdcUid)
            .Concat(
                docs.Where(d => d.SdcReferenceSdcUid != null)
                    .Select(d => d.SdcReferenceSdcUid!.Value)
            )
            .Distinct()
            .ToList();
        var allocatedDocs = await db
            .SalesDocument.AsNoTracking()
            .Include(d => d.DocumentCertification)
            .Where(d => allocated.Contains(d.SdcUid))
            .ToDictionaryAsync(d => d.SdcUid, ct);
        foreach (var a in docs.SelectMany(d => d.Payment).SelectMany(p => p.PaymentAllocation))
            a.PalSdcU = allocatedDocs[a.PalSdcUid];
        foreach (var d in docs.Where(d => d.SdcReferenceSdcUid != null))
            d.SdcReferenceSdcU = allocatedDocs[d.SdcReferenceSdcUid!.Value];
        var taxId = await par.TextAsync("FSS_TAXPAYER_TAX_ID", "", ct);
        var name = await par.TextAsync("FSS_TAXPAYER_NAME", "Hortomar", ct);
        var address = await par.TextAsync("FSS_TAXPAYER_ADDRESS", "Luanda", ct);
        string CustomerId(SalesDocument d) => d.SdcBuyU?.BuyCode ?? "CF";

        var header = E(
            "Header",
            new object[]
            {
                E("AuditFileVersion", "1.01_01"),
                E("CompanyID", taxId),
                E("TaxRegistrationNumber", taxId),
                E("TaxAccountingBasis", "F"),
                E("CompanyName", name),
                E(
                    "CompanyAddress",
                    new object[]
                    {
                        E("AddressDetail", address),
                        E("City", "Luanda"),
                        E("Country", "AO"),
                    }
                ),
                E("FiscalYear", from.Year),
                E("StartDate", from.ToString("yyyy-MM-dd")),
                E("EndDate", to.ToString("yyyy-MM-dd")),
                E("CurrencyCode", "AOA"),
                E("DateCreated", DateTime.UtcNow.AddHours(1).ToString("yyyy-MM-dd")),
                E("TaxEntity", "Global"),
                E("ProductCompanyTaxID", taxId),
                E(
                    "SoftwareValidationNumber",
                    await par.TextAsync("AGT_SOFTWARE_VALIDATION_NO", "0", ct)
                ),
                E("ProductID", $"{AgtService.ProductId}/Hortomar"),
                E("ProductVersion", AgtService.ProductVersion),
            }
        );

        var customers = docs.GroupBy(CustomerId)
            .Select(g => g.First())
            .Select(d =>
                E(
                    "Customer",
                    new object[]
                    {
                        E("CustomerID", CustomerId(d)),
                        E("AccountID", "Desconhecido"),
                        E("CustomerTaxID", d.SdcCustomerTaxId),
                        E("CompanyName", d.SdcCustomerName),
                        E(
                            "BillingAddress",
                            new object[]
                            {
                                E("AddressDetail", d.SdcBuyU?.BuyMarketName ?? "Desconhecido"),
                                E("City", "Desconhecido"),
                                E("Country", d.SdcCustomerCountry),
                            }
                        ),
                        E("SelfBillingIndicator", 0),
                    }
                )
            );
        var products = docs.SelectMany(d => d.SalesDocumentLine)
            .GroupBy(l => l.SdlProductCode)
            .Select(g => g.First())
            .Select(l =>
                E(
                    "Product",
                    new object[]
                    {
                        E("ProductType", "P"),
                        E("ProductCode", l.SdlProductCode),
                        E("ProductDescription", l.SdlDescription),
                        E("ProductNumberCode", l.SdlProductCode),
                    }
                )
            );
        var taxes = docs.SelectMany(d => d.SalesDocumentLine)
            .Select(l => l.SdlTxr)
            .DistinctBy(t => t.TxrId)
            .Select(t =>
                E(
                    "TaxTableEntry",
                    new object[]
                    {
                        E("TaxType", t.TxrTaxType),
                        E("TaxCountryRegion", t.TxrRegion),
                        E("TaxCode", t.TxrTaxCode),
                        E("Description", t.TxrDescription ?? t.TxrTaxCode),
                        E("TaxPercentage", D(t.TxrPercentage)),
                    }
                )
            );

        var invoices = docs.Where(d => d.SdcDocType is "FT" or "FR" or "NC" or "ND").ToList();
        var valid = invoices.Where(d => d.DocStatus() == 'N').ToList();
        var sales = E(
            "SalesInvoices",
            new object[]
            {
                E("NumberOfEntries", invoices.Count),
                E("TotalDebit", D(valid.Where(d => d.SdcDocType == "NC").Sum(d => d.SdcNetTotal))),
                E("TotalCredit", D(valid.Where(d => d.SdcDocType != "NC").Sum(d => d.SdcNetTotal))),
            }
                .Concat(invoices.Select(d => (object)Invoice(d, CustomerId(d))))
                .ToArray()
        );

        var receipts = docs.Where(d => d.SdcDocType == "RC").ToList();
        var payments = E(
            "Payments",
            new object[]
            {
                E("NumberOfEntries", receipts.Count),
                E("TotalDebit", D(0)),
                E(
                    "TotalCredit",
                    D(receipts.Where(d => d.DocStatus() == 'N').Sum(d => d.SdcGrossTotal))
                ),
            }
                .Concat(
                    receipts.Select(d =>
                        (object)E(
                            "Payment",
                            new object[]
                            {
                                E("PaymentRefNo", d.DocumentNo()),
                                E("Period", d.SdcDocumentDate.Month),
                                E("TransactionDate", d.SdcDocumentDate.ToString("yyyy-MM-dd")),
                                E("PaymentType", "RC"),
                                E(
                                    "DocumentStatus",
                                    new object[]
                                    {
                                        E("PaymentStatus", d.DocStatus().ToString()),
                                        E(
                                            "PaymentStatusDate",
                                            d.StatusDate().ToString("yyyy-MM-dd'T'HH:mm:ss")
                                        ),
                                        E("SourceID", d.SdcOperatorUsrId.ToString("N")[..8]),
                                        E("SourcePayment", "P"),
                                    }
                                ),
                                E(
                                    "PaymentMethod",
                                    d.Payment.Select(p =>
                                            new object[]
                                            {
                                                E("PaymentMechanism", p.PayPmt.PmtCode),
                                                E("PaymentAmount", D(p.PayAmount)),
                                                E(
                                                    "PaymentDate",
                                                    SalesDocumentService
                                                        .LocalDate(p.PayPaidAt)
                                                        .ToString("yyyy-MM-dd")
                                                ),
                                            }
                                        )
                                        .FirstOrDefault()
                                ),
                                E("SourceID", d.SdcOperatorUsrId.ToString("N")[..8]),
                                E(
                                    "SystemEntryDate",
                                    d.SdcSystemEntryAt.AddHours(1).ToString("yyyy-MM-dd'T'HH:mm:ss")
                                ),
                                E("CustomerID", CustomerId(d)),
                            }
                                .Concat(
                                    d.Payment.SelectMany(p => p.PaymentAllocation)
                                        .Select(
                                            (a, i) =>
                                                (object)E(
                                                    "Line",
                                                    new object[]
                                                    {
                                                        E("LineNumber", i + 1),
                                                        E(
                                                            "SourceDocumentID",
                                                            new object[]
                                                            {
                                                                E(
                                                                    "OriginatingON",
                                                                    a.PalSdcU.DocumentNo()
                                                                ),
                                                                E(
                                                                    "InvoiceDate",
                                                                    a.PalSdcU.SdcDocumentDate.ToString(
                                                                        "yyyy-MM-dd"
                                                                    )
                                                                ),
                                                            }
                                                        ),
                                                        E("CreditAmount", D(a.PalAmount)),
                                                    }
                                                )
                                        )
                                )
                                .Append(
                                    E(
                                        "DocumentTotals",
                                        new object[]
                                        {
                                            E("TaxPayable", D(0)),
                                            E("NetTotal", D(d.SdcNetTotal)),
                                            E("GrossTotal", D(d.SdcGrossTotal)),
                                        }
                                    )
                                )
                                .ToArray()
                        )
                    )
                )
                .ToArray()
        );

        var xml = new XDocument(
            new XDeclaration("1.0", "UTF-8", null),
            new XElement(
                Ns + "AuditFile",
                header,
                E(
                    "MasterFiles",
                    customers
                        .Cast<object>()
                        .Concat(products)
                        .Concat([E("TaxTable", taxes.Cast<object>().ToArray())])
                        .ToArray()
                ),
                E("SourceDocuments", new object[] { sales, payments })
            )
        );
        await using var ms = new MemoryStream();
        await using (
            var w = System.Xml.XmlWriter.Create(
                ms,
                new System.Xml.XmlWriterSettings
                {
                    Encoding = new UTF8Encoding(false),
                    Indent = true,
                    Async = true,
                }
            )
        )
            await xml.SaveAsync(w, ct);
        var bytes = ms.ToArray();

        // arquivo: ficheiro guardado (CORE.ATTACHMENT) e registo da exportação (FSS.SAFT_EXPORT)
        var fileName = $"SAFT_AO_{taxId}_{from:yyyyMMdd}_{to:yyyyMMdd}.xml";
        var root = config["HortoGest:Storage:Root"] is { Length: > 0 } sr
            ? sr
            : Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "HortoGest",
                "storage"
            );
        var key = $"saft/{DateTime.UtcNow:yyyy/MM}/{Guid.CreateVersion7():N}.xml";
        Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(root, key))!);
        await File.WriteAllBytesAsync(Path.Combine(root, key), bytes, ct);
        var att = new Attachment
        {
            AttUid = Guid.CreateVersion7(),
            AttEntityName = "SAFT_EXPORT",
            AttEntityKey = $"{from:yyyy-MM-dd}/{to:yyyy-MM-dd}",
            AttCategory = "SAFT",
            AttFileName = fileName,
            AttMimeType = "application/xml",
            AttSizeBytes = bytes.Length,
            AttSha256 = Convert.ToHexStringLower(SHA256.HashData(bytes)),
            AttStorageKey = key,
            AttUploadStatus = "STORED",
        };
        db.Attachment.Add(att);
        var exp = new SaftExport
        {
            SfxFileType = "BILLING",
            SfxPeriodStart = from,
            SfxPeriodEnd = to,
            SfxFileAttUid = att.AttUid,
            SfxGeneratedAt = DateTime.UtcNow,
            SfxCreatedBy = userId,
        };
        db.SaftExport.Add(exp);
        await db.SaveChangesAsync(ct);
        return (bytes, fileName, exp.SfxId);
    }

    private static string Src(SalesDocument d) => d.SdcOperatorUsrId.ToString("N")[..8];

    private static XElement Invoice(SalesDocument d, string customerId)
    {
        var content = new List<object?>
        {
            E("InvoiceNo", d.DocumentNo()),
            E(
                "DocumentStatus",
                new object?[]
                {
                    E("InvoiceStatus", d.DocStatus().ToString()),
                    E("InvoiceStatusDate", d.StatusDate().ToString("yyyy-MM-dd'T'HH:mm:ss")),
                    d.DocStatus() == 'A' ? E("Reason", d.CancelReason()) : null,
                    E("SourceID", Src(d)),
                    E("SourceBilling", "P"),
                }
            ),
            E("Hash", d.Jws()?.Split('.').Last() ?? "0"),
            E("HashControl", d.KeyVersion() ?? 1),
            E("Period", d.SdcDocumentDate.Month),
            E("InvoiceDate", d.SdcDocumentDate.ToString("yyyy-MM-dd")),
            E("InvoiceType", d.SdcDocType),
            E(
                "SpecialRegimes",
                new object[]
                {
                    E("SelfBillingIndicator", 0),
                    E("CashVATSchemeIndicator", 0),
                    E("ThirdPartiesBillingIndicator", 0),
                }
            ),
            E("SourceID", Src(d)),
            E("SystemEntryDate", d.SdcSystemEntryAt.AddHours(1).ToString("yyyy-MM-dd'T'HH:mm:ss")),
            E("CustomerID", customerId),
        };
        foreach (var l in d.SalesDocumentLine.OrderBy(l => l.SdlLineNo))
            content.Add(
                E(
                    "Line",
                    new object?[]
                    {
                        E("LineNumber", l.SdlLineNo),
                        d.SdcReferenceSdcU is { } r
                            ? E(
                                "References",
                                new object[]
                                {
                                    E("Reference", r.DocumentNo()),
                                    E("Reason", d.SdcReason),
                                }
                            )
                            : null,
                        E("ProductCode", l.SdlProductCode),
                        E("ProductDescription", l.SdlDescription),
                        E("Quantity", Q(l.SdlQuantity)),
                        E("UnitOfMeasure", l.SdlUomCode),
                        E("UnitPrice", D(l.SdlUnitPrice)),
                        E("TaxPointDate", d.SdcDocumentDate.ToString("yyyy-MM-dd")),
                        E("Description", l.SdlDescription),
                        E(
                            d.SdcDocType == "NC" ? "DebitAmount" : "CreditAmount",
                            D(l.SdlLineNetAmount)
                        ),
                        E(
                            "Tax",
                            new object[]
                            {
                                E("TaxType", l.SdlTxr.TxrTaxType),
                                E("TaxCountryRegion", l.SdlTxr.TxrRegion),
                                E("TaxCode", l.SdlTxr.TxrTaxCode),
                                E("TaxPercentage", D(l.SdlTaxPercent)),
                            }
                        ),
                        l.SdlTxeCode is { } x ? E("TaxExemptionCode", x) : null,
                        E("SettlementAmount", D(l.SdlSettlementAmount)),
                    }
                )
            );
        var pay =
            d.SdcDocType == "FR" ? d.Payment.FirstOrDefault(p => p.PayStatus != "REVERSED") : null;
        content.Add(
            E(
                "DocumentTotals",
                new object?[]
                {
                    E("TaxPayable", D(d.SdcTaxPayable)),
                    E("NetTotal", D(d.SdcNetTotal)),
                    E("GrossTotal", D(d.SdcGrossTotal)),
                    pay is null
                        ? null
                        : E(
                            "Payment",
                            new object[]
                            {
                                E("PaymentMechanism", pay.PayPmt.PmtCode),
                                E("PaymentAmount", D(pay.PayAmount)),
                                E(
                                    "PaymentDate",
                                    SalesDocumentService
                                        .LocalDate(pay.PayPaidAt)
                                        .ToString("yyyy-MM-dd")
                                ),
                            }
                        ),
                }
            )
        );
        return E("Invoice", content.ToArray());
    }
}
