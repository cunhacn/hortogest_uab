/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Data.Entities.Plt;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Infrastructure.Data;

/// <summary>
/// Vistas de estado derivado (ADR-053): mapeadas como entidades só de leitura, com uma navegação 1:1 a partir da tabela
/// de que derivam (ex.: <c>fishing.StatusView.Status</c>), para que as consultas filtrem e projetem o estado sem o gravar.
/// </summary>
public partial class HortoGestDbContext
{
    public virtual DbSet<VwFishingStatus> VwFishingStatus { get; set; }

    public virtual DbSet<VwVesselStatus> VwVesselStatus { get; set; }

    public virtual DbSet<VwSalesDocumentStatus> VwSalesDocumentStatus { get; set; }

    public virtual DbSet<VwLandingStatus> VwLandingStatus { get; set; }

    public virtual DbSet<VwBuyerCreditStatus> VwBuyerCreditStatus { get; set; }

    public virtual DbSet<VwCashSessionBalance> VwCashSessionBalance { get; set; }

    public virtual DbSet<VwExpenseStatus> VwExpenseStatus { get; set; }

    public virtual DbSet<VwAdvanceBalance> VwAdvanceBalance { get; set; }

    public virtual DbSet<VwDeviceStatus> VwDeviceStatus { get; set; }

    private static void ConfigureDerivedViews(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<VwFishingStatus>(entity =>
        {
            entity.HasKey(e => e.FisUid);
            entity.ToView("vw_fishing_status", "fps");
            entity.Property(e => e.FisUid).HasColumnName("fis_uid");
            entity.Property(e => e.FisVslId).HasColumnName("fis_vsl_id");
            entity.Property(e => e.Status).HasColumnName("status");
            entity.Property(e => e.ActualDepartureAt).HasColumnName("actual_departure_at");
            entity.Property(e => e.ActualReturnAt).HasColumnName("actual_return_at");
            entity.Property(e => e.LandingPorId).HasColumnName("landing_por_id");
            entity.Property(e => e.CancelReasonCode).HasColumnName("cancel_reason_code");
            entity.Property(e => e.CancelReasonText).HasColumnName("cancel_reason_text");
            entity.Property(e => e.CancelledAt).HasColumnName("cancelled_at");
            entity.Property(e => e.PendingReason).HasColumnName("pending_reason");
            entity
                .HasOne<Fishing>()
                .WithOne(p => p.StatusView)
                .HasForeignKey<VwFishingStatus>(e => e.FisUid)
                .OnDelete(DeleteBehavior.ClientNoAction);
        });

        modelBuilder.Entity<VwVesselStatus>(entity =>
        {
            entity.HasKey(e => e.VslId);
            entity.ToView("vw_vessel_status", "fps");
            entity.Property(e => e.VslId).HasColumnName("vsl_id");
            entity.Property(e => e.VssId).HasColumnName("vss_id");
            entity.Property(e => e.VssCode).HasColumnName("vss_code");
            entity.Property(e => e.VssNamePt).HasColumnName("vss_name_pt");
            entity.Property(e => e.VssAllowsFishing).HasColumnName("vss_allows_fishing");
            entity.Property(e => e.StatusSince).HasColumnName("status_since");
            entity
                .HasOne<Vessel>()
                .WithOne(p => p.StatusView)
                .HasForeignKey<VwVesselStatus>(e => e.VslId)
                .OnDelete(DeleteBehavior.ClientNoAction);
        });

        modelBuilder.Entity<VwSalesDocumentStatus>(entity =>
        {
            entity.HasKey(e => e.SdcUid);
            entity.ToView("vw_sales_document_status", "fss");
            entity.Property(e => e.SdcUid).HasColumnName("sdc_uid");
            entity.Property(e => e.SdcDocType).HasColumnName("sdc_doc_type");
            entity.Property(e => e.DocStatus).HasColumnName("doc_status");
            entity.Property(e => e.AgtStatus).HasColumnName("agt_status");
            entity.Property(e => e.AgtRequestId).HasColumnName("agt_request_id");
            entity.Property(e => e.DocumentNo).HasColumnName("document_no");
            entity.Property(e => e.IsContingency).HasColumnName("is_contingency");
            entity.Property(e => e.IsSigned).HasColumnName("is_signed");
            entity.Property(e => e.PrintCount).HasColumnName("print_count");
            entity.Property(e => e.CancelReason).HasColumnName("cancel_reason");
            entity.Property(e => e.CancelledAt).HasColumnName("cancelled_at");
            entity
                .HasOne<SalesDocument>()
                .WithOne(p => p.StatusView)
                .HasForeignKey<VwSalesDocumentStatus>(e => e.SdcUid)
                .OnDelete(DeleteBehavior.ClientNoAction);
        });

        modelBuilder.Entity<VwLandingStatus>(entity =>
        {
            entity.HasKey(e => e.LndUid);
            entity.ToView("vw_landing_status", "fss");
            entity.Property(e => e.LndUid).HasColumnName("lnd_uid");
            entity.Property(e => e.Status).HasColumnName("status");
            entity.Property(e => e.ClosedAt).HasColumnName("closed_at");
            entity.Property(e => e.ReconciledAt).HasColumnName("reconciled_at");
            entity
                .HasOne<Landing>()
                .WithOne(p => p.StatusView)
                .HasForeignKey<VwLandingStatus>(e => e.LndUid)
                .OnDelete(DeleteBehavior.ClientNoAction);
        });

        modelBuilder.Entity<VwBuyerCreditStatus>(entity =>
        {
            entity.HasKey(e => e.BuyUid);
            entity.ToView("vw_buyer_credit_status", "fss");
            entity.Property(e => e.BuyUid).HasColumnName("buy_uid");
            entity.Property(e => e.CreditLimit).HasColumnName("credit_limit");
            entity.Property(e => e.TermDays).HasColumnName("term_days");
            entity.Property(e => e.CreditAuthorized).HasColumnName("credit_authorized");
            entity.Property(e => e.AuthorizedBy).HasColumnName("authorized_by");
            entity.Property(e => e.AuthorizedAt).HasColumnName("authorized_at");
            entity.Property(e => e.OpenAmount).HasColumnName("open_amount");
            entity.Property(e => e.MaxDaysOverdue).HasColumnName("max_days_overdue");
            entity
                .HasOne<Buyer>()
                .WithOne(p => p.CreditView)
                .HasForeignKey<VwBuyerCreditStatus>(e => e.BuyUid)
                .OnDelete(DeleteBehavior.ClientNoAction);
        });

        modelBuilder.Entity<VwCashSessionBalance>(entity =>
        {
            entity.HasKey(e => e.CssUid);
            entity.ToView("vw_cash_session_balance", "fss");
            entity.Property(e => e.CssUid).HasColumnName("css_uid");
            entity.Property(e => e.CashReceived).HasColumnName("cash_received");
            entity.Property(e => e.CashIn).HasColumnName("cash_in");
            entity.Property(e => e.CashOut).HasColumnName("cash_out");
            entity
                .HasOne<CashSession>()
                .WithOne(p => p.BalanceView)
                .HasForeignKey<VwCashSessionBalance>(e => e.CssUid)
                .OnDelete(DeleteBehavior.ClientNoAction);
        });

        modelBuilder.Entity<VwExpenseStatus>(entity =>
        {
            entity.HasKey(e => e.ExpUid);
            entity.ToView("vw_expense_status", "ems");
            entity.Property(e => e.ExpUid).HasColumnName("exp_uid");
            entity.Property(e => e.Status).HasColumnName("status");
            entity.Property(e => e.ApprovalLevelDone).HasColumnName("approval_level_done");
            entity.Property(e => e.DecidedBy).HasColumnName("decided_by");
            entity.Property(e => e.DecidedAt).HasColumnName("decided_at");
            entity.Property(e => e.RejectionReason).HasColumnName("rejection_reason");
            entity.Property(e => e.PaidAmount).HasColumnName("paid_amount");
            entity.Property(e => e.AgtResult).HasColumnName("agt_result");
            entity.Property(e => e.DeductibleTaxPct).HasColumnName("deductible_tax_pct");
            entity.Property(e => e.AgtValidatedAt).HasColumnName("agt_validated_at");
            entity
                .HasOne<Expense>()
                .WithOne(p => p.StatusView)
                .HasForeignKey<VwExpenseStatus>(e => e.ExpUid)
                .OnDelete(DeleteBehavior.ClientNoAction);
        });

        modelBuilder.Entity<VwAdvanceBalance>(entity =>
        {
            entity.HasKey(e => e.EadUid);
            entity.ToView("vw_advance_balance", "ems");
            entity.Property(e => e.EadUid).HasColumnName("ead_uid");
            entity.Property(e => e.EadEmpId).HasColumnName("ead_emp_id");
            entity.Property(e => e.EadAmount).HasColumnName("ead_amount");
            entity.Property(e => e.Deducted).HasColumnName("deducted");
            entity.Property(e => e.Balance).HasColumnName("balance");
            entity.Property(e => e.SettledPyiId).HasColumnName("settled_pyi_id");
            entity
                .HasOne<EmployeeAdvance>()
                .WithOne(p => p.BalanceView)
                .HasForeignKey<VwAdvanceBalance>(e => e.EadUid)
                .OnDelete(DeleteBehavior.ClientNoAction);
        });

        modelBuilder.Entity<VwDeviceStatus>(entity =>
        {
            entity.HasKey(e => e.DevId);
            entity.ToView("vw_device_status", "plt");
            entity.Property(e => e.DevId).HasColumnName("dev_id");
            entity.Property(e => e.Status).HasColumnName("status");
            entity.Property(e => e.DecidedAt).HasColumnName("decided_at");
            entity.Property(e => e.DecidedBy).HasColumnName("decided_by");
            entity.Property(e => e.LastSyncAt).HasColumnName("last_sync_at");
            entity.Property(e => e.AppVersion).HasColumnName("app_version");
            entity
                .HasOne<Device>()
                .WithOne(p => p.StatusView)
                .HasForeignKey<VwDeviceStatus>(e => e.DevId)
                .OnDelete(DeleteBehavior.ClientNoAction);
        });
    }
}
