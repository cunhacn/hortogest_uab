/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text;
using HortoGest.Api.Tests.Support;
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Data.Entities.Plt;
using HortoGest.Infrastructure.Persistence;
using HortoGest.Infrastructure.Persistence.Setup;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HortoGest.Api.Tests;

/// <summary>
/// Regras de negócio e integridade aplicadas na gravação (ADR-041), verificadas no MySQL. Corre numa base própria só com
/// dados de referência; cada passo usa um contexto novo (uma transação) e o resultado de todos os passos é gravado em
/// db/out/db_test_results_mysql.csv.
/// </summary>
[Collection("api")]
public sealed class RulesTests(ApiFactory api)
{
    private const string Db = "hortogest_it_rules";
    private static readonly Guid Seller = Guid.Parse("00000000-0000-7000-8000-000000000001"),
        Board = Guid.Parse("00000000-0000-7000-8000-000000000002");
    private static readonly Guid Pos = Guid.Parse("00000000-0000-7000-8000-0000000000d1");
    private static readonly Guid F1 = G("f1"),
        F2 = G("f2"),
        F3 = G("f3"),
        Maint = G("e1"),
        NoCredit = G("b1"),
        Credit = G("b2"),
        Fr1 = G("a001"),
        Ft1 = G("a101"),
        Lot = G("d001"),
        Exp = G("e101");

    private static Guid G(string tail) =>
        Guid.Parse("00000000-0000-7000-8000-" + tail.PadLeft(12, '0'));

    private readonly List<(string Name, bool Ok, string Detail)> _results = [];
    private DatabaseTarget Target => ApiFactory.Target(Db);

    private HortoGestDbContext New() =>
        api.Services.GetRequiredService<TenantDbFactory>().Create(Target);

    private static DateTime Now => DateTime.UtcNow;
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    private async Task Ok(string name, Func<HortoGestDbContext, Task> act)
    {
        await using var db = New();
        try
        {
            await act(db);
            await db.SaveChangesAsync();
            _results.Add((name, true, "ok"));
        }
        catch (Exception ex)
        {
            _results.Add((name, false, Message(ex)));
        }
    }

    /// <summary>Espera recusa: código de regra (FPL-…, FSSR-…) nas violações, ou qualquer recusa das restrições declarativas (ck_/ux_).</summary>
    private async Task Err(string name, string pattern, Func<HortoGestDbContext, Task> act)
    {
        await using var db = New();
        try
        {
            await act(db);
            await db.SaveChangesAsync();
            _results.Add((name, false, $"esperava erro \"{pattern}\" mas a operação foi aceite"));
        }
        catch (Exception ex)
        {
            var msg = Message(ex);
            var declarative =
                pattern.StartsWith("ck_", StringComparison.Ordinal)
                || pattern.StartsWith("ux_", StringComparison.Ordinal);
            var ok =
                msg.Contains(pattern, StringComparison.OrdinalIgnoreCase)
                || (
                    declarative
                    && HortoGest.Infrastructure.DbErrors.ToViolations(ex) is { Count: > 0 }
                );
            _results.Add((name, ok, msg));
        }
    }

    private async Task True(string name, Func<HortoGestDbContext, Task<bool>> q)
    {
        await using var db = New();
        try
        {
            var v = await q(db);
            _results.Add((name, v, v ? "ok" : "condição falsa"));
        }
        catch (Exception ex)
        {
            _results.Add((name, false, Message(ex)));
        }
    }

    private static string Message(Exception ex)
    {
        var sb = new StringBuilder();
        for (var e = ex; e is not null; e = e.InnerException)
            sb.Append(e.Message).Append(" | ");
        if (ex is DomainException de)
            sb.Append(string.Join(",", de.Violations.Select(v => v.RuleId)));
        return sb.ToString();
    }

    /// <summary>Documento e a sua certificação (DOCUMENT_CERTIFICATION, ADR-FSS-01): a numeração e a série ficam no facto da certificação.</summary>
    private static (SalesDocument Doc, DocumentCertification Cert) Doc(
        int ser,
        string type,
        int no,
        string docNo,
        decimal net,
        decimal tax,
        decimal gross,
        Guid? buyer = null,
        string terms = "CASH",
        DateOnly? due = null,
        DateOnly? date = null,
        Guid? uid = null,
        Guid? reference = null,
        string? reason = null,
        Guid? landing = null
    )
    {
        var d = NewDoc(
            ser,
            type,
            net,
            tax,
            gross,
            buyer,
            terms,
            due,
            date,
            uid,
            reference,
            reason,
            landing
        );
        return (
            d,
            new DocumentCertification
            {
                DceUid = Guid.CreateVersion7(),
                DceSdcUid = d.SdcUid,
                DceSerId = ser,
                DceNumber = no,
                DceDocumentNo = docNo,
            }
        );
    }

    private static SalesDocument NewDoc(
        int ser,
        string type,
        decimal net,
        decimal tax,
        decimal gross,
        Guid? buyer,
        string terms,
        DateOnly? due,
        DateOnly? date,
        Guid? uid,
        Guid? reference,
        string? reason,
        Guid? landing
    ) =>
        new()
        {
            SdcUid = uid ?? Guid.CreateVersion7(),
            SdcDocType = type,
            SdcDocumentDate = date ?? Today,
            SdcSystemEntryAt = Now,
            SdcLndUid = landing,
            SdcBuyUid = buyer,
            SdcCustomerTaxId = "999999999",
            SdcCustomerName = "Consumidor",
            SdcPaymentTerms = terms,
            SdcDueDate = due,
            SdcNetTotal = net,
            SdcTaxPayable = tax,
            SdcGrossTotal = gross,
            SdcOperatorUsrId = Seller,
            SdcReferenceSdcUid = reference,
            SdcReason = reason,
            SdcOriginDevId = ser == 1001 ? Pos : null, // a série 1001 é do POS (FSSR-004: série do próprio dispositivo)
        };

    /// <summary>Documento certificado com uma linha (FSS-RF-011: só os recibos não têm linhas).</summary>
    private static void AddDoc(
        HortoGestDbContext db,
        (SalesDocument Doc, DocumentCertification Cert) x,
        decimal quantity = 1
    )
    {
        var d = x.Doc;
        db.SalesDocument.Add(d);
        db.DocumentCertification.Add(x.Cert);
        db.SalesDocumentLine.Add(
            new SalesDocumentLine
            {
                SdlSdcUid = d.SdcUid,
                SdlLineNo = 1,
                SdlPrdId = 1,
                SdlProductCode = "CRP-CX",
                SdlDescription = "Carapau fresco — caixa",
                SdlQuantity = quantity,
                SdlUomCode = "BX",
                SdlUnitPriceBase = d.SdcNetTotal / quantity,
                SdlUnitPrice = d.SdcNetTotal / quantity,
                SdlLineNetAmount = d.SdcNetTotal,
                SdlTxrId = 1,
                SdlTaxPercent = 14,
                SdlTaxAmount = d.SdcTaxPayable,
            }
        );
    }

    private static Fishing Trip(
        string code,
        int vessel,
        DateTime dep,
        DateTime ret,
        Guid? uid = null
    ) =>
        new()
        {
            FisUid = uid ?? Guid.CreateVersion7(),
            FisCode = code,
            FisVslId = vessel,
            FisPlannedDepartureAt = dep,
            FisPlannedReturnAt = ret,
            FisDeparturePorId = 1,
            FisMasterEmpId = uid is null ? null : 1001,
        };

    /// <summary>Estado derivado da pesca (vw_fishing_status, ADR-053).</summary>
    private static async Task<string?> Status(HortoGestDbContext db, string code) =>
        await db
            .Fishing.AsNoTracking()
            .Where(f => f.FisCode == code)
            .Select(f => f.StatusView!.Status)
            .FirstOrDefaultAsync();

    /// <summary>Mudança de estado da embarcação (facto VESSEL_STATUS_CHANGE, UC-FPS-04).</summary>
    private static async Task VesselStatus(HortoGestDbContext db, int vessel, int to)
    {
        var from = await db
            .VwVesselStatus.AsNoTracking()
            .Where(v => v.VslId == vessel)
            .Select(v => (int?)v.VssId)
            .FirstOrDefaultAsync();
        db.VesselStatusChange.Add(
            new VesselStatusChange
            {
                VscVslId = vessel,
                VscFromVssId = from,
                VscToVssId = to,
                VscChangedAt = DateTime.UtcNow,
                VscReason = "Teste",
            }
        );
    }

    [Fact]
    public async Task Business_rules_hold_on_save_ADR_041()
    {
        await DatabaseSetup.CreateTenantDatabaseAsync(Target, demo: false, drop: true);

        // ------------------------------------------------------------ fixtures (sem regras: dados já consistentes)
        await using (
            var db = api.Services.GetRequiredService<TenantDbFactory>().Create(Target, rules: false)
        )
        {
            db.AppUser.AddRange(
                new AppUser
                {
                    UsrId = Seller,
                    UsrUsername = "vendedora1",
                    UsrDisplayName = "Vendedora 1",
                    UsrEmail = "v1@hortomar.test",
                },
                new AppUser
                {
                    UsrId = Board,
                    UsrUsername = "direcao",
                    UsrDisplayName = "Direção",
                    UsrEmail = "dir@hortomar.test",
                }
            );
            db.UserCredential.AddRange(
                new UserCredential
                {
                    UcrUsrId = Seller,
                    UcrTwoFactorEnabled = true,
                    UcrChangedAt = Now,
                },
                new UserCredential
                {
                    UcrUsrId = Board,
                    UcrTwoFactorEnabled = true,
                    UcrChangedAt = Now,
                }
            );
            db.Device.Add(
                new Device
                {
                    DevId = Pos,
                    DevName = "POS-DOCA-01",
                    DevDeviceType = "POS",
                    DevModel = "Sunmi V2 PRO",
                }
            );
            db.DeviceApproval.Add(
                new DeviceApproval
                {
                    DapDevId = Pos,
                    DapDecision = "APPROVED",
                    DapDecidedAt = Now,
                }
            );
            db.Company.AddRange(
                new Company
                {
                    CpyId = 1001,
                    CpyPartyType = 'O',
                    CpyName = "Hortomar, Lda.",
                    CpyTaxId = "5000000001",
                },
                new Company
                {
                    CpyId = 1002,
                    CpyPartyType = 'P',
                    CpyName = "Sócio A",
                    CpyTaxId = "0000000002",
                },
                new Company
                {
                    CpyId = 1003,
                    CpyPartyType = 'P',
                    CpyName = "Sócio B",
                    CpyTaxId = "0000000003",
                },
                new Company
                {
                    CpyId = 1004,
                    CpyPartyType = 'O',
                    CpyName = "Combustíveis Teste, SA",
                    CpyTaxId = "5000000004",
                }
            );
            db.CompanyOwner.Add(new CompanyOwner { CowId = 1001, CowCpyId = 1001 });
            db.CompanyPartner.AddRange(
                new CompanyPartner { CppId = 1002, CppCpyId = 1002 },
                new CompanyPartner { CppId = 1003, CppCpyId = 1003 },
                new CompanyPartner { CppId = 1004, CppCpyId = 1004 }
            );
            db.Bank.Add(
                new Bank
                {
                    BnkId = 1001,
                    BnkName = "Banco Teste",
                    BnkBic = "BTSTAOLU",
                }
            );
            Vessel V(int id, string? imo, string name, string reg, int vlc, int vss) =>
                new()
                {
                    VslId = id,
                    VslImoNo = imo,
                    VslName = name,
                    VslRegistrationNo = reg,
                    VslVstId = 1,
                    VslMainFgtId = 1,
                    VslLengthOverallM = 24,
                    VslBreadthM = 6.5m,
                    VslVenId = 1,
                    VslCrewCapacity = 20,
                    VslCowId = 1001,
                    VslVlcId = vlc,
                };
            db.Vessel.AddRange(
                V(1001, "9074729", "Hortomar I", "LDA-1234-PC", 3, 3),
                V(1002, null, "Hortomar II", "LDA-5678-PC", 3, 3),
                V(1003, null, "Projeto III", "LDA-0003-PC", 2, 2)
            );
            // estado inicial de cada embarcação (facto VESSEL_STATUS_CHANGE, ADR-FPS-06)
            foreach (var (vsl, vss) in new[] { (1001, 3), (1002, 3), (1003, 2) })
                db.VesselStatusChange.Add(
                    new VesselStatusChange
                    {
                        VscVslId = vsl,
                        VscToVssId = vss,
                        VscChangedAt = Now.AddDays(-90),
                        VscReason = "Estado inicial",
                    }
                );
            db.CostCenter.Add(
                new CostCenter
                {
                    CctId = 1001,
                    CctCode = "CC-HM1",
                    CctName = "Hortomar I",
                    CctCenterType = "VESSEL",
                    CctVslId = 1001,
                }
            );
            db.CompanySupplier.Add(new CompanySupplier { CsuId = 1001, CsuCpyId = 1004 });
            await db.SaveChangesAsync();
            var types = await db
                .CertificateType.Where(c =>
                    c.CetCode == "FISHING_LICENSE" || c.CetCode == "SEAWORTHINESS"
                )
                .ToListAsync();
            foreach (var c in types)
                db.VesselCertificate.Add(
                    new VesselCertificate
                    {
                        VceVslId = 1001,
                        VceCetId = c.CetId,
                        VceNumber = "LIC-" + c.CetCode,
                        VceValidFrom = Today.AddDays(-30),
                        VceValidTo = Today.AddDays(c.CetCode == "FISHING_LICENSE" ? 200 : 300),
                    }
                );
            db.VesselEvents.Add(
                new VesselEvents
                {
                    VseUid = Maint,
                    VseVslId = 1001,
                    VseVetId = 3,
                    VseVlcId = 3,
                    VseDescription = "Manutenção preventiva anual",
                    VseIsPlanned = true,
                    VseStatus = "DONE",
                    VseStartAt = Now.AddDays(-60),
                    VseEndAt = Now.AddDays(-59),
                }
            );
            db.VesselMaintenanceEvent.Add(
                new VesselMaintenanceEvent { VmeVseUid = Maint, VmeMaintenanceType = "PREVENTIVE" }
            );
            db.VesselTanksDetails.Add(
                new VesselTanksDetails
                {
                    VtdId = 1001,
                    VtdVslId = 1001,
                    VtdName = "Porão 1",
                    VtdTankType = "FISH_HOLD",
                    VtdPreservation = "ICE",
                    VtdVolumeM3 = 40,
                    VtdKgPerM3 = 800,
                }
            );
            Employee E(int id, string no, string name, int ejc, string status, DateOnly hire) =>
                new()
                {
                    EmpId = id,
                    EmpNumber = no,
                    EmpFullName = name,
                    EmpEptId = 2,
                    EmpEjcId = ejc,
                    EmpHireDate = hire,
                    EmpStatus = status,
                    EmpSeafarerBookExpiry = new(2035, 1, 1),
                    EmpTerminationDate = status == "TERMINATED" ? new(2021, 1, 1) : null,
                }; // FPL-021 e FPS-RF-003
            db.Employee.AddRange(
                E(1001, "E1001", "Mestre Teste", 1, "ACTIVE", new(2024, 1, 1)),
                E(1002, "E1002", "Marinheiro Um", 4, "ACTIVE", new(2024, 1, 1)),
                E(1003, "E1003", "Marinheiro Antigo", 4, "TERMINATED", new(2020, 1, 1)),
                E(1004, "E1004", "Marinheiro Ausente", 4, "ACTIVE", new(2024, 1, 1))
            );
            await db.SaveChangesAsync();
        }

        // ------------------------------------------------------------ integridade básica
        await Ok("Conta bancária com IBAN válido", db =>
        {
            db.BankAccount.Add(
                new BankAccount
                {
                    BkaId = 1001,
                    BkaCpyId = 1001,
                    BkaBnkId = 1001,
                    BkaIban = "AO30004000001234567890123",
                }
            );
            return Task.CompletedTask;
        });
        await Err("IMO com dígito de controlo errado é rejeitado", "ck_vsl_imo_no", db =>
        {
            db.Vessel.Add(
                new Vessel
                {
                    VslImoNo = "9074728",
                    VslName = "X",
                    VslRegistrationNo = "X-1",
                    VslVstId = 1,
                    VslLengthOverallM = 10,
                    VslBreadthM = 3,
                    VslVenId = 1,
                    VslCowId = 1001,
                    VslVlcId = 3,
                }
            );
            return Task.CompletedTask;
        });
        await Err("IBAN inválido é rejeitado (ISO 13616)", "ck_bka_iban", db =>
        {
            db.BankAccount.Add(
                new BankAccount
                {
                    BkaCpyId = 1001,
                    BkaBnkId = 1001,
                    BkaIban = "AO31004000001234567890123",
                }
            );
            return Task.CompletedTask;
        });
        await Err("Conta bancária exige exatamente um titular", "ck_bka_owner", db =>
        {
            db.BankAccount.Add(
                new BankAccount { BkaBnkId = 1001, BkaIban = "AO16005500009876543210177" }
            );
            return Task.CompletedTask;
        });
        await Err("Telefone fora do formato E.164 é rejeitado", "ck_cpy_phone", db =>
        {
            db.Company.Add(
                new Company
                {
                    CpyName = "Tel",
                    CpyPhone = "923000000",
                    CpyPartyType = 'O',
                }
            );
            return Task.CompletedTask;
        });

        // ------------------------------------------------------------ sócios (FPL-008/009/018)
        await Ok("Sócios com 60% + 40%", db =>
        {
            db.VesselPartners.AddRange(
                new VesselPartners
                {
                    VspVslId = 1001,
                    VspCppId = 1002,
                    VspSharePercent = 60,
                    VspStartDate = new(2025, 1, 1),
                },
                new VesselPartners
                {
                    VspVslId = 1001,
                    VspCppId = 1003,
                    VspSharePercent = 40,
                    VspStartDate = new(2025, 1, 1),
                }
            );
            return Task.CompletedTask;
        });
        await True("FPL-018: histórico de quotas criado automaticamente", async db =>
            await db.VesselPartnersHistory.CountAsync(h =>
                h.VphVslId == 1001 && h.VphChangeType == "ENTRY"
            ) == 2
        );
        await Err("FPL-009: soma das quotas diferente de 100% é rejeitada", "FPL-009", db =>
        {
            db.VesselPartners.Add(
                new VesselPartners
                {
                    VspVslId = 1001,
                    VspCppId = 1004,
                    VspSharePercent = 10,
                    VspStartDate = Today,
                }
            );
            return Task.CompletedTask;
        });
        await Err(
            "FPL-008: o mesmo sócio não pode ter duas quotas ativas",
            "ux_vsp_active_partner",
            db =>
            {
                db.VesselPartners.Add(
                    new VesselPartners
                    {
                        VspVslId = 1001,
                        VspCppId = 1002,
                        VspSharePercent = 5,
                        VspStartDate = Today,
                    }
                );
                return Task.CompletedTask;
            }
        );
        await Ok("FPL-009: redistribuição de quotas na mesma gravação é aceite", async db =>
        {
            foreach (var p in await db.VesselPartners.Where(p => p.VspVslId == 1001).ToListAsync())
                p.VspSharePercent = 50;
        });

        // ------------------------------------------------------------ ciclo de vida (FPL-001/016)
        await Err(
            "FPL-001: transitar de fase sem eventos na fase atual é rejeitado",
            "FPL-001",
            async db => (await db.Vessel.FindAsync(1003))!.VslVlcId = 3
        );
        await Err("FPL-016: saltar fases do ciclo de vida é rejeitado", "FPL-016", async db =>
            (await db.Vessel.FindAsync(1003))!.VslVlcId = 4
        );

        // ------------------------------------------------------------ elegibilidade (FPL-002/006/007/010)
        await Ok("Pesca válida criada", db =>
        {
            db.Fishing.Add(Trip("P-T-1", 1001, Now.AddDays(1), Now.AddHours(36), F1));
            return Task.CompletedTask;
        });
        await True("Pesca criada como PLANNED (estado derivado)", async db =>
            await Status(db, "P-T-1") == "PLANNED"
        );
        await Err(
            "FPL-006: embarcação sem licença/certificados não pode ter pescas",
            "FPL-006",
            db =>
            {
                db.Fishing.Add(Trip("P-T-X", 1002, Now.AddDays(2), Now.AddDays(3)));
                return Task.CompletedTask;
            }
        );
        await Err(
            "FPL-010: embarcação sem manutenção preventiva recente não pode ter pescas",
            "FPL-010",
            db =>
            {
                db.Fishing.Add(Trip("P-T-X", 1002, Now.AddDays(2), Now.AddDays(3)));
                return Task.CompletedTask;
            }
        );
        await Err("FPL-007: pesca a menos de 7 dias do fim da licença é rejeitada", "FPL-007", db =>
        {
            db.Fishing.Add(
                Trip(
                    "P-T-L",
                    1001,
                    Today.AddDays(196).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
                    Today.AddDays(197).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)
                )
            );
            return Task.CompletedTask;
        });
        await Err("Regresso planeado anterior à partida é rejeitado", "FPS-RF-002.a", db =>
        {
            db.Fishing.Add(Trip("P-T-S", 1001, Now.AddDays(3), Now.AddDays(2)));
            return Task.CompletedTask;
        });
        await True("Sem violações para embarcação elegível", async db =>
            (
                await HortoGest.Modules.Fps.Services.FpsChecks.EligibilityAsync(
                    db,
                    1001,
                    Now.AddDays(1)
                )
            ).Count == 0
        );

        // ------------------------------------------------------------ FPL-005: estado da embarcação e pescas pendentes
        await Ok("Embarcação entra em manutenção", db => VesselStatus(db, 1001, 5));
        await True(
            "FPL-005: pescas planeadas ficam PENDING (derivado do estado da embarcação)",
            async db => await Status(db, "P-T-1") == "PENDING"
        );
        await True("Mudança de estado da embarcação registada", async db =>
            await db.VesselStatusChange.CountAsync(s => s.VscVslId == 1001 && s.VscToVssId == 5)
            >= 1
        );
        await Err(
            "PLTR-004: o histórico de estados da embarcação é só de acréscimo",
            "PLTR-004",
            async db =>
                (
                    await db
                        .VesselStatusChange.OrderByDescending(s => s.VscId)
                        .FirstAsync(s => s.VscVslId == 1001)
                ).VscToVssId = 3
        );
        await Ok("Embarcação volta a operacional", db => VesselStatus(db, 1001, 3));
        await True("FPL-005: pescas pendentes regressam a PLANNED", async db =>
            await Status(db, "P-T-1") == "PLANNED"
        );
        await Ok("Embarcação avaria", db => VesselStatus(db, 1001, 4));
        await True("FPL-005: cancelamento automático no dia da pesca", async db =>
            (
                await new HortoGest.Modules.Fps.Services.CancellationService(
                    db
                ).CancelOverduePendingAsync(Now.AddDays(2), default)
            ).Count >= 1
        );
        await True("Pesca cancelada pelo agendador (motivo OVERDUE)", async db =>
            await db.FishingCancellation.AsNoTracking().FirstOrDefaultAsync(c => c.FcnFisUid == F1)
                is { FcnReasonCode: "OVERDUE", FcnSource: "SCHEDULER" }
            && await Status(db, "P-T-1") == "CANCELLED"
        );
        await Err("PLTR-004: um cancelamento não pode ser desfeito", "PLTR-004", async db =>
            db.FishingCancellation.Remove(
                await db.FishingCancellation.FirstAsync(c => c.FcnFisUid == F1)
            )
        );
        await Err("Embarcação avariada impede novas pescas (FPL-002)", "FPL-002", db =>
        {
            db.Fishing.Add(Trip("P-T-B", 1001, Now.AddDays(5), Now.AddDays(6)));
            return Task.CompletedTask;
        });
        await Ok("Embarcação operacional", db => VesselStatus(db, 1001, 3));
        await Ok("Duas pescas seguidas e uma ausência", db =>
        {
            db.Fishing.AddRange(
                Trip("P-T-2", 1001, Now.AddDays(3), Now.AddDays(3).AddHours(12), F2),
                Trip("P-T-3", 1001, Now.AddDays(3).AddHours(20), Now.AddDays(4).AddHours(6), F3)
            );
            db.EmployeeAbsence.Add(
                new EmployeeAbsence
                {
                    EabEmpId = 1004,
                    EabAbsenceType = "VACATION",
                    EabStartDate = Today.AddDays(2),
                    EabEndDate = Today.AddDays(5),
                }
            );
            return Task.CompletedTask;
        });

        // ------------------------------------------------------------ tripulação (FPL-003/004/012)
        FishingCrew Crew(Guid fis, int emp, int ejc) =>
            new()
            {
                FscFisUid = fis,
                FscEmpId = emp,
                FscEjcId = ejc,
            };
        await Ok("Escalar mestre ativo", db =>
        {
            db.FishingCrew.Add(Crew(F2, 1001, 1));
            return Task.CompletedTask;
        });
        await Err(
            "FPL-003: tripulante sem 12 h de repouso entre pescas é rejeitado",
            "FPL-003",
            db =>
            {
                db.FishingCrew.Add(Crew(F3, 1001, 1));
                return Task.CompletedTask;
            }
        );
        await Err("FPL-004: empregado inativo não pode ser escalado", "FPL-004", db =>
        {
            db.FishingCrew.Add(Crew(F2, 1003, 4));
            return Task.CompletedTask;
        });
        await Err(
            "FPL-012: empregado com ausência no período não pode ser escalado",
            "FPL-012",
            db =>
            {
                db.FishingCrew.Add(Crew(F2, 1004, 4));
                return Task.CompletedTask;
            }
        );
        await Ok("Escalar marinheiro ativo", db =>
        {
            db.FishingCrew.Add(Crew(F2, 1002, 4));
            return Task.CompletedTask;
        });

        // ------------------------------------------------------------ máquina de estados da pesca
        await Err("PLANNED → COMPLETED é uma transição inválida", "FPS-STATE", db =>
        {
            db.FishingCompletion.Add(
                new FishingCompletion
                {
                    FcmUid = Guid.CreateVersion7(),
                    FcmFisUid = F2,
                    FcmActualReturnAt = Now,
                    FcmLandingPorId = 1,
                }
            );
            return Task.CompletedTask;
        });
        await Err("Cancelar exige motivo", "FPS-RF-002.f", db =>
        {
            db.FishingCancellation.Add(
                new FishingCancellation
                {
                    FcnUid = Guid.CreateVersion7(),
                    FcnFisUid = F3,
                    FcnReasonCode = "",
                    FcnSource = "MANUAL",
                    FcnCancelledAt = Now,
                }
            );
            return Task.CompletedTask;
        });
        // FPL-013: mestre presente e tripulação mínima — esta empresa de teste opera com 2 tripulantes
        await Ok("Tripulação mínima da empresa: 2", async db =>
            (await db.SystemParameter.FirstAsync(p => p.ParCode == "FPS_MIN_CREW")).ParValue = "2"
        );
        Guid Dep = G("fd01");
        await Ok("Iniciar pesca: partida com as presenças (PLANNED → IN_PROGRESS)", db =>
        {
            db.FishingDeparture.Add(
                new FishingDeparture
                {
                    FdpUid = Dep,
                    FdpFisUid = F2,
                    FdpActualDepartureAt = Now.AddDays(3),
                    FdpDeparturePorId = 1,
                    FdpMasterEmpId = 1001,
                }
            );
            db.DepartureAttendance.AddRange(
                new DepartureAttendance
                {
                    DatUid = Guid.CreateVersion7(),
                    DatFdpUid = Dep,
                    DatEmpId = 1001,
                    DatEjcId = 1,
                    DatPresent = true,
                },
                new DepartureAttendance
                {
                    DatUid = Guid.CreateVersion7(),
                    DatFdpUid = Dep,
                    DatEmpId = 1002,
                    DatEjcId = 4,
                    DatPresent = true,
                }
            );
            return Task.CompletedTask;
        });
        await True("Pesca em curso (estado derivado da partida)", async db =>
            await Status(db, "P-T-2") == "IN_PROGRESS"
        );
        await Err("PLTR-004: a partida registada não pode ser alterada", "PLTR-004", async db =>
            (await db.FishingDeparture.FindAsync(Dep))!.FdpActualDepartureAt = Now.AddDays(4)
        );
        await Err("FPL-020: estimativa acima da capacidade do tanque é rejeitada", "FPL-020", db =>
        {
            db.FishingTanksVolumes.Add(
                new FishingTanksVolumes
                {
                    FtvFisUid = F2,
                    FtvVtdId = 1001,
                    FtvFshId = 1,
                    FtvFillPercent = 100,
                    FtvEstimatedVolumeM3 = 45,
                    FtvEstimatedWeightKg = 36000,
                    FtvRecordedAt = Now,
                }
            );
            return Task.CompletedTask;
        });
        await Ok("Registar produção estimada", db =>
        {
            db.FishingTanksVolumes.Add(
                new FishingTanksVolumes
                {
                    FtvFisUid = F2,
                    FtvVtdId = 1001,
                    FtvFshId = 1,
                    FtvFillPercent = 75,
                    FtvEstimatedVolumeM3 = 30,
                    FtvEstimatedWeightKg = 24000,
                    FtvEstimatedBoxes = 960,
                    FtvRecordedAt = Now,
                }
            );
            return Task.CompletedTask;
        });
        await Ok("Finalizar pesca (IN_PROGRESS → COMPLETED)", db =>
        {
            db.FishingCompletion.Add(
                new FishingCompletion
                {
                    FcmUid = Guid.CreateVersion7(),
                    FcmFisUid = F2,
                    FcmActualReturnAt = Now.AddDays(3).AddHours(14),
                    FcmLandingPorId = 1,
                }
            );
            // FPL-014: leitura final de combustível
            db.FishingDetails.Add(
                new FishingDetails
                {
                    FsdUid = Guid.CreateVersion7(),
                    FsdFisUid = F2,
                    FsdRecordedAt = Now.AddDays(3).AddHours(14),
                    FsdPhase = "ARRIVAL",
                    FsdFuelLevelL = 800,
                }
            );
            return Task.CompletedTask;
        });
        await True("Pesca concluída (estado derivado do fim)", async db =>
            await Status(db, "P-T-2") == "COMPLETED"
        );
        await True(
            "Sincronização: alterações de FISHING no CHANGE_LOG com âmbito da embarcação",
            async db =>
            {
                var l = await db
                    .ChangeLog.AsNoTracking()
                    .Where(c => c.ChgTableName == "FISHING")
                    .ToListAsync();
                return l.Count >= 3 && l.All(c => c.ChgScopeVslId == 1001);
            }
        );
        await True(
            "Concorrência otimista: ROW_VERSION incrementado e UPDATED_AT preenchido",
            async db =>
                await db
                    .VesselPartners.AsNoTracking()
                    .FirstAsync(p => p.VspVslId == 1001 && p.VspCppId == 1002)
                    is { VspRowVersion: >= 2, VspUpdatedAt: not null }
        );

        // ------------------------------------------------------------ FSS: séries, documentos, crédito
        await Ok("Séries e compradores", db =>
        {
            db.InvoiceSeries.AddRange(
                new InvoiceSeries
                {
                    SerId = 1001,
                    SerCode = "HGPOS1FR2026",
                    SerDocType = "FR",
                    SerSeriesYear = 2026,
                    SerDevId = Pos,
                    SerStatus = "ACTIVE",
                },
                new InvoiceSeries
                {
                    SerId = 1002,
                    SerCode = "HGFT2026",
                    SerDocType = "FT",
                    SerSeriesYear = 2026,
                    SerStatus = "ACTIVE",
                },
                new InvoiceSeries
                {
                    SerId = 1003,
                    SerCode = "HGNC2026",
                    SerDocType = "NC",
                    SerSeriesYear = 2026,
                    SerStatus = "ACTIVE",
                }
            );
            db.Buyer.AddRange(
                new Buyer
                {
                    BuyUid = NoCredit,
                    BuyCode = "P001",
                    BuyFullName = "Peixeira Sem Crédito",
                    BuySex = 2,
                },
                new Buyer
                {
                    BuyUid = Credit,
                    BuyCode = "P002",
                    BuyFullName = "Peixeira Com Crédito",
                    BuySex = 2,
                    BuyTaxId = "5417000001",
                }
            );
            // autorização de crédito da Direção (BUYER_CREDIT, UC-FSS-09a)
            db.BuyerCredit.Add(
                new BuyerCredit
                {
                    BcrUid = Guid.CreateVersion7(),
                    BcrBuyUid = Credit,
                    BcrCreditLimit = 100000,
                    BcrTermDays = 7,
                    BcrValidFrom = Today.AddDays(-60),
                    BcrAuthorizedBy = Board,
                    BcrAuthorizedAt = Now,
                }
            );
            return Task.CompletedTask;
        });
        await Ok("Emitir fatura-recibo FR n.º 1", db =>
        {
            var (d, c) = Doc(
                1001,
                "FR",
                1,
                "FR HGPOS1FR2026/1",
                100000,
                14000,
                114000,
                NoCredit,
                uid: Fr1
            );
            db.SalesDocument.Add(d);
            db.DocumentCertification.Add(c);
            db.SalesDocumentLine.Add(
                new SalesDocumentLine
                {
                    SdlSdcUid = Fr1,
                    SdlLineNo = 1,
                    SdlPrdId = 1,
                    SdlProductCode = "CRP-CX",
                    SdlDescription = "Carapau fresco — caixa",
                    SdlQuantity = 4,
                    SdlUomCode = "BX",
                    SdlUnitPriceBase = 25000,
                    SdlUnitPrice = 25000,
                    SdlLineNetAmount = 100000,
                    SdlTxrId = 1,
                    SdlTaxPercent = 14,
                    SdlTaxAmount = 14000,
                }
            );
            // FSS-RF-003: a fatura-recibo é paga pelo total
            db.Payment.Add(
                new Payment
                {
                    PayUid = Guid.CreateVersion7(),
                    PayReceiptSdcUid = Fr1,
                    PayPaidAt = Now,
                    PayAmount = 114000,
                    PayPmtId = 1,
                }
            );
            return Task.CompletedTask;
        });
        await True("Série avança para o número 2 (derivado da última certificação)", async db =>
            await db.DocumentCertification.Where(c => c.DceSerId == 1001).MaxAsync(c => c.DceNumber)
                + 1
            == 2
        );
        await Err("FSSR-004: número fora de sequência é rejeitado", "FSSR-004", db =>
        {
            AddDoc(db, Doc(1001, "FR", 3, "FR HGPOS1FR2026/3", 100, 14, 114));
            return Task.CompletedTask;
        });
        await Err("FSSR-004: tipo de documento diferente do da série é rejeitado", "FSSR-004", db =>
        {
            AddDoc(db, Doc(1001, "FT", 2, "FT HGPOS1FR2026/2", 100, 14, 114));
            return Task.CompletedTask;
        });
        await Err(
            "Totais incoerentes (bruto ≠ líquido + imposto) são rejeitados",
            "ck_sdc_totals",
            db =>
            {
                AddDoc(db, Doc(1001, "FR", 2, "FR HGPOS1FR2026/2", 100, 14, 120));
                return Task.CompletedTask;
            }
        );
        await Err(
            "FSSR-004: alterar totais de documento emitido é rejeitado",
            "FSSR-004",
            async db =>
            {
                var d = await db.SalesDocument.FindAsync(Fr1);
                d!.SdcNetTotal = 90000;
                d.SdcGrossTotal = 104000;
            }
        );
        await Err("FSSR-004: eliminar documento é rejeitado", "FSSR-004", async db =>
            db.SalesDocument.Remove((await db.SalesDocument.FindAsync(Fr1))!)
        );
        await Err(
            "FSSR-004: alterar linhas de documento emitido é rejeitado",
            "FSSR-004",
            async db =>
                (await db.SalesDocumentLine.FirstAsync(l => l.SdlSdcUid == Fr1)).SdlQuantity = 5
        );
        await Err("FSSR-013: linha isenta sem motivo de isenção é rejeitada", "FSSR-013", db =>
        {
            db.SalesDocumentLine.Add(
                new SalesDocumentLine
                {
                    SdlSdcUid = Fr1,
                    SdlLineNo = 2,
                    SdlPrdId = 1,
                    SdlProductCode = "CRP-CX",
                    SdlDescription = "x",
                    SdlQuantity = 1,
                    SdlUomCode = "BX",
                    SdlUnitPriceBase = 1,
                    SdlUnitPrice = 1,
                    SdlLineNetAmount = 1,
                    SdlTxrId = 2,
                    SdlTaxPercent = 0,
                    SdlTaxAmount = 0,
                }
            );
            return Task.CompletedTask;
        });
        await Ok("Assinar documento (assinatura acrescentada uma vez)", async db =>
        {
            var c = await db.DocumentCertification.FirstAsync(x => x.DceSdcUid == Fr1);
            c.DceJwsSignature = "eyJhbGciOiJSUzI1NiJ9.teste.assinatura";
            c.DceSigningKeyVersion = 1;
            c.DceSignedAt = Now;
        });
        await Err("FSSR-005: substituir assinatura é rejeitado", "FSSR-005", async db =>
            (await db.DocumentCertification.FirstAsync(x => x.DceSdcUid == Fr1)).DceJwsSignature =
                "outra"
        );
        await Err("FSSR-004: alterar a numeração certificada é rejeitado", "FSSR-004", async db =>
            (await db.DocumentCertification.FirstAsync(x => x.DceSdcUid == Fr1)).DceNumber = 7
        );
        await Err("Anulação exige motivo", "FSS-RF-012", db =>
        {
            db.DocumentCancellation.Add(
                new DocumentCancellation
                {
                    DcaUid = Guid.CreateVersion7(),
                    DcaSdcUid = Fr1,
                    DcaReason = "",
                    DcaCancelledAt = Now,
                }
            );
            return Task.CompletedTask;
        });
        await Ok("Anular documento com motivo", db =>
        {
            db.DocumentCancellation.Add(
                new DocumentCancellation
                {
                    DcaUid = Guid.CreateVersion7(),
                    DcaSdcUid = Fr1,
                    DcaReason = "Erro na identificação do comprador",
                    DcaCancelledAt = Now,
                    DcaCancelledBy = Board,
                }
            );
            return Task.CompletedTask;
        });
        await True("Documento anulado (estado derivado A)", async db =>
            (
                await db.VwSalesDocumentStatus.AsNoTracking().FirstAsync(x => x.SdcUid == Fr1)
            ).DocStatus == "A"
        );
        await Err("FSSR-004: reverter anulação é rejeitado", "FSSR-004", async db =>
            db.DocumentCancellation.Remove(
                await db.DocumentCancellation.FirstAsync(x => x.DcaSdcUid == Fr1)
            )
        );

        await Err("FSSR-001: comprador não autorizado não compra a crédito", "FSSR-001", db =>
        {
            AddDoc(
                db,
                Doc(
                    1002,
                    "FT",
                    1,
                    "FT HGFT2026/1",
                    1000,
                    140,
                    1140,
                    NoCredit,
                    "CREDIT",
                    Today.AddDays(7)
                )
            );
            return Task.CompletedTask;
        });
        await Ok("Venda a crédito dentro do limite (FT n.º 1)", db =>
        {
            AddDoc(
                db,
                Doc(
                    1002,
                    "FT",
                    1,
                    "FT HGFT2026/1",
                    70000,
                    9800,
                    79800,
                    Credit,
                    "CREDIT",
                    Today.AddDays(7),
                    uid: Ft1
                )
            );
            return Task.CompletedTask;
        });
        await Err(
            "FSSR-002: venda a crédito acima do limite disponível é rejeitada",
            "FSSR-002",
            db =>
            {
                AddDoc(
                    db,
                    Doc(
                        1002,
                        "FT",
                        2,
                        "FT HGFT2026/2",
                        20000,
                        2800,
                        22800,
                        Credit,
                        "CREDIT",
                        Today.AddDays(7)
                    )
                );
                return Task.CompletedTask;
            }
        );
        // a fatura a crédito sem vencimento recebe-o da regra FSS-DUE (data + prazo do comprador): ck_sdc_credit_due fica só como garantia da base
        await Err(
            "FSSR-008: nota de crédito acima do valor do documento de origem é rejeitada",
            "FSSR-008",
            db =>
            {
                AddDoc(
                    db,
                    Doc(
                        1003,
                        "NC",
                        1,
                        "NC HGNC2026/1",
                        78947.37m,
                        11052.63m,
                        90000,
                        Credit,
                        reference: Ft1,
                        reason: "Devolução"
                    )
                );
                return Task.CompletedTask;
            }
        );
        await Err(
            "Nota de crédito sem documento de origem é rejeitada (regra da gravação antes da restrição ck_sdc_reference)",
            "FSSR-008",
            db =>
            {
                AddDoc(db, Doc(1003, "NC", 1, "NC HGNC2026/1", 10, 1.4m, 11.4m));
                return Task.CompletedTask;
            }
        );
        Guid P1 = G("c001"),
            P2 = G("c002");
        await Ok("Recebimentos de 50 000 e 30 000 Kz", db =>
        {
            db.Payment.AddRange(
                new Payment
                {
                    PayUid = P1,
                    PayBuyUid = Credit,
                    PayPaidAt = Now,
                    PayAmount = 50000,
                    PayPmtId = 1,
                },
                new Payment
                {
                    PayUid = P2,
                    PayBuyUid = Credit,
                    PayPaidAt = Now,
                    PayAmount = 30000,
                    PayPmtId = 1,
                }
            );
            return Task.CompletedTask;
        });
        await Ok("Imputar 50 000 Kz à FT n.º 1", db =>
        {
            db.PaymentAllocation.Add(
                new PaymentAllocation
                {
                    PalPayUid = P1,
                    PalSdcUid = Ft1,
                    PalAmount = 50000,
                }
            );
            return Task.CompletedTask;
        });
        await True("Saldo em dívida atualizado (29 800 Kz)", async db =>
            (await db.VwOpenItems.AsNoTracking().FirstAsync(o => o.SdcUid == Ft1)).OpenAmount
            == 29800
        );
        await Err("FSSR-009: imputar mais do que o valor em dívida é rejeitado", "FSSR-009", db =>
        {
            db.PaymentAllocation.Add(
                new PaymentAllocation
                {
                    PalPayUid = P2,
                    PalSdcUid = Ft1,
                    PalAmount = 30000,
                }
            );
            return Task.CompletedTask;
        });
        await Ok("Imputar o remanescente (29 800 Kz)", db =>
        {
            db.PaymentAllocation.Add(
                new PaymentAllocation
                {
                    PalPayUid = P2,
                    PalSdcUid = Ft1,
                    PalAmount = 29800,
                }
            );
            return Task.CompletedTask;
        });
        await True("Fatura liquidada sai da conta corrente", async db =>
            !await db.VwOpenItems.AsNoTracking().AnyAsync(o => o.SdcUid == Ft1)
        );
        await Ok("Venda a crédito antiga (vencida há 20 dias)", db =>
        {
            AddDoc(
                db,
                Doc(
                    1002,
                    "FT",
                    2,
                    "FT HGFT2026/2",
                    10000,
                    1400,
                    11400,
                    Credit,
                    "CREDIT",
                    Today.AddDays(-20),
                    Today.AddDays(-27)
                )
            );
            return Task.CompletedTask;
        });
        await Err(
            "FSSR-003: comprador com faturas vencidas há mais de 15 dias fica bloqueado",
            "FSSR-003",
            db =>
            {
                AddDoc(
                    db,
                    Doc(
                        1002,
                        "FT",
                        3,
                        "FT HGFT2026/3",
                        1000,
                        140,
                        1140,
                        Credit,
                        "CREDIT",
                        Today.AddDays(7)
                    )
                );
                return Task.CompletedTask;
            }
        );
        await True("Antiguidade: saldo vencido 1-30 dias = 11 400 Kz", async db =>
            (
                await db.VwReceivablesAging.AsNoTracking().FirstAsync(a => a.BuyCode == "P002")
            ).Overdue130 == 11400
        );

        // ------------------------------------------------------------ lote desembarcado (FSSR-007/014/015)
        await Ok("Lote com 100 caixas", db =>
        {
            db.Landing.Add(
                new Landing
                {
                    LndUid = Lot,
                    LndCode = "D-T-1",
                    LndFisUid = F2,
                    LndVslId = 1001,
                    LndPorId = 1,
                    LndLandedAt = Now,
                }
            );
            db.LandingItem.Add(
                new LandingItem
                {
                    LniLndUid = Lot,
                    LniPrdId = 1,
                    LniBoxes = 100,
                }
            );
            return Task.CompletedTask;
        });
        LotClosureItem Out(string type, decimal boxes, int? emp = null, string? reason = null) =>
            new()
            {
                LciUid = Guid.CreateVersion7(),
                LciLndUid = Lot,
                LciPrdId = 1,
                LciItemType = type,
                LciBoxes = boxes,
                LciEmpId = emp,
                LciReason = reason,
                LciOccurredAt = Now,
            };
        await Ok("Venda de 60 caixas do lote (FR n.º 2)", db =>
        {
            var (d, c) = Doc(
                1001,
                "FR",
                2,
                "FR HGPOS1FR2026/2",
                60000,
                8400,
                68400,
                NoCredit,
                landing: Lot
            );
            AddDoc(db, (d, c), 60);
            db.Payment.Add(
                new Payment
                {
                    PayUid = Guid.CreateVersion7(),
                    PayReceiptSdcUid = d.SdcUid,
                    PayPaidAt = Now,
                    PayAmount = 68400,
                    PayPmtId = 1,
                }
            );
            return Task.CompletedTask;
        });
        await Err("FSSR-007: saídas acima do desembarcado são rejeitadas", "FSSR-007", db =>
        {
            db.LotClosureItem.Add(Out("CREW_SHARE", 50, emp: 1002));
            return Task.CompletedTask;
        });
        await Err("Perdas exigem motivo", "FSSR-007", db =>
        {
            db.LotClosureItem.Add(Out("LOSS", 2));
            return Task.CompletedTask;
        });
        await True("Balanço do lote: 40 caixas por vender", async db =>
            (
                await db.VwLandingBalance.AsNoTracking().FirstAsync(b => b.LndCode == "D-T-1")
            ).RemainingBoxes == 40
        );
        await Err("FSSR-014: fechar lote com caixas por vender é rejeitado", "FSSR-014", db =>
        {
            db.LotClosure.Add(
                new LotClosure
                {
                    LclUid = Guid.CreateVersion7(),
                    LclLndUid = Lot,
                    LclClosedAt = Now,
                }
            );
            return Task.CompletedTask;
        });
        await Ok("Abater o resto do lote (perda com motivo)", db =>
        {
            db.LotClosureItem.Add(Out("LOSS", 40, reason: "Teste: deteriorado"));
            return Task.CompletedTask;
        });
        await Ok("FSSR-014: lote com toda a produção vendida ou abatida fecha", db =>
        {
            db.LotClosure.Add(
                new LotClosure
                {
                    LclUid = Guid.CreateVersion7(),
                    LclLndUid = Lot,
                    LclClosedAt = Now,
                    LclClosedBy = Board,
                }
            );
            return Task.CompletedTask;
        });
        await True("Lote fechado (estado derivado)", async db =>
            (await db.VwLandingStatus.AsNoTracking().FirstAsync(x => x.LndUid == Lot)).Status
            == "CLOSED"
        );
        await Err("FSSR-015: reabrir sem motivo é rejeitado", "FSSR-015", async db =>
            (await db.LotClosure.FirstAsync(c => c.LclLndUid == Lot)).LclReopenedAt = Now
        );
        await Ok("FSSR-015: lote fechado pode ser reaberto", async db =>
        {
            var c = await db.LotClosure.FirstAsync(c => c.LclLndUid == Lot);
            c.LclReopenedAt = Now;
            c.LclReopenReason = "Teste: venda esquecida";
        });
        await True("Lote reaberto (estado derivado)", async db =>
            (await db.VwLandingStatus.AsNoTracking().FirstAsync(x => x.LndUid == Lot)).Status
            == "OPEN"
        );

        // ------------------------------------------------------------ EMS (EMS-RF-005, EMSR-002/004/009)
        await True(
            "EMS-RF-005: centro de custo da embarcação nova (CostCenterService, fps.vessel.created.v1)",
            async db =>
            {
                db.Vessel.Add(
                    new Vessel
                    {
                        VslId = 1010,
                        VslName = "Hortomar X",
                        VslRegistrationNo = "LDA-0010-PC",
                        VslVstId = 1,
                        VslLengthOverallM = 12,
                        VslBreadthM = 4,
                        VslVenId = 1,
                        VslCowId = 1001,
                        VslVlcId = 1,
                    }
                );
                await db.SaveChangesAsync();
                await new HortoGest.Modules.Ems.Services.CostCenterService(db).EnsureVesselAsync(
                    1010
                );
                await new HortoGest.Modules.Ems.Services.CostCenterService(db).EnsureVesselAsync(
                    1010
                ); // idempotente
                return await db.CostCenter.CountAsync(c =>
                        c.CctVslId == 1010 && c.CctCenterType == "VESSEL"
                    ) == 1;
            }
        );
        await Ok("Despesa submetida com comprovativo", db =>
        {
            var receipt = Guid.CreateVersion7();
            db.Attachment.Add(
                new Attachment
                {
                    AttUid = receipt,
                    AttEntityName = "EXPENSE",
                    AttEntityKey = Exp.ToString(),
                    AttCategory = "RECEIPT",
                    AttFileName = "fatura.png",
                    AttMimeType = "image/png",
                    AttSizeBytes = 1,
                    AttSha256 = new string('0', 64),
                    AttStorageKey = "receipt/teste",
                    AttUploadStatus = "STORED",
                }
            );
            db.Expense.Add(
                new Expense
                {
                    ExpUid = Exp,
                    ExpCode = "D-T-1",
                    ExpExcId = 1,
                    ExpCctId = 1001,
                    ExpVslId = 1001,
                    ExpFisUid = F2,
                    ExpCsuId = 1001,
                    ExpSupplierDocType = "FT",
                    ExpSupplierDocNo = "FT A/123",
                    ExpExpenseDate = Today,
                    ExpDescription = "Gasóleo para a pesca P-T-2",
                    ExpQuantity = 2000,
                    ExpUomCode = "LTR",
                    ExpNetAmount = 500000,
                    ExpTaxAmount = 70000,
                    ExpGrossAmount = 570000,
                    ExpAmountAoa = 570000,
                    ExpSubmittedBy = Seller,
                    ExpSubmittedAt = Now,
                    ExpSubmissionRound = 1,
                    ExpReceiptAttUid = receipt,
                }
            );
            return Task.CompletedTask;
        });
        await True("Despesa SUBMITTED (estado derivado)", async db =>
            (await db.VwExpenseStatus.AsNoTracking().FirstAsync(e => e.ExpUid == Exp)).Status
            == "SUBMITTED"
        );
        await Err("EMSR-002: despesa submetida não muda de valor", "EMSR-002", async db =>
        {
            var e = await db.Expense.FindAsync(Exp);
            e!.ExpNetAmount = 400000;
            e.ExpGrossAmount = 470000;
        });
        ExpenseApproval Decision(
            Guid user,
            string decision,
            bool final,
            string? comment = null,
            short level = 1
        ) =>
            new()
            {
                EapExpUid = Exp,
                EapRound = 1,
                EapLevel = level,
                EapRole = level == 1 ? "FINANCE" : "MANAGEMENT",
                EapDecision = decision,
                EapUsrId = user,
                EapDecidedAt = Now,
                EapIsFinal = final,
                EapComment = comment,
            };
        await Err("EMSR-002: quem submete não regista decisão de aprovação", "EMSR-002", db =>
        {
            db.ExpenseApproval.Add(Decision(Seller, "APPROVED", true));
            return Task.CompletedTask;
        });
        await Err("Rejeição exige motivo", "EMSR-002", db =>
        {
            db.ExpenseApproval.Add(Decision(Board, "REJECTED", true));
            return Task.CompletedTask;
        });
        await Err("EMSR-004: pagar despesa não aprovada é rejeitado", "EMSR-004", db =>
        {
            db.ExpensePayment.Add(
                new ExpensePayment
                {
                    EpyExpUid = Exp,
                    EpyPaidAt = Now,
                    EpyAmount = 570000,
                    EpyPmtId = 3,
                    EpyReference = "TRF-0",
                }
            );
            return Task.CompletedTask;
        });
        await Ok("Aprovação final pela direção", db =>
        {
            db.ExpenseApproval.Add(Decision(Board, "APPROVED", true));
            return Task.CompletedTask;
        });
        await True("Despesa APPROVED (estado derivado da decisão final)", async db =>
            await db.VwExpenseStatus.AsNoTracking().FirstAsync(e => e.ExpUid == Exp)
                is { Status: "APPROVED", ApprovalLevelDone: 1, DecidedBy: var by }
            && by == Board
        );
        await Err("PLTR-004: decisões de aprovação são só de acréscimo", "PLTR-004", async db =>
            (await db.ExpenseApproval.FirstAsync(a => a.EapExpUid == Exp)).EapDecision = "REJECTED"
        );
        await Err("EMSR-004: pagamento acima do valor da despesa é rejeitado", "EMSR-004", db =>
        {
            db.ExpensePayment.Add(
                new ExpensePayment
                {
                    EpyExpUid = Exp,
                    EpyPaidAt = Now,
                    EpyAmount = 600000,
                    EpyPmtId = 3,
                    EpyReference = "TRF-X",
                }
            );
            return Task.CompletedTask;
        });
        await Ok("Pagamento integral", db =>
        {
            db.ExpensePayment.Add(
                new ExpensePayment
                {
                    EpyExpUid = Exp,
                    EpyPaidAt = Now,
                    EpyAmount = 570000,
                    EpyPmtId = 3,
                    EpyReference = "TRF-1",
                }
            );
            return Task.CompletedTask;
        });
        await True("Despesa PAID após pagamento integral (estado derivado)", async db =>
            (await db.VwExpenseStatus.AsNoTracking().FirstAsync(e => e.ExpUid == Exp)).Status
            == "PAID"
        );
        await Err("EMSR-009: documento do fornecedor duplicado é rejeitado", "EMSR-009", db =>
        {
            db.Expense.Add(
                new Expense
                {
                    ExpCode = "D-T-2",
                    ExpExcId = 1,
                    ExpCctId = 1001,
                    ExpCsuId = 1001,
                    ExpSupplierDocNo = "FT A/123",
                    ExpExpenseDate = Today,
                    ExpDescription = "dup",
                    ExpNetAmount = 1,
                    ExpGrossAmount = 1,
                    ExpAmountAoa = 1,
                }
            );
            return Task.CompletedTask;
        });
        await Err("EMSR-004: despesa paga é final", "EMSR-004", async db =>
        {
            var e = await db.Expense.FindAsync(Exp);
            e!.ExpCancelledAt = Now;
            e.ExpCancelReason = "teste";
        });
        await Err(
            "EMS-RF-010: resultado da validação AGT fora do domínio é rejeitado",
            "ck_sic_result",
            db =>
            {
                db.SupplierInvoiceCheck.Add(
                    new SupplierInvoiceCheck
                    {
                        SicExpUid = Exp,
                        SicResult = "TALVEZ",
                        SicValidatedAt = Now,
                        SicDeductibleTaxPct = 100,
                    }
                );
                return Task.CompletedTask;
            }
        );

        // ------------------------------------------------------------ indicadores (vistas)
        await True(
            "Economia da pesca: receita líquida da pesca P-T-2 sem vendas = 0 e custos diretos 500 000",
            async db =>
                await db.VwTripEconomics.AsNoTracking().FirstAsync(t => t.FisCode == "P-T-2")
                    is { DirectCosts: 500000 }
        );
        await True("Custo da despesa líquido do IVA dedutível (EMS-RF-010)", async db =>
            await db.VwExpenseCost.AsNoTracking().FirstAsync(e => e.ExpCode == "D-T-1")
                is { CostAoa: 500000, DeductibleVatAoa: 70000, PaidAmount: 570000 }
        );
        await True("Atividade do pessoal: mestre com 1 pesca concluída", async db =>
            (await db.VwCrewActivity.AsNoTracking().FirstAsync(c => c.EmpId == 1001)).Trips == 1
        );
        await True("Situação da frota: próxima expiração de documento obrigatório", async db =>
            (
                await db.VwFleetStatus.AsNoTracking().FirstAsync(v => v.VslId == 1001)
            ).NextRequiredDocExpiry == Today.AddDays(200)
        );

        // ------------------------------------------------------------ auditoria (PLTR-004)
        await Ok("Registo de auditoria", db =>
        {
            db.AuditLog.Add(
                new AuditLog
                {
                    AudOccurredAt = Now,
                    AudAction = "ISSUE_INVOICE",
                    AudEntityName = "SALES_DOCUMENT",
                    AudEntityKey = "FR HGPOS1FR2026/1",
                }
            );
            return Task.CompletedTask;
        });
        await Err("PLTR-004: registo de auditoria não pode ser alterado", "PLTR-004", async db =>
            (await db.AuditLog.OrderByDescending(a => a.AudId).FirstAsync()).AudAction = "X"
        );
        await Err("PLTR-004: registo de auditoria não pode ser eliminado", "PLTR-004", async db =>
            db.AuditLog.Remove(await db.AuditLog.OrderByDescending(a => a.AudId).FirstAsync())
        );

        // ------------------------------------------------------------ resumo
        var csv = new StringBuilder("id,name,ok,detail\n");
        foreach (var (r, i) in _results.Select((r, i) => (r, i + 1)))
            csv.Append(i)
                .Append(",\"")
                .Append(r.Name.Replace("\"", "\"\""))
                .Append("\",")
                .Append(r.Ok ? "t" : "f")
                .Append(",\"")
                .Append(r.Detail.Replace("\"", "\"\"").ReplaceLineEndings(" "))
                .Append("\"\n");
        try
        {
            File.WriteAllText(
                Path.Combine(Root(), "db", "out", "db_test_results_mysql.csv"),
                csv.ToString()
            );
        }
        catch (IOException) { }
        var failed = _results.Where(r => !r.Ok).ToList();
        Assert.True(
            failed.Count == 0,
            $"MySQL: {failed.Count} de {_results.Count} falharam:\n"
                + string.Join("\n", failed.Select(f => $"- {f.Name}: {f.Detail}"))
        );
        Assert.True(_results.Count >= 95);
    }

    private static string Root()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !Directory.Exists(Path.Combine(d.FullName, "db", "out")))
            d = d.Parent;
        return d!.FullName;
    }
}
