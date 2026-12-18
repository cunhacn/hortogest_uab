/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Data.Entities.Emd;
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Data.Entities.Identity;
using HortoGest.Infrastructure.Data.Entities.Plt;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Infrastructure.Data;

public partial class HortoGestDbContext : DbContext
{
    public HortoGestDbContext(DbContextOptions<HortoGestDbContext> options)
        : base(options) { }

    public virtual DbSet<AdminSubdivision> AdminSubdivision { get; set; }

    public virtual DbSet<AgtSubmission> AgtSubmission { get; set; }

    public virtual DbSet<AgtSubmissionDocument> AgtSubmissionDocument { get; set; }

    public virtual DbSet<AppRole> AppRole { get; set; }

    public virtual DbSet<AppUser> AppUser { get; set; }

    public virtual DbSet<ApprovalRule> ApprovalRule { get; set; }

    public virtual DbSet<AspNetRoleClaims> AspNetRoleClaims { get; set; }

    public virtual DbSet<AspNetRoles> AspNetRoles { get; set; }

    public virtual DbSet<AspNetUserClaims> AspNetUserClaims { get; set; }

    public virtual DbSet<AspNetUserLogins> AspNetUserLogins { get; set; }

    public virtual DbSet<AspNetUserTokens> AspNetUserTokens { get; set; }

    public virtual DbSet<AspNetUsers> AspNetUsers { get; set; }

    public virtual DbSet<Attachment> Attachment { get; set; }

    public virtual DbSet<AuditLog> AuditLog { get; set; }

    public virtual DbSet<BackupRecord> BackupRecord { get; set; }

    public virtual DbSet<Bank> Bank { get; set; }

    public virtual DbSet<BankAccount> BankAccount { get; set; }

    public virtual DbSet<Boats> Boats { get; set; }

    public virtual DbSet<Buyer> Buyer { get; set; }

    public virtual DbSet<BuyerCredit> BuyerCredit { get; set; }

    public virtual DbSet<CashMovement> CashMovement { get; set; }

    public virtual DbSet<CashSession> CashSession { get; set; }

    public virtual DbSet<CertificateType> CertificateType { get; set; }

    public virtual DbSet<ChangeLog> ChangeLog { get; set; }

    public virtual DbSet<ClimateInfo> ClimateInfo { get; set; }

    public virtual DbSet<Company> Company { get; set; }

    public virtual DbSet<CompanyOperator> CompanyOperator { get; set; }

    public virtual DbSet<CompanyOwner> CompanyOwner { get; set; }

    public virtual DbSet<CompanyPartner> CompanyPartner { get; set; }

    public virtual DbSet<CompanySupplier> CompanySupplier { get; set; }

    public virtual DbSet<CostCenter> CostCenter { get; set; }

    public virtual DbSet<Country> Country { get; set; }

    public virtual DbSet<Currency> Currency { get; set; }

    public virtual DbSet<Dashboard> Dashboard { get; set; }

    public virtual DbSet<DashboardWidget> DashboardWidget { get; set; }

    public virtual DbSet<DepartureAttendance> DepartureAttendance { get; set; }

    public virtual DbSet<Device> Device { get; set; }

    public virtual DbSet<DeviceApproval> DeviceApproval { get; set; }

    public virtual DbSet<DocumentCancellation> DocumentCancellation { get; set; }

    public virtual DbSet<DocumentCertification> DocumentCertification { get; set; }

    public virtual DbSet<EfMigrationsHistory> EfMigrationsHistory { get; set; }

    public virtual DbSet<Employee> Employee { get; set; }

    public virtual DbSet<EmployeeAbsence> EmployeeAbsence { get; set; }

    public virtual DbSet<EmployeeAdvance> EmployeeAdvance { get; set; }

    public virtual DbSet<EmployeeJobCategory> EmployeeJobCategory { get; set; }

    public virtual DbSet<EmployeeType> EmployeeType { get; set; }

    public virtual DbSet<EventsTypeInfo> EventsTypeInfo { get; set; }

    public virtual DbSet<ExchangeRate> ExchangeRate { get; set; }

    public virtual DbSet<Expense> Expense { get; set; }

    public virtual DbSet<ExpenseApproval> ExpenseApproval { get; set; }

    public virtual DbSet<ExpenseCategory> ExpenseCategory { get; set; }

    public virtual DbSet<ExpensePayment> ExpensePayment { get; set; }

    public virtual DbSet<ExternalApiConfig> ExternalApiConfig { get; set; }

    public virtual DbSet<Fish> Fish { get; set; }

    public virtual DbSet<FishFamily> FishFamily { get; set; }

    public virtual DbSet<Fishing> Fishing { get; set; }

    public virtual DbSet<FishingArea> FishingArea { get; set; }

    public virtual DbSet<FishingCancellation> FishingCancellation { get; set; }

    public virtual DbSet<FishingCompletion> FishingCompletion { get; set; }

    public virtual DbSet<FishingCrew> FishingCrew { get; set; }

    public virtual DbSet<FishingDeparture> FishingDeparture { get; set; }

    public virtual DbSet<FishingDetails> FishingDetails { get; set; }

    public virtual DbSet<FishingGearType> FishingGearType { get; set; }

    public virtual DbSet<FishingOperation> FishingOperation { get; set; }

    public virtual DbSet<FishingProductionAllocations> FishingProductionAllocations { get; set; }

    public virtual DbSet<FishingSupportBoats> FishingSupportBoats { get; set; }

    public virtual DbSet<FishingTanksVolumes> FishingTanksVolumes { get; set; }

    public virtual DbSet<FishingVisitor> FishingVisitor { get; set; }

    public virtual DbSet<IdDocumentType> IdDocumentType { get; set; }

    public virtual DbSet<InvoiceSeries> InvoiceSeries { get; set; }

    public virtual DbSet<IrtBracket> IrtBracket { get; set; }

    public virtual DbSet<KpiAlert> KpiAlert { get; set; }

    public virtual DbSet<KpiDefinition> KpiDefinition { get; set; }

    public virtual DbSet<KpiSnapshot> KpiSnapshot { get; set; }

    public virtual DbSet<KpiTarget> KpiTarget { get; set; }

    public virtual DbSet<Landing> Landing { get; set; }

    public virtual DbSet<LandingItem> LandingItem { get; set; }

    public virtual DbSet<LotClosure> LotClosure { get; set; }

    public virtual DbSet<LotClosureItem> LotClosureItem { get; set; }

    public virtual DbSet<LotReconciliation> LotReconciliation { get; set; }

    public virtual DbSet<MvDailySales> MvDailySales { get; set; }

    public virtual DbSet<Notification> Notification { get; set; }

    public virtual DbSet<OutboxMessage> OutboxMessage { get; set; }

    public virtual DbSet<Payment> Payment { get; set; }

    public virtual DbSet<PaymentAllocation> PaymentAllocation { get; set; }

    public virtual DbSet<PaymentMethod> PaymentMethod { get; set; }

    public virtual DbSet<PayrollAdvanceDeduction> PayrollAdvanceDeduction { get; set; }

    public virtual DbSet<PayrollItem> PayrollItem { get; set; }

    public virtual DbSet<PayrollRun> PayrollRun { get; set; }

    public virtual DbSet<Port> Port { get; set; }

    public virtual DbSet<PortType> PortType { get; set; }

    public virtual DbSet<PrintRecord> PrintRecord { get; set; }

    public virtual DbSet<Product> Product { get; set; }

    public virtual DbSet<ProductPrice> ProductPrice { get; set; }

    public virtual DbSet<ProfitDistribution> ProfitDistribution { get; set; }

    public virtual DbSet<ProfitDistributionShare> ProfitDistributionShare { get; set; }

    public virtual DbSet<RecurringExpense> RecurringExpense { get; set; }

    public virtual DbSet<SaftExport> SaftExport { get; set; }

    public virtual DbSet<SalesDocument> SalesDocument { get; set; }

    public virtual DbSet<SalesDocumentLine> SalesDocumentLine { get; set; }

    public virtual DbSet<SeaCurrentsInfo> SeaCurrentsInfo { get; set; }

    public virtual DbSet<SeaTidesInfo> SeaTidesInfo { get; set; }

    public virtual DbSet<SigningKey> SigningKey { get; set; }

    public virtual DbSet<SupplierInvoiceCheck> SupplierInvoiceCheck { get; set; }

    public virtual DbSet<SyncCheckpoint> SyncCheckpoint { get; set; }

    public virtual DbSet<SyncInbox> SyncInbox { get; set; }

    public virtual DbSet<SystemParameter> SystemParameter { get; set; }

    public virtual DbSet<TaxExemptionReason> TaxExemptionReason { get; set; }

    public virtual DbSet<TaxRate> TaxRate { get; set; }

    public virtual DbSet<UnitOfMeasure> UnitOfMeasure { get; set; }

    public virtual DbSet<UserCredential> UserCredential { get; set; }

    public virtual DbSet<UserRole> UserRole { get; set; }

    public virtual DbSet<Vessel> Vessel { get; set; }

    public virtual DbSet<VesselCertificate> VesselCertificate { get; set; }

    public virtual DbSet<VesselEngineType> VesselEngineType { get; set; }

    public virtual DbSet<VesselEquipment> VesselEquipment { get; set; }

    public virtual DbSet<VesselEquipmentType> VesselEquipmentType { get; set; }

    public virtual DbSet<VesselEvents> VesselEvents { get; set; }

    public virtual DbSet<VesselEventsType> VesselEventsType { get; set; }

    public virtual DbSet<VesselLifecycle> VesselLifecycle { get; set; }

    public virtual DbSet<VesselLifecycleChange> VesselLifecycleChange { get; set; }

    public virtual DbSet<VesselMaintenanceEvent> VesselMaintenanceEvent { get; set; }

    public virtual DbSet<VesselMaintenanceEventDetails> VesselMaintenanceEventDetails { get; set; }

    public virtual DbSet<VesselPartners> VesselPartners { get; set; }

    public virtual DbSet<VesselPartnersHistory> VesselPartnersHistory { get; set; }

    public virtual DbSet<VesselPosition> VesselPosition { get; set; }

    public virtual DbSet<VesselStatus> VesselStatus { get; set; }

    public virtual DbSet<VesselStatusChange> VesselStatusChange { get; set; }

    public virtual DbSet<VesselTanksDetails> VesselTanksDetails { get; set; }

    public virtual DbSet<VesselType> VesselType { get; set; }

    public virtual DbSet<VwCrewActivity> VwCrewActivity { get; set; }

    public virtual DbSet<VwExpenseCost> VwExpenseCost { get; set; }

    public virtual DbSet<VwFleetStatus> VwFleetStatus { get; set; }

    public virtual DbSet<VwLandingBalance> VwLandingBalance { get; set; }

    public virtual DbSet<VwOpenItems> VwOpenItems { get; set; }

    public virtual DbSet<VwReceivablesAging> VwReceivablesAging { get; set; }

    public virtual DbSet<VwTripEconomics> VwTripEconomics { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AdminSubdivision>(entity =>
        {
            entity.HasKey(e => e.SubCode).HasName("pk_admin_subdivision");

            entity.ToTable("admin_subdivision", "core", tb =>
                tb.HasComment(
                    "Subdivisões administrativas — Províncias/regiões de cada país, usadas em moradas de compradores, portos e empresas."
                )
            );

            entity.HasIndex(e => e.SubCtrCode, "ix_sub_ctr_code");

            entity
                .Property(e => e.SubCode)
                .HasMaxLength(6)
                .HasComment("Código ISO 3166-2 (ex.: AO-LUA, AO-BGU, AO-NAM).")
                .HasColumnName("sub_code");
            entity
                .Property(e => e.SubCategory)
                .HasMaxLength(30)
                .HasComment("Categoria da subdivisão segundo a norma (ex.: província).")
                .HasColumnName("sub_category");
            entity
                .Property(e => e.SubCtrCode)
                .HasMaxLength(3)
                .IsFixedLength()
                .HasComment("País a que pertence a subdivisão.")
                .HasColumnName("sub_ctr_code");
            entity
                .Property(e => e.SubIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("sub_is_active");
            entity
                .Property(e => e.SubName)
                .HasMaxLength(80)
                .HasComment("Nome da subdivisão (ex.: Luanda, Benguela, Namibe).")
                .HasColumnName("sub_name");

            entity
                .HasOne(d => d.SubCtrCodeNavigation)
                .WithMany(p => p.AdminSubdivision)
                .HasForeignKey(d => d.SubCtrCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_admin_subdivision_ctr_code");
        });

        modelBuilder.Entity<AgtSubmission>(entity =>
        {
            entity.HasKey(e => e.AgsUid).HasName("pk_agt_submission");

            entity.ToTable("agt_submission", "fss", tb =>
                tb.HasComment(
                    "Submissões à AGT — Pedidos registarFactura enviados à AGT (máx. 30 documentos por pedido) e seu estado de validação."
                )
            );

            entity
                .HasIndex(e => e.AgsSubmissionUuid, "uq_agt_submission_submission_uuid")
                .IsUnique();

            entity
                .Property(e => e.AgsUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador.")
                .HasColumnName("ags_uid");
            entity
                .Property(e => e.AgsCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("ags_created_at");
            entity
                .Property(e => e.AgsCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("ags_created_by");
            entity
                .Property(e => e.AgsDocumentCount)
                .HasComment("Número de documentos (numberOfEntries).")
                .HasColumnName("ags_document_count");
            entity
                .Property(e => e.AgsHttpStatus)
                .HasComment("Código HTTP da resposta.")
                .HasColumnName("ags_http_status");
            entity
                .Property(e => e.AgsLastCheckedAt)
                .HasComment("Última consulta de estado.")
                .HasColumnName("ags_last_checked_at");
            entity
                .Property(e => e.AgsRequestId)
                .HasMaxLength(15)
                .HasComment("requestID devolvido pela AGT.")
                .HasColumnName("ags_request_id");
            entity
                .Property(e => e.AgsResponse)
                .HasComment("Resposta completa (para auditoria).")
                .HasColumnType("jsonb")
                .HasColumnName("ags_response");
            entity
                .Property(e => e.AgsRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("ags_row_version");
            entity
                .Property(e => e.AgsSubmissionUuid)
                .HasComment("submissionUUID enviado (idempotência).")
                .HasColumnName("ags_submission_uuid");
            entity
                .Property(e => e.AgsSubmittedAt)
                .HasComment("Instante do envio.")
                .HasColumnName("ags_submitted_at");
            entity
                .Property(e => e.AgsUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("ags_updated_at");
            entity
                .Property(e => e.AgsUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("ags_updated_by");
            entity
                .Property(e => e.AgsValidationStatus)
                .HasMaxLength(12)
                .HasDefaultValueSql("'SENT'::character varying")
                .HasComment("Estado da validação assíncrona.")
                .HasColumnName("ags_validation_status");
        });

        modelBuilder.Entity<AgtSubmissionDocument>(entity =>
        {
            entity.HasKey(e => e.AgdId).HasName("pk_agt_submission_document");

            entity.ToTable("agt_submission_document", "fss", tb =>
                tb.HasComment("Documentos submetidos — Resultado da validação AGT por documento.")
            );

            entity.HasIndex(e => e.AgdAgsUid, "ix_agd_ags_uid");

            entity.HasIndex(e => e.AgdSdcUid, "ix_agd_sdc_uid");

            entity
                .HasIndex(
                    e => new { e.AgdAgsUid, e.AgdSdcUid },
                    "uq_agt_submission_document_ags_uid_sdc_uid"
                )
                .IsUnique();

            entity.Property(e => e.AgdId).HasComment("Identificador.").HasColumnName("agd_id");
            entity.Property(e => e.AgdAgsUid).HasComment("Submissão.").HasColumnName("agd_ags_uid");
            entity
                .Property(e => e.AgdCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("agd_created_at");
            entity
                .Property(e => e.AgdCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("agd_created_by");
            entity
                .Property(e => e.AgdErrorCode)
                .HasMaxLength(5)
                .HasComment("Código de erro AGT (ex.: E09, E46).")
                .HasColumnName("agd_error_code");
            entity
                .Property(e => e.AgdErrorDesc)
                .HasMaxLength(500)
                .HasComment("Descrição do erro.")
                .HasColumnName("agd_error_desc");
            entity
                .Property(e => e.AgdResult)
                .HasMaxLength(10)
                .HasDefaultValueSql("'PENDING'::character varying")
                .HasComment("Resultado.")
                .HasColumnName("agd_result");
            entity
                .Property(e => e.AgdRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("agd_row_version");
            entity.Property(e => e.AgdSdcUid).HasComment("Documento.").HasColumnName("agd_sdc_uid");
            entity
                .Property(e => e.AgdUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("agd_updated_at");
            entity
                .Property(e => e.AgdUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("agd_updated_by");

            entity
                .HasOne(d => d.AgdAgsU)
                .WithMany(p => p.AgtSubmissionDocument)
                .HasForeignKey(d => d.AgdAgsUid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_agt_submission_document_ags_uid");

            entity
                .HasOne(d => d.AgdSdcU)
                .WithMany(p => p.AgtSubmissionDocument)
                .HasForeignKey(d => d.AgdSdcUid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_agt_submission_document_sdc_uid");
        });

        modelBuilder.Entity<AppRole>(entity =>
        {
            entity.HasKey(e => e.RolCode).HasName("pk_app_role");

            entity.ToTable("app_role", "plt", tb =>
                tb.HasComment("Papéis — Papéis de acesso (RBAC) transversais aos subsistemas.")
            );

            entity
                .Property(e => e.RolCode)
                .HasMaxLength(20)
                .HasComment(
                    "Código do papel (ADMIN, MANAGEMENT, FLEET_MANAGER, MASTER, SALES_OPERATOR, FINANCE, ACCOUNTANT, PARTNER)."
                )
                .HasColumnName("rol_code");
            entity
                .Property(e => e.RolDescription)
                .HasMaxLength(300)
                .HasComment("Âmbito do papel.")
                .HasColumnName("rol_description");
            entity
                .Property(e => e.RolName)
                .HasMaxLength(60)
                .HasComment("Designação.")
                .HasColumnName("rol_name");
        });

        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.HasKey(e => e.UsrId).HasName("pk_app_user");

            entity.ToTable("app_user", "plt", tb =>
                tb.HasComment(
                    "Utilizadores — Perfil aplicacional do utilizador; credenciais, 2FA (TOTP) e passkeys são geridos pelas tabelas do ASP.NET Core Identity, ligadas 1:1 por USR_ID."
                )
            );

            entity.HasIndex(e => e.UsrEmpId, "ix_usr_emp_id");

            entity.HasIndex(e => e.UsrEmail, "uq_app_user_email").IsUnique();

            entity.HasIndex(e => e.UsrUsername, "uq_app_user_username").IsUnique();

            entity
                .Property(e => e.UsrId)
                .ValueGeneratedNever()
                .HasComment("Identificador (igual ao Id do utilizador Identity).")
                .HasColumnName("usr_id");
            entity
                .Property(e => e.UsrCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("usr_created_at");
            entity
                .Property(e => e.UsrCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("usr_created_by");
            entity
                .Property(e => e.UsrDisplayName)
                .HasMaxLength(100)
                .HasComment("Nome a apresentar.")
                .HasColumnName("usr_display_name");
            entity
                .Property(e => e.UsrEmail)
                .HasMaxLength(254)
                .HasComment("Correio eletrónico.")
                .HasColumnName("usr_email");
            entity
                .Property(e => e.UsrEmpId)
                .HasComment("Empregado correspondente (se aplicável).")
                .HasColumnName("usr_emp_id");
            entity
                .Property(e => e.UsrIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("usr_is_active");
            entity
                .Property(e => e.UsrLocale)
                .HasMaxLength(10)
                .HasDefaultValueSql("'pt-AO'::character varying")
                .HasComment("Idioma/região (BCP 47).")
                .HasColumnName("usr_locale");
            entity
                .Property(e => e.UsrPhone)
                .HasMaxLength(16)
                .HasComment("Telefone E.164 (alertas SMS).")
                .HasColumnName("usr_phone");
            entity
                .Property(e => e.UsrRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("usr_row_version");
            entity
                .Property(e => e.UsrTimeZone)
                .HasMaxLength(40)
                .HasDefaultValueSql("'Africa/Luanda'::character varying")
                .HasComment("Fuso horário IANA.")
                .HasColumnName("usr_time_zone");
            entity
                .Property(e => e.UsrUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("usr_updated_at");
            entity
                .Property(e => e.UsrUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("usr_updated_by");
            entity
                .Property(e => e.UsrUsername)
                .HasMaxLength(60)
                .HasComment("Nome de utilizador.")
                .HasColumnName("usr_username");

            entity
                .HasOne(d => d.UsrEmp)
                .WithMany(p => p.AppUser)
                .HasForeignKey(d => d.UsrEmpId)
                .HasConstraintName("fk_app_user_emp_id");
        });

        modelBuilder.Entity<ApprovalRule>(entity =>
        {
            entity.HasKey(e => e.AprId).HasName("pk_approval_rule");

            entity.ToTable("approval_rule", "ems", tb =>
                tb.HasComment(
                    "Regras de aprovação — Limites de valor por categoria que definem quem aprova as despesas (segregação de funções)."
                )
            );

            entity.HasIndex(e => e.AprApproverRole, "ix_apr_approver_role");

            entity.HasIndex(e => e.AprExcId, "ix_apr_exc_id");

            entity.Property(e => e.AprId).HasComment("Identificador.").HasColumnName("apr_id");
            entity
                .Property(e => e.AprApprovalLevel)
                .HasDefaultValue((short)1)
                .HasComment("Nível sequencial (1 = primeira aprovação).")
                .HasColumnName("apr_approval_level");
            entity
                .Property(e => e.AprApproverRole)
                .HasMaxLength(20)
                .HasComment("Papel que pode aprovar.")
                .HasColumnName("apr_approver_role");
            entity
                .Property(e => e.AprCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("apr_created_at");
            entity
                .Property(e => e.AprCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("apr_created_by");
            entity
                .Property(e => e.AprExcId)
                .HasComment("Categoria (nula = todas).")
                .HasColumnName("apr_exc_id");
            entity
                .Property(e => e.AprIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("apr_is_active");
            entity
                .Property(e => e.AprMaxAmountAoa)
                .HasPrecision(18, 2)
                .HasComment("Valor máximo (nulo = sem limite).")
                .HasColumnName("apr_max_amount_aoa");
            entity
                .Property(e => e.AprMinAmountAoa)
                .HasPrecision(18, 2)
                .HasComment("Valor mínimo (AOA) a partir do qual a regra se aplica.")
                .HasColumnName("apr_min_amount_aoa");
            entity
                .Property(e => e.AprRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("apr_row_version");
            entity
                .Property(e => e.AprUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("apr_updated_at");
            entity
                .Property(e => e.AprUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("apr_updated_by");

            entity
                .HasOne(d => d.AprApproverRoleNavigation)
                .WithMany(p => p.ApprovalRule)
                .HasForeignKey(d => d.AprApproverRole)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_approval_rule_approver_role");

            entity
                .HasOne(d => d.AprExc)
                .WithMany(p => p.ApprovalRule)
                .HasForeignKey(d => d.AprExcId)
                .HasConstraintName("fk_approval_rule_exc_id");
        });

        modelBuilder.Entity<AspNetRoleClaims>(entity =>
        {
            entity.ToTable("AspNetRoleClaims", "identity");

            entity.HasIndex(e => e.RoleId, "IX_AspNetRoleClaims_RoleId");

            entity
                .HasOne(d => d.Role)
                .WithMany(p => p.AspNetRoleClaims)
                .HasForeignKey(d => d.RoleId);
        });

        modelBuilder.Entity<AspNetRoles>(entity =>
        {
            entity.ToTable("AspNetRoles", "identity");

            entity.HasIndex(e => e.NormalizedName, "RoleNameIndex").IsUnique();

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Name).HasMaxLength(256);
            entity.Property(e => e.NormalizedName).HasMaxLength(256);
        });

        modelBuilder.Entity<AspNetUserClaims>(entity =>
        {
            entity.ToTable("AspNetUserClaims", "identity");

            entity.HasIndex(e => e.UserId, "IX_AspNetUserClaims_UserId");

            entity
                .HasOne(d => d.User)
                .WithMany(p => p.AspNetUserClaims)
                .HasForeignKey(d => d.UserId);
        });

        modelBuilder.Entity<AspNetUserLogins>(entity =>
        {
            entity.HasKey(e => new { e.LoginProvider, e.ProviderKey });

            entity.ToTable("AspNetUserLogins", "identity");

            entity.HasIndex(e => e.UserId, "IX_AspNetUserLogins_UserId");

            entity
                .HasOne(d => d.User)
                .WithMany(p => p.AspNetUserLogins)
                .HasForeignKey(d => d.UserId);
        });

        modelBuilder.Entity<AspNetUserTokens>(entity =>
        {
            entity.HasKey(e => new
            {
                e.UserId,
                e.LoginProvider,
                e.Name,
            });

            entity.ToTable("AspNetUserTokens", "identity");

            entity
                .HasOne(d => d.User)
                .WithMany(p => p.AspNetUserTokens)
                .HasForeignKey(d => d.UserId);
        });

        modelBuilder.Entity<AspNetUsers>(entity =>
        {
            entity.ToTable("AspNetUsers", "identity");

            entity.HasIndex(e => e.NormalizedEmail, "EmailIndex");

            entity.HasIndex(e => e.NormalizedUserName, "UserNameIndex").IsUnique();

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Email).HasMaxLength(256);
            entity.Property(e => e.NormalizedEmail).HasMaxLength(256);
            entity.Property(e => e.NormalizedUserName).HasMaxLength(256);
            entity.Property(e => e.UserName).HasMaxLength(256);

            entity
                .HasMany(d => d.Role)
                .WithMany(p => p.User)
                .UsingEntity<Dictionary<string, object>>(
                    "AspNetUserRoles",
                    r => r.HasOne<AspNetRoles>().WithMany().HasForeignKey("RoleId"),
                    l => l.HasOne<AspNetUsers>().WithMany().HasForeignKey("UserId"),
                    j =>
                    {
                        j.HasKey("UserId", "RoleId");
                        j.ToTable("AspNetUserRoles", "identity");
                        j.HasIndex(new[] { "RoleId" }, "IX_AspNetUserRoles_RoleId");
                    }
                );
        });

        modelBuilder.Entity<Attachment>(entity =>
        {
            entity.HasKey(e => e.AttUid).HasName("pk_attachment");

            entity.ToTable("attachment", "core", tb =>
                tb.HasComment(
                    "Anexos — Metadados de ficheiros (fotografias, comprovativos, certificados, PDF de faturas). O conteúdo binário fica num armazenamento de objetos (S3 compatível) em vez de BLOB na base de dados."
                )
            );

            entity.HasIndex(e => new { e.AttEntityName, e.AttEntityKey }, "ix_att_entity");

            entity.HasIndex(e => e.AttOriginDevId, "ix_att_origin_dev_id");

            entity
                .Property(e => e.AttUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador do anexo (UUID v7).")
                .HasColumnName("att_uid");
            entity
                .Property(e => e.AttCategory)
                .HasMaxLength(30)
                .HasComment("Categoria (PHOTO, RECEIPT, CERTIFICATE, INVOICE_PDF, SAFT, OTHER).")
                .HasColumnName("att_category");
            entity
                .Property(e => e.AttCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("att_created_at");
            entity
                .Property(e => e.AttCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("att_created_by");
            entity
                .Property(e => e.AttEntityKey)
                .HasMaxLength(64)
                .HasComment("Chave do registo a que o anexo pertence.")
                .HasColumnName("att_entity_key");
            entity
                .Property(e => e.AttEntityName)
                .HasMaxLength(60)
                .HasComment("Tabela a que o anexo pertence (ex.: VESSEL, EXPENSE).")
                .HasColumnName("att_entity_name");
            entity
                .Property(e => e.AttFileName)
                .HasMaxLength(255)
                .HasComment("Nome original do ficheiro.")
                .HasColumnName("att_file_name");
            entity
                .Property(e => e.AttIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("att_is_deleted");
            entity
                .Property(e => e.AttMimeType)
                .HasMaxLength(100)
                .HasComment("Tipo MIME (IANA), ex.: image/jpeg.")
                .HasColumnName("att_mime_type");
            entity
                .Property(e => e.AttOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("att_origin_dev_id");
            entity
                .Property(e => e.AttRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("att_row_version");
            entity
                .Property(e => e.AttSha256)
                .HasMaxLength(64)
                .IsFixedLength()
                .HasComment("Resumo SHA-256 em hexadecimal para integridade e deduplicação.")
                .HasColumnName("att_sha256");
            entity
                .Property(e => e.AttSizeBytes)
                .HasComment("Tamanho em bytes.")
                .HasColumnName("att_size_bytes");
            entity
                .Property(e => e.AttStorageKey)
                .HasMaxLength(400)
                .HasComment("Chave/caminho no armazenamento de objetos.")
                .HasColumnName("att_storage_key");
            entity
                .Property(e => e.AttUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("att_updated_at");
            entity
                .Property(e => e.AttUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("att_updated_by");
            entity
                .Property(e => e.AttUploadStatus)
                .HasMaxLength(12)
                .HasDefaultValueSql("'PENDING'::character varying")
                .HasComment(
                    "Estado do upload (PENDING enquanto o ficheiro ainda está no dispositivo)."
                )
                .HasColumnName("att_upload_status");

            entity
                .HasOne(d => d.AttOriginDev)
                .WithMany(p => p.Attachment)
                .HasForeignKey(d => d.AttOriginDevId)
                .HasConstraintName("fk_attachment_origin_dev_id");
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(e => e.AudId).HasName("pk_audit_log");

            entity.ToTable("audit_log", "plt", tb =>
                tb.HasComment(
                    "Registo de auditoria — Histórico imutável (append-only) das ações dos utilizadores — exigido também pela certificação AGT."
                )
            );

            entity.HasIndex(e => new { e.AudEntityName, e.AudEntityKey }, "ix_aud_entity");

            entity.Property(e => e.AudId).HasComment("Identificador.").HasColumnName("aud_id");
            entity
                .Property(e => e.AudAction)
                .HasMaxLength(40)
                .HasComment(
                    "Ação (LOGIN, CREATE, UPDATE, DELETE, ISSUE_INVOICE, CANCEL_INVOICE, APPROVE, EXPORT...)."
                )
                .HasColumnName("aud_action");
            entity
                .Property(e => e.AudCorrelationId)
                .HasMaxLength(64)
                .HasComment("Identificador de correlação (W3C Trace Context).")
                .HasColumnName("aud_correlation_id");
            entity.Property(e => e.AudDevId).HasComment("Dispositivo.").HasColumnName("aud_dev_id");
            entity
                .Property(e => e.AudEntityKey)
                .HasMaxLength(64)
                .HasComment("Chave do registo.")
                .HasColumnName("aud_entity_key");
            entity
                .Property(e => e.AudEntityName)
                .HasMaxLength(60)
                .HasComment("Entidade.")
                .HasColumnName("aud_entity_name");
            entity
                .Property(e => e.AudIpAddress)
                .HasMaxLength(45)
                .HasComment("Endereço IP.")
                .HasColumnName("aud_ip_address");
            entity
                .Property(e => e.AudNewValues)
                .HasComment("Valores novos.")
                .HasColumnType("jsonb")
                .HasColumnName("aud_new_values");
            entity
                .Property(e => e.AudOccurredAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora.")
                .HasColumnName("aud_occurred_at");
            entity
                .Property(e => e.AudOldValues)
                .HasComment("Valores anteriores.")
                .HasColumnType("jsonb")
                .HasColumnName("aud_old_values");
            entity.Property(e => e.AudUsrId).HasComment("Utilizador.").HasColumnName("aud_usr_id");
        });

        modelBuilder.Entity<BackupRecord>(entity =>
        {
            entity.HasKey(e => e.BkrId).HasName("pk_backup_record");

            entity.ToTable("backup_record", "plt", tb =>
                tb.HasComment(
                    "Cópia de segurança — Registo de cada cópia de segurança da base da empresa (UC-PLT-10)."
                )
            );

            entity
                .Property(e => e.BkrCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("bkr_created_at");
            entity
                .Property(e => e.BkrCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("bkr_created_by");
            entity
                .Property(e => e.BkrFinishedAt)
                .HasComment("Fim.")
                .HasColumnName("bkr_finished_at");
            entity.Property(e => e.BkrId).HasComment("Identificador.").HasColumnName("bkr_id");
            entity
                .Property(e => e.BkrLocation)
                .HasMaxLength(300)
                .HasComment("Local de armazenamento.")
                .HasColumnName("bkr_location");
            entity
                .Property(e => e.BkrMessage)
                .HasMaxLength(500)
                .HasComment("Mensagem de erro.")
                .HasColumnName("bkr_message");
            entity
                .Property(e => e.BkrResult)
                .HasMaxLength(10)
                .HasComment("Resultado.")
                .HasColumnName("bkr_result");
            entity
                .Property(e => e.BkrRowVersion)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("bkr_row_version");
            entity
                .Property(e => e.BkrSizeBytes)
                .HasComment("Tamanho.")
                .HasColumnName("bkr_size_bytes");
            entity
                .Property(e => e.BkrStartedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Início.")
                .HasColumnName("bkr_started_at");
            entity
                .Property(e => e.BkrUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("bkr_updated_at");
            entity
                .Property(e => e.BkrUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("bkr_updated_by");
        });

        modelBuilder.Entity<Bank>(entity =>
        {
            entity.HasKey(e => e.BnkId).HasName("pk_bank");

            entity.ToTable("bank", "core", tb =>
                tb.HasComment(
                    "Bancos comerciais — Bancos usados pela Hortomar, sócios, empregados e compradores (pagamentos por transferência e TPA)."
                )
            );

            entity.HasIndex(e => e.BnkCtrCode, "ix_bnk_ctr_code");

            entity
                .Property(e => e.BnkId)
                .HasComment("Identificador do banco.")
                .HasColumnName("bnk_id");
            entity
                .Property(e => e.BnkBic)
                .HasMaxLength(11)
                .HasComment("Business Identifier Code (8 ou 11 caracteres).")
                .HasColumnName("bnk_bic");
            entity
                .Property(e => e.BnkCtrCode)
                .HasMaxLength(3)
                .HasDefaultValueSql("'AGO'::bpchar")
                .IsFixedLength()
                .HasComment("País do banco.")
                .HasColumnName("bnk_ctr_code");
            entity
                .Property(e => e.BnkIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("bnk_is_active");
            entity
                .Property(e => e.BnkLocalCode)
                .HasMaxLength(10)
                .HasComment(
                    "Código do banco no sistema de pagamentos nacional (componente do IBAN angolano)."
                )
                .HasColumnName("bnk_local_code");
            entity
                .Property(e => e.BnkName)
                .HasMaxLength(100)
                .HasComment("Nome do banco.")
                .HasColumnName("bnk_name");

            entity
                .HasOne(d => d.BnkCtrCodeNavigation)
                .WithMany(p => p.Bank)
                .HasForeignKey(d => d.BnkCtrCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_bank_ctr_code");
        });

        modelBuilder.Entity<BankAccount>(entity =>
        {
            entity.HasKey(e => e.BkaId).HasName("pk_bank_account");

            entity.ToTable("bank_account", "core", tb =>
                tb.HasComment(
                    "Contas bancárias — Contas bancárias de entidades ou empregados (substitui os campos de IBAN/BIC do relatório intermédio na entidade Sócios)."
                )
            );

            entity.HasIndex(e => e.BkaBnkId, "ix_bka_bnk_id");

            entity.HasIndex(e => e.BkaCpyId, "ix_bka_cpy_id");

            entity.HasIndex(e => e.BkaCurCode, "ix_bka_cur_code");

            entity.HasIndex(e => e.BkaEmpId, "ix_bka_emp_id");

            entity.HasIndex(e => e.BkaIban, "uq_bank_account_iban").IsUnique();

            entity
                .Property(e => e.BkaId)
                .HasComment("Identificador da conta.")
                .HasColumnName("bka_id");
            entity
                .Property(e => e.BkaBnkId)
                .HasComment("Banco da conta.")
                .HasColumnName("bka_bnk_id");
            entity
                .Property(e => e.BkaCpyId)
                .HasComment("Entidade titular (preenchido se o titular for uma entidade).")
                .HasColumnName("bka_cpy_id");
            entity
                .Property(e => e.BkaCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("bka_created_at");
            entity
                .Property(e => e.BkaCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("bka_created_by");
            entity
                .Property(e => e.BkaCurCode)
                .HasMaxLength(3)
                .HasDefaultValueSql("'AOA'::bpchar")
                .IsFixedLength()
                .HasComment("Moeda da conta.")
                .HasColumnName("bka_cur_code");
            entity
                .Property(e => e.BkaEmpId)
                .HasComment("Empregado titular (preenchido se o titular for um empregado).")
                .HasColumnName("bka_emp_id");
            entity
                .Property(e => e.BkaIban)
                .HasMaxLength(34)
                .HasComment(
                    "IBAN validado pelo algoritmo mod-97 (ISO 13616). Em Angola tem 25 caracteres (AO06...)."
                )
                .HasColumnName("bka_iban");
            entity
                .Property(e => e.BkaIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("bka_is_active");
            entity
                .Property(e => e.BkaIsPrimary)
                .HasComment("Conta preferencial para pagamentos/recebimentos.")
                .HasColumnName("bka_is_primary");
            entity
                .Property(e => e.BkaRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("bka_row_version");
            entity
                .Property(e => e.BkaUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("bka_updated_at");
            entity
                .Property(e => e.BkaUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("bka_updated_by");

            entity
                .HasOne(d => d.BkaBnk)
                .WithMany(p => p.BankAccount)
                .HasForeignKey(d => d.BkaBnkId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_bank_account_bnk_id");

            entity
                .HasOne(d => d.BkaCpy)
                .WithMany(p => p.BankAccount)
                .HasForeignKey(d => d.BkaCpyId)
                .HasConstraintName("fk_bank_account_cpy_id");

            entity
                .HasOne(d => d.BkaCurCodeNavigation)
                .WithMany(p => p.BankAccount)
                .HasForeignKey(d => d.BkaCurCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_bank_account_cur_code");

            entity
                .HasOne(d => d.BkaEmp)
                .WithMany(p => p.BankAccount)
                .HasForeignKey(d => d.BkaEmpId)
                .HasConstraintName("fk_bank_account_emp_id");
        });

        modelBuilder.Entity<Boats>(entity =>
        {
            entity.HasKey(e => e.BtsId).HasName("pk_boats");

            entity.ToTable("boats", "fps", tb =>
                tb.HasComment(
                    "Barcos de apoio — Pequenas embarcações (botes/chatas) contratadas para apoiar o cerco."
                )
            );

            entity.HasIndex(e => e.BtsOwnerCpyId, "ix_bts_owner_cpy_id");

            entity.Property(e => e.BtsId).HasComment("Identificador.").HasColumnName("bts_id");
            entity
                .Property(e => e.BtsContactPhone)
                .HasMaxLength(16)
                .HasComment("Telefone de contacto.")
                .HasColumnName("bts_contact_phone");
            entity
                .Property(e => e.BtsCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("bts_created_at");
            entity
                .Property(e => e.BtsCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("bts_created_by");
            entity
                .Property(e => e.BtsEngineHp)
                .HasPrecision(6, 1)
                .HasComment("Potência do motor (cv).")
                .HasColumnName("bts_engine_hp");
            entity
                .Property(e => e.BtsIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("bts_is_active");
            entity
                .Property(e => e.BtsLengthM)
                .HasPrecision(5, 2)
                .HasComment("Comprimento (m).")
                .HasColumnName("bts_length_m");
            entity
                .Property(e => e.BtsName)
                .HasMaxLength(60)
                .HasComment("Nome do barco.")
                .HasColumnName("bts_name");
            entity
                .Property(e => e.BtsOwnerCpyId)
                .HasComment("Proprietário.")
                .HasColumnName("bts_owner_cpy_id");
            entity
                .Property(e => e.BtsRegistrationNo)
                .HasMaxLength(30)
                .HasComment("Matrícula.")
                .HasColumnName("bts_registration_no");
            entity
                .Property(e => e.BtsRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("bts_row_version");
            entity
                .Property(e => e.BtsUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("bts_updated_at");
            entity
                .Property(e => e.BtsUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("bts_updated_by");

            entity
                .HasOne(d => d.BtsOwnerCpy)
                .WithMany(p => p.Boats)
                .HasForeignKey(d => d.BtsOwnerCpyId)
                .HasConstraintName("fk_boats_owner_cpy_id");
        });

        modelBuilder.Entity<Buyer>(entity =>
        {
            entity.HasKey(e => e.BuyUid).HasName("pk_buyer");

            entity.ToTable("buyer", "fss", tb =>
                tb.HasComment(
                    "Compradores (peixeiras) — Registo dos compradores, em especial peixeiras, incluindo autorização e limite de crédito (FSSR-001). Origem: BUYER do SQLite."
                )
            );

            entity.HasIndex(e => e.BuyCpyId, "ix_buy_cpy_id");

            entity.HasIndex(e => e.BuyIdtId, "ix_buy_idt_id");

            entity.HasIndex(e => e.BuyOriginDevId, "ix_buy_origin_dev_id");

            entity.HasIndex(e => e.BuyPhotoAttUid, "ix_buy_photo_att_uid");

            entity.HasIndex(e => e.BuySubCode, "ix_buy_sub_code");

            entity.HasIndex(e => e.BuyCode, "uq_buyer_code").IsUnique();

            entity
                .Property(e => e.BuyUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador (pode ser criado no POS durante uma venda).")
                .HasColumnName("buy_uid");
            entity
                .Property(e => e.BuyCode)
                .HasMaxLength(15)
                .HasComment("Código curto do comprador (impresso no talão).")
                .HasColumnName("buy_code");
            entity
                .Property(e => e.BuyCpyId)
                .HasComment("Empresa, quando o comprador é institucional.")
                .HasColumnName("buy_cpy_id");
            entity
                .Property(e => e.BuyCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("buy_created_at");
            entity
                .Property(e => e.BuyCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("buy_created_by");
            entity
                .Property(e => e.BuyFullName)
                .HasMaxLength(150)
                .HasComment("Nome completo.")
                .HasColumnName("buy_full_name");
            entity
                .Property(e => e.BuyIdDocNo)
                .HasMaxLength(30)
                .HasComment("Número do documento de identificação.")
                .HasColumnName("buy_id_doc_no");
            entity
                .Property(e => e.BuyIdtId)
                .HasComment("Tipo de documento de identificação.")
                .HasColumnName("buy_idt_id");
            entity
                .Property(e => e.BuyIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("buy_is_active");
            entity
                .Property(e => e.BuyIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("buy_is_deleted");
            entity
                .Property(e => e.BuyMarketName)
                .HasMaxLength(80)
                .HasComment("Mercado/praça onde revende.")
                .HasColumnName("buy_market_name");
            entity
                .Property(e => e.BuyNickname)
                .HasMaxLength(40)
                .HasComment("Nome pelo qual é conhecida na praça.")
                .HasColumnName("buy_nickname");
            entity
                .Property(e => e.BuyOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("buy_origin_dev_id");
            entity
                .Property(e => e.BuyPhone1)
                .HasMaxLength(16)
                .HasComment("Telefone principal (E.164).")
                .HasColumnName("buy_phone1");
            entity
                .Property(e => e.BuyPhone2)
                .HasMaxLength(16)
                .HasComment("Telefone alternativo (E.164).")
                .HasColumnName("buy_phone2");
            entity
                .Property(e => e.BuyPhotoAttUid)
                .HasComment("Fotografia (identificação visual na doca).")
                .HasColumnName("buy_photo_att_uid");
            entity
                .Property(e => e.BuyRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("buy_row_version");
            entity
                .Property(e => e.BuySex)
                .HasComment("Sexo (ISO/IEC 5218).")
                .HasColumnName("buy_sex");
            entity
                .Property(e => e.BuySubCode)
                .HasMaxLength(6)
                .HasComment("Província de atividade.")
                .HasColumnName("buy_sub_code");
            entity
                .Property(e => e.BuyTaxId)
                .HasMaxLength(20)
                .HasComment(
                    "NIF. Quando ausente, as faturas usam o NIF genérico de consumidor final definido pela AGT."
                )
                .HasColumnName("buy_tax_id");
            entity
                .Property(e => e.BuyUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("buy_updated_at");
            entity
                .Property(e => e.BuyUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("buy_updated_by");

            entity
                .HasOne(d => d.BuyCpy)
                .WithMany(p => p.Buyer)
                .HasForeignKey(d => d.BuyCpyId)
                .HasConstraintName("fk_buyer_cpy_id");

            entity
                .HasOne(d => d.BuyIdt)
                .WithMany(p => p.Buyer)
                .HasForeignKey(d => d.BuyIdtId)
                .HasConstraintName("fk_buyer_idt_id");

            entity
                .HasOne(d => d.BuyOriginDev)
                .WithMany(p => p.Buyer)
                .HasForeignKey(d => d.BuyOriginDevId)
                .HasConstraintName("fk_buyer_origin_dev_id");

            entity
                .HasOne(d => d.BuyPhotoAttU)
                .WithMany(p => p.Buyer)
                .HasForeignKey(d => d.BuyPhotoAttUid)
                .HasConstraintName("fk_buyer_photo_att_uid");

            entity
                .HasOne(d => d.BuySubCodeNavigation)
                .WithMany(p => p.Buyer)
                .HasForeignKey(d => d.BuySubCode)
                .HasConstraintName("fk_buyer_sub_code");
        });

        modelBuilder.Entity<BuyerCredit>(entity =>
        {
            entity.HasKey(e => e.BcrUid).HasName("pk_buyer_credit");

            entity.ToTable("buyer_credit", "fss", tb =>
                tb.HasComment(
                    "Crédito do comprador — Autorização de crédito de um comprador pela Direção (UC-FSS-09a): limite, prazo e validade. Vale a autorização mais recente em vigor."
                )
            );

            entity.HasIndex(e => e.BcrBuyUid, "ix_bcr_buy_uid");

            entity.HasIndex(e => e.BcrOriginDevId, "ix_bcr_origin_dev_id");

            entity
                .Property(e => e.BcrAuthorizedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) da autorização.")
                .HasColumnName("bcr_authorized_at");
            entity
                .Property(e => e.BcrAuthorizedBy)
                .HasComment("Utilizador da Direção que autorizou.")
                .HasColumnName("bcr_authorized_by");
            entity.Property(e => e.BcrBuyUid).HasComment("Comprador.").HasColumnName("bcr_buy_uid");
            entity
                .Property(e => e.BcrCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("bcr_created_at");
            entity
                .Property(e => e.BcrCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("bcr_created_by");
            entity
                .Property(e => e.BcrCreditLimit)
                .HasPrecision(18, 2)
                .HasComment("Limite de crédito (0 = sem crédito).")
                .HasColumnName("bcr_credit_limit");
            entity
                .Property(e => e.BcrIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("bcr_is_deleted");
            entity
                .Property(e => e.BcrOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("bcr_origin_dev_id");
            entity
                .Property(e => e.BcrReason)
                .HasMaxLength(300)
                .HasComment("Justificação.")
                .HasColumnName("bcr_reason");
            entity
                .Property(e => e.BcrRowVersion)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("bcr_row_version");
            entity
                .Property(e => e.BcrTermDays)
                .HasComment("Prazo de pagamento, em dias.")
                .HasColumnName("bcr_term_days");
            entity
                .Property(e => e.BcrUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador (UUID v7, pode nascer offline).")
                .HasColumnName("bcr_uid");
            entity
                .Property(e => e.BcrUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("bcr_updated_at");
            entity
                .Property(e => e.BcrUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("bcr_updated_by");
            entity
                .Property(e => e.BcrValidFrom)
                .HasComment("Início da validade.")
                .HasColumnName("bcr_valid_from");
            entity
                .Property(e => e.BcrValidTo)
                .HasComment("Fim da validade.")
                .HasColumnName("bcr_valid_to");

            entity
                .HasOne(d => d.BcrBuyU)
                .WithMany(p => p.BuyerCredit)
                .HasForeignKey(d => d.BcrBuyUid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_buyer_credit_buy_uid");

            entity
                .HasOne(d => d.BcrOriginDev)
                .WithMany()
                .HasForeignKey(d => d.BcrOriginDevId)
                .HasConstraintName("fk_buyer_credit_origin_dev_id");
        });

        modelBuilder.Entity<CashMovement>(entity =>
        {
            entity.HasKey(e => e.CsmUid).HasName("pk_cash_movement");

            entity.ToTable("cash_movement", "fss", tb =>
                tb.HasComment(
                    "Movimentos de caixa — Entradas/saídas de numerário que não são vendas (ex.: pagamento a barco de apoio, depósito no banco)."
                )
            );

            entity.HasIndex(e => e.CsmCssUid, "ix_csm_css_uid");

            entity.HasIndex(e => e.CsmExpUid, "ix_csm_exp_uid");

            entity.HasIndex(e => e.CsmOriginDevId, "ix_csm_origin_dev_id");

            entity
                .Property(e => e.CsmUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador.")
                .HasColumnName("csm_uid");
            entity
                .Property(e => e.CsmAmount)
                .HasPrecision(18, 2)
                .HasComment("Montante.")
                .HasColumnName("csm_amount");
            entity
                .Property(e => e.CsmCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("csm_created_at");
            entity
                .Property(e => e.CsmCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("csm_created_by");
            entity
                .Property(e => e.CsmCssUid)
                .HasComment("Sessão de caixa.")
                .HasColumnName("csm_css_uid");
            entity
                .Property(e => e.CsmDirection)
                .HasMaxLength(3)
                .HasComment("IN ou OUT.")
                .HasColumnName("csm_direction");
            entity
                .Property(e => e.CsmExpUid)
                .HasComment("Despesa paga a partir da caixa.")
                .HasColumnName("csm_exp_uid");
            entity
                .Property(e => e.CsmIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("csm_is_deleted");
            entity
                .Property(e => e.CsmOccurredAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora.")
                .HasColumnName("csm_occurred_at");
            entity
                .Property(e => e.CsmOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("csm_origin_dev_id");
            entity
                .Property(e => e.CsmReason)
                .HasMaxLength(200)
                .HasComment("Motivo.")
                .HasColumnName("csm_reason");
            entity
                .Property(e => e.CsmRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("csm_row_version");
            entity
                .Property(e => e.CsmUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("csm_updated_at");
            entity
                .Property(e => e.CsmUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("csm_updated_by");

            entity
                .HasOne(d => d.CsmCssU)
                .WithMany(p => p.CashMovement)
                .HasForeignKey(d => d.CsmCssUid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_cash_movement_css_uid");

            entity
                .HasOne(d => d.CsmExpU)
                .WithMany(p => p.CashMovement)
                .HasForeignKey(d => d.CsmExpUid)
                .HasConstraintName("fk_cash_movement_exp_uid");

            entity
                .HasOne(d => d.CsmOriginDev)
                .WithMany(p => p.CashMovement)
                .HasForeignKey(d => d.CsmOriginDevId)
                .HasConstraintName("fk_cash_movement_origin_dev_id");
        });

        modelBuilder.Entity<CashSession>(entity =>
        {
            entity.HasKey(e => e.CssUid).HasName("pk_cash_session");

            entity.ToTable("cash_session", "fss", tb =>
                tb.HasComment(
                    "Sessões de caixa — Abertura e fecho de caixa por operador/dispositivo, com conferência do numerário."
                )
            );

            entity.HasIndex(e => e.CssDevId, "ix_css_dev_id");

            entity.HasIndex(e => e.CssLndUid, "ix_css_lnd_uid");

            entity.HasIndex(e => e.CssOperatorUsrId, "ix_css_operator_usr_id");

            entity.HasIndex(e => e.CssOriginDevId, "ix_css_origin_dev_id");

            entity.HasIndex(e => e.CssVerifiedBy, "ix_css_verified_by");

            entity
                .Property(e => e.CssUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador.")
                .HasColumnName("css_uid");
            entity.Property(e => e.CssClosedAt).HasComment("Fecho.").HasColumnName("css_closed_at");
            entity
                .Property(e => e.CssCountedCash)
                .HasPrecision(18, 2)
                .HasComment("Numerário contado no fecho.")
                .HasColumnName("css_counted_cash");
            entity
                .Property(e => e.CssCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("css_created_at");
            entity
                .Property(e => e.CssCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("css_created_by");
            entity
                .Property(e => e.CssDevId)
                .HasComment("Dispositivo (POS).")
                .HasColumnName("css_dev_id");
            entity
                .Property(e => e.CssIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("css_is_deleted");
            entity
                .Property(e => e.CssLndUid)
                .HasComment("Desembarque principal da sessão.")
                .HasColumnName("css_lnd_uid");
            entity
                .Property(e => e.CssOpenedAt)
                .HasComment("Abertura.")
                .HasColumnName("css_opened_at");
            entity
                .Property(e => e.CssOpeningFloat)
                .HasPrecision(18, 2)
                .HasComment("Fundo de maneio inicial.")
                .HasColumnName("css_opening_float");
            entity
                .Property(e => e.CssOperatorUsrId)
                .HasComment("Operador.")
                .HasColumnName("css_operator_usr_id");
            entity
                .Property(e => e.CssOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("css_origin_dev_id");
            entity
                .Property(e => e.CssRemarks)
                .HasMaxLength(300)
                .HasComment("Justificação da diferença de caixa (FSSR-011).")
                .HasColumnName("css_remarks");
            entity
                .Property(e => e.CssRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("css_row_version");
            entity
                .Property(e => e.CssStatus)
                .HasMaxLength(8)
                .HasDefaultValueSql("'OPEN'::character varying")
                .HasComment("Estado.")
                .HasColumnName("css_status");
            entity
                .Property(e => e.CssUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("css_updated_at");
            entity
                .Property(e => e.CssUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("css_updated_by");
            entity
                .Property(e => e.CssVerifiedAt)
                .HasComment("Quando foi validado o fecho.")
                .HasColumnName("css_verified_at");
            entity
                .Property(e => e.CssVerifiedBy)
                .HasComment("Quem validou o fecho (Financeiro).")
                .HasColumnName("css_verified_by");

            entity
                .HasOne(d => d.CssDev)
                .WithMany(p => p.CashSessionCssDev)
                .HasForeignKey(d => d.CssDevId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_cash_session_dev_id");

            entity
                .HasOne(d => d.CssLndU)
                .WithMany(p => p.CashSession)
                .HasForeignKey(d => d.CssLndUid)
                .HasConstraintName("fk_cash_session_lnd_uid");

            entity
                .HasOne(d => d.CssOperatorUsr)
                .WithMany(p => p.CashSessionCssOperatorUsr)
                .HasForeignKey(d => d.CssOperatorUsrId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_cash_session_operator_usr_id");

            entity
                .HasOne(d => d.CssOriginDev)
                .WithMany(p => p.CashSessionCssOriginDev)
                .HasForeignKey(d => d.CssOriginDevId)
                .HasConstraintName("fk_cash_session_origin_dev_id");

            entity
                .HasOne(d => d.CssVerifiedByNavigation)
                .WithMany(p => p.CashSessionCssVerifiedByNavigation)
                .HasForeignKey(d => d.CssVerifiedBy)
                .HasConstraintName("fk_cash_session_verified_by");
        });

        modelBuilder.Entity<CertificateType>(entity =>
        {
            entity.HasKey(e => e.CetId).HasName("pk_certificate_type");

            entity.ToTable("certificate_type", "fps", tb =>
                tb.HasComment(
                    "Tipo de licença/certificado — Tipos de licenças e certificados da embarcação (licença de pesca, navegabilidade, meios de salvação, rádio, seguro, sanitário)."
                )
            );

            entity.HasIndex(e => e.CetCode, "uq_certificate_type_code").IsUnique();

            entity
                .Property(e => e.CetId)
                .HasComment("Identificador do tipo.")
                .HasColumnName("cet_id");
            entity
                .Property(e => e.CetCode)
                .HasMaxLength(20)
                .HasComment(
                    "Código (FISHING_LICENSE, SEAWORTHINESS, SAFETY, RADIO, INSURANCE, SANITARY)."
                )
                .HasColumnName("cet_code");
            entity
                .Property(e => e.CetIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("cet_is_active");
            entity
                .Property(e => e.CetIssuingAuthority)
                .HasMaxLength(100)
                .HasComment("Entidade emissora habitual.")
                .HasColumnName("cet_issuing_authority");
            entity
                .Property(e => e.CetNamePt)
                .HasMaxLength(80)
                .HasComment("Designação.")
                .HasColumnName("cet_name_pt");
            entity
                .Property(e => e.CetRenewalLeadDays)
                .HasDefaultValue((short)30)
                .HasComment("Antecedência do alerta de renovação, em dias.")
                .HasColumnName("cet_renewal_lead_days");
            entity
                .Property(e => e.CetRequiredForFishing)
                .HasComment(
                    "Se a validade deste documento é obrigatória para planear/iniciar pescas (FPL-006)."
                )
                .HasColumnName("cet_required_for_fishing");
        });

        modelBuilder.Entity<ChangeLog>(entity =>
        {
            entity.HasKey(e => e.ChgId).HasName("pk_change_log");

            entity.ToTable("change_log", "plt", tb =>
                tb.HasComment(
                    "Registo de alterações (sincronização) — Feed de alterações monotónico usado pelos dispositivos para obter apenas o que mudou (pull incremental). Preenchido por triggers."
                )
            );

            entity.HasIndex(e => new { e.ChgTableName, e.ChgId }, "ix_chg_table");

            entity
                .Property(e => e.ChgId)
                .HasComment("Versão global (monotónica).")
                .HasColumnName("chg_id");
            entity
                .Property(e => e.ChgChangedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora.")
                .HasColumnName("chg_changed_at");
            entity
                .Property(e => e.ChgOperation)
                .HasMaxLength(1)
                .HasComment("I insert, U update, D delete lógico.")
                .HasColumnName("chg_operation");
            entity
                .Property(e => e.ChgRowKey)
                .HasMaxLength(64)
                .HasComment("Chave do registo.")
                .HasColumnName("chg_row_key");
            entity
                .Property(e => e.ChgScopeVslId)
                .HasComment("Embarcação de âmbito (para filtrar o que cada tablet recebe).")
                .HasColumnName("chg_scope_vsl_id");
            entity
                .Property(e => e.ChgTableName)
                .HasMaxLength(60)
                .HasComment("Tabela alterada.")
                .HasColumnName("chg_table_name");
        });

        modelBuilder.Entity<ClimateInfo>(entity =>
        {
            entity.HasKey(e => e.CliId).HasName("pk_climate_info");

            entity.ToTable("climate_info", "fps", tb =>
                tb.HasComment(
                    "Clima (meteorologia marinha) — Previsões e observações meteorológicas e de agitação marítima por ponto/zona."
                )
            );

            entity.HasIndex(e => e.CliFiaId, "ix_cli_fia_id");

            entity.HasIndex(
                e => new
                {
                    e.CliLatitude,
                    e.CliLongitude,
                    e.CliValidAt,
                },
                "ix_cli_point_time"
            );

            entity.Property(e => e.CliId).HasComment("Identificador.").HasColumnName("cli_id");
            entity
                .Property(e => e.CliAirTempC)
                .HasPrecision(4, 1)
                .HasComment("Temperatura do ar (°C).")
                .HasColumnName("cli_air_temp_c");
            entity
                .Property(e => e.CliBeaufort)
                .HasComment("Força do vento na escala de Beaufort (derivada).")
                .HasColumnName("cli_beaufort");
            entity
                .Property(e => e.CliFiaId)
                .HasComment("Zona de pesca (quando a previsão é por zona).")
                .HasColumnName("cli_fia_id");
            entity
                .Property(e => e.CliIsObserved)
                .HasComment("TRUE se for observação registada a bordo; FALSE se previsão.")
                .HasColumnName("cli_is_observed");
            entity
                .Property(e => e.CliIssuedAt)
                .HasComment("Instante de emissão da previsão.")
                .HasColumnName("cli_issued_at");
            entity
                .Property(e => e.CliLatitude)
                .HasPrecision(9, 6)
                .HasComment("Latitude do ponto.")
                .HasColumnName("cli_latitude");
            entity
                .Property(e => e.CliLongitude)
                .HasPrecision(9, 6)
                .HasComment("Longitude do ponto.")
                .HasColumnName("cli_longitude");
            entity
                .Property(e => e.CliModel)
                .HasMaxLength(40)
                .HasComment("Modelo numérico usado pela fonte.")
                .HasColumnName("cli_model");
            entity
                .Property(e => e.CliPrecipitationMm)
                .HasPrecision(5, 1)
                .HasComment("Precipitação (mm).")
                .HasColumnName("cli_precipitation_mm");
            entity
                .Property(e => e.CliPressureHpa)
                .HasPrecision(6, 1)
                .HasComment("Pressão atmosférica (hPa).")
                .HasColumnName("cli_pressure_hpa");
            entity
                .Property(e => e.CliSeaSurfaceTempC)
                .HasPrecision(4, 1)
                .HasComment("Temperatura da superfície do mar (°C).")
                .HasColumnName("cli_sea_surface_temp_c");
            entity
                .Property(e => e.CliSource)
                .HasMaxLength(20)
                .HasComment("Fonte (OPEN_METEO, WINDY, CREW).")
                .HasColumnName("cli_source");
            entity
                .Property(e => e.CliSwellHeightM)
                .HasPrecision(4, 2)
                .HasComment("Altura da ondulação (swell) (m).")
                .HasColumnName("cli_swell_height_m");
            entity
                .Property(e => e.CliValidAt)
                .HasComment("Instante a que os valores se referem.")
                .HasColumnName("cli_valid_at");
            entity
                .Property(e => e.CliVisibilityKm)
                .HasPrecision(5, 1)
                .HasComment("Visibilidade (km).")
                .HasColumnName("cli_visibility_km");
            entity
                .Property(e => e.CliWaveDirDeg)
                .HasComment("Direção da onda (graus).")
                .HasColumnName("cli_wave_dir_deg");
            entity
                .Property(e => e.CliWaveHeightM)
                .HasPrecision(4, 2)
                .HasComment("Altura significativa da onda (m).")
                .HasColumnName("cli_wave_height_m");
            entity
                .Property(e => e.CliWavePeriodS)
                .HasPrecision(4, 1)
                .HasComment("Período da onda (s).")
                .HasColumnName("cli_wave_period_s");
            entity
                .Property(e => e.CliWindDirDeg)
                .HasComment("Direção do vento (graus).")
                .HasColumnName("cli_wind_dir_deg");
            entity
                .Property(e => e.CliWindGustKn)
                .HasPrecision(5, 1)
                .HasComment("Rajada (nós).")
                .HasColumnName("cli_wind_gust_kn");
            entity
                .Property(e => e.CliWindSpeedKn)
                .HasPrecision(5, 1)
                .HasComment("Velocidade do vento (nós).")
                .HasColumnName("cli_wind_speed_kn");

            entity
                .HasOne(d => d.CliFia)
                .WithMany(p => p.ClimateInfo)
                .HasForeignKey(d => d.CliFiaId)
                .HasConstraintName("fk_climate_info_fia_id");
        });

        modelBuilder.Entity<Company>(entity =>
        {
            entity.HasKey(e => e.CpyId).HasName("pk_company");

            entity.ToTable("company", "core", tb =>
                tb.HasComment(
                    "Empresas / Entidades — Entidades (empresas ou indivíduos) que podem ser proprietários, operadores, sócios, fornecedores ou compradores institucionais. Generalização das funções específicas."
                )
            );

            entity.HasIndex(e => e.CpyCtrCode, "ix_cpy_ctr_code");

            entity.HasIndex(e => e.CpySubCode, "ix_cpy_sub_code");

            entity
                .HasIndex(e => new { e.CpyCtrCode, e.CpyTaxId }, "uq_company_ctr_code_tax_id")
                .IsUnique();

            entity
                .Property(e => e.CpyId)
                .HasComment("Identificador da entidade.")
                .HasColumnName("cpy_id");
            entity
                .Property(e => e.CpyAddressLine)
                .HasMaxLength(200)
                .HasComment("Morada (rua, número, bairro).")
                .HasColumnName("cpy_address_line");
            entity
                .Property(e => e.CpyCity)
                .HasMaxLength(80)
                .HasComment("Localidade/município.")
                .HasColumnName("cpy_city");
            entity
                .Property(e => e.CpyCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("cpy_created_at");
            entity
                .Property(e => e.CpyCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("cpy_created_by");
            entity
                .Property(e => e.CpyCtrCode)
                .HasMaxLength(3)
                .HasDefaultValueSql("'AGO'::bpchar")
                .IsFixedLength()
                .HasComment("País da sede/residência fiscal.")
                .HasColumnName("cpy_ctr_code");
            entity
                .Property(e => e.CpyEmail)
                .HasMaxLength(254)
                .HasComment("Endereço de correio eletrónico.")
                .HasColumnName("cpy_email");
            entity
                .Property(e => e.CpyIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("cpy_is_active");
            entity
                .Property(e => e.CpyLegalName)
                .HasMaxLength(200)
                .HasComment("Denominação social completa (para documentos fiscais).")
                .HasColumnName("cpy_legal_name");
            entity
                .Property(e => e.CpyName)
                .HasMaxLength(150)
                .HasComment("Nome comercial ou nome da pessoa.")
                .HasColumnName("cpy_name");
            entity
                .Property(e => e.CpyPartyType)
                .HasMaxLength(1)
                .HasDefaultValueSql("'O'::bpchar")
                .HasComment("Tipo de entidade: O = organização, P = pessoa singular.")
                .HasColumnName("cpy_party_type");
            entity
                .Property(e => e.CpyPhone)
                .HasMaxLength(16)
                .HasComment("Telefone em formato internacional E.164 (ex.: +244923000000).")
                .HasColumnName("cpy_phone");
            entity
                .Property(e => e.CpyPostalCode)
                .HasMaxLength(20)
                .HasComment("Código postal (quando aplicável).")
                .HasColumnName("cpy_postal_code");
            entity
                .Property(e => e.CpyRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("cpy_row_version");
            entity
                .Property(e => e.CpySubCode)
                .HasMaxLength(6)
                .HasComment("Província/região (ISO 3166-2).")
                .HasColumnName("cpy_sub_code");
            entity
                .Property(e => e.CpyTaxId)
                .HasMaxLength(20)
                .HasComment(
                    "Número de Identificação Fiscal (NIF) atribuído pela AGT ou administração fiscal estrangeira."
                )
                .HasColumnName("cpy_tax_id");
            entity
                .Property(e => e.CpyUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("cpy_updated_at");
            entity
                .Property(e => e.CpyUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("cpy_updated_by");

            entity
                .HasOne(d => d.CpyCtrCodeNavigation)
                .WithMany(p => p.Company)
                .HasForeignKey(d => d.CpyCtrCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_company_ctr_code");

            entity
                .HasOne(d => d.CpySubCodeNavigation)
                .WithMany(p => p.Company)
                .HasForeignKey(d => d.CpySubCode)
                .HasConstraintName("fk_company_sub_code");
        });

        modelBuilder.Entity<CompanyOperator>(entity =>
        {
            entity.HasKey(e => e.CopId).HasName("pk_company_operator");

            entity.ToTable("company_operator", "fps", tb =>
                tb.HasComment(
                    "Operadores — Especialização de Empresas: entidades que operam embarcações, com período de operação."
                )
            );

            entity.HasIndex(e => e.CopCpyId, "ix_cop_cpy_id");

            entity
                .Property(e => e.CopId)
                .HasComment("Identificador do operador.")
                .HasColumnName("cop_id");
            entity.Property(e => e.CopCpyId).HasComment("Entidade.").HasColumnName("cop_cpy_id");
            entity
                .Property(e => e.CopCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("cop_created_at");
            entity
                .Property(e => e.CopCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("cop_created_by");
            entity
                .Property(e => e.CopEndDate)
                .HasComment("Fim do período de operação (nulo = em curso).")
                .HasColumnName("cop_end_date");
            entity
                .Property(e => e.CopIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("cop_is_active");
            entity
                .Property(e => e.CopRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("cop_row_version");
            entity
                .Property(e => e.CopStartDate)
                .HasComment("Início do período de operação.")
                .HasColumnName("cop_start_date");
            entity
                .Property(e => e.CopUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("cop_updated_at");
            entity
                .Property(e => e.CopUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("cop_updated_by");

            entity
                .HasOne(d => d.CopCpy)
                .WithMany(p => p.CompanyOperator)
                .HasForeignKey(d => d.CopCpyId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_company_operator_cpy_id");
        });

        modelBuilder.Entity<CompanyOwner>(entity =>
        {
            entity.HasKey(e => e.CowId).HasName("pk_company_owner");

            entity.ToTable("company_owner", "fps", tb =>
                tb.HasComment(
                    "Proprietários — Especialização de Empresas: entidades proprietárias registadas de embarcações."
                )
            );

            entity.HasIndex(e => e.CowCpyId, "ix_cow_cpy_id");

            entity.HasIndex(e => e.CowCpyId, "uq_company_owner_cpy_id").IsUnique();

            entity
                .Property(e => e.CowId)
                .HasComment("Identificador do proprietário.")
                .HasColumnName("cow_id");
            entity.Property(e => e.CowCpyId).HasComment("Entidade.").HasColumnName("cow_cpy_id");
            entity
                .Property(e => e.CowCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("cow_created_at");
            entity
                .Property(e => e.CowCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("cow_created_by");
            entity
                .Property(e => e.CowIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("cow_is_active");
            entity
                .Property(e => e.CowRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("cow_row_version");
            entity
                .Property(e => e.CowUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("cow_updated_at");
            entity
                .Property(e => e.CowUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("cow_updated_by");

            entity
                .HasOne(d => d.CowCpy)
                .WithOne(p => p.CompanyOwner)
                .HasForeignKey<CompanyOwner>(d => d.CowCpyId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_company_owner_cpy_id");
        });

        modelBuilder.Entity<CompanyPartner>(entity =>
        {
            entity.HasKey(e => e.CppId).HasName("pk_company_partner");

            entity.ToTable("company_partner", "fps", tb =>
                tb.HasComment(
                    "Sócios — Especialização de Empresas: sócios/acionistas de embarcações. Dados bancários movidos para BANK_ACCOUNT."
                )
            );

            entity.HasIndex(e => e.CppCpyId, "ix_cpp_cpy_id");

            entity.HasIndex(e => e.CppDefaultBkaId, "ix_cpp_default_bka_id");

            entity.HasIndex(e => e.CppCpyId, "uq_company_partner_cpy_id").IsUnique();

            entity
                .Property(e => e.CppId)
                .HasComment("Identificador do sócio.")
                .HasColumnName("cpp_id");
            entity
                .Property(e => e.CppCpyId)
                .HasComment("Entidade (pessoa ou empresa).")
                .HasColumnName("cpp_cpy_id");
            entity
                .Property(e => e.CppCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("cpp_created_at");
            entity
                .Property(e => e.CppCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("cpp_created_by");
            entity
                .Property(e => e.CppDefaultBkaId)
                .HasComment("Conta bancária para pagamento de dividendos.")
                .HasColumnName("cpp_default_bka_id");
            entity
                .Property(e => e.CppIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("cpp_is_active");
            entity
                .Property(e => e.CppRepresentativeName)
                .HasMaxLength(100)
                .HasComment("Nome do representante legal (quando o sócio é uma empresa).")
                .HasColumnName("cpp_representative_name");
            entity
                .Property(e => e.CppRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("cpp_row_version");
            entity
                .Property(e => e.CppUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("cpp_updated_at");
            entity
                .Property(e => e.CppUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("cpp_updated_by");

            entity
                .HasOne(d => d.CppCpy)
                .WithOne(p => p.CompanyPartner)
                .HasForeignKey<CompanyPartner>(d => d.CppCpyId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_company_partner_cpy_id");

            entity
                .HasOne(d => d.CppDefaultBka)
                .WithMany(p => p.CompanyPartner)
                .HasForeignKey(d => d.CppDefaultBkaId)
                .HasConstraintName("fk_company_partner_default_bka_id");
        });

        modelBuilder.Entity<CompanySupplier>(entity =>
        {
            entity.HasKey(e => e.CsuId).HasName("pk_company_supplier");

            entity.ToTable("company_supplier", "ems", tb =>
                tb.HasComment(
                    "Fornecedores — Especialização de Empresas: fornecedores de bens e serviços (combustível, gelo, estaleiros, peças). Funde SELLER do SQLite."
                )
            );

            entity.HasIndex(e => e.CsuCpyId, "ix_csu_cpy_id");

            entity.HasIndex(e => e.CsuDefaultBkaId, "ix_csu_default_bka_id");

            entity.HasIndex(e => e.CsuDefaultExcId, "ix_csu_default_exc_id");

            entity.HasIndex(e => e.CsuCpyId, "uq_company_supplier_cpy_id").IsUnique();

            entity.Property(e => e.CsuId).HasComment("Identificador.").HasColumnName("csu_id");
            entity.Property(e => e.CsuCpyId).HasComment("Entidade.").HasColumnName("csu_cpy_id");
            entity
                .Property(e => e.CsuCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("csu_created_at");
            entity
                .Property(e => e.CsuCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("csu_created_by");
            entity
                .Property(e => e.CsuDefaultBkaId)
                .HasComment("Conta bancária para pagamentos.")
                .HasColumnName("csu_default_bka_id");
            entity
                .Property(e => e.CsuDefaultExcId)
                .HasComment("Categoria de despesa habitual.")
                .HasColumnName("csu_default_exc_id");
            entity
                .Property(e => e.CsuIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("csu_is_active");
            entity
                .Property(e => e.CsuPaymentTermDays)
                .HasComment("Prazo de pagamento acordado (dias).")
                .HasColumnName("csu_payment_term_days");
            entity
                .Property(e => e.CsuRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("csu_row_version");
            entity
                .Property(e => e.CsuUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("csu_updated_at");
            entity
                .Property(e => e.CsuUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("csu_updated_by");

            entity
                .HasOne(d => d.CsuCpy)
                .WithOne(p => p.CompanySupplier)
                .HasForeignKey<CompanySupplier>(d => d.CsuCpyId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_company_supplier_cpy_id");

            entity
                .HasOne(d => d.CsuDefaultBka)
                .WithMany(p => p.CompanySupplier)
                .HasForeignKey(d => d.CsuDefaultBkaId)
                .HasConstraintName("fk_company_supplier_default_bka_id");

            entity
                .HasOne(d => d.CsuDefaultExc)
                .WithMany(p => p.CompanySupplier)
                .HasForeignKey(d => d.CsuDefaultExcId)
                .HasConstraintName("fk_company_supplier_default_exc_id");
        });

        modelBuilder.Entity<CostCenter>(entity =>
        {
            entity.HasKey(e => e.CctId).HasName("pk_cost_center");

            entity.ToTable("cost_center", "ems", tb =>
                tb.HasComment(
                    "Centros de custo — Centros de custo (uma por embarcação, administração, vendas) para apuramento de resultados."
                )
            );

            entity.HasIndex(e => e.CctVslId, "ix_cct_vsl_id");

            entity.HasIndex(e => e.CctCode, "uq_cost_center_code").IsUnique();

            entity.HasIndex(e => e.CctVslId, "uq_cost_center_vsl_id").IsUnique();

            entity.Property(e => e.CctId).HasComment("Identificador.").HasColumnName("cct_id");
            entity
                .Property(e => e.CctCenterType)
                .HasMaxLength(10)
                .HasComment("Tipo.")
                .HasColumnName("cct_center_type");
            entity
                .Property(e => e.CctCode)
                .HasMaxLength(20)
                .HasComment("Código.")
                .HasColumnName("cct_code");
            entity
                .Property(e => e.CctCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("cct_created_at");
            entity
                .Property(e => e.CctCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("cct_created_by");
            entity
                .Property(e => e.CctIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("cct_is_active");
            entity
                .Property(e => e.CctName)
                .HasMaxLength(80)
                .HasComment("Designação.")
                .HasColumnName("cct_name");
            entity
                .Property(e => e.CctRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("cct_row_version");
            entity
                .Property(e => e.CctUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("cct_updated_at");
            entity
                .Property(e => e.CctUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("cct_updated_by");
            entity
                .Property(e => e.CctVslId)
                .HasComment("Embarcação (centros do tipo VESSEL).")
                .HasColumnName("cct_vsl_id");

            entity
                .HasOne(d => d.CctVsl)
                .WithOne(p => p.CostCenter)
                .HasForeignKey<CostCenter>(d => d.CctVslId)
                .HasConstraintName("fk_cost_center_vsl_id");
        });

        modelBuilder.Entity<Country>(entity =>
        {
            entity.HasKey(e => e.CtrCode).HasName("pk_country");

            entity.ToTable("country", "core", tb =>
                tb.HasComment("Países — Tabela de países e respetivas bandeiras de registo.")
            );

            entity.HasIndex(e => e.CtrCode2, "uq_country_code2").IsUnique();

            entity
                .Property(e => e.CtrCode)
                .HasMaxLength(3)
                .IsFixedLength()
                .HasComment("Código ISO 3166-1 alpha-3 (ex.: AGO).")
                .HasColumnName("ctr_code");
            entity
                .Property(e => e.CtrCode2)
                .HasMaxLength(2)
                .IsFixedLength()
                .HasComment(
                    "Código ISO 3166-1 alpha-2 (ex.: AO); usado no campo customerCountry da AGT."
                )
                .HasColumnName("ctr_code2");
            entity
                .Property(e => e.CtrIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("ctr_is_active");
            entity
                .Property(e => e.CtrMmsiMid)
                .HasMaxLength(20)
                .HasComment(
                    "Maritime Identification Digits (MID) atribuídos ao país (ex.: 603 para Angola), separados por vírgula."
                )
                .HasColumnName("ctr_mmsi_mid");
            entity
                .Property(e => e.CtrNameEn)
                .HasMaxLength(80)
                .HasComment("Nome do país em inglês.")
                .HasColumnName("ctr_name_en");
            entity
                .Property(e => e.CtrNamePt)
                .HasMaxLength(80)
                .HasComment("Nome do país em português.")
                .HasColumnName("ctr_name_pt");
            entity
                .Property(e => e.CtrNumericCode)
                .HasMaxLength(3)
                .IsFixedLength()
                .HasComment("Código numérico ISO 3166-1 (ex.: 024).")
                .HasColumnName("ctr_numeric_code");
        });

        modelBuilder.Entity<Currency>(entity =>
        {
            entity.HasKey(e => e.CurCode).HasName("pk_currency");

            entity.ToTable("currency", "core", tb =>
                tb.HasComment(
                    "Moedas — Moedas usadas em custos, vendas e câmbios. Por defeito as vendas são feitas em AOA."
                )
            );

            entity
                .Property(e => e.CurCode)
                .HasMaxLength(3)
                .IsFixedLength()
                .HasComment("Código alfabético ISO 4217 (ex.: AOA, EUR, USD).")
                .HasColumnName("cur_code");
            entity
                .Property(e => e.CurIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("cur_is_active");
            entity
                .Property(e => e.CurMinorUnit)
                .HasDefaultValue((short)2)
                .HasComment("Número de casas decimais da moeda (ISO 4217).")
                .HasColumnName("cur_minor_unit");
            entity
                .Property(e => e.CurName)
                .HasMaxLength(50)
                .HasComment("Nome da moeda.")
                .HasColumnName("cur_name");
            entity
                .Property(e => e.CurNumericCode)
                .HasMaxLength(3)
                .IsFixedLength()
                .HasComment("Código numérico ISO 4217 (ex.: 973 para AOA).")
                .HasColumnName("cur_numeric_code");
            entity
                .Property(e => e.CurSymbol)
                .HasMaxLength(5)
                .HasComment("Símbolo para apresentação (ex.: Kz, €).")
                .HasColumnName("cur_symbol");
        });

        modelBuilder.Entity<Dashboard>(entity =>
        {
            entity.HasKey(e => e.DshId).HasName("pk_dashboard");

            entity.ToTable("dashboard", "emd", tb =>
                tb.HasComment("Painéis — Painéis guardados (por utilizador ou partilhados).")
            );

            entity.HasIndex(e => e.DshOwnerUsrId, "ix_dsh_owner_usr_id");

            entity.Property(e => e.DshId).HasComment("Identificador.").HasColumnName("dsh_id");
            entity
                .Property(e => e.DshCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("dsh_created_at");
            entity
                .Property(e => e.DshCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("dsh_created_by");
            entity
                .Property(e => e.DshIsDefault)
                .HasComment("Painel inicial do dono.")
                .HasColumnName("dsh_is_default");
            entity
                .Property(e => e.DshIsShared)
                .HasComment("Visível para outros utilizadores com acesso ao EMD.")
                .HasColumnName("dsh_is_shared");
            entity
                .Property(e => e.DshName)
                .HasMaxLength(80)
                .HasComment("Nome do painel.")
                .HasColumnName("dsh_name");
            entity
                .Property(e => e.DshOwnerUsrId)
                .HasComment("Dono do painel.")
                .HasColumnName("dsh_owner_usr_id");
            entity
                .Property(e => e.DshRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("dsh_row_version");
            entity
                .Property(e => e.DshUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("dsh_updated_at");
            entity
                .Property(e => e.DshUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("dsh_updated_by");

            entity
                .HasOne(d => d.DshOwnerUsr)
                .WithMany(p => p.Dashboard)
                .HasForeignKey(d => d.DshOwnerUsrId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_dashboard_owner_usr_id");
        });

        modelBuilder.Entity<DashboardWidget>(entity =>
        {
            entity.HasKey(e => e.DswId).HasName("pk_dashboard_widget");

            entity.ToTable("dashboard_widget", "emd", tb =>
                tb.HasComment(
                    "Componentes do painel — Gráficos/cartões de um painel, com o indicador, tipo de visualização, posição e filtros."
                )
            );

            entity.HasIndex(e => e.DswDshId, "ix_dsw_dsh_id");

            entity.HasIndex(e => e.DswKpiCode, "ix_dsw_kpi_code");

            entity.Property(e => e.DswId).HasComment("Identificador.").HasColumnName("dsw_id");
            entity
                .Property(e => e.DswCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("dsw_created_at");
            entity
                .Property(e => e.DswCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("dsw_created_by");
            entity.Property(e => e.DswDshId).HasComment("Painel.").HasColumnName("dsw_dsh_id");
            entity
                .Property(e => e.DswFilters)
                .HasComment("Filtros aplicados (período, embarcação, espécie).")
                .HasColumnType("jsonb")
                .HasColumnName("dsw_filters");
            entity
                .Property(e => e.DswKpiCode)
                .HasMaxLength(30)
                .HasComment("Indicador apresentado.")
                .HasColumnName("dsw_kpi_code");
            entity
                .Property(e => e.DswLayout)
                .HasComment("Posição e tamanho na grelha (x, y, w, h).")
                .HasColumnType("jsonb")
                .HasColumnName("dsw_layout");
            entity
                .Property(e => e.DswRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("dsw_row_version");
            entity
                .Property(e => e.DswUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("dsw_updated_at");
            entity
                .Property(e => e.DswUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("dsw_updated_by");
            entity
                .Property(e => e.DswVisual)
                .HasMaxLength(12)
                .HasComment("Tipo de visualização.")
                .HasColumnName("dsw_visual");

            entity
                .HasOne(d => d.DswDsh)
                .WithMany(p => p.DashboardWidget)
                .HasForeignKey(d => d.DswDshId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_dashboard_widget_dsh_id");

            entity
                .HasOne(d => d.DswKpiCodeNavigation)
                .WithMany(p => p.DashboardWidget)
                .HasForeignKey(d => d.DswKpiCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_dashboard_widget_kpi_code");
        });

        modelBuilder.Entity<DepartureAttendance>(entity =>
        {
            entity.HasKey(e => e.DatUid).HasName("pk_departure_attendance");

            entity.ToTable("departure_attendance", "fps", tb =>
                tb.HasComment(
                    "Presença à partida — Presença de cada tripulante à partida, incluindo tripulantes de última hora não escalados (FPL-011)."
                )
            );

            entity.HasIndex(e => e.DatFdpUid, "ix_dat_fdp_uid");

            entity.HasIndex(e => e.DatEmpId, "ix_dat_emp_id");

            entity.HasIndex(e => e.DatEjcId, "ix_dat_ejc_id");

            entity.HasIndex(e => e.DatOriginDevId, "ix_dat_origin_dev_id");

            entity
                .HasIndex(
                    e => new { e.DatFdpUid, e.DatEmpId },
                    "uq_departure_attendance_fdp_uid_emp_id"
                )
                .IsUnique();

            entity
                .Property(e => e.DatAbsenceReason)
                .HasMaxLength(200)
                .HasComment("Motivo da falta.")
                .HasColumnName("dat_absence_reason");
            entity
                .Property(e => e.DatCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("dat_created_at");
            entity
                .Property(e => e.DatCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("dat_created_by");
            entity
                .Property(e => e.DatEjcId)
                .HasComment("Categoria a bordo.")
                .HasColumnName("dat_ejc_id");
            entity.Property(e => e.DatEmpId).HasComment("Tripulante.").HasColumnName("dat_emp_id");
            entity.Property(e => e.DatFdpUid).HasComment("Partida.").HasColumnName("dat_fdp_uid");
            entity
                .Property(e => e.DatIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("dat_is_deleted");
            entity
                .Property(e => e.DatLastMinute)
                .HasComment("Tripulante acrescentado à partida, fora da escala.")
                .HasColumnName("dat_last_minute");
            entity
                .Property(e => e.DatOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("dat_origin_dev_id");
            entity
                .Property(e => e.DatPresent)
                .HasComment("Se está a bordo (1) ou faltou (0).")
                .HasColumnName("dat_present");
            entity
                .Property(e => e.DatRowVersion)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("dat_row_version");
            entity
                .Property(e => e.DatUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador (UUID v7, pode nascer offline).")
                .HasColumnName("dat_uid");
            entity
                .Property(e => e.DatUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("dat_updated_at");
            entity
                .Property(e => e.DatUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("dat_updated_by");

            entity
                .HasOne(d => d.DatFdpU)
                .WithMany(p => p.DepartureAttendance)
                .HasForeignKey(d => d.DatFdpUid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_departure_attendance_fdp_uid");

            entity
                .HasOne(d => d.DatEmp)
                .WithMany()
                .HasForeignKey(d => d.DatEmpId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_departure_attendance_emp_id");

            entity
                .HasOne(d => d.DatEjc)
                .WithMany()
                .HasForeignKey(d => d.DatEjcId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_departure_attendance_ejc_id");

            entity
                .HasOne(d => d.DatOriginDev)
                .WithMany()
                .HasForeignKey(d => d.DatOriginDevId)
                .HasConstraintName("fk_departure_attendance_origin_dev_id");
        });

        modelBuilder.Entity<Device>(entity =>
        {
            entity.HasKey(e => e.DevId).HasName("pk_device");

            entity.ToTable("device", "plt", tb =>
                tb.HasComment(
                    "Dispositivos — Dispositivos móveis registados (tablets de bordo, POS Sunmi, telemóveis) — requisito do Administrador."
                )
            );

            entity.HasIndex(e => e.DevAssignedVslId, "ix_dev_assigned_vsl_id");

            entity.HasIndex(e => e.DevName, "uq_device_name").IsUnique();

            entity.HasIndex(e => e.DevSerialNo, "uq_device_serial_no").IsUnique();

            entity
                .Property(e => e.DevId)
                .ValueGeneratedNever()
                .HasComment("Identificador do dispositivo (gerado no registo).")
                .HasColumnName("dev_id");
            entity
                .Property(e => e.DevAssignedVslId)
                .HasComment("Embarcação a que o tablet está afeto.")
                .HasColumnName("dev_assigned_vsl_id");
            entity
                .Property(e => e.DevCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("dev_created_at");
            entity
                .Property(e => e.DevCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("dev_created_by");
            entity
                .Property(e => e.DevDeviceType)
                .HasMaxLength(8)
                .HasComment("Tipo.")
                .HasColumnName("dev_device_type");
            entity
                .Property(e => e.DevIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("dev_is_active");
            entity
                .Property(e => e.DevModel)
                .HasMaxLength(60)
                .HasComment("Modelo (ex.: Sunmi V2 PRO).")
                .HasColumnName("dev_model");
            entity
                .Property(e => e.DevName)
                .HasMaxLength(60)
                .HasComment("Nome (ex.: POS-DOCA-01, TAB-HORTOMAR-I).")
                .HasColumnName("dev_name");
            entity
                .Property(e => e.DevPublicKeyPem)
                .HasComment(
                    "Chave pública do dispositivo (autenticação do dispositivo e assinatura dos lotes de sincronização)."
                )
                .HasColumnName("dev_public_key_pem");
            entity
                .Property(e => e.DevPushToken)
                .HasMaxLength(300)
                .HasComment("Token de notificações push.")
                .HasColumnName("dev_push_token");
            entity
                .Property(e => e.DevRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("dev_row_version");
            entity
                .Property(e => e.DevSerialNo)
                .HasMaxLength(60)
                .HasComment("Número de série.")
                .HasColumnName("dev_serial_no");
            entity
                .Property(e => e.DevUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("dev_updated_at");
            entity
                .Property(e => e.DevUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("dev_updated_by");

            entity
                .HasOne(d => d.DevAssignedVsl)
                .WithMany(p => p.Device)
                .HasForeignKey(d => d.DevAssignedVslId)
                .HasConstraintName("fk_device_assigned_vsl_id");
        });

        modelBuilder.Entity<DeviceApproval>(entity =>
        {
            entity.HasKey(e => e.DapId).HasName("pk_device_approval");

            entity.ToTable("device_approval", "plt", tb =>
                tb.HasComment(
                    "Aprovação do dispositivo — Aprovação, bloqueio ou retirada de um tablet ou POS registado, pelo administrador (UC-PLT-03b). Vale a decisão mais recente."
                )
            );

            entity.HasIndex(e => e.DapDevId, "ix_dap_dev_id");

            entity
                .Property(e => e.DapCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("dap_created_at");
            entity
                .Property(e => e.DapCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("dap_created_by");
            entity
                .Property(e => e.DapDecidedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC).")
                .HasColumnName("dap_decided_at");
            entity
                .Property(e => e.DapDecidedBy)
                .HasComment("Administrador.")
                .HasColumnName("dap_decided_by");
            entity
                .Property(e => e.DapDecision)
                .HasMaxLength(10)
                .HasComment("Decisão.")
                .HasColumnName("dap_decision");
            entity.Property(e => e.DapDevId).HasComment("Dispositivo.").HasColumnName("dap_dev_id");
            entity.Property(e => e.DapId).HasComment("Identificador.").HasColumnName("dap_id");
            entity
                .Property(e => e.DapReason)
                .HasMaxLength(300)
                .HasComment("Motivo.")
                .HasColumnName("dap_reason");
            entity
                .Property(e => e.DapRowVersion)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("dap_row_version");
            entity
                .Property(e => e.DapUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("dap_updated_at");
            entity
                .Property(e => e.DapUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("dap_updated_by");

            entity
                .HasOne(d => d.DapDev)
                .WithMany(p => p.DeviceApproval)
                .HasForeignKey(d => d.DapDevId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_device_approval_dev_id");
        });

        modelBuilder.Entity<DocumentCancellation>(entity =>
        {
            entity.HasKey(e => e.DcaUid).HasName("pk_document_cancellation");

            entity.ToTable("document_cancellation", "fss", tb =>
                tb.HasComment(
                    "Anulação do documento — Anulação de um documento de venda com motivo (UC-FSS-08b). O estado A do documento é derivado; a anulação é comunicada à AGT."
                )
            );

            entity.HasIndex(e => e.DcaSdcUid, "ix_dca_sdc_uid");

            entity.HasIndex(e => e.DcaSdcUid, "uq_document_cancellation_sdc_uid").IsUnique();

            entity
                .Property(e => e.DcaCancelledAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) da anulação.")
                .HasColumnName("dca_cancelled_at");
            entity
                .Property(e => e.DcaCancelledBy)
                .HasComment("Utilizador (Financeiro ou Direção).")
                .HasColumnName("dca_cancelled_by");
            entity
                .Property(e => e.DcaCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("dca_created_at");
            entity
                .Property(e => e.DcaCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("dca_created_by");
            entity
                .Property(e => e.DcaReason)
                .HasMaxLength(300)
                .HasComment("Motivo da anulação.")
                .HasColumnName("dca_reason");
            entity
                .Property(e => e.DcaRowVersion)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("dca_row_version");
            entity
                .Property(e => e.DcaSdcUid)
                .HasComment("Documento anulado.")
                .HasColumnName("dca_sdc_uid");
            entity
                .Property(e => e.DcaUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador (UUID v7, pode nascer offline).")
                .HasColumnName("dca_uid");
            entity
                .Property(e => e.DcaUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("dca_updated_at");
            entity
                .Property(e => e.DcaUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("dca_updated_by");

            entity
                .HasOne(d => d.DcaSdcU)
                .WithOne(p => p.DocumentCancellation)
                .HasForeignKey<DocumentCancellation>(d => d.DcaSdcUid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_document_cancellation_sdc_uid");
        });

        modelBuilder.Entity<DocumentCertification>(entity =>
        {
            entity.HasKey(e => e.DceUid).HasName("pk_document_certification");

            entity.ToTable("document_certification", "fss", tb =>
                tb.HasComment(
                    "Certificação do documento — Numeração na série, encadeamento e assinatura de cada documento de venda (UC-FSS-06, incluído na emissão). Uma por documento; o número é dado pelo servidor ou, em contingência, pelo POS; a assinatura é sempre do servidor."
                )
            );

            entity.HasIndex(e => e.DceSdcUid, "ix_dce_sdc_uid");

            entity.HasIndex(e => e.DceSdcUid, "uq_document_certification_sdc_uid").IsUnique();

            entity.HasIndex(e => e.DceSerId, "ix_dce_ser_id");

            entity
                .HasIndex(e => e.DceDocumentNo, "uq_document_certification_document_no")
                .IsUnique();

            entity.HasIndex(e => e.DcePreviousSdcUid, "ix_dce_previous_sdc_uid");

            entity.HasIndex(e => e.DceOriginDevId, "ix_dce_origin_dev_id");

            entity
                .HasIndex(
                    e => new { e.DceSerId, e.DceNumber },
                    "uq_document_certification_ser_id_number"
                )
                .IsUnique();

            entity
                .Property(e => e.DceChainHash)
                .HasMaxLength(64)
                .IsFixedLength()
                .HasComment("Hash SHA-256 em cadeia (FSSR-004).")
                .HasColumnName("dce_chain_hash");
            entity
                .Property(e => e.DceCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("dce_created_at");
            entity
                .Property(e => e.DceCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("dce_created_by");
            entity
                .Property(e => e.DceDocumentNo)
                .HasMaxLength(60)
                .HasComment("Número do documento (ex.: FR HGPAB12FR2026/57).")
                .HasColumnName("dce_document_no");
            entity
                .Property(e => e.DceIsContingency)
                .HasComment("Emitido em contingência (sem rede, numeração do POS).")
                .HasColumnName("dce_is_contingency");
            entity
                .Property(e => e.DceIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("dce_is_deleted");
            entity
                .Property(e => e.DceJwsSignature)
                .HasMaxLength(1024)
                .HasComment("Assinatura JWS RS256 (FSSR-005).")
                .HasColumnName("dce_jws_signature");
            entity
                .Property(e => e.DceNumber)
                .HasComment("Número sequencial na série.")
                .HasColumnName("dce_number");
            entity
                .Property(e => e.DceOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("dce_origin_dev_id");
            entity
                .Property(e => e.DcePreviousSdcUid)
                .HasComment("Documento anterior na cadeia da série.")
                .HasColumnName("dce_previous_sdc_uid");
            entity
                .Property(e => e.DceQrPayload)
                .HasMaxLength(1000)
                .HasComment("Conteúdo do código QR.")
                .HasColumnName("dce_qr_payload");
            entity
                .Property(e => e.DceRowVersion)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("dce_row_version");
            entity.Property(e => e.DceSdcUid).HasComment("Documento.").HasColumnName("dce_sdc_uid");
            entity.Property(e => e.DceSerId).HasComment("Série.").HasColumnName("dce_ser_id");
            entity
                .Property(e => e.DceSignedAt)
                .HasComment("Data/hora (UTC) da assinatura.")
                .HasColumnName("dce_signed_at");
            entity
                .Property(e => e.DceSigningKeyVersion)
                .HasComment("Versão da chave usada.")
                .HasColumnName("dce_signing_key_version");
            entity
                .Property(e => e.DceUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador (UUID v7, pode nascer offline).")
                .HasColumnName("dce_uid");
            entity
                .Property(e => e.DceUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("dce_updated_at");
            entity
                .Property(e => e.DceUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("dce_updated_by");

            entity
                .HasOne(d => d.DceSdcU)
                .WithOne(p => p.DocumentCertification)
                .HasForeignKey<DocumentCertification>(d => d.DceSdcUid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_document_certification_sdc_uid");

            entity
                .HasOne(d => d.DceSer)
                .WithMany()
                .HasForeignKey(d => d.DceSerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_document_certification_ser_id");

            entity
                .HasOne(d => d.DcePreviousSdcU)
                .WithMany()
                .HasForeignKey(d => d.DcePreviousSdcUid)
                .HasConstraintName("fk_document_certification_previous_sdc_uid");

            entity
                .HasOne(d => d.DceOriginDev)
                .WithMany()
                .HasForeignKey(d => d.DceOriginDevId)
                .HasConstraintName("fk_document_certification_origin_dev_id");
        });

        modelBuilder.Entity<EfMigrationsHistory>(entity =>
        {
            entity.HasKey(e => e.MigrationId);

            entity.ToTable("__ef_migrations_history", "identity");

            entity.Property(e => e.MigrationId).HasMaxLength(150);
            entity.Property(e => e.ProductVersion).HasMaxLength(32);
        });

        modelBuilder.Entity<Employee>(entity =>
        {
            entity.HasKey(e => e.EmpId).HasName("pk_employee");

            entity.ToTable("employee", "fps", tb =>
                tb.HasComment(
                    "Empregado — Dados do pessoal (tripulação, vendedoras e pessoal de terra), incluindo informação exigida por lei. Funde PERSONNEL do SQLite."
                )
            );

            entity.HasIndex(e => e.EmpEjcId, "ix_emp_ejc_id");

            entity.HasIndex(e => e.EmpEptId, "ix_emp_ept_id");

            entity.HasIndex(e => e.EmpIdtId, "ix_emp_idt_id");

            entity.HasIndex(e => e.EmpNationalityCtrCode, "ix_emp_nationality_ctr_code");

            entity.HasIndex(e => e.EmpPhotoAttUid, "ix_emp_photo_att_uid");

            entity.HasIndex(e => e.EmpSalaryCurCode, "ix_emp_salary_cur_code");

            entity.HasIndex(e => e.EmpNumber, "uq_employee_number").IsUnique();

            entity
                .Property(e => e.EmpId)
                .HasComment("Identificador do empregado.")
                .HasColumnName("emp_id");
            entity
                .Property(e => e.EmpAddress)
                .HasMaxLength(200)
                .HasComment("Morada.")
                .HasColumnName("emp_address");
            entity
                .Property(e => e.EmpBaseSalary)
                .HasPrecision(18, 2)
                .HasComment("Salário base mensal (assalariados).")
                .HasColumnName("emp_base_salary");
            entity
                .Property(e => e.EmpBirthDate)
                .HasComment("Data de nascimento.")
                .HasColumnName("emp_birth_date");
            entity
                .Property(e => e.EmpCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("emp_created_at");
            entity
                .Property(e => e.EmpCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("emp_created_by");
            entity
                .Property(e => e.EmpEjcId)
                .HasComment("Categoria profissional.")
                .HasColumnName("emp_ejc_id");
            entity
                .Property(e => e.EmpEmail)
                .HasMaxLength(254)
                .HasComment("Correio eletrónico.")
                .HasColumnName("emp_email");
            entity
                .Property(e => e.EmpEmergencyContact)
                .HasMaxLength(150)
                .HasComment("Nome e telefone do contacto de emergência.")
                .HasColumnName("emp_emergency_contact");
            entity
                .Property(e => e.EmpEptId)
                .HasComment("Tipo de empregado.")
                .HasColumnName("emp_ept_id");
            entity
                .Property(e => e.EmpFullName)
                .HasMaxLength(150)
                .HasComment("Nome completo.")
                .HasColumnName("emp_full_name");
            entity
                .Property(e => e.EmpHireDate)
                .HasComment("Data de admissão.")
                .HasColumnName("emp_hire_date");
            entity
                .Property(e => e.EmpIdDocExpiry)
                .HasComment("Validade do documento de identificação.")
                .HasColumnName("emp_id_doc_expiry");
            entity
                .Property(e => e.EmpIdDocNo)
                .HasMaxLength(30)
                .HasComment("Número do documento de identificação.")
                .HasColumnName("emp_id_doc_no");
            entity
                .Property(e => e.EmpIdtId)
                .HasComment("Tipo de documento de identificação.")
                .HasColumnName("emp_idt_id");
            entity
                .Property(e => e.EmpIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("emp_is_active");
            entity
                .Property(e => e.EmpNationalityCtrCode)
                .HasMaxLength(3)
                .HasDefaultValueSql("'AGO'::bpchar")
                .IsFixedLength()
                .HasComment("Nacionalidade.")
                .HasColumnName("emp_nationality_ctr_code");
            entity
                .Property(e => e.EmpNumber)
                .HasMaxLength(15)
                .HasComment("Número mecanográfico.")
                .HasColumnName("emp_number");
            entity
                .Property(e => e.EmpPhone)
                .HasMaxLength(16)
                .HasComment("Telefone E.164.")
                .HasColumnName("emp_phone");
            entity
                .Property(e => e.EmpPhotoAttUid)
                .HasComment("Fotografia.")
                .HasColumnName("emp_photo_att_uid");
            entity
                .Property(e => e.EmpRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("emp_row_version");
            entity
                .Property(e => e.EmpSalaryCurCode)
                .HasMaxLength(3)
                .HasDefaultValueSql("'AOA'::bpchar")
                .IsFixedLength()
                .HasComment("Moeda do salário.")
                .HasColumnName("emp_salary_cur_code");
            entity
                .Property(e => e.EmpSeafarerBookExpiry)
                .HasComment("Validade da cédula marítima.")
                .HasColumnName("emp_seafarer_book_expiry");
            entity
                .Property(e => e.EmpSeafarerBookNo)
                .HasMaxLength(30)
                .HasComment("Número da cédula marítima (tripulação).")
                .HasColumnName("emp_seafarer_book_no");
            entity
                .Property(e => e.EmpSex)
                .HasComment(
                    "Sexo segundo ISO/IEC 5218 (0 desconhecido, 1 masculino, 2 feminino, 9 não aplicável)."
                )
                .HasColumnName("emp_sex");
            entity
                .Property(e => e.EmpSharePoints)
                .HasPrecision(5, 2)
                .HasComment(
                    "Pontos de quinhão individuais (substitui PaymtPerc do SQLite); nulo = valor da categoria."
                )
                .HasColumnName("emp_share_points");
            entity
                .Property(e => e.EmpShortName)
                .HasMaxLength(40)
                .HasComment("Nome curto/alcunha usado no dia-a-dia.")
                .HasColumnName("emp_short_name");
            entity
                .Property(e => e.EmpSocialSecurityNo)
                .HasMaxLength(20)
                .HasComment("Número de inscrição no INSS.")
                .HasColumnName("emp_social_security_no");
            entity
                .Property(e => e.EmpStatus)
                .HasMaxLength(12)
                .HasDefaultValueSql("'ACTIVE'::character varying")
                .HasComment("Situação (do SQLite EMPLOYEE_STATUS).")
                .HasColumnName("emp_status");
            entity
                .Property(e => e.EmpTaxId)
                .HasMaxLength(20)
                .HasComment("NIF.")
                .HasColumnName("emp_tax_id");
            entity
                .Property(e => e.EmpTerminationDate)
                .HasComment("Data de cessação.")
                .HasColumnName("emp_termination_date");
            entity
                .Property(e => e.EmpUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("emp_updated_at");
            entity
                .Property(e => e.EmpUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("emp_updated_by");

            entity
                .HasOne(d => d.EmpEjc)
                .WithMany(p => p.Employee)
                .HasForeignKey(d => d.EmpEjcId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_employee_ejc_id");

            entity
                .HasOne(d => d.EmpEpt)
                .WithMany(p => p.Employee)
                .HasForeignKey(d => d.EmpEptId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_employee_ept_id");

            entity
                .HasOne(d => d.EmpIdt)
                .WithMany(p => p.Employee)
                .HasForeignKey(d => d.EmpIdtId)
                .HasConstraintName("fk_employee_idt_id");

            entity
                .HasOne(d => d.EmpNationalityCtrCodeNavigation)
                .WithMany(p => p.Employee)
                .HasForeignKey(d => d.EmpNationalityCtrCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_employee_nationality_ctr_code");

            entity
                .HasOne(d => d.EmpPhotoAttU)
                .WithMany(p => p.Employee)
                .HasForeignKey(d => d.EmpPhotoAttUid)
                .HasConstraintName("fk_employee_photo_att_uid");

            entity
                .HasOne(d => d.EmpSalaryCurCodeNavigation)
                .WithMany(p => p.Employee)
                .HasForeignKey(d => d.EmpSalaryCurCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_employee_salary_cur_code");
        });

        modelBuilder.Entity<EmployeeAbsence>(entity =>
        {
            entity.HasKey(e => e.EabUid).HasName("pk_employee_absence");

            entity.ToTable("employee_absence", "fps", tb =>
                tb.HasComment(
                    "Ausências — Ausências do pessoal (necessárias para o Relatório do Pessoal, FPS-RF-005.c). Apenas o tipo é registado — sem dados clínicos."
                )
            );

            entity.HasIndex(e => e.EabEmpId, "ix_eab_emp_id");

            entity.HasIndex(e => e.EabOriginDevId, "ix_eab_origin_dev_id");

            entity
                .Property(e => e.EabUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador da ausência.")
                .HasColumnName("eab_uid");
            entity
                .Property(e => e.EabAbsenceType)
                .HasMaxLength(15)
                .HasComment("Tipo de ausência.")
                .HasColumnName("eab_absence_type");
            entity
                .Property(e => e.EabCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("eab_created_at");
            entity
                .Property(e => e.EabCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("eab_created_by");
            entity.Property(e => e.EabEmpId).HasComment("Empregado.").HasColumnName("eab_emp_id");
            entity.Property(e => e.EabEndDate).HasComment("Fim.").HasColumnName("eab_end_date");
            entity
                .Property(e => e.EabIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("eab_is_deleted");
            entity
                .Property(e => e.EabOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("eab_origin_dev_id");
            entity
                .Property(e => e.EabRemarks)
                .HasMaxLength(200)
                .HasComment("Observações (sem informação clínica).")
                .HasColumnName("eab_remarks");
            entity
                .Property(e => e.EabRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("eab_row_version");
            entity
                .Property(e => e.EabStartDate)
                .HasComment("Início.")
                .HasColumnName("eab_start_date");
            entity
                .Property(e => e.EabUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("eab_updated_at");
            entity
                .Property(e => e.EabUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("eab_updated_by");

            entity
                .HasOne(d => d.EabEmp)
                .WithMany(p => p.EmployeeAbsence)
                .HasForeignKey(d => d.EabEmpId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_employee_absence_emp_id");

            entity
                .HasOne(d => d.EabOriginDev)
                .WithMany(p => p.EmployeeAbsence)
                .HasForeignKey(d => d.EabOriginDevId)
                .HasConstraintName("fk_employee_absence_origin_dev_id");
        });

        modelBuilder.Entity<EmployeeAdvance>(entity =>
        {
            entity.HasKey(e => e.EadUid).HasName("pk_employee_advance");

            entity.ToTable("employee_advance", "ems", tb =>
                tb.HasComment(
                    "Adiantamentos (vales) — Adiantamentos ao pessoal a descontar no processamento seguinte."
                )
            );

            entity.HasIndex(e => e.EadCsmUid, "ix_ead_csm_uid");

            entity.HasIndex(e => e.EadEmpId, "ix_ead_emp_id");

            entity.HasIndex(e => e.EadOriginDevId, "ix_ead_origin_dev_id");

            entity.HasIndex(e => e.EadPmtId, "ix_ead_pmt_id");

            entity.HasIndex(e => e.EadRegisteredBy, "ix_ead_registered_by");

            entity
                .Property(e => e.EadUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador.")
                .HasColumnName("ead_uid");
            entity
                .Property(e => e.EadAdvanceDate)
                .HasComment("Data.")
                .HasColumnName("ead_advance_date");
            entity
                .Property(e => e.EadAmount)
                .HasPrecision(18, 2)
                .HasComment("Montante.")
                .HasColumnName("ead_amount");
            entity
                .Property(e => e.EadCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("ead_created_at");
            entity
                .Property(e => e.EadCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("ead_created_by");
            entity
                .Property(e => e.EadCsmUid)
                .HasComment("Movimento de caixa (se pago em numerário).")
                .HasColumnName("ead_csm_uid");
            entity.Property(e => e.EadEmpId).HasComment("Empregado.").HasColumnName("ead_emp_id");
            entity
                .Property(e => e.EadIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("ead_is_deleted");
            entity
                .Property(e => e.EadOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("ead_origin_dev_id");
            entity
                .Property(e => e.EadPmtId)
                .HasComment("Meio de pagamento.")
                .HasColumnName("ead_pmt_id");
            entity
                .Property(e => e.EadReason)
                .HasMaxLength(200)
                .HasComment("Motivo.")
                .HasColumnName("ead_reason");
            entity
                .Property(e => e.EadRegisteredBy)
                .HasComment("Quem registou.")
                .HasColumnName("ead_registered_by");
            entity
                .Property(e => e.EadRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("ead_row_version");
            entity
                .Property(e => e.EadUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("ead_updated_at");
            entity
                .Property(e => e.EadUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("ead_updated_by");

            entity
                .HasOne(d => d.EadCsmU)
                .WithMany(p => p.EmployeeAdvance)
                .HasForeignKey(d => d.EadCsmUid)
                .HasConstraintName("fk_employee_advance_csm_uid");

            entity
                .HasOne(d => d.EadEmp)
                .WithMany(p => p.EmployeeAdvance)
                .HasForeignKey(d => d.EadEmpId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_employee_advance_emp_id");

            entity
                .HasOne(d => d.EadOriginDev)
                .WithMany(p => p.EmployeeAdvance)
                .HasForeignKey(d => d.EadOriginDevId)
                .HasConstraintName("fk_employee_advance_origin_dev_id");

            entity
                .HasOne(d => d.EadPmt)
                .WithMany(p => p.EmployeeAdvance)
                .HasForeignKey(d => d.EadPmtId)
                .HasConstraintName("fk_employee_advance_pmt_id");

            entity
                .HasOne(d => d.EadRegisteredByNavigation)
                .WithMany(p => p.EmployeeAdvance)
                .HasForeignKey(d => d.EadRegisteredBy)
                .HasConstraintName("fk_employee_advance_registered_by");
        });

        modelBuilder.Entity<EmployeeJobCategory>(entity =>
        {
            entity.HasKey(e => e.EjcId).HasName("pk_employee_job_category");

            entity.ToTable("employee_job_category", "fps", tb =>
                tb.HasComment(
                    "Categoria profissional — Categoria do empregado (mestre, contramestre, maquinista, marinheiro, argoleiro, cozinheiro, vendedora, administrativo) mapeada para a ISCO-08."
                )
            );

            entity.Property(e => e.EjcId).HasComment("Identificador.").HasColumnName("ejc_id");
            entity
                .Property(e => e.EjcCanBeMaster)
                .HasComment("Se pode comandar a embarcação (mestre/arrais).")
                .HasColumnName("ejc_can_be_master");
            entity
                .Property(e => e.EjcDefaultSharePoints)
                .HasPrecision(5, 2)
                .HasDefaultValue(1m)
                .HasComment("Pontos de quinhão por defeito para remuneração à parte.")
                .HasColumnName("ejc_default_share_points");
            entity
                .Property(e => e.EjcIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("ejc_is_active");
            entity
                .Property(e => e.EjcIsCrew)
                .HasDefaultValue(true)
                .HasComment("Se a categoria embarca (tripulação).")
                .HasColumnName("ejc_is_crew");
            entity
                .Property(e => e.EjcIsco08Code)
                .HasMaxLength(4)
                .IsFixedLength()
                .HasComment("Grupo unitário ISCO-08 correspondente.")
                .HasColumnName("ejc_isco08_code");
            entity
                .Property(e => e.EjcName)
                .HasMaxLength(50)
                .HasComment("Designação local.")
                .HasColumnName("ejc_name");
        });

        modelBuilder.Entity<EmployeeType>(entity =>
        {
            entity.HasKey(e => e.EptId).HasName("pk_employee_type");

            entity.ToTable("employee_type", "fps", tb =>
                tb.HasComment(
                    "Tipo de empregado — Vínculo e forma de remuneração (assalariado, avençado/à parte, diarista)."
                )
            );

            entity.Property(e => e.EptId).HasComment("Identificador.").HasColumnName("ept_id");
            entity
                .Property(e => e.EptIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("ept_is_active");
            entity
                .Property(e => e.EptName)
                .HasMaxLength(50)
                .HasComment("Designação.")
                .HasColumnName("ept_name");
            entity
                .Property(e => e.EptPayScheme)
                .HasMaxLength(15)
                .HasComment("Esquema de remuneração.")
                .HasColumnName("ept_pay_scheme");
        });

        modelBuilder.Entity<EventsTypeInfo>(entity =>
        {
            entity.HasKey(e => e.EtiId).HasName("pk_events_type_info");

            entity.ToTable("events_type_info", "fps", tb =>
                tb.HasComment(
                    "Informação dos tipos de eventos — Definição de atributos adicionais por tipo de evento (formulários dinâmicos). Os valores são guardados em VSE_EXTRA_DATA (JSONB) e validados contra esta definição."
                )
            );

            entity.HasIndex(e => e.EtiVetId, "ix_eti_vet_id");

            entity
                .HasIndex(
                    e => new { e.EtiVetId, e.EtiFieldKey },
                    "uq_events_type_info_vet_id_field_key"
                )
                .IsUnique();

            entity
                .Property(e => e.EtiId)
                .HasComment("Identificador do atributo.")
                .HasColumnName("eti_id");
            entity
                .Property(e => e.EtiDataType)
                .HasMaxLength(10)
                .HasComment("Tipo de dados.")
                .HasColumnName("eti_data_type");
            entity
                .Property(e => e.EtiFieldKey)
                .HasMaxLength(40)
                .HasComment("Chave técnica do atributo no JSON (ex.: engine_hours).")
                .HasColumnName("eti_field_key");
            entity
                .Property(e => e.EtiIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("eti_is_active");
            entity
                .Property(e => e.EtiIsRequired)
                .HasComment("Se é obrigatório.")
                .HasColumnName("eti_is_required");
            entity
                .Property(e => e.EtiLabelPt)
                .HasMaxLength(80)
                .HasComment("Rótulo apresentado no formulário.")
                .HasColumnName("eti_label_pt");
            entity
                .Property(e => e.EtiOptions)
                .HasComment("Opções válidas para tipo LIST.")
                .HasColumnType("jsonb")
                .HasColumnName("eti_options");
            entity
                .Property(e => e.EtiSeq)
                .HasComment("Ordem no formulário.")
                .HasColumnName("eti_seq");
            entity
                .Property(e => e.EtiVetId)
                .HasComment("Tipo de evento.")
                .HasColumnName("eti_vet_id");

            entity
                .HasOne(d => d.EtiVet)
                .WithMany(p => p.EventsTypeInfo)
                .HasForeignKey(d => d.EtiVetId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_events_type_info_vet_id");
        });

        modelBuilder.Entity<ExchangeRate>(entity =>
        {
            entity.HasKey(e => e.ExrId).HasName("pk_exchange_rate");

            entity.ToTable("exchange_rate", "core", tb =>
                tb.HasComment(
                    "Taxas de câmbio — Taxas de câmbio diárias (fonte de referência: Banco Nacional de Angola) para converter custos em moeda estrangeira para AOA."
                )
            );

            entity.HasIndex(e => e.ExrFromCurCode, "ix_exr_from_cur_code");

            entity.HasIndex(e => e.ExrToCurCode, "ix_exr_to_cur_code");

            entity
                .HasIndex(
                    e => new
                    {
                        e.ExrFromCurCode,
                        e.ExrToCurCode,
                        e.ExrRateDate,
                    },
                    "uq_exchange_rate_from_cur_code_to_cur_code_rate_date"
                )
                .IsUnique();

            entity
                .Property(e => e.ExrId)
                .HasComment("Identificador da taxa.")
                .HasColumnName("exr_id");
            entity
                .Property(e => e.ExrCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("exr_created_at");
            entity
                .Property(e => e.ExrCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("exr_created_by");
            entity
                .Property(e => e.ExrFromCurCode)
                .HasMaxLength(3)
                .IsFixedLength()
                .HasComment("Moeda de origem.")
                .HasColumnName("exr_from_cur_code");
            entity
                .Property(e => e.ExrRate)
                .HasPrecision(18, 8)
                .HasComment("Unidades da moeda de destino por 1 unidade da moeda de origem.")
                .HasColumnName("exr_rate");
            entity
                .Property(e => e.ExrRateDate)
                .HasComment("Data de referência da taxa.")
                .HasColumnName("exr_rate_date");
            entity
                .Property(e => e.ExrRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("exr_row_version");
            entity
                .Property(e => e.ExrSource)
                .HasMaxLength(30)
                .HasDefaultValueSql("'BNA'::character varying")
                .HasComment("Fonte da taxa (ex.: BNA).")
                .HasColumnName("exr_source");
            entity
                .Property(e => e.ExrToCurCode)
                .HasMaxLength(3)
                .IsFixedLength()
                .HasComment("Moeda de destino (normalmente AOA).")
                .HasColumnName("exr_to_cur_code");
            entity
                .Property(e => e.ExrUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("exr_updated_at");
            entity
                .Property(e => e.ExrUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("exr_updated_by");

            entity
                .HasOne(d => d.ExrFromCurCodeNavigation)
                .WithMany(p => p.ExchangeRateExrFromCurCodeNavigation)
                .HasForeignKey(d => d.ExrFromCurCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_exchange_rate_from_cur_code");

            entity
                .HasOne(d => d.ExrToCurCodeNavigation)
                .WithMany(p => p.ExchangeRateExrToCurCodeNavigation)
                .HasForeignKey(d => d.ExrToCurCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_exchange_rate_to_cur_code");
        });

        modelBuilder.Entity<Expense>(entity =>
        {
            entity.HasKey(e => e.ExpUid).HasName("pk_expense");

            entity.ToTable("expense", "ems", tb =>
                tb.HasComment(
                    "Despesas — Despesas da empresa com comprovativo, associação a embarcação/pesca/evento e fluxo de aprovação. Funde BOAT_TRIP_EXPENSES do SQLite."
                )
            );

            entity.HasIndex(e => e.ExpCctId, "ix_exp_cct_id");

            entity.HasIndex(e => e.ExpCsuId, "ix_exp_csu_id");

            entity.HasIndex(e => e.ExpCurCode, "ix_exp_cur_code");

            entity.HasIndex(e => e.ExpExcId, "ix_exp_exc_id");

            entity.HasIndex(e => e.ExpFisUid, "ix_exp_fis").HasFilter("(exp_fis_uid IS NOT NULL)");

            entity.HasIndex(e => e.ExpFisUid, "ix_exp_fis_uid");

            entity.HasIndex(e => e.ExpFsbUid, "ix_exp_fsb_uid");

            entity.HasIndex(e => e.ExpOriginDevId, "ix_exp_origin_dev_id");

            entity.HasIndex(e => e.ExpReceiptAttUid, "ix_exp_receipt_att_uid");

            entity.HasIndex(e => e.ExpRecurringRexId, "ix_exp_recurring_rex_id");

            entity.HasIndex(e => e.ExpSubmittedBy, "ix_exp_submitted_by");

            entity.HasIndex(e => e.ExpUomCode, "ix_exp_uom_code");

            entity.HasIndex(e => e.ExpVceId, "ix_exp_vce_id");

            entity.HasIndex(e => e.ExpVseUid, "ix_exp_vse_uid");

            entity.HasIndex(e => e.ExpVslId, "ix_exp_vsl_id");

            entity.HasIndex(e => e.ExpCode, "uq_expense_code").IsUnique();

            entity
                .HasIndex(e => new { e.ExpCsuId, e.ExpSupplierDocNo }, "ux_exp_supplier_doc")
                .IsUnique()
                .HasFilter(
                    "((exp_supplier_doc_no IS NOT NULL) AND ((exp_status)::text <> 'CANCELLED'::text) AND (NOT exp_is_deleted))"
                );

            entity
                .Property(e => e.ExpUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador (pode ser registada no telemóvel/tablet).")
                .HasColumnName("exp_uid");
            entity
                .Property(e => e.ExpAmountAoa)
                .HasPrecision(18, 2)
                .HasComment("Valor total convertido em AOA (base dos indicadores).")
                .HasColumnName("exp_amount_aoa");
            entity
                .Property(e => e.ExpCctId)
                .HasComment("Centro de custo.")
                .HasColumnName("exp_cct_id");
            entity
                .Property(e => e.ExpCode)
                .HasMaxLength(20)
                .HasComment("Código legível (ex.: D-2026-00123).")
                .HasColumnName("exp_code");
            entity
                .Property(e => e.ExpCostClass)
                .HasMaxLength(5)
                .HasDefaultValueSql("'OPEX'::character varying")
                .HasComment("CAPEX ou OPEX.")
                .HasColumnName("exp_cost_class");
            entity
                .Property(e => e.ExpCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("exp_created_at");
            entity
                .Property(e => e.ExpCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("exp_created_by");
            entity.Property(e => e.ExpCsuId).HasComment("Fornecedor.").HasColumnName("exp_csu_id");
            entity
                .Property(e => e.ExpCurCode)
                .HasMaxLength(3)
                .HasDefaultValueSql("'AOA'::bpchar")
                .IsFixedLength()
                .HasComment("Moeda.")
                .HasColumnName("exp_cur_code");
            entity
                .Property(e => e.ExpDescription)
                .HasMaxLength(300)
                .HasComment("Descrição.")
                .HasColumnName("exp_description");
            entity
                .Property(e => e.ExpDueDate)
                .HasComment("Data-limite de pagamento.")
                .HasColumnName("exp_due_date");
            entity.Property(e => e.ExpExcId).HasComment("Categoria.").HasColumnName("exp_exc_id");
            entity
                .Property(e => e.ExpExchangeRate)
                .HasPrecision(18, 8)
                .HasDefaultValue(1m)
                .HasComment("Câmbio para AOA à data da despesa.")
                .HasColumnName("exp_exchange_rate");
            entity
                .Property(e => e.ExpExpenseDate)
                .HasComment("Data da despesa.")
                .HasColumnName("exp_expense_date");
            entity.Property(e => e.ExpFisUid).HasComment("Pesca.").HasColumnName("exp_fis_uid");
            entity
                .Property(e => e.ExpFsbUid)
                .HasComment(
                    "Barco de apoio da pesca cuja componente em dinheiro originou a despesa."
                )
                .HasColumnName("exp_fsb_uid");
            entity
                .Property(e => e.ExpGrossAmount)
                .HasPrecision(18, 2)
                .HasComment("Valor total.")
                .HasColumnName("exp_gross_amount");
            entity
                .Property(e => e.ExpIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("exp_is_deleted");
            entity
                .Property(e => e.ExpNetAmount)
                .HasPrecision(18, 2)
                .HasComment("Valor sem IVA.")
                .HasColumnName("exp_net_amount");
            entity
                .Property(e => e.ExpOrigin)
                .HasMaxLength(12)
                .HasDefaultValueSql("'MANUAL'::character varying")
                .HasComment("Origem do registo.")
                .HasColumnName("exp_origin");
            entity
                .Property(e => e.ExpOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("exp_origin_dev_id");
            entity
                .Property(e => e.ExpQuantity)
                .HasPrecision(14, 3)
                .HasComment("Quantidade (ex.: litros de combustível).")
                .HasColumnName("exp_quantity");
            entity
                .Property(e => e.ExpReceiptAttUid)
                .HasComment("Fotografia/PDF do comprovativo.")
                .HasColumnName("exp_receipt_att_uid");
            entity
                .Property(e => e.ExpRecurringRexId)
                .HasComment("Despesa recorrente que a originou.")
                .HasColumnName("exp_recurring_rex_id");
            entity
                .Property(e => e.ExpRemarks)
                .HasMaxLength(300)
                .HasComment("Observações.")
                .HasColumnName("exp_remarks");
            entity
                .Property(e => e.ExpCancelledAt)
                .HasComment(
                    "Data/hora (UTC) em que o requerente cancelou a despesa (antes de paga)."
                )
                .HasColumnName("exp_cancelled_at");
            entity
                .Property(e => e.ExpCancelReason)
                .HasMaxLength(300)
                .HasComment("Motivo do cancelamento.")
                .HasColumnName("exp_cancel_reason");
            entity
                .Property(e => e.ExpRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("exp_row_version");
            entity
                .Property(e => e.ExpSubmissionRound)
                .HasComment(
                    "N.º da submissão (incrementa a cada nova submissão após rejeição) — agrupa as aprovações."
                )
                .HasColumnName("exp_submission_round");
            entity
                .Property(e => e.ExpSubmittedAt)
                .HasComment("Quando foi submetida.")
                .HasColumnName("exp_submitted_at");
            entity
                .Property(e => e.ExpSubmittedBy)
                .HasComment("Quem submeteu.")
                .HasColumnName("exp_submitted_by");
            entity
                .Property(e => e.ExpSupplierDocNo)
                .HasMaxLength(60)
                .HasComment("Número do documento do fornecedor.")
                .HasColumnName("exp_supplier_doc_no");
            entity
                .Property(e => e.ExpSupplierDocType)
                .HasMaxLength(4)
                .HasDefaultValueSql("'FT'::character varying")
                .HasComment(
                    "Tipo do documento do fornecedor (FT, FR, RC, VD venda a dinheiro, NONE)."
                )
                .HasColumnName("exp_supplier_doc_type");
            entity
                .Property(e => e.ExpSupplierTaxId)
                .HasMaxLength(20)
                .HasComment("NIF do fornecedor no documento.")
                .HasColumnName("exp_supplier_tax_id");
            entity
                .Property(e => e.ExpTaxAmount)
                .HasPrecision(18, 2)
                .HasComment("IVA suportado.")
                .HasColumnName("exp_tax_amount");
            entity
                .Property(e => e.ExpUomCode)
                .HasMaxLength(3)
                .HasComment("Unidade da quantidade.")
                .HasColumnName("exp_uom_code");
            entity
                .Property(e => e.ExpUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("exp_updated_at");
            entity
                .Property(e => e.ExpUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("exp_updated_by");
            entity
                .Property(e => e.ExpVceId)
                .HasComment("Licença/certificado que originou a despesa (FPS-RF-007, EMSR-010).")
                .HasColumnName("exp_vce_id");
            entity
                .Property(e => e.ExpVseUid)
                .HasComment("Evento da embarcação (ex.: manutenção).")
                .HasColumnName("exp_vse_uid");
            entity.Property(e => e.ExpVslId).HasComment("Embarcação.").HasColumnName("exp_vsl_id");

            entity
                .HasOne(d => d.ExpCct)
                .WithMany(p => p.Expense)
                .HasForeignKey(d => d.ExpCctId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_expense_cct_id");

            entity
                .HasOne(d => d.ExpCsu)
                .WithMany(p => p.Expense)
                .HasForeignKey(d => d.ExpCsuId)
                .HasConstraintName("fk_expense_csu_id");

            entity
                .HasOne(d => d.ExpCurCodeNavigation)
                .WithMany(p => p.Expense)
                .HasForeignKey(d => d.ExpCurCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_expense_cur_code");

            entity
                .HasOne(d => d.ExpExc)
                .WithMany(p => p.Expense)
                .HasForeignKey(d => d.ExpExcId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_expense_exc_id");

            entity
                .HasOne(d => d.ExpFisU)
                .WithMany(p => p.Expense)
                .HasForeignKey(d => d.ExpFisUid)
                .HasConstraintName("fk_expense_fis_uid");

            entity
                .HasOne(d => d.ExpFsbU)
                .WithMany(p => p.Expense)
                .HasForeignKey(d => d.ExpFsbUid)
                .HasConstraintName("fk_expense_fsb_uid");

            entity
                .HasOne(d => d.ExpOriginDev)
                .WithMany(p => p.Expense)
                .HasForeignKey(d => d.ExpOriginDevId)
                .HasConstraintName("fk_expense_origin_dev_id");

            entity
                .HasOne(d => d.ExpReceiptAttU)
                .WithMany(p => p.Expense)
                .HasForeignKey(d => d.ExpReceiptAttUid)
                .HasConstraintName("fk_expense_receipt_att_uid");

            entity
                .HasOne(d => d.ExpRecurringRex)
                .WithMany(p => p.Expense)
                .HasForeignKey(d => d.ExpRecurringRexId)
                .HasConstraintName("fk_expense_recurring_rex_id");

            entity
                .HasOne(d => d.ExpSubmittedByNavigation)
                .WithMany(p => p.ExpenseExpSubmittedByNavigation)
                .HasForeignKey(d => d.ExpSubmittedBy)
                .HasConstraintName("fk_expense_submitted_by");

            entity
                .HasOne(d => d.ExpUomCodeNavigation)
                .WithMany(p => p.Expense)
                .HasForeignKey(d => d.ExpUomCode)
                .HasConstraintName("fk_expense_uom_code");

            entity
                .HasOne(d => d.ExpVce)
                .WithMany(p => p.Expense)
                .HasForeignKey(d => d.ExpVceId)
                .HasConstraintName("fk_expense_vce_id");

            entity
                .HasOne(d => d.ExpVseU)
                .WithMany(p => p.Expense)
                .HasForeignKey(d => d.ExpVseUid)
                .HasConstraintName("fk_expense_vse_uid");

            entity
                .HasOne(d => d.ExpVsl)
                .WithMany(p => p.Expense)
                .HasForeignKey(d => d.ExpVslId)
                .HasConstraintName("fk_expense_vsl_id");
        });

        modelBuilder.Entity<ExpenseApproval>(entity =>
        {
            entity.HasKey(e => e.EapId).HasName("pk_expense_approval");

            entity.ToTable("expense_approval", "ems", tb =>
                tb.HasComment(
                    "Aprovações de despesas — Decisões de aprovação/rejeição por nível e por submissão (rasto da segregação de funções, EMSR-002/003)."
                )
            );

            entity.HasIndex(e => e.EapExpUid, "ix_eap_exp_uid");

            entity.HasIndex(e => e.EapRole, "ix_eap_role");

            entity.HasIndex(e => e.EapUsrId, "ix_eap_usr_id");

            entity
                .HasIndex(
                    e => new
                    {
                        e.EapExpUid,
                        e.EapRound,
                        e.EapLevel,
                    },
                    "uq_expense_approval_exp_uid_round_level"
                )
                .IsUnique();

            entity.Property(e => e.EapId).HasComment("Identificador.").HasColumnName("eap_id");
            entity
                .Property(e => e.EapComment)
                .HasMaxLength(300)
                .HasComment("Comentário ou motivo da rejeição.")
                .HasColumnName("eap_comment");
            entity
                .Property(e => e.EapIsFinal)
                .HasComment(
                    "A decisão fecha o circuito de aprovação da ronda (último nível aprovado ou rejeição)."
                )
                .HasColumnName("eap_is_final");
            entity
                .Property(e => e.EapCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("eap_created_at");
            entity
                .Property(e => e.EapCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("eap_created_by");
            entity
                .Property(e => e.EapDecidedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Quando.")
                .HasColumnName("eap_decided_at");
            entity
                .Property(e => e.EapDecision)
                .HasMaxLength(10)
                .HasComment("Decisão.")
                .HasColumnName("eap_decision");
            entity.Property(e => e.EapExpUid).HasComment("Despesa.").HasColumnName("eap_exp_uid");
            entity
                .Property(e => e.EapLevel)
                .HasComment("Nível de aprovação.")
                .HasColumnName("eap_level");
            entity
                .Property(e => e.EapRole)
                .HasMaxLength(20)
                .HasComment("Papel exigido pela regra.")
                .HasColumnName("eap_role");
            entity
                .Property(e => e.EapRound)
                .HasComment("Submissão a que a decisão respeita.")
                .HasColumnName("eap_round");
            entity
                .Property(e => e.EapRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("eap_row_version");
            entity
                .Property(e => e.EapUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("eap_updated_at");
            entity
                .Property(e => e.EapUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("eap_updated_by");
            entity
                .Property(e => e.EapUsrId)
                .HasComment("Quem decidiu.")
                .HasColumnName("eap_usr_id");

            entity
                .HasOne(d => d.EapExpU)
                .WithMany(p => p.ExpenseApproval)
                .HasForeignKey(d => d.EapExpUid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_expense_approval_exp_uid");

            entity
                .HasOne(d => d.EapRoleNavigation)
                .WithMany(p => p.ExpenseApproval)
                .HasForeignKey(d => d.EapRole)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_expense_approval_role");

            entity
                .HasOne(d => d.EapUsr)
                .WithMany(p => p.ExpenseApproval)
                .HasForeignKey(d => d.EapUsrId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_expense_approval_usr_id");
        });

        modelBuilder.Entity<ExpenseCategory>(entity =>
        {
            entity.HasKey(e => e.ExcId).HasName("pk_expense_category");

            entity.ToTable("expense_category", "ems", tb =>
                tb.HasComment(
                    "Categorias de despesa — Categorias de custo mapeadas para contas do Plano Geral de Contabilidade de Angola (classe 7 — custos e perdas por natureza). Funde EXPENSE_TYPE do SQLite."
                )
            );

            entity.HasIndex(e => e.ExcParentExcId, "ix_exc_parent_exc_id");

            entity.HasIndex(e => e.ExcCode, "uq_expense_category_code").IsUnique();

            entity.Property(e => e.ExcId).HasComment("Identificador.").HasColumnName("exc_id");
            entity
                .Property(e => e.ExcCode)
                .HasMaxLength(20)
                .HasComment("Código interno (ex.: FUEL, MAINT, CREW_SHARE).")
                .HasColumnName("exc_code");
            entity
                .Property(e => e.ExcCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("exc_created_at");
            entity
                .Property(e => e.ExcCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("exc_created_by");
            entity
                .Property(e => e.ExcDefaultCostClass)
                .HasMaxLength(5)
                .HasDefaultValueSql("'OPEX'::character varying")
                .HasComment("CAPEX ou OPEX por defeito.")
                .HasColumnName("exc_default_cost_class");
            entity
                .Property(e => e.ExcIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("exc_is_active");
            entity
                .Property(e => e.ExcIsCommonTripCost)
                .HasDefaultValue(true)
                .HasComment("Conta como custo comum da viagem no cálculo do quinhão (EMSR-007).")
                .HasColumnName("exc_is_common_trip_cost");
            entity
                .Property(e => e.ExcName)
                .HasMaxLength(80)
                .HasComment("Designação.")
                .HasColumnName("exc_name");
            entity
                .Property(e => e.ExcParentExcId)
                .HasComment("Categoria-mãe (hierarquia).")
                .HasColumnName("exc_parent_exc_id");
            entity
                .Property(e => e.ExcPgcAccount)
                .HasMaxLength(12)
                .HasComment("Conta PGC correspondente (definida pelo contabilista certificado).")
                .HasColumnName("exc_pgc_account");
            entity
                .Property(e => e.ExcRequiresFishing)
                .HasComment("Exige associação a uma pesca (ex.: combustível da viagem).")
                .HasColumnName("exc_requires_fishing");
            entity
                .Property(e => e.ExcRequiresReceipt)
                .HasDefaultValue(true)
                .HasComment(
                    "Exige comprovativo para submeter (EMSR-001); falso para encargos bancários e remunerações."
                )
                .HasColumnName("exc_requires_receipt");
            entity
                .Property(e => e.ExcRequiresVessel)
                .HasComment("Exige associação a uma embarcação.")
                .HasColumnName("exc_requires_vessel");
            entity
                .Property(e => e.ExcRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("exc_row_version");
            entity
                .Property(e => e.ExcUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("exc_updated_at");
            entity
                .Property(e => e.ExcUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("exc_updated_by");

            entity
                .HasOne(d => d.ExcParentExc)
                .WithMany(p => p.InverseExcParentExc)
                .HasForeignKey(d => d.ExcParentExcId)
                .HasConstraintName("fk_expense_category_parent_exc_id");
        });

        modelBuilder.Entity<ExpensePayment>(entity =>
        {
            entity.HasKey(e => e.EpyUid).HasName("pk_expense_payment");

            entity.ToTable("expense_payment", "ems", tb =>
                tb.HasComment(
                    "Pagamentos de despesas — Pagamentos (totais ou parciais) das despesas aprovadas."
                )
            );

            entity.HasIndex(e => e.EpyCsmUid, "ix_epy_csm_uid");

            entity.HasIndex(e => e.EpyExpUid, "ix_epy_exp_uid");

            entity.HasIndex(e => e.EpyFromBkaId, "ix_epy_from_bka_id");

            entity.HasIndex(e => e.EpyOriginDevId, "ix_epy_origin_dev_id");

            entity.HasIndex(e => e.EpyPaidBy, "ix_epy_paid_by");

            entity.HasIndex(e => e.EpyPmtId, "ix_epy_pmt_id");

            entity
                .Property(e => e.EpyUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador.")
                .HasColumnName("epy_uid");
            entity
                .Property(e => e.EpyAmount)
                .HasPrecision(18, 2)
                .HasComment("Montante pago (na moeda da despesa).")
                .HasColumnName("epy_amount");
            entity
                .Property(e => e.EpyCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("epy_created_at");
            entity
                .Property(e => e.EpyCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("epy_created_by");
            entity
                .Property(e => e.EpyCsmUid)
                .HasComment("Movimento de caixa (pagamentos em numerário).")
                .HasColumnName("epy_csm_uid");
            entity.Property(e => e.EpyExpUid).HasComment("Despesa.").HasColumnName("epy_exp_uid");
            entity
                .Property(e => e.EpyFromBkaId)
                .HasComment("Conta da Hortomar debitada.")
                .HasColumnName("epy_from_bka_id");
            entity
                .Property(e => e.EpyIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("epy_is_deleted");
            entity
                .Property(e => e.EpyOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("epy_origin_dev_id");
            entity
                .Property(e => e.EpyPaidAt)
                .HasComment("Data/hora do pagamento.")
                .HasColumnName("epy_paid_at");
            entity
                .Property(e => e.EpyPaidBy)
                .HasComment("Quem registou o pagamento.")
                .HasColumnName("epy_paid_by");
            entity
                .Property(e => e.EpyPmtId)
                .HasComment("Meio de pagamento.")
                .HasColumnName("epy_pmt_id");
            entity
                .Property(e => e.EpyReference)
                .HasMaxLength(60)
                .HasComment("Referência da transferência/cheque.")
                .HasColumnName("epy_reference");
            entity
                .Property(e => e.EpyRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("epy_row_version");
            entity
                .Property(e => e.EpyUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("epy_updated_at");
            entity
                .Property(e => e.EpyUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("epy_updated_by");

            entity
                .HasOne(d => d.EpyCsmU)
                .WithMany(p => p.ExpensePayment)
                .HasForeignKey(d => d.EpyCsmUid)
                .HasConstraintName("fk_expense_payment_csm_uid");

            entity
                .HasOne(d => d.EpyExpU)
                .WithMany(p => p.ExpensePayment)
                .HasForeignKey(d => d.EpyExpUid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_expense_payment_exp_uid");

            entity
                .HasOne(d => d.EpyFromBka)
                .WithMany(p => p.ExpensePayment)
                .HasForeignKey(d => d.EpyFromBkaId)
                .HasConstraintName("fk_expense_payment_from_bka_id");

            entity
                .HasOne(d => d.EpyOriginDev)
                .WithMany(p => p.ExpensePayment)
                .HasForeignKey(d => d.EpyOriginDevId)
                .HasConstraintName("fk_expense_payment_origin_dev_id");

            entity
                .HasOne(d => d.EpyPaidByNavigation)
                .WithMany(p => p.ExpensePayment)
                .HasForeignKey(d => d.EpyPaidBy)
                .HasConstraintName("fk_expense_payment_paid_by");

            entity
                .HasOne(d => d.EpyPmt)
                .WithMany(p => p.ExpensePayment)
                .HasForeignKey(d => d.EpyPmtId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_expense_payment_pmt_id");
        });

        modelBuilder.Entity<ExternalApiConfig>(entity =>
        {
            entity.HasKey(e => e.ExaCode).HasName("pk_external_api_config");

            entity.ToTable("external_api_config", "plt", tb =>
                tb.HasComment(
                    "Configuração de APIs externas — Fontes externas (Open-Meteo, Windy, tábua de marés, AIS, AGT) configuradas pelo Administrador; segredos ficam no cofre."
                )
            );

            entity
                .Property(e => e.ExaCode)
                .HasMaxLength(30)
                .HasComment("Código (OPEN_METEO_MARINE, WINDY_POINT, TIDES, AIS, AGT_FE).")
                .HasColumnName("exa_code");
            entity
                .Property(e => e.ExaBaseUrl)
                .HasMaxLength(300)
                .HasComment("URL base.")
                .HasColumnName("exa_base_url");
            entity
                .Property(e => e.ExaCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("exa_created_at");
            entity
                .Property(e => e.ExaCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("exa_created_by");
            entity
                .Property(e => e.ExaDailyQuota)
                .HasComment("Quota diária de pedidos.")
                .HasColumnName("exa_daily_quota");
            entity
                .Property(e => e.ExaIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("exa_is_active");
            entity
                .Property(e => e.ExaLastError)
                .HasMaxLength(1000)
                .HasComment("Último erro.")
                .HasColumnName("exa_last_error");
            entity
                .Property(e => e.ExaLastSuccessAt)
                .HasComment("Última chamada bem-sucedida.")
                .HasColumnName("exa_last_success_at");
            entity
                .Property(e => e.ExaPollIntervalMin)
                .HasDefaultValue(180)
                .HasComment("Intervalo de atualização (minutos).")
                .HasColumnName("exa_poll_interval_min");
            entity
                .Property(e => e.ExaRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("exa_row_version");
            entity
                .Property(e => e.ExaSecretRef)
                .HasMaxLength(200)
                .HasComment("Referência da chave de API no cofre de segredos.")
                .HasColumnName("exa_secret_ref");
            entity
                .Property(e => e.ExaUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("exa_updated_at");
            entity
                .Property(e => e.ExaUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("exa_updated_by");
        });

        modelBuilder.Entity<Fish>(entity =>
        {
            entity.HasKey(e => e.FshId).HasName("pk_fish");

            entity.ToTable("fish", "fps", tb =>
                tb.HasComment(
                    "Peixe (espécie) — Catálogo de espécies, em especial pelágicas (carapau, sardinela, cavala)."
                )
            );

            entity.HasIndex(e => e.FshFsfId, "ix_fsh_fsf_id");

            entity.HasIndex(e => e.FshAsfis3aCode, "uq_fish_asfis_3a_code").IsUnique();

            entity.Property(e => e.FshId).HasComment("Identificador.").HasColumnName("fsh_id");
            entity
                .Property(e => e.FshAsfis3aCode)
                .HasMaxLength(3)
                .IsFixedLength()
                .HasComment("Código FAO 3-alfa.")
                .HasColumnName("fsh_asfis_3a_code");
            entity.Property(e => e.FshFsfId).HasComment("Família.").HasColumnName("fsh_fsf_id");
            entity
                .Property(e => e.FshIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("fsh_is_active");
            entity
                .Property(e => e.FshIsPelagic)
                .HasDefaultValue(true)
                .HasComment("Se é espécie pelágica.")
                .HasColumnName("fsh_is_pelagic");
            entity
                .Property(e => e.FshIsscaapGroup)
                .HasComment("Grupo ISSCAAP.")
                .HasColumnName("fsh_isscaap_group");
            entity
                .Property(e => e.FshLocalName)
                .HasMaxLength(60)
                .HasComment(
                    "Designação comercial local (ex.: carapau, carapeta, sardinha, cavala)."
                )
                .HasColumnName("fsh_local_name");
            entity
                .Property(e => e.FshMinLandingSizeCm)
                .HasPrecision(5, 1)
                .HasComment("Tamanho mínimo legal de captura/desembarque (cm), se definido.")
                .HasColumnName("fsh_min_landing_size_cm");
            entity
                .Property(e => e.FshNameEn)
                .HasMaxLength(100)
                .HasComment("Nome comum FAO em inglês.")
                .HasColumnName("fsh_name_en");
            entity
                .Property(e => e.FshNamePt)
                .HasMaxLength(100)
                .HasComment("Nome comum em português.")
                .HasColumnName("fsh_name_pt");
            entity
                .Property(e => e.FshScientificName)
                .HasMaxLength(100)
                .HasComment("Nome científico (ex.: Trachurus trecae).")
                .HasColumnName("fsh_scientific_name");
            entity
                .Property(e => e.FshTaxocode)
                .HasMaxLength(13)
                .HasComment("Código taxonómico ASFIS.")
                .HasColumnName("fsh_taxocode");

            entity
                .HasOne(d => d.FshFsf)
                .WithMany(p => p.Fish)
                .HasForeignKey(d => d.FshFsfId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_fish_fsf_id");
        });

        modelBuilder.Entity<FishFamily>(entity =>
        {
            entity.HasKey(e => e.FsfId).HasName("pk_fish_family");

            entity.ToTable("fish_family", "fps", tb =>
                tb.HasComment(
                    "Família do peixe — Famílias taxonómicas (ex.: Carangidae, Clupeidae, Scombridae)."
                )
            );

            entity.HasIndex(e => e.FsfScientificName, "uq_fish_family_scientific_name").IsUnique();

            entity.Property(e => e.FsfId).HasComment("Identificador.").HasColumnName("fsf_id");
            entity
                .Property(e => e.FsfIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("fsf_is_active");
            entity
                .Property(e => e.FsfNamePt)
                .HasMaxLength(60)
                .HasComment("Nome comum em português.")
                .HasColumnName("fsf_name_pt");
            entity
                .Property(e => e.FsfOrderName)
                .HasMaxLength(60)
                .HasComment("Ordem taxonómica (conforme ASFIS).")
                .HasColumnName("fsf_order_name");
            entity
                .Property(e => e.FsfScientificName)
                .HasMaxLength(60)
                .HasComment("Nome científico da família.")
                .HasColumnName("fsf_scientific_name");
        });

        modelBuilder.Entity<Fishing>(entity =>
        {
            entity.HasKey(e => e.FisUid).HasName("pk_fishing");

            entity.ToTable("fishing", "fps", tb =>
                tb.HasComment(
                    "Pesca (plano e viagem) — Plano de pesca e respetiva execução (viagem). Funde BOAT_TRIP do SQLite."
                )
            );

            entity.HasIndex(e => e.FisDeparturePorId, "ix_fis_departure_por_id");

            entity.HasIndex(e => e.FisMasterEmpId, "ix_fis_master_emp_id");

            entity.HasIndex(e => e.FisOriginDevId, "ix_fis_origin_dev_id");

            entity.HasIndex(e => e.FisPlannedFiaId, "ix_fis_planned_fia_id");

            entity.HasIndex(e => e.FisTargetFshId, "ix_fis_target_fsh_id");

            entity.HasIndex(e => new { e.FisVslId, e.FisPlannedDepartureAt }, "ix_fis_vsl_dep");

            entity.HasIndex(e => e.FisVslId, "ix_fis_vsl_id");

            entity.HasIndex(e => e.FisCode, "uq_fishing_code").IsUnique();

            entity
                .Property(e => e.FisUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador da pesca (UUID v7, pode nascer offline).")
                .HasColumnName("fis_uid");
            entity
                .Property(e => e.FisCode)
                .HasMaxLength(20)
                .HasComment("Código legível (ex.: P-2026-0042).")
                .HasColumnName("fis_code");
            entity
                .Property(e => e.FisCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("fis_created_at");
            entity
                .Property(e => e.FisCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("fis_created_by");
            entity
                .Property(e => e.FisDeparturePorId)
                .HasComment("Porto de partida.")
                .HasColumnName("fis_departure_por_id");
            entity
                .Property(e => e.FisIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("fis_is_deleted");
            entity
                .Property(e => e.FisMasterEmpId)
                .HasComment("Mestre/arrais responsável (CaptainID no SQLite).")
                .HasColumnName("fis_master_emp_id");
            entity
                .Property(e => e.FisOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("fis_origin_dev_id");
            entity
                .Property(e => e.FisPlannedDepartureAt)
                .HasComment("Partida planeada.")
                .HasColumnName("fis_planned_departure_at");
            entity
                .Property(e => e.FisPlannedFiaId)
                .HasComment("Zona de pesca planeada.")
                .HasColumnName("fis_planned_fia_id");
            entity
                .Property(e => e.FisPlannedReturnAt)
                .HasComment("Regresso planeado.")
                .HasColumnName("fis_planned_return_at");
            entity
                .Property(e => e.FisRemarks)
                .HasComment("Observações.")
                .HasColumnName("fis_remarks");
            entity
                .Property(e => e.FisRedRiskAuthBy)
                .HasComment("Quem autorizou a partida com risco vermelho (FPL-015).")
                .HasColumnName("fis_red_risk_auth_by");
            entity
                .Property(e => e.FisRedRiskAuthAt)
                .HasComment("Quando foi autorizada a partida com risco vermelho.")
                .HasColumnName("fis_red_risk_auth_at");
            entity
                .Property(e => e.FisRedRiskAuthReason)
                .HasMaxLength(300)
                .HasComment("Justificação da autorização com risco vermelho.")
                .HasColumnName("fis_red_risk_auth_reason");
            entity
                .Property(e => e.FisRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("fis_row_version");
            entity
                .Property(e => e.FisTargetFshId)
                .HasComment("Espécie-alvo.")
                .HasColumnName("fis_target_fsh_id");
            entity
                .Property(e => e.FisUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("fis_updated_at");
            entity
                .Property(e => e.FisUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("fis_updated_by");
            entity.Property(e => e.FisVslId).HasComment("Embarcação.").HasColumnName("fis_vsl_id");

            entity
                .HasOne(d => d.FisDeparturePor)
                .WithMany(p => p.FishingFisDeparturePor)
                .HasForeignKey(d => d.FisDeparturePorId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_fishing_departure_por_id");

            entity
                .HasOne(d => d.FisMasterEmp)
                .WithMany(p => p.Fishing)
                .HasForeignKey(d => d.FisMasterEmpId)
                .HasConstraintName("fk_fishing_master_emp_id");

            entity
                .HasOne(d => d.FisOriginDev)
                .WithMany(p => p.Fishing)
                .HasForeignKey(d => d.FisOriginDevId)
                .HasConstraintName("fk_fishing_origin_dev_id");

            entity
                .HasOne(d => d.FisPlannedFia)
                .WithMany(p => p.Fishing)
                .HasForeignKey(d => d.FisPlannedFiaId)
                .HasConstraintName("fk_fishing_planned_fia_id");

            entity
                .HasOne(d => d.FisTargetFsh)
                .WithMany(p => p.Fishing)
                .HasForeignKey(d => d.FisTargetFshId)
                .HasConstraintName("fk_fishing_target_fsh_id");

            entity
                .HasOne(d => d.FisVsl)
                .WithMany(p => p.Fishing)
                .HasForeignKey(d => d.FisVslId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_fishing_vsl_id");
        });

        modelBuilder.Entity<FishingArea>(entity =>
        {
            entity.HasKey(e => e.FiaId).HasName("pk_fishing_area");

            entity.ToTable("fishing_area", "fps", tb =>
                tb.HasComment(
                    "Zonas de pesca — Zonas onde a pesca é efetuada, com geometria e profundidade."
                )
            );

            entity.HasIndex(e => e.FiaBasePorId, "ix_fia_base_por_id");

            entity
                .Property(e => e.FiaId)
                .HasComment("Identificador da zona.")
                .HasColumnName("fia_id");
            entity
                .Property(e => e.FiaBasePorId)
                .HasComment("Porto de referência.")
                .HasColumnName("fia_base_por_id");
            entity
                .Property(e => e.FiaCenterLat)
                .HasPrecision(9, 6)
                .HasComment("Latitude do centroide.")
                .HasColumnName("fia_center_lat");
            entity
                .Property(e => e.FiaCenterLon)
                .HasPrecision(9, 6)
                .HasComment("Longitude do centroide.")
                .HasColumnName("fia_center_lon");
            entity
                .Property(e => e.FiaCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("fia_created_at");
            entity
                .Property(e => e.FiaCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("fia_created_by");
            entity
                .Property(e => e.FiaDepthMaxM)
                .HasPrecision(7, 1)
                .HasComment("Profundidade máxima (m).")
                .HasColumnName("fia_depth_max_m");
            entity
                .Property(e => e.FiaDepthMinM)
                .HasPrecision(7, 1)
                .HasComment("Profundidade mínima (m).")
                .HasColumnName("fia_depth_min_m");
            entity
                .Property(e => e.FiaDistanceFromPortNm)
                .HasPrecision(7, 1)
                .HasComment("Distância ao porto de referência em milhas náuticas.")
                .HasColumnName("fia_distance_from_port_nm");
            entity
                .Property(e => e.FiaFaoAreaCode)
                .HasMaxLength(12)
                .HasDefaultValueSql("'47'::character varying")
                .HasComment("Área/subárea FAO (ex.: 47).")
                .HasColumnName("fia_fao_area_code");
            entity
                .Property(e => e.FiaGeometry)
                .HasComment("Polígono GeoJSON (RFC 7946) da zona.")
                .HasColumnType("jsonb")
                .HasColumnName("fia_geometry");
            entity
                .Property(e => e.FiaIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("fia_is_active");
            entity
                .Property(e => e.FiaName)
                .HasMaxLength(80)
                .HasComment("Designação local da zona.")
                .HasColumnName("fia_name");
            entity
                .Property(e => e.FiaRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("fia_row_version");
            entity
                .Property(e => e.FiaUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("fia_updated_at");
            entity
                .Property(e => e.FiaUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("fia_updated_by");

            entity
                .HasOne(d => d.FiaBasePor)
                .WithMany(p => p.FishingArea)
                .HasForeignKey(d => d.FiaBasePorId)
                .HasConstraintName("fk_fishing_area_base_por_id");
        });

        modelBuilder.Entity<FishingCancellation>(entity =>
        {
            entity.HasKey(e => e.FcnUid).HasName("pk_fishing_cancellation");

            entity.ToTable("fishing_cancellation", "fps", tb =>
                tb.HasComment(
                    "Cancelamento da pesca — Cancelamento de uma pesca planeada ou pendente (UC-FPS-12), manual ou pelo agendador (FPL-005)."
                )
            );

            entity.HasIndex(e => e.FcnFisUid, "ix_fcn_fis_uid");

            entity.HasIndex(e => e.FcnFisUid, "uq_fishing_cancellation_fis_uid").IsUnique();

            entity.HasIndex(e => e.FcnOriginDevId, "ix_fcn_origin_dev_id");

            entity
                .Property(e => e.FcnCancelledAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) do cancelamento.")
                .HasColumnName("fcn_cancelled_at");
            entity
                .Property(e => e.FcnCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("fcn_created_at");
            entity
                .Property(e => e.FcnCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("fcn_created_by");
            entity.Property(e => e.FcnFisUid).HasComment("Pesca.").HasColumnName("fcn_fis_uid");
            entity
                .Property(e => e.FcnIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("fcn_is_deleted");
            entity
                .Property(e => e.FcnOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("fcn_origin_dev_id");
            entity
                .Property(e => e.FcnReasonCode)
                .HasMaxLength(20)
                .HasComment("Motivo do cancelamento.")
                .HasColumnName("fcn_reason_code");
            entity
                .Property(e => e.FcnReasonText)
                .HasMaxLength(300)
                .HasComment("Descrição do cancelamento.")
                .HasColumnName("fcn_reason_text");
            entity
                .Property(e => e.FcnRowVersion)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("fcn_row_version");
            entity
                .Property(e => e.FcnSource)
                .HasMaxLength(10)
                .HasComment("Origem: MANUAL ou SCHEDULER.")
                .HasColumnName("fcn_source");
            entity
                .Property(e => e.FcnUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador (UUID v7, pode nascer offline).")
                .HasColumnName("fcn_uid");
            entity
                .Property(e => e.FcnUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("fcn_updated_at");
            entity
                .Property(e => e.FcnUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("fcn_updated_by");

            entity
                .HasOne(d => d.FcnFisU)
                .WithOne(p => p.FishingCancellation)
                .HasForeignKey<FishingCancellation>(d => d.FcnFisUid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_fishing_cancellation_fis_uid");

            entity
                .HasOne(d => d.FcnOriginDev)
                .WithMany()
                .HasForeignKey(d => d.FcnOriginDevId)
                .HasConstraintName("fk_fishing_cancellation_origin_dev_id");
        });

        modelBuilder.Entity<FishingCompletion>(entity =>
        {
            entity.HasKey(e => e.FcmUid).HasName("pk_fishing_completion");

            entity.ToTable("fishing_completion", "fps", tb =>
                tb.HasComment(
                    "Fim da pesca — Finalização da pesca (UC-FPS-11): regresso efetivo, porto de desembarque, gasóleo restante, milhas e horas de motor. Origina o evento fps.fishing.completed.v1."
                )
            );

            entity.HasIndex(e => e.FcmFisUid, "ix_fcm_fis_uid");

            entity.HasIndex(e => e.FcmFisUid, "uq_fishing_completion_fis_uid").IsUnique();

            entity.HasIndex(e => e.FcmLandingPorId, "ix_fcm_landing_por_id");

            entity.HasIndex(e => e.FcmOriginDevId, "ix_fcm_origin_dev_id");

            entity
                .Property(e => e.FcmActualReturnAt)
                .HasComment("Regresso efetivo.")
                .HasColumnName("fcm_actual_return_at");
            entity
                .Property(e => e.FcmCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("fcm_created_at");
            entity
                .Property(e => e.FcmCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("fcm_created_by");
            entity
                .Property(e => e.FcmEngineHours)
                .HasPrecision(10, 1)
                .HasComment("Contador de horas do motor no regresso.")
                .HasColumnName("fcm_engine_hours");
            entity.Property(e => e.FcmFisUid).HasComment("Pesca.").HasColumnName("fcm_fis_uid");
            entity
                .Property(e => e.FcmFuelLeftL)
                .HasPrecision(9, 2)
                .HasComment("Gasóleo restante, em litros.")
                .HasColumnName("fcm_fuel_left_l");
            entity
                .Property(e => e.FcmIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("fcm_is_deleted");
            entity
                .Property(e => e.FcmLandingPorId)
                .HasComment("Porto de desembarque.")
                .HasColumnName("fcm_landing_por_id");
            entity
                .Property(e => e.FcmMilesNm)
                .HasPrecision(10, 1)
                .HasComment("Milhas náuticas percorridas.")
                .HasColumnName("fcm_miles_nm");
            entity
                .Property(e => e.FcmOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("fcm_origin_dev_id");
            entity
                .Property(e => e.FcmRemarks)
                .HasMaxLength(500)
                .HasComment("Observações.")
                .HasColumnName("fcm_remarks");
            entity
                .Property(e => e.FcmRowVersion)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("fcm_row_version");
            entity
                .Property(e => e.FcmUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador (UUID v7, pode nascer offline).")
                .HasColumnName("fcm_uid");
            entity
                .Property(e => e.FcmUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("fcm_updated_at");
            entity
                .Property(e => e.FcmUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("fcm_updated_by");

            entity
                .HasOne(d => d.FcmFisU)
                .WithOne(p => p.FishingCompletion)
                .HasForeignKey<FishingCompletion>(d => d.FcmFisUid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_fishing_completion_fis_uid");

            entity
                .HasOne(d => d.FcmLandingPor)
                .WithMany()
                .HasForeignKey(d => d.FcmLandingPorId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_fishing_completion_landing_por_id");

            entity
                .HasOne(d => d.FcmOriginDev)
                .WithMany()
                .HasForeignKey(d => d.FcmOriginDevId)
                .HasConstraintName("fk_fishing_completion_origin_dev_id");
        });

        modelBuilder.Entity<FishingCrew>(entity =>
        {
            entity.HasKey(e => e.FscUid).HasName("pk_fishing_crew");

            entity.ToTable("fishing_crew", "fps", tb =>
                tb.HasComment(
                    "Pessoal a bordo — Tripulação planeada e presenças efetivas — base do manifesto."
                )
            );

            entity.HasIndex(e => e.FscEjcId, "ix_fsc_ejc_id");

            entity.HasIndex(e => e.FscEmpId, "ix_fsc_emp_id");

            entity.HasIndex(e => e.FscFisUid, "ix_fsc_fis_uid");

            entity.HasIndex(e => e.FscOriginDevId, "ix_fsc_origin_dev_id");

            entity
                .HasIndex(e => new { e.FscFisUid, e.FscEmpId }, "uq_fishing_crew_fis_uid_emp_id")
                .IsUnique();

            entity
                .Property(e => e.FscUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador.")
                .HasColumnName("fsc_uid");
            entity
                .Property(e => e.FscCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("fsc_created_at");
            entity
                .Property(e => e.FscCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("fsc_created_by");
            entity
                .Property(e => e.FscEjcId)
                .HasComment("Função nesta pesca.")
                .HasColumnName("fsc_ejc_id");
            entity.Property(e => e.FscEmpId).HasComment("Empregado.").HasColumnName("fsc_emp_id");
            entity.Property(e => e.FscFisUid).HasComment("Pesca.").HasColumnName("fsc_fis_uid");
            entity
                .Property(e => e.FscIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("fsc_is_deleted");
            entity
                .Property(e => e.FscOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("fsc_origin_dev_id");
            entity
                .Property(e => e.FscRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("fsc_row_version");
            entity
                .Property(e => e.FscSharePoints)
                .HasPrecision(5, 2)
                .HasComment("Pontos de quinhão nesta pesca.")
                .HasColumnName("fsc_share_points");
            entity
                .Property(e => e.FscUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("fsc_updated_at");
            entity
                .Property(e => e.FscUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("fsc_updated_by");

            entity
                .HasOne(d => d.FscEjc)
                .WithMany(p => p.FishingCrew)
                .HasForeignKey(d => d.FscEjcId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_fishing_crew_ejc_id");

            entity
                .HasOne(d => d.FscEmp)
                .WithMany(p => p.FishingCrew)
                .HasForeignKey(d => d.FscEmpId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_fishing_crew_emp_id");

            entity
                .HasOne(d => d.FscFisU)
                .WithMany(p => p.FishingCrew)
                .HasForeignKey(d => d.FscFisUid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_fishing_crew_fis_uid");

            entity
                .HasOne(d => d.FscOriginDev)
                .WithMany(p => p.FishingCrew)
                .HasForeignKey(d => d.FscOriginDevId)
                .HasConstraintName("fk_fishing_crew_origin_dev_id");
        });

        modelBuilder.Entity<FishingDeparture>(entity =>
        {
            entity.HasKey(e => e.FdpUid).HasName("pk_fishing_departure");

            entity.ToTable("fishing_departure", "fps", tb =>
                tb.HasComment(
                    "Partida da pesca — Início da pesca a bordo ou no backoffice (UC-FPS-09): partida efetiva, porto, gasóleo e horas de motor à saída. Uma por pesca."
                )
            );

            entity.HasIndex(e => e.FdpFisUid, "ix_fdp_fis_uid");

            entity.HasIndex(e => e.FdpFisUid, "uq_fishing_departure_fis_uid").IsUnique();

            entity.HasIndex(e => e.FdpDeparturePorId, "ix_fdp_departure_por_id");

            entity.HasIndex(e => e.FdpMasterEmpId, "ix_fdp_master_emp_id");

            entity.HasIndex(e => e.FdpOriginDevId, "ix_fdp_origin_dev_id");

            entity
                .Property(e => e.FdpActualDepartureAt)
                .HasComment("Partida efetiva.")
                .HasColumnName("fdp_actual_departure_at");
            entity
                .Property(e => e.FdpCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("fdp_created_at");
            entity
                .Property(e => e.FdpCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("fdp_created_by");
            entity
                .Property(e => e.FdpDeparturePorId)
                .HasComment("Porto de partida efetivo.")
                .HasColumnName("fdp_departure_por_id");
            entity
                .Property(e => e.FdpEngineHours)
                .HasPrecision(10, 1)
                .HasComment("Contador de horas do motor à partida.")
                .HasColumnName("fdp_engine_hours");
            entity.Property(e => e.FdpFisUid).HasComment("Pesca.").HasColumnName("fdp_fis_uid");
            entity
                .Property(e => e.FdpFuelOnBoardL)
                .HasPrecision(9, 2)
                .HasComment("Gasóleo a bordo à partida, em litros.")
                .HasColumnName("fdp_fuel_on_board_l");
            entity
                .Property(e => e.FdpIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("fdp_is_deleted");
            entity
                .Property(e => e.FdpMasterEmpId)
                .HasComment("Mestre que iniciou a pesca.")
                .HasColumnName("fdp_master_emp_id");
            entity
                .Property(e => e.FdpOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("fdp_origin_dev_id");
            entity
                .Property(e => e.FdpRemarks)
                .HasMaxLength(500)
                .HasComment("Observações à partida.")
                .HasColumnName("fdp_remarks");
            entity
                .Property(e => e.FdpRowVersion)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("fdp_row_version");
            entity
                .Property(e => e.FdpUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador (UUID v7, pode nascer offline).")
                .HasColumnName("fdp_uid");
            entity
                .Property(e => e.FdpUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("fdp_updated_at");
            entity
                .Property(e => e.FdpUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("fdp_updated_by");

            entity
                .HasOne(d => d.FdpFisU)
                .WithOne(p => p.FishingDeparture)
                .HasForeignKey<FishingDeparture>(d => d.FdpFisUid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_fishing_departure_fis_uid");

            entity
                .HasOne(d => d.FdpDeparturePor)
                .WithMany()
                .HasForeignKey(d => d.FdpDeparturePorId)
                .HasConstraintName("fk_fishing_departure_departure_por_id");

            entity
                .HasOne(d => d.FdpMasterEmp)
                .WithMany()
                .HasForeignKey(d => d.FdpMasterEmpId)
                .HasConstraintName("fk_fishing_departure_master_emp_id");

            entity
                .HasOne(d => d.FdpOriginDev)
                .WithMany()
                .HasForeignKey(d => d.FdpOriginDevId)
                .HasConstraintName("fk_fishing_departure_origin_dev_id");
        });

        modelBuilder.Entity<FishingDetails>(entity =>
        {
            entity.HasKey(e => e.FsdUid).HasName("pk_fishing_details");

            entity.ToTable("fishing_details", "fps", tb =>
                tb.HasComment(
                    "Detalhes da pesca (diário de bordo) — Leituras operacionais ao longo da viagem: partida, lances, regresso — combustível, horas de motor, milhas, posição."
                )
            );

            entity.HasIndex(e => e.FsdFisUid, "ix_fsd_fis_uid");

            entity.HasIndex(e => e.FsdOriginDevId, "ix_fsd_origin_dev_id");

            entity
                .Property(e => e.FsdUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador da leitura.")
                .HasColumnName("fsd_uid");
            entity
                .Property(e => e.FsdCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("fsd_created_at");
            entity
                .Property(e => e.FsdCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("fsd_created_by");
            entity
                .Property(e => e.FsdEngineHours)
                .HasPrecision(10, 1)
                .HasComment("Contador de horas do motor.")
                .HasColumnName("fsd_engine_hours");
            entity.Property(e => e.FsdFisUid).HasComment("Pesca.").HasColumnName("fsd_fis_uid");
            entity
                .Property(e => e.FsdFuelLevelL)
                .HasPrecision(9, 1)
                .HasComment("Nível de combustível (litros).")
                .HasColumnName("fsd_fuel_level_l");
            entity
                .Property(e => e.FsdIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("fsd_is_deleted");
            entity
                .Property(e => e.FsdLatitude)
                .HasPrecision(9, 6)
                .HasComment("Latitude.")
                .HasColumnName("fsd_latitude");
            entity
                .Property(e => e.FsdLogNm)
                .HasPrecision(10, 1)
                .HasComment("Odómetro/milhas percorridas acumuladas (NM).")
                .HasColumnName("fsd_log_nm");
            entity
                .Property(e => e.FsdLongitude)
                .HasPrecision(9, 6)
                .HasComment("Longitude.")
                .HasColumnName("fsd_longitude");
            entity
                .Property(e => e.FsdObsBeaufort)
                .HasComment("Vento observado (Beaufort).")
                .HasColumnName("fsd_obs_beaufort");
            entity
                .Property(e => e.FsdObsSeaState)
                .HasComment("Estado do mar observado (escala de Douglas 0-9).")
                .HasColumnName("fsd_obs_sea_state");
            entity
                .Property(e => e.FsdOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("fsd_origin_dev_id");
            entity
                .Property(e => e.FsdPhase)
                .HasMaxLength(10)
                .HasComment("Fase (DEPARTURE, AT_SEA, ARRIVAL, LANDING).")
                .HasColumnName("fsd_phase");
            entity
                .Property(e => e.FsdRecordedAt)
                .HasComment("Instante da leitura.")
                .HasColumnName("fsd_recorded_at");
            entity
                .Property(e => e.FsdRemarks)
                .HasMaxLength(300)
                .HasComment("Observações.")
                .HasColumnName("fsd_remarks");
            entity
                .Property(e => e.FsdRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("fsd_row_version");
            entity
                .Property(e => e.FsdUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("fsd_updated_at");
            entity
                .Property(e => e.FsdUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("fsd_updated_by");

            entity
                .HasOne(d => d.FsdFisU)
                .WithMany(p => p.FishingDetails)
                .HasForeignKey(d => d.FsdFisUid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_fishing_details_fis_uid");

            entity
                .HasOne(d => d.FsdOriginDev)
                .WithMany(p => p.FishingDetails)
                .HasForeignKey(d => d.FsdOriginDevId)
                .HasConstraintName("fk_fishing_details_origin_dev_id");
        });

        modelBuilder.Entity<FishingGearType>(entity =>
        {
            entity.HasKey(e => e.FgtId).HasName("pk_fishing_gear_type");

            entity.ToTable("fishing_gear_type", "fps", tb =>
                tb.HasComment(
                    "Arte de pesca — Tipos de arte de pesca (ex.: rede de cerco com retenida)."
                )
            );

            entity.HasIndex(e => e.FgtIsscfgCode, "uq_fishing_gear_type_isscfg_code").IsUnique();

            entity
                .Property(e => e.FgtId)
                .HasComment("Identificador da arte.")
                .HasColumnName("fgt_id");
            entity
                .Property(e => e.FgtAbbrev)
                .HasMaxLength(5)
                .HasComment("Abreviatura padrão (ex.: PS).")
                .HasColumnName("fgt_abbrev");
            entity
                .Property(e => e.FgtIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("fgt_is_active");
            entity
                .Property(e => e.FgtIsscfgCode)
                .HasMaxLength(10)
                .HasComment("Código ISSCFG Rev.1 (ex.: 01.1).")
                .HasColumnName("fgt_isscfg_code");
            entity
                .Property(e => e.FgtNameEn)
                .HasMaxLength(100)
                .HasComment("Designação inglesa oficial.")
                .HasColumnName("fgt_name_en");
            entity
                .Property(e => e.FgtNamePt)
                .HasMaxLength(100)
                .HasComment("Designação portuguesa.")
                .HasColumnName("fgt_name_pt");
        });

        modelBuilder.Entity<FishingOperation>(entity =>
        {
            entity.HasKey(e => e.FopUid).HasName("pk_fishing_operation");

            entity.ToTable("fishing_operation", "fps", tb =>
                tb.HasComment(
                    "Lance de pesca — Cada lance (largada e alagem da rede) com posição, arte e captura estimada."
                )
            );

            entity.HasIndex(e => e.FopFgtId, "ix_fop_fgt_id");

            entity.HasIndex(e => e.FopFiaId, "ix_fop_fia_id");

            entity.HasIndex(e => e.FopFisUid, "ix_fop_fis_uid");

            entity.HasIndex(e => e.FopMainFshId, "ix_fop_main_fsh_id");

            entity.HasIndex(e => e.FopOriginDevId, "ix_fop_origin_dev_id");

            entity
                .HasIndex(
                    e => new { e.FopFisUid, e.FopSeqNo },
                    "uq_fishing_operation_fis_uid_seq_no"
                )
                .IsUnique();

            entity
                .Property(e => e.FopUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador do lance.")
                .HasColumnName("fop_uid");
            entity
                .Property(e => e.FopCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("fop_created_at");
            entity
                .Property(e => e.FopCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("fop_created_by");
            entity
                .Property(e => e.FopEndAt)
                .HasComment("Fim do lance.")
                .HasColumnName("fop_end_at");
            entity
                .Property(e => e.FopEstimatedCatchKg)
                .HasPrecision(10, 1)
                .HasComment("Captura estimada (kg).")
                .HasColumnName("fop_estimated_catch_kg");
            entity.Property(e => e.FopFgtId).HasComment("Arte usada.").HasColumnName("fop_fgt_id");
            entity
                .Property(e => e.FopFiaId)
                .HasComment("Zona de pesca.")
                .HasColumnName("fop_fia_id");
            entity.Property(e => e.FopFisUid).HasComment("Pesca.").HasColumnName("fop_fis_uid");
            entity
                .Property(e => e.FopIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("fop_is_deleted");
            entity
                .Property(e => e.FopMainFshId)
                .HasComment("Espécie predominante.")
                .HasColumnName("fop_main_fsh_id");
            entity
                .Property(e => e.FopOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("fop_origin_dev_id");
            entity
                .Property(e => e.FopResult)
                .HasMaxLength(12)
                .HasDefaultValueSql("'SUCCESS'::character varying")
                .HasComment("Resultado do lance.")
                .HasColumnName("fop_result");
            entity
                .Property(e => e.FopRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("fop_row_version");
            entity
                .Property(e => e.FopSeqNo)
                .HasComment("Número sequencial do lance na viagem.")
                .HasColumnName("fop_seq_no");
            entity
                .Property(e => e.FopStartAt)
                .HasComment("Início do lance.")
                .HasColumnName("fop_start_at");
            entity
                .Property(e => e.FopStartLat)
                .HasPrecision(9, 6)
                .HasComment("Latitude no início.")
                .HasColumnName("fop_start_lat");
            entity
                .Property(e => e.FopStartLon)
                .HasPrecision(9, 6)
                .HasComment("Longitude no início.")
                .HasColumnName("fop_start_lon");
            entity
                .Property(e => e.FopUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("fop_updated_at");
            entity
                .Property(e => e.FopUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("fop_updated_by");

            entity
                .HasOne(d => d.FopFgt)
                .WithMany(p => p.FishingOperation)
                .HasForeignKey(d => d.FopFgtId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_fishing_operation_fgt_id");

            entity
                .HasOne(d => d.FopFia)
                .WithMany(p => p.FishingOperation)
                .HasForeignKey(d => d.FopFiaId)
                .HasConstraintName("fk_fishing_operation_fia_id");

            entity
                .HasOne(d => d.FopFisU)
                .WithMany(p => p.FishingOperation)
                .HasForeignKey(d => d.FopFisUid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_fishing_operation_fis_uid");

            entity
                .HasOne(d => d.FopMainFsh)
                .WithMany(p => p.FishingOperation)
                .HasForeignKey(d => d.FopMainFshId)
                .HasConstraintName("fk_fishing_operation_main_fsh_id");

            entity
                .HasOne(d => d.FopOriginDev)
                .WithMany(p => p.FishingOperation)
                .HasForeignKey(d => d.FopOriginDevId)
                .HasConstraintName("fk_fishing_operation_origin_dev_id");
        });

        modelBuilder.Entity<FishingProductionAllocations>(entity =>
        {
            entity.HasKey(e => e.FpaUid).HasName("pk_fishing_production_allocations");

            entity.ToTable("fishing_production_allocations", "fps", tb =>
                tb.HasComment(
                    "Alocação da produção — Produto distribuído no fim da pesca que não é vendido: barcos de apoio, quinhão em peixe da tripulação, perdas/rejeições."
                )
            );

            entity.HasIndex(e => e.FpaEmpId, "ix_fpa_emp_id");

            entity.HasIndex(e => e.FpaFisUid, "ix_fpa_fis_uid");

            entity.HasIndex(e => e.FpaFsbUid, "ix_fpa_fsb_uid");

            entity.HasIndex(e => e.FpaFshId, "ix_fpa_fsh_id");

            entity.HasIndex(e => e.FpaOriginDevId, "ix_fpa_origin_dev_id");

            entity
                .Property(e => e.FpaUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador.")
                .HasColumnName("fpa_uid");
            entity
                .Property(e => e.FpaAllocationType)
                .HasMaxLength(15)
                .HasComment("Destino.")
                .HasColumnName("fpa_allocation_type");
            entity
                .Property(e => e.FpaBoxes)
                .HasPrecision(7, 1)
                .HasComment("Número de caixas.")
                .HasColumnName("fpa_boxes");
            entity
                .Property(e => e.FpaCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("fpa_created_at");
            entity
                .Property(e => e.FpaCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("fpa_created_by");
            entity
                .Property(e => e.FpaEmpId)
                .HasComment("Tripulante beneficiário.")
                .HasColumnName("fpa_emp_id");
            entity
                .Property(e => e.FpaEstimatedValue)
                .HasPrecision(18, 2)
                .HasComment("Valor estimado ao preço do dia (para custos/quinhões).")
                .HasColumnName("fpa_estimated_value");
            entity.Property(e => e.FpaFisUid).HasComment("Pesca.").HasColumnName("fpa_fis_uid");
            entity
                .Property(e => e.FpaFsbUid)
                .HasComment("Barco de apoio beneficiário.")
                .HasColumnName("fpa_fsb_uid");
            entity.Property(e => e.FpaFshId).HasComment("Espécie.").HasColumnName("fpa_fsh_id");
            entity
                .Property(e => e.FpaIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("fpa_is_deleted");
            entity
                .Property(e => e.FpaOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("fpa_origin_dev_id");
            entity
                .Property(e => e.FpaRemarks)
                .HasMaxLength(200)
                .HasComment("Observações.")
                .HasColumnName("fpa_remarks");
            entity
                .Property(e => e.FpaRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("fpa_row_version");
            entity
                .Property(e => e.FpaUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("fpa_updated_at");
            entity
                .Property(e => e.FpaUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("fpa_updated_by");
            entity
                .Property(e => e.FpaWeightKg)
                .HasPrecision(10, 1)
                .HasComment("Peso (kg).")
                .HasColumnName("fpa_weight_kg");

            entity
                .HasOne(d => d.FpaEmp)
                .WithMany(p => p.FishingProductionAllocations)
                .HasForeignKey(d => d.FpaEmpId)
                .HasConstraintName("fk_fishing_production_allocations_emp_id");

            entity
                .HasOne(d => d.FpaFisU)
                .WithMany(p => p.FishingProductionAllocations)
                .HasForeignKey(d => d.FpaFisUid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_fishing_production_allocations_fis_uid");

            entity
                .HasOne(d => d.FpaFsbU)
                .WithMany(p => p.FishingProductionAllocations)
                .HasForeignKey(d => d.FpaFsbUid)
                .HasConstraintName("fk_fishing_production_allocations_fsb_uid");

            entity
                .HasOne(d => d.FpaFsh)
                .WithMany(p => p.FishingProductionAllocations)
                .HasForeignKey(d => d.FpaFshId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_fishing_production_allocations_fsh_id");

            entity
                .HasOne(d => d.FpaOriginDev)
                .WithMany(p => p.FishingProductionAllocations)
                .HasForeignKey(d => d.FpaOriginDevId)
                .HasConstraintName("fk_fishing_production_allocations_origin_dev_id");
        });

        modelBuilder.Entity<FishingSupportBoats>(entity =>
        {
            entity.HasKey(e => e.FsbUid).HasName("pk_fishing_support_boats");

            entity.ToTable("fishing_support_boats", "fps", tb =>
                tb.HasComment(
                    "Barcos de apoio à pesca — Barcos de apoio que participaram numa pesca e o acordo de pagamento."
                )
            );

            entity.HasIndex(e => e.FsbBtsId, "ix_fsb_bts_id");

            entity.HasIndex(e => e.FsbCurCode, "ix_fsb_cur_code");

            entity.HasIndex(e => e.FsbFisUid, "ix_fsb_fis_uid");

            entity.HasIndex(e => e.FsbOriginDevId, "ix_fsb_origin_dev_id");

            entity
                .HasIndex(
                    e => new { e.FsbFisUid, e.FsbBtsId },
                    "uq_fishing_support_boats_fis_uid_bts_id"
                )
                .IsUnique();

            entity
                .Property(e => e.FsbUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador.")
                .HasColumnName("fsb_uid");
            entity
                .Property(e => e.FsbAgreedAmount)
                .HasPrecision(18, 2)
                .HasComment("Valor acordado (componente dinheiro).")
                .HasColumnName("fsb_agreed_amount");
            entity
                .Property(e => e.FsbAgreedBoxes)
                .HasPrecision(7, 1)
                .HasComment("Caixas acordadas (componente peixe).")
                .HasColumnName("fsb_agreed_boxes");
            entity
                .Property(e => e.FsbBtsId)
                .HasComment("Barco de apoio.")
                .HasColumnName("fsb_bts_id");
            entity
                .Property(e => e.FsbCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("fsb_created_at");
            entity
                .Property(e => e.FsbCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("fsb_created_by");
            entity
                .Property(e => e.FsbCrewCount)
                .HasComment("Número de pessoas.")
                .HasColumnName("fsb_crew_count");
            entity
                .Property(e => e.FsbCurCode)
                .HasMaxLength(3)
                .HasDefaultValueSql("'AOA'::bpchar")
                .IsFixedLength()
                .HasComment("Moeda.")
                .HasColumnName("fsb_cur_code");
            entity.Property(e => e.FsbFisUid).HasComment("Pesca.").HasColumnName("fsb_fis_uid");
            entity
                .Property(e => e.FsbIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("fsb_is_deleted");
            entity
                .Property(e => e.FsbOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("fsb_origin_dev_id");
            entity
                .Property(e => e.FsbPaymentType)
                .HasMaxLength(10)
                .HasDefaultValueSql("'FISH'::character varying")
                .HasComment("Forma de pagamento acordada: dinheiro, caixas de peixe ou misto.")
                .HasColumnName("fsb_payment_type");
            entity
                .Property(e => e.FsbRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("fsb_row_version");
            entity
                .Property(e => e.FsbSkipperName)
                .HasMaxLength(100)
                .HasComment("Responsável do barco.")
                .HasColumnName("fsb_skipper_name");
            entity
                .Property(e => e.FsbUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("fsb_updated_at");
            entity
                .Property(e => e.FsbUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("fsb_updated_by");

            entity
                .HasOne(d => d.FsbBts)
                .WithMany(p => p.FishingSupportBoats)
                .HasForeignKey(d => d.FsbBtsId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_fishing_support_boats_bts_id");

            entity
                .HasOne(d => d.FsbCurCodeNavigation)
                .WithMany(p => p.FishingSupportBoats)
                .HasForeignKey(d => d.FsbCurCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_fishing_support_boats_cur_code");

            entity
                .HasOne(d => d.FsbFisU)
                .WithMany(p => p.FishingSupportBoats)
                .HasForeignKey(d => d.FsbFisUid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_fishing_support_boats_fis_uid");

            entity
                .HasOne(d => d.FsbOriginDev)
                .WithMany(p => p.FishingSupportBoats)
                .HasForeignKey(d => d.FsbOriginDevId)
                .HasConstraintName("fk_fishing_support_boats_origin_dev_id");
        });

        modelBuilder.Entity<FishingTanksVolumes>(entity =>
        {
            entity.HasKey(e => e.FtvUid).HasName("pk_fishing_tanks_volumes");

            entity.ToTable("fishing_tanks_volumes", "fps", tb =>
                tb.HasComment(
                    "Produção da pesca (estimada) — Estimativa da captura por tanque com base no enchimento — o valor real só se conhece no desembarque/venda."
                )
            );

            entity.HasIndex(e => e.FtvFisUid, "ix_ftv_fis_uid");

            entity.HasIndex(e => e.FtvFshId, "ix_ftv_fsh_id");

            entity.HasIndex(e => e.FtvOriginDevId, "ix_ftv_origin_dev_id");

            entity.HasIndex(e => e.FtvVtdId, "ix_ftv_vtd_id");

            entity
                .HasIndex(
                    e => new
                    {
                        e.FtvFisUid,
                        e.FtvVtdId,
                        e.FtvFshId,
                    },
                    "uq_fishing_tanks_volumes_fis_uid_vtd_id_fsh_id"
                )
                .IsUnique();

            entity
                .Property(e => e.FtvUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador.")
                .HasColumnName("ftv_uid");
            entity
                .Property(e => e.FtvCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("ftv_created_at");
            entity
                .Property(e => e.FtvCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("ftv_created_by");
            entity
                .Property(e => e.FtvEstimatedBoxes)
                .HasPrecision(7, 1)
                .HasComment("Caixas estimadas = peso / peso nominal da caixa.")
                .HasColumnName("ftv_estimated_boxes");
            entity
                .Property(e => e.FtvEstimatedVolumeM3)
                .HasPrecision(8, 3)
                .HasComment("Volume estimado (m³) = volume do tanque × enchimento.")
                .HasColumnName("ftv_estimated_volume_m3");
            entity
                .Property(e => e.FtvEstimatedWeightKg)
                .HasPrecision(10, 1)
                .HasComment("Peso estimado (kg) = volume × fator kg/m³.")
                .HasColumnName("ftv_estimated_weight_kg");
            entity
                .Property(e => e.FtvFillPercent)
                .HasPrecision(7, 4)
                .HasComment("Percentagem de enchimento.")
                .HasColumnName("ftv_fill_percent");
            entity.Property(e => e.FtvFisUid).HasComment("Pesca.").HasColumnName("ftv_fis_uid");
            entity
                .Property(e => e.FtvFshId)
                .HasComment("Espécie predominante no tanque.")
                .HasColumnName("ftv_fsh_id");
            entity
                .Property(e => e.FtvIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("ftv_is_deleted");
            entity
                .Property(e => e.FtvOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("ftv_origin_dev_id");
            entity
                .Property(e => e.FtvRecordedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Instante do registo.")
                .HasColumnName("ftv_recorded_at");
            entity
                .Property(e => e.FtvRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("ftv_row_version");
            entity
                .Property(e => e.FtvUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("ftv_updated_at");
            entity
                .Property(e => e.FtvUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("ftv_updated_by");
            entity.Property(e => e.FtvVtdId).HasComment("Tanque.").HasColumnName("ftv_vtd_id");

            entity
                .HasOne(d => d.FtvFisU)
                .WithMany(p => p.FishingTanksVolumes)
                .HasForeignKey(d => d.FtvFisUid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_fishing_tanks_volumes_fis_uid");

            entity
                .HasOne(d => d.FtvFsh)
                .WithMany(p => p.FishingTanksVolumes)
                .HasForeignKey(d => d.FtvFshId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_fishing_tanks_volumes_fsh_id");

            entity
                .HasOne(d => d.FtvOriginDev)
                .WithMany(p => p.FishingTanksVolumes)
                .HasForeignKey(d => d.FtvOriginDevId)
                .HasConstraintName("fk_fishing_tanks_volumes_origin_dev_id");

            entity
                .HasOne(d => d.FtvVtd)
                .WithMany(p => p.FishingTanksVolumes)
                .HasForeignKey(d => d.FtvVtdId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_fishing_tanks_volumes_vtd_id");
        });

        modelBuilder.Entity<FishingVisitor>(entity =>
        {
            entity.HasKey(e => e.FsvUid).HasName("pk_fishing_visitor");

            entity.ToTable("fishing_visitor", "fps", tb =>
                tb.HasComment(
                    "Visitantes a bordo — Pessoas a bordo que não são tripulação (fiscais, observadores, técnicos) — completam o manifesto. Origem: BOAT_TRIP_VISITOR do SQLite."
                )
            );

            entity.HasIndex(e => e.FsvFisUid, "ix_fsv_fis_uid");

            entity.HasIndex(e => e.FsvIdtId, "ix_fsv_idt_id");

            entity.HasIndex(e => e.FsvOriginDevId, "ix_fsv_origin_dev_id");

            entity
                .Property(e => e.FsvUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador.")
                .HasColumnName("fsv_uid");
            entity
                .Property(e => e.FsvCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("fsv_created_at");
            entity
                .Property(e => e.FsvCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("fsv_created_by");
            entity.Property(e => e.FsvFisUid).HasComment("Pesca.").HasColumnName("fsv_fis_uid");
            entity
                .Property(e => e.FsvFullName)
                .HasMaxLength(150)
                .HasComment("Nome completo.")
                .HasColumnName("fsv_full_name");
            entity
                .Property(e => e.FsvIdDocNo)
                .HasMaxLength(30)
                .HasComment("Número do documento.")
                .HasColumnName("fsv_id_doc_no");
            entity
                .Property(e => e.FsvIdtId)
                .HasComment("Tipo de documento.")
                .HasColumnName("fsv_idt_id");
            entity
                .Property(e => e.FsvIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("fsv_is_deleted");
            entity
                .Property(e => e.FsvOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("fsv_origin_dev_id");
            entity
                .Property(e => e.FsvPhone)
                .HasMaxLength(16)
                .HasComment("Telefone E.164.")
                .HasColumnName("fsv_phone");
            entity
                .Property(e => e.FsvPurpose)
                .HasMaxLength(12)
                .HasComment("Motivo do embarque.")
                .HasColumnName("fsv_purpose");
            entity
                .Property(e => e.FsvRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("fsv_row_version");
            entity
                .Property(e => e.FsvUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("fsv_updated_at");
            entity
                .Property(e => e.FsvUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("fsv_updated_by");

            entity
                .HasOne(d => d.FsvFisU)
                .WithMany(p => p.FishingVisitor)
                .HasForeignKey(d => d.FsvFisUid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_fishing_visitor_fis_uid");

            entity
                .HasOne(d => d.FsvIdt)
                .WithMany(p => p.FishingVisitor)
                .HasForeignKey(d => d.FsvIdtId)
                .HasConstraintName("fk_fishing_visitor_idt_id");

            entity
                .HasOne(d => d.FsvOriginDev)
                .WithMany(p => p.FishingVisitor)
                .HasForeignKey(d => d.FsvOriginDevId)
                .HasConstraintName("fk_fishing_visitor_origin_dev_id");
        });

        modelBuilder.Entity<IdDocumentType>(entity =>
        {
            entity.HasKey(e => e.IdtId).HasName("pk_id_document_type");

            entity.ToTable("id_document_type", "core", tb =>
                tb.HasComment(
                    "Tipos de documento de identificação — Tipos de documento de identificação (Bilhete de Identidade, Passaporte, Cartão de Residente, Cédula Marítima). Origem: tabela TYPEDOCS do SQLite."
                )
            );

            entity.HasIndex(e => e.IdtCode, "uq_id_document_type_code").IsUnique();

            entity
                .Property(e => e.IdtId)
                .HasComment("Identificador do tipo de documento.")
                .HasColumnName("idt_id");
            entity
                .Property(e => e.IdtCode)
                .HasMaxLength(10)
                .HasComment("Código curto (ex.: BI, PASS, CR, CM).")
                .HasColumnName("idt_code");
            entity
                .Property(e => e.IdtIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("idt_is_active");
            entity
                .Property(e => e.IdtName)
                .HasMaxLength(60)
                .HasComment("Designação do documento.")
                .HasColumnName("idt_name");
        });

        modelBuilder.Entity<InvoiceSeries>(entity =>
        {
            entity.HasKey(e => e.SerId).HasName("pk_invoice_series");

            entity.ToTable("invoice_series", "fss", tb =>
                tb.HasComment(
                    "Séries de faturação — Séries de numeração autorizadas pela AGT (serviço solicitarSerie), uma por tipo de documento, ano, estabelecimento e dispositivo — permite numeração offline sem colisões."
                )
            );

            entity.HasIndex(e => e.SerDevId, "ix_ser_dev_id");

            entity.HasIndex(e => e.SerCode, "uq_invoice_series_code").IsUnique();

            entity.Property(e => e.SerId).HasComment("Identificador.").HasColumnName("ser_id");
            entity
                .Property(e => e.SerAgtResponse)
                .HasComment("Resposta do serviço solicitarSerie.")
                .HasColumnType("jsonb")
                .HasColumnName("ser_agt_response");
            entity
                .Property(e => e.SerCode)
                .HasMaxLength(60)
                .HasComment("Código da série atribuído pela AGT (seriesCode).")
                .HasColumnName("ser_code");
            entity
                .Property(e => e.SerCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("ser_created_at");
            entity
                .Property(e => e.SerCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("ser_created_by");
            entity
                .Property(e => e.SerDevId)
                .HasComment("Dispositivo POS a que a série está atribuída (nulo = backoffice).")
                .HasColumnName("ser_dev_id");
            entity
                .Property(e => e.SerDocType)
                .HasMaxLength(2)
                .IsFixedLength()
                .HasComment("Tipo de documento AGT (FT, FR, NC, ND, RC, RG, ...).")
                .HasColumnName("ser_doc_type");
            entity
                .Property(e => e.SerEstablishmentNo)
                .HasMaxLength(20)
                .HasDefaultValueSql("'SEDE'::character varying")
                .HasComment("Estabelecimento (SEDE ou filial registada no Portal do Contribuinte).")
                .HasColumnName("ser_establishment_no");
            entity
                .Property(e => e.SerFirstNo)
                .HasDefaultValue(1)
                .HasComment("Primeiro número autorizado.")
                .HasColumnName("ser_first_no");
            entity
                .Property(e => e.SerIsContingency)
                .HasComment("Série de contingência (seriesContingencyIndicator = C).")
                .HasColumnName("ser_is_contingency");
            entity
                .Property(e => e.SerLastNo)
                .HasComment("Último número autorizado (authorizedQuantity).")
                .HasColumnName("ser_last_no");
            entity
                .Property(e => e.SerRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("ser_row_version");
            entity
                .Property(e => e.SerSeriesYear)
                .HasComment("Ano da série.")
                .HasColumnName("ser_series_year");
            entity
                .Property(e => e.SerStatus)
                .HasMaxLength(10)
                .HasDefaultValueSql("'REQUESTED'::character varying")
                .HasComment("Estado da série.")
                .HasColumnName("ser_status");
            entity
                .Property(e => e.SerUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("ser_updated_at");
            entity
                .Property(e => e.SerUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("ser_updated_by");

            entity
                .HasOne(d => d.SerDev)
                .WithMany(p => p.InvoiceSeries)
                .HasForeignKey(d => d.SerDevId)
                .HasConstraintName("fk_invoice_series_dev_id");
        });

        modelBuilder.Entity<IrtBracket>(entity =>
        {
            entity.HasKey(e => e.ItbId).HasName("pk_irt_bracket");

            entity.ToTable("irt_bracket", "ems", tb =>
                tb.HasComment(
                    "Tabela do IRT (Grupo A) — Escalões do Imposto sobre os Rendimentos do Trabalho, Grupo A — Código do IRT (Lei n.º 18/14) com as alterações da Lei n.º 28/20 e da Lei n.º 14/25 (OGE 2026). IRT = parcela fixa + (matéria coletável − excesso) × taxa."
                )
            );

            entity
                .HasIndex(
                    e => new { e.ItbValidFrom, e.ItbLowerAoa },
                    "uq_irt_bracket_valid_from_lower_aoa"
                )
                .IsUnique();

            entity.Property(e => e.ItbId).HasComment("Identificador.").HasColumnName("itb_id");
            entity
                .Property(e => e.ItbCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("itb_created_at");
            entity
                .Property(e => e.ItbCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("itb_created_by");
            entity
                .Property(e => e.ItbExcessOverAoa)
                .HasPrecision(18, 2)
                .HasComment("Valor sobre cujo excesso se aplica a taxa.")
                .HasColumnName("itb_excess_over_aoa");
            entity
                .Property(e => e.ItbFixedAoa)
                .HasPrecision(18, 2)
                .HasComment("Parcela fixa.")
                .HasColumnName("itb_fixed_aoa");
            entity
                .Property(e => e.ItbLowerAoa)
                .HasPrecision(18, 2)
                .HasComment("Limite inferior do escalão (exclusivo, exceto o 1.º).")
                .HasColumnName("itb_lower_aoa");
            entity
                .Property(e => e.ItbRatePct)
                .HasPrecision(7, 4)
                .HasComment("Taxa marginal.")
                .HasColumnName("itb_rate_pct");
            entity
                .Property(e => e.ItbRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("itb_row_version");
            entity
                .Property(e => e.ItbUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("itb_updated_at");
            entity
                .Property(e => e.ItbUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("itb_updated_by");
            entity
                .Property(e => e.ItbUpperAoa)
                .HasPrecision(18, 2)
                .HasComment("Limite superior do escalão (inclusivo; nulo = sem limite).")
                .HasColumnName("itb_upper_aoa");
            entity
                .Property(e => e.ItbValidFrom)
                .HasComment("Início de vigência da tabela.")
                .HasColumnName("itb_valid_from");
        });

        modelBuilder.Entity<KpiAlert>(entity =>
        {
            entity.HasKey(e => e.KalId).HasName("pk_kpi_alert");

            entity.ToTable("kpi_alert", "emd", tb =>
                tb.HasComment(
                    "Alerta de meta — Alerta gerado quando um indicador ultrapassa o limiar de aviso ou crítico da meta (UC-EMD-06, tarefa emd.alerts)."
                )
            );

            entity.HasIndex(e => e.KalKpiCode, "ix_kal_kpi_code");

            entity.HasIndex(e => e.KalKptId, "ix_kal_kpt_id");

            entity.HasIndex(e => e.KalVslId, "ix_kal_vsl_id");

            entity
                .HasIndex(
                    e => new
                    {
                        e.KalKptId,
                        e.KalPeriodStart,
                        e.KalLevel,
                    },
                    "uq_kpi_alert_kpt_id_period_start_level"
                )
                .IsUnique();

            entity
                .Property(e => e.KalAcknowledgedAt)
                .HasComment("Visto pela Direção.")
                .HasColumnName("kal_acknowledged_at");
            entity
                .Property(e => e.KalCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("kal_created_at");
            entity
                .Property(e => e.KalCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("kal_created_by");
            entity.Property(e => e.KalId).HasComment("Identificador.").HasColumnName("kal_id");
            entity
                .Property(e => e.KalKpiCode)
                .HasMaxLength(30)
                .HasComment("Indicador.")
                .HasColumnName("kal_kpi_code");
            entity.Property(e => e.KalKptId).HasComment("Meta.").HasColumnName("kal_kpt_id");
            entity
                .Property(e => e.KalLevel)
                .HasMaxLength(8)
                .HasComment("Nível.")
                .HasColumnName("kal_level");
            entity
                .Property(e => e.KalPeriodStart)
                .HasComment("Início do período avaliado.")
                .HasColumnName("kal_period_start");
            entity
                .Property(e => e.KalRaisedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC).")
                .HasColumnName("kal_raised_at");
            entity
                .Property(e => e.KalRowVersion)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("kal_row_version");
            entity
                .Property(e => e.KalUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("kal_updated_at");
            entity
                .Property(e => e.KalUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("kal_updated_by");
            entity
                .Property(e => e.KalValue)
                .HasPrecision(18, 4)
                .HasComment("Valor do indicador.")
                .HasColumnName("kal_value");
            entity
                .Property(e => e.KalVslId)
                .HasComment("Embarcação (se aplicável).")
                .HasColumnName("kal_vsl_id");

            entity
                .HasOne(d => d.KalKpiCodeNavigation)
                .WithMany()
                .HasForeignKey(d => d.KalKpiCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_kpi_alert_kpi_code");

            entity
                .HasOne(d => d.KalKpt)
                .WithMany(p => p.KpiAlert)
                .HasForeignKey(d => d.KalKptId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_kpi_alert_kpt_id");

            entity
                .HasOne(d => d.KalVsl)
                .WithMany()
                .HasForeignKey(d => d.KalVslId)
                .HasConstraintName("fk_kpi_alert_vsl_id");
        });

        modelBuilder.Entity<KpiDefinition>(entity =>
        {
            entity.HasKey(e => e.KpiCode).HasName("pk_kpi_definition");

            entity.ToTable("kpi_definition", "emd", tb =>
                tb.HasComment(
                    "Definição de indicadores — Catálogo de indicadores (KPI) com fórmula, unidade, perspetiva Balanced Scorecard e tipo (leading/lagging)."
                )
            );

            entity.HasIndex(e => e.KpiUomCode, "ix_kpi_uom_code");

            entity
                .Property(e => e.KpiCode)
                .HasMaxLength(30)
                .HasComment("Código do indicador (ex.: CPUE_KG_PER_DAY).")
                .HasColumnName("kpi_code");
            entity
                .Property(e => e.KpiCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("kpi_created_at");
            entity
                .Property(e => e.KpiCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("kpi_created_by");
            entity
                .Property(e => e.KpiDescription)
                .HasMaxLength(500)
                .HasComment("Descrição e interpretação.")
                .HasColumnName("kpi_description");
            entity
                .Property(e => e.KpiDirection)
                .HasMaxLength(6)
                .HasComment("Sentido desejável.")
                .HasColumnName("kpi_direction");
            entity
                .Property(e => e.KpiFormula)
                .HasMaxLength(500)
                .HasComment("Fórmula de cálculo (documental).")
                .HasColumnName("kpi_formula");
            entity
                .Property(e => e.KpiIndicatorType)
                .HasMaxLength(7)
                .HasComment("LEADING (antecipa resultados) ou LAGGING (mede resultados).")
                .HasColumnName("kpi_indicator_type");
            entity
                .Property(e => e.KpiIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("kpi_is_active");
            entity
                .Property(e => e.KpiName)
                .HasMaxLength(100)
                .HasComment("Designação.")
                .HasColumnName("kpi_name");
            entity
                .Property(e => e.KpiPerspective)
                .HasMaxLength(10)
                .HasComment("Perspetiva BSC.")
                .HasColumnName("kpi_perspective");
            entity
                .Property(e => e.KpiRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("kpi_row_version");
            entity
                .Property(e => e.KpiSourceView)
                .HasMaxLength(60)
                .HasComment("Vista/materialized view que calcula o indicador.")
                .HasColumnName("kpi_source_view");
            entity
                .Property(e => e.KpiUnitLabel)
                .HasMaxLength(20)
                .HasComment("Rótulo da unidade (ex.: kg/dia, %, Kz).")
                .HasColumnName("kpi_unit_label");
            entity
                .Property(e => e.KpiUomCode)
                .HasMaxLength(3)
                .HasComment("Unidade do valor.")
                .HasColumnName("kpi_uom_code");
            entity
                .Property(e => e.KpiUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("kpi_updated_at");
            entity
                .Property(e => e.KpiUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("kpi_updated_by");

            entity
                .HasOne(d => d.KpiUomCodeNavigation)
                .WithMany(p => p.KpiDefinition)
                .HasForeignKey(d => d.KpiUomCode)
                .HasConstraintName("fk_kpi_definition_uom_code");
        });

        modelBuilder.Entity<KpiSnapshot>(entity =>
        {
            entity.HasKey(e => e.KpsId).HasName("pk_kpi_snapshot");

            entity.ToTable("kpi_snapshot", "emd", tb =>
                tb.HasComment(
                    "Valores dos indicadores — Valores pré-calculados por dia/embarcação/espécie para garantir tempos de resposta < 20 s (EMD-RN-002)."
                )
            );

            entity.HasIndex(e => e.KpsFshId, "ix_kps_fsh_id");

            entity.HasIndex(e => e.KpsKpiCode, "ix_kps_kpi_code");

            entity.HasIndex(e => e.KpsVslId, "ix_kps_vsl_id");

            entity.Property(e => e.KpsId).HasComment("Identificador.").HasColumnName("kps_id");
            entity
                .Property(e => e.KpsComputedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora do cálculo.")
                .HasColumnName("kps_computed_at");
            entity
                .Property(e => e.KpsFshId)
                .HasComment("Espécie (nula = todas).")
                .HasColumnName("kps_fsh_id");
            entity
                .Property(e => e.KpsKpiCode)
                .HasMaxLength(30)
                .HasComment("Indicador.")
                .HasColumnName("kps_kpi_code");
            entity
                .Property(e => e.KpsSnapshotDate)
                .HasComment("Dia a que o valor respeita.")
                .HasColumnName("kps_snapshot_date");
            entity
                .Property(e => e.KpsValue)
                .HasPrecision(18, 4)
                .HasComment("Valor calculado.")
                .HasColumnName("kps_value");
            entity
                .Property(e => e.KpsVslId)
                .HasComment("Embarcação (nula = total).")
                .HasColumnName("kps_vsl_id");

            entity
                .HasOne(d => d.KpsFsh)
                .WithMany(p => p.KpiSnapshot)
                .HasForeignKey(d => d.KpsFshId)
                .HasConstraintName("fk_kpi_snapshot_fsh_id");

            entity
                .HasOne(d => d.KpsKpiCodeNavigation)
                .WithMany(p => p.KpiSnapshot)
                .HasForeignKey(d => d.KpsKpiCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_kpi_snapshot_kpi_code");

            entity
                .HasOne(d => d.KpsVsl)
                .WithMany(p => p.KpiSnapshot)
                .HasForeignKey(d => d.KpsVslId)
                .HasConstraintName("fk_kpi_snapshot_vsl_id");
        });

        modelBuilder.Entity<KpiTarget>(entity =>
        {
            entity.HasKey(e => e.KptId).HasName("pk_kpi_target");

            entity.ToTable("kpi_target", "emd", tb =>
                tb.HasComment(
                    "Metas dos indicadores — Metas e limiares de alerta por indicador, período e (opcionalmente) embarcação."
                )
            );

            entity.HasIndex(e => e.KptKpiCode, "ix_kpt_kpi_code");

            entity.HasIndex(e => e.KptVslId, "ix_kpt_vsl_id");

            entity.Property(e => e.KptId).HasComment("Identificador.").HasColumnName("kpt_id");
            entity
                .Property(e => e.KptCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("kpt_created_at");
            entity
                .Property(e => e.KptCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("kpt_created_by");
            entity
                .Property(e => e.KptCriticalValue)
                .HasPrecision(18, 4)
                .HasComment("Limiar crítico (vermelho) — gera notificação.")
                .HasColumnName("kpt_critical_value");
            entity
                .Property(e => e.KptKpiCode)
                .HasMaxLength(30)
                .HasComment("Indicador.")
                .HasColumnName("kpt_kpi_code");
            entity
                .Property(e => e.KptPeriodEnd)
                .HasComment("Fim do período.")
                .HasColumnName("kpt_period_end");
            entity
                .Property(e => e.KptPeriodStart)
                .HasComment("Início do período.")
                .HasColumnName("kpt_period_start");
            entity
                .Property(e => e.KptRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("kpt_row_version");
            entity
                .Property(e => e.KptTargetValue)
                .HasPrecision(18, 4)
                .HasComment("Valor-meta.")
                .HasColumnName("kpt_target_value");
            entity
                .Property(e => e.KptUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("kpt_updated_at");
            entity
                .Property(e => e.KptUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("kpt_updated_by");
            entity
                .Property(e => e.KptVslId)
                .HasComment("Embarcação (nula = empresa).")
                .HasColumnName("kpt_vsl_id");
            entity
                .Property(e => e.KptWarningValue)
                .HasPrecision(18, 4)
                .HasComment("Limiar de aviso (amarelo).")
                .HasColumnName("kpt_warning_value");

            entity
                .HasOne(d => d.KptKpiCodeNavigation)
                .WithMany(p => p.KpiTarget)
                .HasForeignKey(d => d.KptKpiCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_kpi_target_kpi_code");

            entity
                .HasOne(d => d.KptVsl)
                .WithMany(p => p.KpiTarget)
                .HasForeignKey(d => d.KptVslId)
                .HasConstraintName("fk_kpi_target_vsl_id");
        });

        modelBuilder.Entity<Landing>(entity =>
        {
            entity.HasKey(e => e.LndUid).HasName("pk_landing");

            entity.ToTable("landing", "fss", tb =>
                tb.HasComment(
                    "Desembarque — Lote desembarcado no cais. Pode existir sem pesca associada (venda direta, FSS-RF-002) e ser reconciliado depois."
                )
            );

            entity.HasIndex(e => e.LndFisUid, "ix_lnd_fis_uid");

            entity.HasIndex(e => e.LndOriginDevId, "ix_lnd_origin_dev_id");

            entity.HasIndex(e => e.LndPorId, "ix_lnd_por_id");

            entity.HasIndex(e => e.LndVslId, "ix_lnd_vsl_id");

            entity.HasIndex(e => e.LndCode, "uq_landing_code").IsUnique();

            entity
                .Property(e => e.LndUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador.")
                .HasColumnName("lnd_uid");
            entity
                .Property(e => e.LndCode)
                .HasMaxLength(20)
                .HasComment("Código legível (ex.: D-2026-0042).")
                .HasColumnName("lnd_code");
            entity
                .Property(e => e.LndCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("lnd_created_at");
            entity
                .Property(e => e.LndCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("lnd_created_by");
            entity
                .Property(e => e.LndFisUid)
                .HasComment("Pesca de origem (nula até à reconciliação).")
                .HasColumnName("lnd_fis_uid");
            entity
                .Property(e => e.LndIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("lnd_is_deleted");
            entity
                .Property(e => e.LndLandedAt)
                .HasComment("Data/hora do desembarque.")
                .HasColumnName("lnd_landed_at");
            entity
                .Property(e => e.LndOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("lnd_origin_dev_id");
            entity
                .Property(e => e.LndPorId)
                .HasComment("Local de desembarque.")
                .HasColumnName("lnd_por_id");
            entity
                .Property(e => e.LndRemarks)
                .HasMaxLength(300)
                .HasComment("Observações.")
                .HasColumnName("lnd_remarks");
            entity
                .Property(e => e.LndRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("lnd_row_version");
            entity
                .Property(e => e.LndUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("lnd_updated_at");
            entity
                .Property(e => e.LndUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("lnd_updated_by");
            entity.Property(e => e.LndVslId).HasComment("Embarcação.").HasColumnName("lnd_vsl_id");

            entity
                .HasOne(d => d.LndFisU)
                .WithMany(p => p.Landing)
                .HasForeignKey(d => d.LndFisUid)
                .HasConstraintName("fk_landing_fis_uid");

            entity
                .HasOne(d => d.LndOriginDev)
                .WithMany(p => p.Landing)
                .HasForeignKey(d => d.LndOriginDevId)
                .HasConstraintName("fk_landing_origin_dev_id");

            entity
                .HasOne(d => d.LndPor)
                .WithMany(p => p.Landing)
                .HasForeignKey(d => d.LndPorId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_landing_por_id");

            entity
                .HasOne(d => d.LndVsl)
                .WithMany(p => p.Landing)
                .HasForeignKey(d => d.LndVslId)
                .HasConstraintName("fk_landing_vsl_id");
        });

        modelBuilder.Entity<LandingItem>(entity =>
        {
            entity.HasKey(e => e.LniUid).HasName("pk_landing_item");

            entity.ToTable("landing_item", "fss", tb =>
                tb.HasComment(
                    "Itens do desembarque — Quantidades desembarcadas por produto (caixas e peso)."
                )
            );

            entity.HasIndex(e => e.LniLndUid, "ix_lni_lnd_uid");

            entity.HasIndex(e => e.LniOriginDevId, "ix_lni_origin_dev_id");

            entity.HasIndex(e => e.LniPrdId, "ix_lni_prd_id");

            entity
                .HasIndex(e => new { e.LniLndUid, e.LniPrdId }, "uq_landing_item_lnd_uid_prd_id")
                .IsUnique();

            entity
                .Property(e => e.LniUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador.")
                .HasColumnName("lni_uid");
            entity
                .Property(e => e.LniBoxes)
                .HasPrecision(7, 1)
                .HasComment("Caixas desembarcadas.")
                .HasColumnName("lni_boxes");
            entity
                .Property(e => e.LniCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("lni_created_at");
            entity
                .Property(e => e.LniCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("lni_created_by");
            entity
                .Property(e => e.LniFreshnessGrade)
                .HasMaxLength(5)
                .HasComment("Categoria de frescura (EXTRA, A, B).")
                .HasColumnName("lni_freshness_grade");
            entity
                .Property(e => e.LniIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("lni_is_deleted");
            entity
                .Property(e => e.LniLndUid)
                .HasComment("Desembarque.")
                .HasColumnName("lni_lnd_uid");
            entity
                .Property(e => e.LniOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("lni_origin_dev_id");
            entity.Property(e => e.LniPrdId).HasComment("Produto.").HasColumnName("lni_prd_id");
            entity
                .Property(e => e.LniRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("lni_row_version");
            entity
                .Property(e => e.LniUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("lni_updated_at");
            entity
                .Property(e => e.LniUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("lni_updated_by");
            entity
                .Property(e => e.LniWeightKg)
                .HasPrecision(10, 1)
                .HasComment("Peso total (kg), se pesado.")
                .HasColumnName("lni_weight_kg");

            entity
                .HasOne(d => d.LniLndU)
                .WithMany(p => p.LandingItem)
                .HasForeignKey(d => d.LniLndUid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_landing_item_lnd_uid");

            entity
                .HasOne(d => d.LniOriginDev)
                .WithMany(p => p.LandingItem)
                .HasForeignKey(d => d.LniOriginDevId)
                .HasConstraintName("fk_landing_item_origin_dev_id");

            entity
                .HasOne(d => d.LniPrd)
                .WithMany(p => p.LandingItem)
                .HasForeignKey(d => d.LniPrdId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_landing_item_prd_id");
        });

        modelBuilder.Entity<LotClosure>(entity =>
        {
            entity.HasKey(e => e.LclUid).HasName("pk_lot_closure");

            entity.ToTable("lot_closure", "fss", tb =>
                tb.HasComment(
                    "Fecho do lote — Fecho do lote desembarcado (UC-FSS-15); uma reabertura justificada marca o fecho como reaberto."
                )
            );

            entity.HasIndex(e => e.LclLndUid, "ix_lcl_lnd_uid");

            entity.HasIndex(e => e.LclOriginDevId, "ix_lcl_origin_dev_id");

            entity
                .Property(e => e.LclClosedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) do fecho.")
                .HasColumnName("lcl_closed_at");
            entity
                .Property(e => e.LclClosedBy)
                .HasComment("Utilizador que fechou.")
                .HasColumnName("lcl_closed_by");
            entity
                .Property(e => e.LclCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("lcl_created_at");
            entity
                .Property(e => e.LclCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("lcl_created_by");
            entity
                .Property(e => e.LclIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("lcl_is_deleted");
            entity.Property(e => e.LclLndUid).HasComment("Lote.").HasColumnName("lcl_lnd_uid");
            entity
                .Property(e => e.LclOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("lcl_origin_dev_id");
            entity
                .Property(e => e.LclReopenReason)
                .HasMaxLength(300)
                .HasComment("Motivo da reabertura.")
                .HasColumnName("lcl_reopen_reason");
            entity
                .Property(e => e.LclReopenedAt)
                .HasComment("Data/hora da reabertura.")
                .HasColumnName("lcl_reopened_at");
            entity
                .Property(e => e.LclRowVersion)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("lcl_row_version");
            entity
                .Property(e => e.LclUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador (UUID v7, pode nascer offline).")
                .HasColumnName("lcl_uid");
            entity
                .Property(e => e.LclUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("lcl_updated_at");
            entity
                .Property(e => e.LclUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("lcl_updated_by");

            entity
                .HasOne(d => d.LclLndU)
                .WithMany(p => p.LotClosure)
                .HasForeignKey(d => d.LclLndUid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_lot_closure_lnd_uid");

            entity
                .HasOne(d => d.LclOriginDev)
                .WithMany()
                .HasForeignKey(d => d.LclOriginDevId)
                .HasConstraintName("fk_lot_closure_origin_dev_id");
        });

        modelBuilder.Entity<LotClosureItem>(entity =>
        {
            entity.HasKey(e => e.LciUid).HasName("pk_lot_closure_item");

            entity.ToTable("lot_closure_item", "fss", tb =>
                tb.HasComment(
                    "Saída do lote (não venda) — Saídas do lote que não são vendas: quinhão em peixe, barcos de apoio pagos em peixe, perdas, doações e acertos (UC-FSS-15). Substitui STOCK_MOVEMENT; as vendas saem das linhas dos documentos."
                )
            );

            entity.HasIndex(e => e.LciLndUid, "ix_lci_lnd_uid");

            entity.HasIndex(e => e.LciPrdId, "ix_lci_prd_id");

            entity.HasIndex(e => e.LciEmpId, "ix_lci_emp_id");

            entity.HasIndex(e => e.LciFsbUid, "ix_lci_fsb_uid");

            entity.HasIndex(e => e.LciOriginDevId, "ix_lci_origin_dev_id");

            entity
                .Property(e => e.LciBoxes)
                .HasPrecision(7, 1)
                .HasComment("Caixas (negativas só em acertos).")
                .HasColumnName("lci_boxes");
            entity
                .Property(e => e.LciCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("lci_created_at");
            entity
                .Property(e => e.LciCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("lci_created_by");
            entity
                .Property(e => e.LciEmpId)
                .HasComment("Tripulante (quinhão em peixe).")
                .HasColumnName("lci_emp_id");
            entity
                .Property(e => e.LciFsbUid)
                .HasComment("Barco de apoio.")
                .HasColumnName("lci_fsb_uid");
            entity
                .Property(e => e.LciIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("lci_is_deleted");
            entity
                .Property(e => e.LciItemType)
                .HasMaxLength(15)
                .HasComment("Tipo de saída.")
                .HasColumnName("lci_item_type");
            entity.Property(e => e.LciLndUid).HasComment("Lote.").HasColumnName("lci_lnd_uid");
            entity
                .Property(e => e.LciOccurredAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC).")
                .HasColumnName("lci_occurred_at");
            entity
                .Property(e => e.LciOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("lci_origin_dev_id");
            entity.Property(e => e.LciPrdId).HasComment("Produto.").HasColumnName("lci_prd_id");
            entity
                .Property(e => e.LciReason)
                .HasMaxLength(200)
                .HasComment("Motivo.")
                .HasColumnName("lci_reason");
            entity
                .Property(e => e.LciRowVersion)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("lci_row_version");
            entity
                .Property(e => e.LciUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador (UUID v7, pode nascer offline).")
                .HasColumnName("lci_uid");
            entity
                .Property(e => e.LciUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("lci_updated_at");
            entity
                .Property(e => e.LciUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("lci_updated_by");
            entity
                .Property(e => e.LciWeightKg)
                .HasPrecision(10, 1)
                .HasComment("Peso em kg.")
                .HasColumnName("lci_weight_kg");

            entity
                .HasOne(d => d.LciLndU)
                .WithMany(p => p.LotClosureItem)
                .HasForeignKey(d => d.LciLndUid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_lot_closure_item_lnd_uid");

            entity
                .HasOne(d => d.LciPrd)
                .WithMany()
                .HasForeignKey(d => d.LciPrdId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_lot_closure_item_prd_id");

            entity
                .HasOne(d => d.LciEmp)
                .WithMany()
                .HasForeignKey(d => d.LciEmpId)
                .HasConstraintName("fk_lot_closure_item_emp_id");

            entity
                .HasOne(d => d.LciFsbU)
                .WithMany()
                .HasForeignKey(d => d.LciFsbUid)
                .HasConstraintName("fk_lot_closure_item_fsb_uid");

            entity
                .HasOne(d => d.LciOriginDev)
                .WithMany()
                .HasForeignKey(d => d.LciOriginDevId)
                .HasConstraintName("fk_lot_closure_item_origin_dev_id");
        });

        modelBuilder.Entity<LotReconciliation>(entity =>
        {
            entity.HasKey(e => e.LrcUid).HasName("pk_lot_reconciliation");

            entity.ToTable("lot_reconciliation", "fss", tb =>
                tb.HasComment(
                    "Reconciliação do lote — Reconciliação do lote com a pesca de origem (UC-FSS-10): desembarcado = vendido + quinhão + barcos de apoio + outras saídas."
                )
            );

            entity.HasIndex(e => e.LrcLndUid, "ix_lrc_lnd_uid");

            entity.HasIndex(e => e.LrcLndUid, "uq_lot_reconciliation_lnd_uid").IsUnique();

            entity.HasIndex(e => e.LrcFisUid, "ix_lrc_fis_uid");

            entity
                .Property(e => e.LrcAccountedBoxes)
                .HasPrecision(9, 1)
                .HasComment("Caixas justificadas (vendas, quinhão, apoio, outras saídas).")
                .HasColumnName("lrc_accounted_boxes");
            entity
                .Property(e => e.LrcCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("lrc_created_at");
            entity
                .Property(e => e.LrcCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("lrc_created_by");
            entity
                .Property(e => e.LrcDifferenceBoxes)
                .HasPrecision(9, 1)
                .HasComment("Diferença (desembarcado − justificado).")
                .HasColumnName("lrc_difference_boxes");
            entity
                .Property(e => e.LrcEstimatedKg)
                .HasPrecision(10, 1)
                .HasComment("Captura estimada a bordo (porões).")
                .HasColumnName("lrc_estimated_kg");
            entity
                .Property(e => e.LrcFisUid)
                .HasComment("Pesca de origem.")
                .HasColumnName("lrc_fis_uid");
            entity
                .Property(e => e.LrcLandedBoxes)
                .HasPrecision(9, 1)
                .HasComment("Caixas desembarcadas.")
                .HasColumnName("lrc_landed_boxes");
            entity.Property(e => e.LrcLndUid).HasComment("Lote.").HasColumnName("lrc_lnd_uid");
            entity
                .Property(e => e.LrcReconciledAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) da reconciliação.")
                .HasColumnName("lrc_reconciled_at");
            entity
                .Property(e => e.LrcReconciledBy)
                .HasComment("Utilizador (Financeiro).")
                .HasColumnName("lrc_reconciled_by");
            entity
                .Property(e => e.LrcRemarks)
                .HasMaxLength(500)
                .HasComment("Observações.")
                .HasColumnName("lrc_remarks");
            entity
                .Property(e => e.LrcRowVersion)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("lrc_row_version");
            entity
                .Property(e => e.LrcUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador (UUID v7, pode nascer offline).")
                .HasColumnName("lrc_uid");
            entity
                .Property(e => e.LrcUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("lrc_updated_at");
            entity
                .Property(e => e.LrcUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("lrc_updated_by");

            entity
                .HasOne(d => d.LrcLndU)
                .WithOne(p => p.LotReconciliation)
                .HasForeignKey<LotReconciliation>(d => d.LrcLndUid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_lot_reconciliation_lnd_uid");

            entity
                .HasOne(d => d.LrcFisU)
                .WithMany()
                .HasForeignKey(d => d.LrcFisUid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_lot_reconciliation_fis_uid");
        });

        modelBuilder.Entity<MvDailySales>(entity =>
        {
            entity.HasNoKey().ToView("mv_daily_sales", "emd");

            entity.Property(e => e.Buyers).HasColumnName("buyers");
            entity.Property(e => e.CreditNetAmount).HasColumnName("credit_net_amount");
            entity.Property(e => e.NetAmount).HasColumnName("net_amount");
            entity.Property(e => e.PrdId).HasColumnName("prd_id");
            entity.Property(e => e.Quantity).HasColumnName("quantity");
            entity.Property(e => e.SaleDate).HasColumnName("sale_date");
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.HasKey(e => e.NtfUid).HasName("pk_notification");

            entity.ToTable("notification", "plt", tb =>
                tb.HasComment(
                    "Notificações — Alertas e notificações enviados aos utilizadores (meteorologia, licenças, manutenções, dívidas, metas)."
                )
            );

            entity.HasIndex(e => e.NtfUsrId, "ix_ntf_usr_id");

            entity
                .Property(e => e.NtfUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador.")
                .HasColumnName("ntf_uid");
            entity
                .Property(e => e.NtfBody)
                .HasMaxLength(1000)
                .HasComment("Mensagem.")
                .HasColumnName("ntf_body");
            entity
                .Property(e => e.NtfChannel)
                .HasMaxLength(6)
                .HasComment("Canal.")
                .HasColumnName("ntf_channel");
            entity
                .Property(e => e.NtfCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("ntf_created_at");
            entity
                .Property(e => e.NtfCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("ntf_created_by");
            entity
                .Property(e => e.NtfEntityKey)
                .HasMaxLength(64)
                .HasComment("Chave relacionada.")
                .HasColumnName("ntf_entity_key");
            entity
                .Property(e => e.NtfEntityName)
                .HasMaxLength(60)
                .HasComment("Entidade relacionada.")
                .HasColumnName("ntf_entity_name");
            entity
                .Property(e => e.NtfNotificationType)
                .HasMaxLength(25)
                .HasComment("Tipo.")
                .HasColumnName("ntf_notification_type");
            entity.Property(e => e.NtfReadAt).HasComment("Leitura.").HasColumnName("ntf_read_at");
            entity
                .Property(e => e.NtfRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("ntf_row_version");
            entity.Property(e => e.NtfSentAt).HasComment("Envio.").HasColumnName("ntf_sent_at");
            entity
                .Property(e => e.NtfSeverity)
                .HasMaxLength(8)
                .HasDefaultValueSql("'INFO'::character varying")
                .HasComment("Gravidade.")
                .HasColumnName("ntf_severity");
            entity
                .Property(e => e.NtfStatus)
                .HasMaxLength(8)
                .HasDefaultValueSql("'QUEUED'::character varying")
                .HasComment("Estado.")
                .HasColumnName("ntf_status");
            entity
                .Property(e => e.NtfTitle)
                .HasMaxLength(120)
                .HasComment("Título.")
                .HasColumnName("ntf_title");
            entity
                .Property(e => e.NtfUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("ntf_updated_at");
            entity
                .Property(e => e.NtfUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("ntf_updated_by");
            entity
                .Property(e => e.NtfUsrId)
                .HasComment("Destinatário.")
                .HasColumnName("ntf_usr_id");

            entity
                .HasOne(d => d.NtfUsr)
                .WithMany(p => p.Notification)
                .HasForeignKey(d => d.NtfUsrId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_notification_usr_id");
        });

        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.HasKey(e => e.ObxId).HasName("pk_outbox_message");

            entity.ToTable("outbox_message", "plt", tb =>
                tb.HasComment(
                    "Mensagens de saída (outbox) — Eventos de integração gravados na mesma transação do negócio e publicados de forma assíncrona entre subsistemas (padrão Transactional Outbox)."
                )
            );

            entity
                .HasIndex(e => e.ObxOccurredAt, "ix_obx_pending")
                .HasFilter("(obx_processed_at IS NULL)");

            entity
                .Property(e => e.ObxId)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador do evento.")
                .HasColumnName("obx_id");
            entity
                .Property(e => e.ObxAttempts)
                .HasComment("Tentativas.")
                .HasColumnName("obx_attempts");
            entity
                .Property(e => e.ObxEventType)
                .HasMaxLength(80)
                .HasComment("Tipo de evento (ex.: fps.fishing.completed.v1).")
                .HasColumnName("obx_event_type");
            entity
                .Property(e => e.ObxLastError)
                .HasMaxLength(1000)
                .HasComment("Último erro.")
                .HasColumnName("obx_last_error");
            entity
                .Property(e => e.ObxOccurredAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora.")
                .HasColumnName("obx_occurred_at");
            entity
                .Property(e => e.ObxPayload)
                .HasComment("Conteúdo (formato CloudEvents 1.0).")
                .HasColumnType("jsonb")
                .HasColumnName("obx_payload");
            entity
                .Property(e => e.ObxProcessedAt)
                .HasComment("Publicação concluída.")
                .HasColumnName("obx_processed_at");
            entity
                .Property(e => e.ObxSourceModule)
                .HasMaxLength(4)
                .HasComment("Módulo emissor.")
                .HasColumnName("obx_source_module");
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.HasKey(e => e.PayUid).HasName("pk_payment");

            entity.ToTable("payment", "fss", tb =>
                tb.HasComment(
                    "Recebimentos — Pagamentos recebidos de compradores (numerário, TPA, transferência), ligados ao recibo/fatura-recibo emitido."
                )
            );

            entity.HasIndex(e => e.PayBkaId, "ix_pay_bka_id");

            entity.HasIndex(e => e.PayBuyUid, "ix_pay_buy_uid");

            entity.HasIndex(e => e.PayCssUid, "ix_pay_css_uid");

            entity.HasIndex(e => e.PayCurCode, "ix_pay_cur_code");

            entity.HasIndex(e => e.PayOriginDevId, "ix_pay_origin_dev_id");

            entity.HasIndex(e => e.PayPmtId, "ix_pay_pmt_id");

            entity.HasIndex(e => e.PayReceiptSdcUid, "ix_pay_receipt_sdc_uid");

            entity
                .Property(e => e.PayUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador.")
                .HasColumnName("pay_uid");
            entity
                .Property(e => e.PayAmount)
                .HasPrecision(18, 2)
                .HasComment("Montante recebido.")
                .HasColumnName("pay_amount");
            entity
                .Property(e => e.PayBkaId)
                .HasComment("Conta da Hortomar onde o valor entra.")
                .HasColumnName("pay_bka_id");
            entity.Property(e => e.PayBuyUid).HasComment("Comprador.").HasColumnName("pay_buy_uid");
            entity
                .Property(e => e.PayCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("pay_created_at");
            entity
                .Property(e => e.PayCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("pay_created_by");
            entity
                .Property(e => e.PayCssUid)
                .HasComment("Sessão de caixa (pagamentos no POS).")
                .HasColumnName("pay_css_uid");
            entity
                .Property(e => e.PayCurCode)
                .HasMaxLength(3)
                .HasDefaultValueSql("'AOA'::bpchar")
                .IsFixedLength()
                .HasComment("Moeda.")
                .HasColumnName("pay_cur_code");
            entity
                .Property(e => e.PayIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("pay_is_deleted");
            entity
                .Property(e => e.PayOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("pay_origin_dev_id");
            entity
                .Property(e => e.PayPaidAt)
                .HasComment("Data/hora do pagamento.")
                .HasColumnName("pay_paid_at");
            entity
                .Property(e => e.PayPmtId)
                .HasComment("Meio de pagamento.")
                .HasColumnName("pay_pmt_id");
            entity
                .Property(e => e.PayReceiptSdcUid)
                .HasComment("Documento de quitação (FR ou RC).")
                .HasColumnName("pay_receipt_sdc_uid");
            entity
                .Property(e => e.PayRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("pay_row_version");
            entity
                .Property(e => e.PayStatus)
                .HasMaxLength(10)
                .HasDefaultValueSql("'CONFIRMED'::character varying")
                .HasComment("Estado.")
                .HasColumnName("pay_status");
            entity
                .Property(e => e.PayTransactionRef)
                .HasMaxLength(60)
                .HasComment("Referência da transação TPA/transferência.")
                .HasColumnName("pay_transaction_ref");
            entity
                .Property(e => e.PayUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("pay_updated_at");
            entity
                .Property(e => e.PayUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("pay_updated_by");

            entity
                .HasOne(d => d.PayBka)
                .WithMany(p => p.Payment)
                .HasForeignKey(d => d.PayBkaId)
                .HasConstraintName("fk_payment_bka_id");

            entity
                .HasOne(d => d.PayBuyU)
                .WithMany(p => p.Payment)
                .HasForeignKey(d => d.PayBuyUid)
                .HasConstraintName("fk_payment_buy_uid");

            entity
                .HasOne(d => d.PayCssU)
                .WithMany(p => p.Payment)
                .HasForeignKey(d => d.PayCssUid)
                .HasConstraintName("fk_payment_css_uid");

            entity
                .HasOne(d => d.PayCurCodeNavigation)
                .WithMany(p => p.Payment)
                .HasForeignKey(d => d.PayCurCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_payment_cur_code");

            entity
                .HasOne(d => d.PayOriginDev)
                .WithMany(p => p.Payment)
                .HasForeignKey(d => d.PayOriginDevId)
                .HasConstraintName("fk_payment_origin_dev_id");

            entity
                .HasOne(d => d.PayPmt)
                .WithMany(p => p.Payment)
                .HasForeignKey(d => d.PayPmtId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_payment_pmt_id");

            entity
                .HasOne(d => d.PayReceiptSdcU)
                .WithMany(p => p.Payment)
                .HasForeignKey(d => d.PayReceiptSdcUid)
                .HasConstraintName("fk_payment_receipt_sdc_uid");
        });

        modelBuilder.Entity<PaymentAllocation>(entity =>
        {
            entity.HasKey(e => e.PalUid).HasName("pk_payment_allocation");

            entity.ToTable("payment_allocation", "fss", tb =>
                tb.HasComment(
                    "Imputação de recebimentos — Imputação de cada recebimento às faturas em dívida (conta corrente do comprador)."
                )
            );

            entity.HasIndex(e => e.PalOriginDevId, "ix_pal_origin_dev_id");

            entity.HasIndex(e => e.PalPayUid, "ix_pal_pay_uid");

            entity.HasIndex(e => e.PalSdcUid, "ix_pal_sdc_uid");

            entity
                .HasIndex(
                    e => new { e.PalPayUid, e.PalSdcUid },
                    "uq_payment_allocation_pay_uid_sdc_uid"
                )
                .IsUnique();

            entity
                .Property(e => e.PalUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador.")
                .HasColumnName("pal_uid");
            entity
                .Property(e => e.PalAmount)
                .HasPrecision(18, 2)
                .HasComment("Montante imputado.")
                .HasColumnName("pal_amount");
            entity
                .Property(e => e.PalCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("pal_created_at");
            entity
                .Property(e => e.PalCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("pal_created_by");
            entity
                .Property(e => e.PalIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("pal_is_deleted");
            entity
                .Property(e => e.PalOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("pal_origin_dev_id");
            entity
                .Property(e => e.PalPayUid)
                .HasComment("Recebimento.")
                .HasColumnName("pal_pay_uid");
            entity
                .Property(e => e.PalRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("pal_row_version");
            entity
                .Property(e => e.PalSdcUid)
                .HasComment("Fatura liquidada.")
                .HasColumnName("pal_sdc_uid");
            entity
                .Property(e => e.PalUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("pal_updated_at");
            entity
                .Property(e => e.PalUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("pal_updated_by");

            entity
                .HasOne(d => d.PalOriginDev)
                .WithMany(p => p.PaymentAllocation)
                .HasForeignKey(d => d.PalOriginDevId)
                .HasConstraintName("fk_payment_allocation_origin_dev_id");

            entity
                .HasOne(d => d.PalPayU)
                .WithMany(p => p.PaymentAllocation)
                .HasForeignKey(d => d.PalPayUid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_payment_allocation_pay_uid");

            entity
                .HasOne(d => d.PalSdcU)
                .WithMany(p => p.PaymentAllocation)
                .HasForeignKey(d => d.PalSdcUid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_payment_allocation_sdc_uid");
        });

        modelBuilder.Entity<PaymentMethod>(entity =>
        {
            entity.HasKey(e => e.PmtId).HasName("pk_payment_method");

            entity.ToTable("payment_method", "fss", tb =>
                tb.HasComment(
                    "Meios de pagamento — Meios de pagamento (numerário, cartão Multicaixa/TPA, transferência, referência). Origem: PAYMENT_TYPE do SQLite."
                )
            );

            entity.HasIndex(e => e.PmtCode, "uq_payment_method_code").IsUnique();

            entity.Property(e => e.PmtId).HasComment("Identificador.").HasColumnName("pmt_id");
            entity
                .Property(e => e.PmtCode)
                .HasMaxLength(2)
                .HasComment(
                    "Código SAF-T PaymentMechanism (ex.: NU numerário, CD cartão de débito, TB transferência)."
                )
                .HasColumnName("pmt_code");
            entity
                .Property(e => e.PmtIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("pmt_is_active");
            entity
                .Property(e => e.PmtIsCash)
                .HasComment("Afeta o saldo físico de caixa.")
                .HasColumnName("pmt_is_cash");
            entity
                .Property(e => e.PmtName)
                .HasMaxLength(50)
                .HasComment("Designação.")
                .HasColumnName("pmt_name");
            entity
                .Property(e => e.PmtRequiresReference)
                .HasComment("Exige referência da transação (ex.: talão TPA).")
                .HasColumnName("pmt_requires_reference");
        });

        modelBuilder.Entity<PayrollAdvanceDeduction>(entity =>
        {
            entity.HasKey(e => e.PadId).HasName("pk_payroll_advance_deduction");

            entity.ToTable("payroll_advance_deduction", "ems", tb =>
                tb.HasComment(
                    "Desconto de adiantamento — Desconto de um adiantamento (vale) numa linha do processamento de remunerações (parte do processamento, UC-EMS-07)."
                )
            );

            entity.HasIndex(e => e.PadPyiId, "ix_pad_pyi_id");

            entity.HasIndex(e => e.PadEadUid, "ix_pad_ead_uid");

            entity.HasIndex(e => e.PadEadUid, "uq_payroll_advance_deduction_ead_uid").IsUnique();

            entity
                .Property(e => e.PadAmount)
                .HasPrecision(18, 2)
                .HasComment("Valor descontado.")
                .HasColumnName("pad_amount");
            entity
                .Property(e => e.PadCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("pad_created_at");
            entity
                .Property(e => e.PadCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("pad_created_by");
            entity
                .Property(e => e.PadEadUid)
                .HasComment("Adiantamento descontado.")
                .HasColumnName("pad_ead_uid");
            entity.Property(e => e.PadId).HasComment("Identificador.").HasColumnName("pad_id");
            entity
                .Property(e => e.PadPyiId)
                .HasComment("Linha do processamento.")
                .HasColumnName("pad_pyi_id");
            entity
                .Property(e => e.PadRowVersion)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("pad_row_version");
            entity
                .Property(e => e.PadUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("pad_updated_at");
            entity
                .Property(e => e.PadUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("pad_updated_by");

            entity
                .HasOne(d => d.PadPyi)
                .WithMany(p => p.PayrollAdvanceDeduction)
                .HasForeignKey(d => d.PadPyiId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_payroll_advance_deduction_pyi_id");

            entity
                .HasOne(d => d.PadEadU)
                .WithOne(p => p.PayrollAdvanceDeduction)
                .HasForeignKey<PayrollAdvanceDeduction>(d => d.PadEadUid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_payroll_advance_deduction_ead_uid");
        });

        modelBuilder.Entity<PayrollItem>(entity =>
        {
            entity.HasKey(e => e.PyiId).HasName("pk_payroll_item");

            entity.ToTable("payroll_item", "ems", tb =>
                tb.HasComment(
                    "Itens de remuneração — Remuneração de cada empregado num processamento (bruto, descontos INSS/IRT, adiantamentos, líquido)."
                )
            );

            entity.HasIndex(e => e.PyiEmpId, "ix_pyi_emp_id");

            entity.HasIndex(e => e.PyiExpUid, "ix_pyi_exp_uid");

            entity.HasIndex(e => e.PyiPyrId, "ix_pyi_pyr_id");

            entity
                .HasIndex(e => new { e.PyiPyrId, e.PyiEmpId }, "uq_payroll_item_pyr_id_emp_id")
                .IsUnique();

            entity.Property(e => e.PyiId).HasComment("Identificador.").HasColumnName("pyi_id");
            entity
                .Property(e => e.PyiBasis)
                .HasPrecision(18, 2)
                .HasComment("Base de cálculo (salário base ou pontos de quinhão).")
                .HasColumnName("pyi_basis");
            entity
                .Property(e => e.PyiCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("pyi_created_at");
            entity
                .Property(e => e.PyiCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("pyi_created_by");
            entity.Property(e => e.PyiEmpId).HasComment("Empregado.").HasColumnName("pyi_emp_id");
            entity
                .Property(e => e.PyiExpUid)
                .HasComment("Despesa gerada para pagamento.")
                .HasColumnName("pyi_exp_uid");
            entity
                .Property(e => e.PyiGrossAmount)
                .HasPrecision(18, 2)
                .HasComment("Remuneração bruta.")
                .HasColumnName("pyi_gross_amount");
            entity
                .Property(e => e.PyiInssEmployee)
                .HasPrecision(18, 2)
                .HasComment("Contribuição INSS do trabalhador.")
                .HasColumnName("pyi_inss_employee");
            entity
                .Property(e => e.PyiInssEmployer)
                .HasPrecision(18, 2)
                .HasComment("Contribuição INSS da entidade empregadora (custo).")
                .HasColumnName("pyi_inss_employer");
            entity
                .Property(e => e.PyiIrtAmount)
                .HasPrecision(18, 2)
                .HasComment("Imposto sobre os Rendimentos do Trabalho retido.")
                .HasColumnName("pyi_irt_amount");
            entity
                .Property(e => e.PyiNetAmount)
                .HasPrecision(18, 2)
                .HasComment("Valor líquido a pagar.")
                .HasColumnName("pyi_net_amount");
            entity
                .Property(e => e.PyiPyrId)
                .HasComment("Processamento.")
                .HasColumnName("pyi_pyr_id");
            entity
                .Property(e => e.PyiRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("pyi_row_version");
            entity
                .Property(e => e.PyiTaxableAmount)
                .HasPrecision(18, 2)
                .HasComment("Matéria coletável do IRT (bruto − INSS do trabalhador).")
                .HasColumnName("pyi_taxable_amount");
            entity
                .Property(e => e.PyiUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("pyi_updated_at");
            entity
                .Property(e => e.PyiUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("pyi_updated_by");

            entity
                .HasOne(d => d.PyiEmp)
                .WithMany(p => p.PayrollItem)
                .HasForeignKey(d => d.PyiEmpId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_payroll_item_emp_id");

            entity
                .HasOne(d => d.PyiExpU)
                .WithMany(p => p.PayrollItem)
                .HasForeignKey(d => d.PyiExpUid)
                .HasConstraintName("fk_payroll_item_exp_uid");

            entity
                .HasOne(d => d.PyiPyr)
                .WithMany(p => p.PayrollItem)
                .HasForeignKey(d => d.PyiPyrId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_payroll_item_pyr_id");
        });

        modelBuilder.Entity<PayrollRun>(entity =>
        {
            entity.HasKey(e => e.PyrId).HasName("pk_payroll_run");

            entity.ToTable("payroll_run", "ems", tb =>
                tb.HasComment(
                    "Processamento de remunerações — Processamento de salários mensais ou de quinhões por pesca (remuneração à parte)."
                )
            );

            entity.HasIndex(e => e.PyrApprovedBy, "ix_pyr_approved_by");

            entity.HasIndex(e => e.PyrFisUid, "ix_pyr_fis_uid");

            entity.Property(e => e.PyrId).HasComment("Identificador.").HasColumnName("pyr_id");
            entity
                .Property(e => e.PyrApprovedAt)
                .HasComment("Quando foi aprovado.")
                .HasColumnName("pyr_approved_at");
            entity
                .Property(e => e.PyrApprovedBy)
                .HasComment("Aprovado por.")
                .HasColumnName("pyr_approved_by");
            entity
                .Property(e => e.PyrCommonCostsAoa)
                .HasPrecision(18, 2)
                .HasComment("Custos comuns da viagem usados no cálculo (CATCH_SHARE).")
                .HasColumnName("pyr_common_costs_aoa");
            entity
                .Property(e => e.PyrCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("pyr_created_at");
            entity
                .Property(e => e.PyrCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("pyr_created_by");
            entity
                .Property(e => e.PyrCrewPercent)
                .HasPrecision(7, 4)
                .HasComment(
                    "Percentagem da tripulação usada (EMS_CREW_SHARE_PERCENT no momento do cálculo)."
                )
                .HasColumnName("pyr_crew_percent");
            entity
                .Property(e => e.PyrFisUid)
                .HasComment("Pesca (processamentos CATCH_SHARE).")
                .HasColumnName("pyr_fis_uid");
            entity
                .Property(e => e.PyrNetRevenueAoa)
                .HasPrecision(18, 2)
                .HasComment("Receita líquida da pesca usada no cálculo (CATCH_SHARE).")
                .HasColumnName("pyr_net_revenue_aoa");
            entity
                .Property(e => e.PyrPeriodEnd)
                .HasComment("Fim do período.")
                .HasColumnName("pyr_period_end");
            entity
                .Property(e => e.PyrPeriodStart)
                .HasComment("Início do período.")
                .HasColumnName("pyr_period_start");
            entity
                .Property(e => e.PyrRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("pyr_row_version");
            entity
                .Property(e => e.PyrRunType)
                .HasMaxLength(15)
                .HasComment("Tipo de processamento.")
                .HasColumnName("pyr_run_type");
            entity
                .Property(e => e.PyrSharePoolAmount)
                .HasPrecision(18, 2)
                .HasComment("Montante a repartir pela tripulação (CATCH_SHARE).")
                .HasColumnName("pyr_share_pool_amount");
            entity
                .Property(e => e.PyrStatus)
                .HasMaxLength(10)
                .HasDefaultValueSql("'DRAFT'::character varying")
                .HasComment("Estado.")
                .HasColumnName("pyr_status");
            entity
                .Property(e => e.PyrTotalEmployerInss)
                .HasPrecision(18, 2)
                .HasComment("Total do INSS da entidade empregadora (custo).")
                .HasColumnName("pyr_total_employer_inss");
            entity
                .Property(e => e.PyrTotalGross)
                .HasPrecision(18, 2)
                .HasComment("Total bruto.")
                .HasColumnName("pyr_total_gross");
            entity
                .Property(e => e.PyrTotalNet)
                .HasPrecision(18, 2)
                .HasComment("Total líquido.")
                .HasColumnName("pyr_total_net");
            entity
                .Property(e => e.PyrUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("pyr_updated_at");
            entity
                .Property(e => e.PyrUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("pyr_updated_by");

            entity
                .HasOne(d => d.PyrApprovedByNavigation)
                .WithMany(p => p.PayrollRun)
                .HasForeignKey(d => d.PyrApprovedBy)
                .HasConstraintName("fk_payroll_run_approved_by");

            entity
                .HasOne(d => d.PyrFisU)
                .WithMany(p => p.PayrollRun)
                .HasForeignKey(d => d.PyrFisUid)
                .HasConstraintName("fk_payroll_run_fis_uid");
        });

        modelBuilder.Entity<Port>(entity =>
        {
            entity.HasKey(e => e.PorId).HasName("pk_port");

            entity.ToTable("port", "core", tb =>
                tb.HasComment(
                    "Portos — Portos e locais de desembarque usados pelas operações da Hortomar."
                )
            );

            entity.HasIndex(e => e.PorCtrCode, "ix_por_ctr_code");

            entity.HasIndex(e => e.PorPtyId, "ix_por_pty_id");

            entity.HasIndex(e => e.PorSubCode, "ix_por_sub_code");

            entity.HasIndex(e => e.PorUnlocode, "uq_port_unlocode").IsUnique();

            entity
                .Property(e => e.PorId)
                .HasComment("Identificador do porto.")
                .HasColumnName("por_id");
            entity
                .Property(e => e.PorCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("por_created_at");
            entity
                .Property(e => e.PorCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("por_created_by");
            entity
                .Property(e => e.PorCtrCode)
                .HasMaxLength(3)
                .HasDefaultValueSql("'AGO'::bpchar")
                .IsFixedLength()
                .HasComment("País do porto.")
                .HasColumnName("por_ctr_code");
            entity
                .Property(e => e.PorIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("por_is_active");
            entity
                .Property(e => e.PorLatitude)
                .HasPrecision(9, 6)
                .HasComment("Latitude WGS84 em graus decimais (ISO 6709).")
                .HasColumnName("por_latitude");
            entity
                .Property(e => e.PorLongitude)
                .HasPrecision(9, 6)
                .HasComment("Longitude WGS84 em graus decimais.")
                .HasColumnName("por_longitude");
            entity
                .Property(e => e.PorName)
                .HasMaxLength(100)
                .HasComment("Nome do porto/local.")
                .HasColumnName("por_name");
            entity
                .Property(e => e.PorPtyId)
                .HasComment("Tipo de porto.")
                .HasColumnName("por_pty_id");
            entity
                .Property(e => e.PorRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("por_row_version");
            entity
                .Property(e => e.PorSubCode)
                .HasMaxLength(6)
                .HasComment("Província.")
                .HasColumnName("por_sub_code");
            entity
                .Property(e => e.PorTideStationRef)
                .HasMaxLength(50)
                .HasComment("Referência da estação/local usado para tábua de marés.")
                .HasColumnName("por_tide_station_ref");
            entity
                .Property(e => e.PorUnlocode)
                .HasMaxLength(5)
                .IsFixedLength()
                .HasComment(
                    "Código UN/LOCODE (2 letras do país + 3 do local, ex.: AOLAD Luanda). Nulo para desembarcadouros sem código."
                )
                .HasColumnName("por_unlocode");
            entity
                .Property(e => e.PorUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("por_updated_at");
            entity
                .Property(e => e.PorUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("por_updated_by");

            entity
                .HasOne(d => d.PorCtrCodeNavigation)
                .WithMany(p => p.Port)
                .HasForeignKey(d => d.PorCtrCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_port_ctr_code");

            entity
                .HasOne(d => d.PorPty)
                .WithMany(p => p.Port)
                .HasForeignKey(d => d.PorPtyId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_port_pty_id");

            entity
                .HasOne(d => d.PorSubCodeNavigation)
                .WithMany(p => p.Port)
                .HasForeignKey(d => d.PorSubCode)
                .HasConstraintName("fk_port_sub_code");
        });

        modelBuilder.Entity<PortType>(entity =>
        {
            entity.HasKey(e => e.PtyId).HasName("pk_port_type");

            entity.ToTable("port_type", "core", tb =>
                tb.HasComment(
                    "Tipos de porto — Tipos de porto (porto comercial, porto de pesca, cais/desembarcadouro, marina). Prefixo corrigido de PRT para PTY."
                )
            );

            entity
                .Property(e => e.PtyId)
                .HasComment("Identificador do tipo de porto.")
                .HasColumnName("pty_id");
            entity
                .Property(e => e.PtyIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("pty_is_active");
            entity
                .Property(e => e.PtyName)
                .HasMaxLength(50)
                .HasComment("Designação do tipo de porto.")
                .HasColumnName("pty_name");
            entity
                .Property(e => e.PtyUnlocodeFunction)
                .HasMaxLength(8)
                .HasComment("Classificador de função UN/LOCODE correspondente (ex.: '1' porto).")
                .HasColumnName("pty_unlocode_function");
        });

        modelBuilder.Entity<PrintRecord>(entity =>
        {
            entity.HasKey(e => e.PrrUid).HasName("pk_print_record");

            entity.ToTable("print_record", "fss", tb =>
                tb.HasComment(
                    "Impressão do documento — Cada impressão do talão ou do PDF (UC-FSS-14); a partir da segunda é uma 2.ª via."
                )
            );

            entity.HasIndex(e => e.PrrSdcUid, "ix_prr_sdc_uid");

            entity.HasIndex(e => e.PrrOriginDevId, "ix_prr_origin_dev_id");

            entity
                .Property(e => e.PrrChannel)
                .HasMaxLength(10)
                .HasComment("Canal: POS ou WEB.")
                .HasColumnName("prr_channel");
            entity
                .Property(e => e.PrrCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("prr_created_at");
            entity
                .Property(e => e.PrrCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("prr_created_by");
            entity
                .Property(e => e.PrrIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("prr_is_deleted");
            entity
                .Property(e => e.PrrOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("prr_origin_dev_id");
            entity
                .Property(e => e.PrrPrintedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC).")
                .HasColumnName("prr_printed_at");
            entity
                .Property(e => e.PrrPrintedBy)
                .HasComment("Utilizador.")
                .HasColumnName("prr_printed_by");
            entity
                .Property(e => e.PrrRowVersion)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("prr_row_version");
            entity.Property(e => e.PrrSdcUid).HasComment("Documento.").HasColumnName("prr_sdc_uid");
            entity
                .Property(e => e.PrrUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador (UUID v7, pode nascer offline).")
                .HasColumnName("prr_uid");
            entity
                .Property(e => e.PrrUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("prr_updated_at");
            entity
                .Property(e => e.PrrUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("prr_updated_by");

            entity
                .HasOne(d => d.PrrSdcU)
                .WithMany(p => p.PrintRecord)
                .HasForeignKey(d => d.PrrSdcUid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_print_record_sdc_uid");

            entity
                .HasOne(d => d.PrrOriginDev)
                .WithMany()
                .HasForeignKey(d => d.PrrOriginDevId)
                .HasConstraintName("fk_print_record_origin_dev_id");
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(e => e.PrdId).HasName("pk_product");

            entity.ToTable("product", "fss", tb =>
                tb.HasComment(
                    "Produtos — Artigos vendáveis (espécie × apresentação × unidade de venda, normalmente a caixa). Origem: PRODUCT do SQLite."
                )
            );

            entity.HasIndex(e => e.PrdFshId, "ix_prd_fsh_id");

            entity.HasIndex(e => e.PrdPhotoAttUid, "ix_prd_photo_att_uid");

            entity.HasIndex(e => e.PrdTxeCode, "ix_prd_txe_code");

            entity.HasIndex(e => e.PrdTxrId, "ix_prd_txr_id");

            entity.HasIndex(e => e.PrdUomCode, "ix_prd_uom_code");

            entity.HasIndex(e => e.PrdCode, "uq_product_code").IsUnique();

            entity.Property(e => e.PrdId).HasComment("Identificador.").HasColumnName("prd_id");
            entity
                .Property(e => e.PrdCode)
                .HasMaxLength(30)
                .HasComment("Código do produto (productCode na fatura eletrónica).")
                .HasColumnName("prd_code");
            entity
                .Property(e => e.PrdCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("prd_created_at");
            entity
                .Property(e => e.PrdCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("prd_created_by");
            entity.Property(e => e.PrdFshId).HasComment("Espécie.").HasColumnName("prd_fsh_id");
            entity
                .Property(e => e.PrdIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("prd_is_active");
            entity
                .Property(e => e.PrdIsscfcCode)
                .HasMaxLength(15)
                .HasComment("Código ISSCFC (opcional, estatística).")
                .HasColumnName("prd_isscfc_code");
            entity
                .Property(e => e.PrdName)
                .HasMaxLength(100)
                .HasComment("Descrição do produto (productDescription).")
                .HasColumnName("prd_name");
            entity
                .Property(e => e.PrdNominalWeightKg)
                .HasPrecision(6, 2)
                .HasComment("Peso nominal por unidade de venda (ex.: caixa de 25 kg).")
                .HasColumnName("prd_nominal_weight_kg");
            entity
                .Property(e => e.PrdPhotoAttUid)
                .HasComment("Fotografia do produto (botões do POS).")
                .HasColumnName("prd_photo_att_uid");
            entity
                .Property(e => e.PrdPresentation)
                .HasMaxLength(15)
                .HasDefaultValueSql("'FRESH_WHOLE'::character varying")
                .HasComment("Apresentação.")
                .HasColumnName("prd_presentation");
            entity
                .Property(e => e.PrdRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("prd_row_version");
            entity
                .Property(e => e.PrdTxeCode)
                .HasMaxLength(5)
                .HasComment("Motivo de isenção por defeito (se isento).")
                .HasColumnName("prd_txe_code");
            entity
                .Property(e => e.PrdTxrId)
                .HasComment("Taxa de imposto por defeito.")
                .HasColumnName("prd_txr_id");
            entity
                .Property(e => e.PrdUomCode)
                .HasMaxLength(3)
                .HasDefaultValueSql("'BX'::character varying")
                .HasComment("Unidade de venda (BX caixa, KGM quilograma).")
                .HasColumnName("prd_uom_code");
            entity
                .Property(e => e.PrdUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("prd_updated_at");
            entity
                .Property(e => e.PrdUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("prd_updated_by");

            entity
                .HasOne(d => d.PrdFsh)
                .WithMany(p => p.Product)
                .HasForeignKey(d => d.PrdFshId)
                .HasConstraintName("fk_product_fsh_id");

            entity
                .HasOne(d => d.PrdPhotoAttU)
                .WithMany(p => p.Product)
                .HasForeignKey(d => d.PrdPhotoAttUid)
                .HasConstraintName("fk_product_photo_att_uid");

            entity
                .HasOne(d => d.PrdTxeCodeNavigation)
                .WithMany(p => p.Product)
                .HasForeignKey(d => d.PrdTxeCode)
                .HasConstraintName("fk_product_txe_code");

            entity
                .HasOne(d => d.PrdTxr)
                .WithMany(p => p.Product)
                .HasForeignKey(d => d.PrdTxrId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_product_txr_id");

            entity
                .HasOne(d => d.PrdUomCodeNavigation)
                .WithMany(p => p.Product)
                .HasForeignKey(d => d.PrdUomCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_product_uom_code");
        });

        modelBuilder.Entity<ProductPrice>(entity =>
        {
            entity.HasKey(e => e.PrcUid).HasName("pk_product_price");

            entity.ToTable("product_price", "fss", tb =>
                tb.HasComment(
                    "Preços — Preço de venda por produto e período (normalmente fixado por dia/desembarque pela direção), com preço mínimo."
                )
            );

            entity.HasIndex(e => e.PrcCurCode, "ix_prc_cur_code");

            entity.HasIndex(e => e.PrcLndUid, "ix_prc_lnd_uid");

            entity.HasIndex(e => e.PrcOriginDevId, "ix_prc_origin_dev_id");

            entity.HasIndex(e => e.PrcPrdId, "ix_prc_prd_id");

            entity
                .Property(e => e.PrcUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador.")
                .HasColumnName("prc_uid");
            entity
                .Property(e => e.PrcCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("prc_created_at");
            entity
                .Property(e => e.PrcCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("prc_created_by");
            entity
                .Property(e => e.PrcCurCode)
                .HasMaxLength(3)
                .HasDefaultValueSql("'AOA'::bpchar")
                .IsFixedLength()
                .HasComment("Moeda.")
                .HasColumnName("prc_cur_code");
            entity
                .Property(e => e.PrcIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("prc_is_deleted");
            entity
                .Property(e => e.PrcLndUid)
                .HasComment("Desembarque específico a que o preço se aplica (opcional).")
                .HasColumnName("prc_lnd_uid");
            entity
                .Property(e => e.PrcMinUnitPrice)
                .HasPrecision(18, 2)
                .HasComment("Preço mínimo permitido sem autorização de supervisor.")
                .HasColumnName("prc_min_unit_price");
            entity
                .Property(e => e.PrcOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("prc_origin_dev_id");
            entity.Property(e => e.PrcPrdId).HasComment("Produto.").HasColumnName("prc_prd_id");
            entity
                .Property(e => e.PrcRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("prc_row_version");
            entity
                .Property(e => e.PrcUnitPrice)
                .HasPrecision(18, 2)
                .HasComment("Preço unitário sem imposto.")
                .HasColumnName("prc_unit_price");
            entity
                .Property(e => e.PrcUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("prc_updated_at");
            entity
                .Property(e => e.PrcUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("prc_updated_by");
            entity
                .Property(e => e.PrcValidFrom)
                .HasComment("Início da validade.")
                .HasColumnName("prc_valid_from");
            entity
                .Property(e => e.PrcValidTo)
                .HasComment("Fim da validade (nulo = em vigor).")
                .HasColumnName("prc_valid_to");

            entity
                .HasOne(d => d.PrcCurCodeNavigation)
                .WithMany(p => p.ProductPrice)
                .HasForeignKey(d => d.PrcCurCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_product_price_cur_code");

            entity
                .HasOne(d => d.PrcLndU)
                .WithMany(p => p.ProductPrice)
                .HasForeignKey(d => d.PrcLndUid)
                .HasConstraintName("fk_product_price_lnd_uid");

            entity
                .HasOne(d => d.PrcOriginDev)
                .WithMany(p => p.ProductPrice)
                .HasForeignKey(d => d.PrcOriginDevId)
                .HasConstraintName("fk_product_price_origin_dev_id");

            entity
                .HasOne(d => d.PrcPrd)
                .WithMany(p => p.ProductPrice)
                .HasForeignKey(d => d.PrcPrdId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_product_price_prd_id");
        });

        modelBuilder.Entity<ProfitDistribution>(entity =>
        {
            entity.HasKey(e => e.PdsId).HasName("pk_profit_distribution");

            entity.ToTable("profit_distribution", "ems", tb =>
                tb.HasComment(
                    "Apuramento e distribuição de resultados — Apuramento do resultado por embarcação e período e montante distribuível aos sócios (FPS-RF-004)."
                )
            );

            entity.HasIndex(e => e.PdsApprovedBy, "ix_pds_approved_by");

            entity.HasIndex(e => e.PdsVslId, "ix_pds_vsl_id");

            entity
                .HasIndex(
                    e => new
                    {
                        e.PdsVslId,
                        e.PdsPeriodStart,
                        e.PdsPeriodEnd,
                    },
                    "uq_profit_distribution_vsl_id_period_start_period_end"
                )
                .IsUnique();

            entity.Property(e => e.PdsId).HasComment("Identificador.").HasColumnName("pds_id");
            entity
                .Property(e => e.PdsApprovedAt)
                .HasComment("Quando foi aprovada.")
                .HasColumnName("pds_approved_at");
            entity
                .Property(e => e.PdsApprovedBy)
                .HasComment("Aprovado por.")
                .HasColumnName("pds_approved_by");
            entity
                .Property(e => e.PdsCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("pds_created_at");
            entity
                .Property(e => e.PdsCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("pds_created_by");
            entity
                .Property(e => e.PdsDistributableAoa)
                .HasPrecision(18, 2)
                .HasComment("Montante a distribuir.")
                .HasColumnName("pds_distributable_aoa");
            entity
                .Property(e => e.PdsExpensesAoa)
                .HasPrecision(18, 2)
                .HasComment("Despesas imputadas do período.")
                .HasColumnName("pds_expenses_aoa");
            entity
                .Property(e => e.PdsPeriodEnd)
                .HasComment("Fim do período.")
                .HasColumnName("pds_period_end");
            entity
                .Property(e => e.PdsPeriodStart)
                .HasComment("Início do período.")
                .HasColumnName("pds_period_start");
            entity
                .Property(e => e.PdsRemarks)
                .HasMaxLength(300)
                .HasComment("Observações (ex.: fundamento da retenção).")
                .HasColumnName("pds_remarks");
            entity
                .Property(e => e.PdsResultAoa)
                .HasPrecision(18, 2)
                .HasComment("Resultado = receitas − despesas.")
                .HasColumnName("pds_result_aoa");
            entity
                .Property(e => e.PdsRetainedAoa)
                .HasPrecision(18, 2)
                .HasComment("Montante retido (reservas/fundo de manutenção).")
                .HasColumnName("pds_retained_aoa");
            entity
                .Property(e => e.PdsRevenueAoa)
                .HasPrecision(18, 2)
                .HasComment("Receitas (vendas líquidas) do período.")
                .HasColumnName("pds_revenue_aoa");
            entity
                .Property(e => e.PdsRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("pds_row_version");
            entity
                .Property(e => e.PdsStatus)
                .HasMaxLength(10)
                .HasDefaultValueSql("'DRAFT'::character varying")
                .HasComment("Estado.")
                .HasColumnName("pds_status");
            entity
                .Property(e => e.PdsUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("pds_updated_at");
            entity
                .Property(e => e.PdsUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("pds_updated_by");
            entity.Property(e => e.PdsVslId).HasComment("Embarcação.").HasColumnName("pds_vsl_id");

            entity
                .HasOne(d => d.PdsApprovedByNavigation)
                .WithMany(p => p.ProfitDistribution)
                .HasForeignKey(d => d.PdsApprovedBy)
                .HasConstraintName("fk_profit_distribution_approved_by");

            entity
                .HasOne(d => d.PdsVsl)
                .WithMany(p => p.ProfitDistribution)
                .HasForeignKey(d => d.PdsVslId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_profit_distribution_vsl_id");
        });

        modelBuilder.Entity<ProfitDistributionShare>(entity =>
        {
            entity.HasKey(e => e.PdhId).HasName("pk_profit_distribution_share");

            entity.ToTable("profit_distribution_share", "ems", tb =>
                tb.HasComment(
                    "Quotas da distribuição — Montante atribuído a cada sócio segundo a quota em vigor no período (snapshot)."
                )
            );

            entity.HasIndex(e => e.PdhBkaId, "ix_pdh_bka_id");

            entity.HasIndex(e => e.PdhCppId, "ix_pdh_cpp_id");

            entity.HasIndex(e => e.PdhPdsId, "ix_pdh_pds_id");

            entity
                .HasIndex(
                    e => new { e.PdhPdsId, e.PdhCppId },
                    "uq_profit_distribution_share_pds_id_cpp_id"
                )
                .IsUnique();

            entity.Property(e => e.PdhId).HasComment("Identificador.").HasColumnName("pdh_id");
            entity
                .Property(e => e.PdhAmountAoa)
                .HasPrecision(18, 2)
                .HasComment("Montante atribuído.")
                .HasColumnName("pdh_amount_aoa");
            entity
                .Property(e => e.PdhBkaId)
                .HasComment("Conta de destino.")
                .HasColumnName("pdh_bka_id");
            entity.Property(e => e.PdhCppId).HasComment("Sócio.").HasColumnName("pdh_cpp_id");
            entity
                .Property(e => e.PdhCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("pdh_created_at");
            entity
                .Property(e => e.PdhCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("pdh_created_by");
            entity
                .Property(e => e.PdhPaidAt)
                .HasComment("Data do pagamento.")
                .HasColumnName("pdh_paid_at");
            entity
                .Property(e => e.PdhPdsId)
                .HasComment("Distribuição.")
                .HasColumnName("pdh_pds_id");
            entity
                .Property(e => e.PdhReference)
                .HasMaxLength(60)
                .HasComment("Referência da transferência.")
                .HasColumnName("pdh_reference");
            entity
                .Property(e => e.PdhRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("pdh_row_version");
            entity
                .Property(e => e.PdhSharePercent)
                .HasPrecision(7, 4)
                .HasComment("Quota usada no cálculo.")
                .HasColumnName("pdh_share_percent");
            entity
                .Property(e => e.PdhUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("pdh_updated_at");
            entity
                .Property(e => e.PdhUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("pdh_updated_by");

            entity
                .HasOne(d => d.PdhBka)
                .WithMany(p => p.ProfitDistributionShare)
                .HasForeignKey(d => d.PdhBkaId)
                .HasConstraintName("fk_profit_distribution_share_bka_id");

            entity
                .HasOne(d => d.PdhCpp)
                .WithMany(p => p.ProfitDistributionShare)
                .HasForeignKey(d => d.PdhCppId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_profit_distribution_share_cpp_id");

            entity
                .HasOne(d => d.PdhPds)
                .WithMany(p => p.ProfitDistributionShare)
                .HasForeignKey(d => d.PdhPdsId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_profit_distribution_share_pds_id");
        });

        modelBuilder.Entity<RecurringExpense>(entity =>
        {
            entity.HasKey(e => e.RexId).HasName("pk_recurring_expense");

            entity.ToTable("recurring_expense", "ems", tb =>
                tb.HasComment(
                    "Despesas recorrentes — Modelos de despesas periódicas (rendas, seguros, comunicações) que geram rascunhos automaticamente."
                )
            );

            entity.HasIndex(e => e.RexCctId, "ix_rex_cct_id");

            entity.HasIndex(e => e.RexCsuId, "ix_rex_csu_id");

            entity.HasIndex(e => e.RexCurCode, "ix_rex_cur_code");

            entity.HasIndex(e => e.RexExcId, "ix_rex_exc_id");

            entity.HasIndex(e => e.RexVslId, "ix_rex_vsl_id");

            entity.Property(e => e.RexId).HasComment("Identificador.").HasColumnName("rex_id");
            entity
                .Property(e => e.RexAmount)
                .HasPrecision(18, 2)
                .HasComment("Valor previsto.")
                .HasColumnName("rex_amount");
            entity
                .Property(e => e.RexCctId)
                .HasComment("Centro de custo.")
                .HasColumnName("rex_cct_id");
            entity
                .Property(e => e.RexCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("rex_created_at");
            entity
                .Property(e => e.RexCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("rex_created_by");
            entity.Property(e => e.RexCsuId).HasComment("Fornecedor.").HasColumnName("rex_csu_id");
            entity
                .Property(e => e.RexCurCode)
                .HasMaxLength(3)
                .HasDefaultValueSql("'AOA'::bpchar")
                .IsFixedLength()
                .HasComment("Moeda.")
                .HasColumnName("rex_cur_code");
            entity
                .Property(e => e.RexDescription)
                .HasMaxLength(300)
                .HasComment("Descrição copiada para a despesa gerada.")
                .HasColumnName("rex_description");
            entity
                .Property(e => e.RexEndDate)
                .HasComment("Fim do contrato (nulo = sem fim).")
                .HasColumnName("rex_end_date");
            entity.Property(e => e.RexExcId).HasComment("Categoria.").HasColumnName("rex_exc_id");
            entity
                .Property(e => e.RexFrequency)
                .HasMaxLength(10)
                .HasComment("Periodicidade.")
                .HasColumnName("rex_frequency");
            entity
                .Property(e => e.RexIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("rex_is_active");
            entity
                .Property(e => e.RexName)
                .HasMaxLength(80)
                .HasComment("Designação.")
                .HasColumnName("rex_name");
            entity
                .Property(e => e.RexNextDueDate)
                .HasComment("Próxima ocorrência.")
                .HasColumnName("rex_next_due_date");
            entity
                .Property(e => e.RexRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("rex_row_version");
            entity
                .Property(e => e.RexUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("rex_updated_at");
            entity
                .Property(e => e.RexUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("rex_updated_by");
            entity
                .Property(e => e.RexVslId)
                .HasComment("Embarcação (quando a categoria a exige).")
                .HasColumnName("rex_vsl_id");

            entity
                .HasOne(d => d.RexCct)
                .WithMany(p => p.RecurringExpense)
                .HasForeignKey(d => d.RexCctId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_recurring_expense_cct_id");

            entity
                .HasOne(d => d.RexCsu)
                .WithMany(p => p.RecurringExpense)
                .HasForeignKey(d => d.RexCsuId)
                .HasConstraintName("fk_recurring_expense_csu_id");

            entity
                .HasOne(d => d.RexCurCodeNavigation)
                .WithMany(p => p.RecurringExpense)
                .HasForeignKey(d => d.RexCurCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_recurring_expense_cur_code");

            entity
                .HasOne(d => d.RexExc)
                .WithMany(p => p.RecurringExpense)
                .HasForeignKey(d => d.RexExcId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_recurring_expense_exc_id");

            entity
                .HasOne(d => d.RexVsl)
                .WithMany(p => p.RecurringExpense)
                .HasForeignKey(d => d.RexVslId)
                .HasConstraintName("fk_recurring_expense_vsl_id");
        });

        modelBuilder.Entity<SaftExport>(entity =>
        {
            entity.HasKey(e => e.SfxId).HasName("pk_saft_export");

            entity.ToTable("saft_export", "fss", tb =>
                tb.HasComment(
                    "Exportações SAF-T (AO) — Ficheiros SAF-T (AO) gerados por período para entrega/consulta da AGT."
                )
            );

            entity.HasIndex(e => e.SfxFileAttUid, "ix_sfx_file_att_uid");

            entity.Property(e => e.SfxId).HasComment("Identificador.").HasColumnName("sfx_id");
            entity
                .Property(e => e.SfxCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("sfx_created_at");
            entity
                .Property(e => e.SfxCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("sfx_created_by");
            entity
                .Property(e => e.SfxFileAttUid)
                .HasComment("Ficheiro XML gerado.")
                .HasColumnName("sfx_file_att_uid");
            entity
                .Property(e => e.SfxFileType)
                .HasMaxLength(12)
                .HasComment("Tipo de ficheiro.")
                .HasColumnName("sfx_file_type");
            entity
                .Property(e => e.SfxGeneratedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora de geração.")
                .HasColumnName("sfx_generated_at");
            entity
                .Property(e => e.SfxPeriodEnd)
                .HasComment("Fim do período.")
                .HasColumnName("sfx_period_end");
            entity
                .Property(e => e.SfxPeriodStart)
                .HasComment("Início do período.")
                .HasColumnName("sfx_period_start");
            entity
                .Property(e => e.SfxRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("sfx_row_version");
            entity
                .Property(e => e.SfxUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("sfx_updated_at");
            entity
                .Property(e => e.SfxUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("sfx_updated_by");

            entity
                .HasOne(d => d.SfxFileAttU)
                .WithMany(p => p.SaftExport)
                .HasForeignKey(d => d.SfxFileAttUid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_saft_export_file_att_uid");
        });

        modelBuilder.Entity<SalesDocument>(entity =>
        {
            entity.HasKey(e => e.SdcUid).HasName("pk_sales_document");

            entity.ToTable("sales_document", "fss", tb =>
                tb.HasComment(
                    "Documentos de venda — Faturas (FT), faturas-recibo (FR), notas de crédito/débito (NC/ND) e recibos (RC/RG). Substitui PRODUCT_SALES do SQLite (cabeçalho/linhas)."
                )
            );

            entity.HasIndex(e => e.SdcBuyUid, "ix_sdc_buy_uid");

            entity.HasIndex(e => new { e.SdcBuyUid, e.SdcDocumentDate }, "ix_sdc_buyer_date");

            entity.HasIndex(e => e.SdcCurCode, "ix_sdc_cur_code");

            entity.HasIndex(e => e.SdcFisUid, "ix_sdc_fis_uid");

            entity.HasIndex(e => e.SdcLndUid, "ix_sdc_lnd_uid");

            entity.HasIndex(e => e.SdcOperatorUsrId, "ix_sdc_operator_usr_id");

            entity.HasIndex(e => e.SdcOriginDevId, "ix_sdc_origin_dev_id");

            entity.HasIndex(e => e.SdcReferenceSdcUid, "ix_sdc_reference_sdc_uid");

            entity
                .Property(e => e.SdcUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador interno.")
                .HasColumnName("sdc_uid");
            entity.Property(e => e.SdcBuyUid).HasComment("Comprador.").HasColumnName("sdc_buy_uid");
            entity
                .Property(e => e.SdcCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("sdc_created_at");
            entity
                .Property(e => e.SdcCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("sdc_created_by");
            entity
                .Property(e => e.SdcCurCode)
                .HasMaxLength(3)
                .HasDefaultValueSql("'AOA'::bpchar")
                .IsFixedLength()
                .HasComment("Moeda.")
                .HasColumnName("sdc_cur_code");
            entity
                .Property(e => e.SdcCustomerCountry)
                .HasMaxLength(2)
                .HasDefaultValueSql("'AO'::bpchar")
                .IsFixedLength()
                .HasComment("País do adquirente (ISO 3166-1 alpha-2).")
                .HasColumnName("sdc_customer_country");
            entity
                .Property(e => e.SdcCustomerName)
                .HasMaxLength(200)
                .HasComment("Nome do adquirente (companyName).")
                .HasColumnName("sdc_customer_name");
            entity
                .Property(e => e.SdcCustomerTaxId)
                .HasMaxLength(50)
                .HasComment("NIF do adquirente no documento (customerTaxID).")
                .HasColumnName("sdc_customer_tax_id");
            entity
                .Property(e => e.SdcDocType)
                .HasMaxLength(2)
                .IsFixedLength()
                .HasComment("Tipo de documento AGT (igual ao da série).")
                .HasColumnName("sdc_doc_type");
            entity
                .Property(e => e.SdcDocumentDate)
                .HasComment("Data do documento (documentDate).")
                .HasColumnName("sdc_document_date");
            entity
                .Property(e => e.SdcDueDate)
                .HasComment("Data de vencimento (vendas a crédito).")
                .HasColumnName("sdc_due_date");
            entity
                .Property(e => e.SdcExchangeRate)
                .HasPrecision(18, 8)
                .HasComment("Câmbio (apenas documentos em moeda estrangeira).")
                .HasColumnName("sdc_exchange_rate");
            entity
                .Property(e => e.SdcFisUid)
                .HasComment("Pesca de origem (após reconciliação).")
                .HasColumnName("sdc_fis_uid");
            entity
                .Property(e => e.SdcGrossTotal)
                .HasPrecision(18, 2)
                .HasComment("Total com impostos (grossTotal).")
                .HasColumnName("sdc_gross_total");
            entity
                .Property(e => e.SdcIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("sdc_is_deleted");
            entity
                .Property(e => e.SdcLndUid)
                .HasComment("Desembarque de origem do produto.")
                .HasColumnName("sdc_lnd_uid");
            entity
                .Property(e => e.SdcNetTotal)
                .HasPrecision(18, 2)
                .HasComment("Total sem impostos (netTotal).")
                .HasColumnName("sdc_net_total");
            entity
                .Property(e => e.SdcOperatorUsrId)
                .HasComment("Utilizador que emitiu.")
                .HasColumnName("sdc_operator_usr_id");
            entity
                .Property(e => e.SdcOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("sdc_origin_dev_id");
            entity
                .Property(e => e.SdcPaymentTerms)
                .HasMaxLength(6)
                .HasDefaultValueSql("'CASH'::character varying")
                .HasComment("CASH (pronto pagamento) ou CREDIT (a crédito).")
                .HasColumnName("sdc_payment_terms");
            entity
                .Property(e => e.SdcReason)
                .HasMaxLength(300)
                .HasComment("Motivo (retificação ou anulação).")
                .HasColumnName("sdc_reason");
            entity
                .Property(e => e.SdcReferenceSdcUid)
                .HasComment("Documento de origem (obrigatório em NC/ND).")
                .HasColumnName("sdc_reference_sdc_uid");
            entity
                .Property(e => e.SdcRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("sdc_row_version");
            entity
                .Property(e => e.SdcSystemEntryAt)
                .HasComment("Data/hora de registo e assinatura (systemEntryDate).")
                .HasColumnName("sdc_system_entry_at");
            entity
                .Property(e => e.SdcTaxPayable)
                .HasPrecision(18, 2)
                .HasComment("Total de impostos (taxPayable).")
                .HasColumnName("sdc_tax_payable");
            entity
                .Property(e => e.SdcUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("sdc_updated_at");
            entity
                .Property(e => e.SdcUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("sdc_updated_by");

            entity
                .HasOne(d => d.SdcBuyU)
                .WithMany(p => p.SalesDocument)
                .HasForeignKey(d => d.SdcBuyUid)
                .HasConstraintName("fk_sales_document_buy_uid");

            entity
                .HasOne(d => d.SdcCurCodeNavigation)
                .WithMany(p => p.SalesDocument)
                .HasForeignKey(d => d.SdcCurCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_sales_document_cur_code");

            entity
                .HasOne(d => d.SdcFisU)
                .WithMany(p => p.SalesDocument)
                .HasForeignKey(d => d.SdcFisUid)
                .HasConstraintName("fk_sales_document_fis_uid");

            entity
                .HasOne(d => d.SdcLndU)
                .WithMany(p => p.SalesDocument)
                .HasForeignKey(d => d.SdcLndUid)
                .HasConstraintName("fk_sales_document_lnd_uid");

            entity
                .HasOne(d => d.SdcOperatorUsr)
                .WithMany(p => p.SalesDocument)
                .HasForeignKey(d => d.SdcOperatorUsrId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_sales_document_operator_usr_id");

            entity
                .HasOne(d => d.SdcOriginDev)
                .WithMany(p => p.SalesDocument)
                .HasForeignKey(d => d.SdcOriginDevId)
                .HasConstraintName("fk_sales_document_origin_dev_id");

            entity
                .HasOne(d => d.SdcReferenceSdcU)
                .WithMany(p => p.InverseSdcReferenceSdcU)
                .HasForeignKey(d => d.SdcReferenceSdcUid)
                .HasConstraintName("fk_sales_document_reference_sdc_uid");
        });

        modelBuilder.Entity<SalesDocumentLine>(entity =>
        {
            entity.HasKey(e => e.SdlUid).HasName("pk_sales_document_line");

            entity.ToTable("sales_document_line", "fss", tb =>
                tb.HasComment(
                    "Linhas dos documentos de venda — Linhas de produto com preços, descontos e impostos (estrutura lines[] da AGT)."
                )
            );

            entity.HasIndex(e => e.SdlOriginDevId, "ix_sdl_origin_dev_id");

            entity.HasIndex(e => e.SdlPrdId, "ix_sdl_prd_id");

            entity.HasIndex(e => e.SdlPriceApprovedBy, "ix_sdl_price_approved_by");

            entity.HasIndex(e => e.SdlReferenceSdlUid, "ix_sdl_reference_sdl_uid");

            entity.HasIndex(e => e.SdlSdcUid, "ix_sdl_sdc_uid");

            entity.HasIndex(e => e.SdlTxeCode, "ix_sdl_txe_code");

            entity.HasIndex(e => e.SdlTxrId, "ix_sdl_txr_id");

            entity.HasIndex(e => e.SdlUomCode, "ix_sdl_uom_code");

            entity
                .HasIndex(
                    e => new { e.SdlSdcUid, e.SdlLineNo },
                    "uq_sales_document_line_sdc_uid_line_no"
                )
                .IsUnique();

            entity
                .Property(e => e.SdlUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador.")
                .HasColumnName("sdl_uid");
            entity
                .Property(e => e.SdlCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("sdl_created_at");
            entity
                .Property(e => e.SdlCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("sdl_created_by");
            entity
                .Property(e => e.SdlDescription)
                .HasMaxLength(200)
                .HasComment("Descrição (productDescription).")
                .HasColumnName("sdl_description");
            entity
                .Property(e => e.SdlDiscountAmount)
                .HasPrecision(18, 2)
                .HasComment("Desconto total da linha.")
                .HasColumnName("sdl_discount_amount");
            entity
                .Property(e => e.SdlIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("sdl_is_deleted");
            entity
                .Property(e => e.SdlLineNetAmount)
                .HasPrecision(18, 2)
                .HasComment("Valor líquido da linha (quantidade × preço unitário).")
                .HasColumnName("sdl_line_net_amount");
            entity
                .Property(e => e.SdlLineNo)
                .HasComment("Número da linha (sequencial a partir de 1).")
                .HasColumnName("sdl_line_no");
            entity
                .Property(e => e.SdlOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("sdl_origin_dev_id");
            entity.Property(e => e.SdlPrdId).HasComment("Produto.").HasColumnName("sdl_prd_id");
            entity
                .Property(e => e.SdlPriceApprovedBy)
                .HasComment("Supervisor que autorizou o preço abaixo do mínimo (FSSR-006).")
                .HasColumnName("sdl_price_approved_by");
            entity
                .Property(e => e.SdlProductCode)
                .HasMaxLength(30)
                .HasComment("Código do produto no momento da venda (productCode).")
                .HasColumnName("sdl_product_code");
            entity
                .Property(e => e.SdlQuantity)
                .HasPrecision(14, 3)
                .HasComment("Quantidade.")
                .HasColumnName("sdl_quantity");
            entity
                .Property(e => e.SdlReferenceSdlUid)
                .HasComment("Linha do documento de origem (NC/ND).")
                .HasColumnName("sdl_reference_sdl_uid");
            entity
                .Property(e => e.SdlRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("sdl_row_version");
            entity.Property(e => e.SdlSdcUid).HasComment("Documento.").HasColumnName("sdl_sdc_uid");
            entity
                .Property(e => e.SdlSettlementAmount)
                .HasPrecision(18, 2)
                .HasComment("Desconto de liquidação (settlementAmount).")
                .HasColumnName("sdl_settlement_amount");
            entity
                .Property(e => e.SdlTaxAmount)
                .HasPrecision(18, 2)
                .HasComment("Imposto da linha (arredondado ao cêntimo superior, conforme AGT).")
                .HasColumnName("sdl_tax_amount");
            entity
                .Property(e => e.SdlTaxPercent)
                .HasPrecision(7, 4)
                .HasComment("Percentagem do imposto no momento da venda.")
                .HasColumnName("sdl_tax_percent");
            entity
                .Property(e => e.SdlTxeCode)
                .HasMaxLength(5)
                .HasComment("Motivo de isenção (obrigatório se taxa ISE).")
                .HasColumnName("sdl_txe_code");
            entity
                .Property(e => e.SdlTxrId)
                .HasComment("Taxa de imposto aplicada.")
                .HasColumnName("sdl_txr_id");
            entity
                .Property(e => e.SdlUnitPrice)
                .HasPrecision(18, 2)
                .HasComment("Preço unitário após desconto, sem impostos (unitPrice).")
                .HasColumnName("sdl_unit_price");
            entity
                .Property(e => e.SdlUnitPriceBase)
                .HasPrecision(18, 2)
                .HasComment("Preço unitário antes de descontos e impostos (unitPriceBase).")
                .HasColumnName("sdl_unit_price_base");
            entity
                .Property(e => e.SdlUomCode)
                .HasMaxLength(3)
                .HasComment("Unidade (unitOfMeasure).")
                .HasColumnName("sdl_uom_code");
            entity
                .Property(e => e.SdlUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("sdl_updated_at");
            entity
                .Property(e => e.SdlUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("sdl_updated_by");

            entity
                .HasOne(d => d.SdlOriginDev)
                .WithMany(p => p.SalesDocumentLine)
                .HasForeignKey(d => d.SdlOriginDevId)
                .HasConstraintName("fk_sales_document_line_origin_dev_id");

            entity
                .HasOne(d => d.SdlPrd)
                .WithMany(p => p.SalesDocumentLine)
                .HasForeignKey(d => d.SdlPrdId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_sales_document_line_prd_id");

            entity
                .HasOne(d => d.SdlPriceApprovedByNavigation)
                .WithMany(p => p.SalesDocumentLine)
                .HasForeignKey(d => d.SdlPriceApprovedBy)
                .HasConstraintName("fk_sales_document_line_price_approved_by");

            entity
                .HasOne(d => d.SdlReferenceSdlU)
                .WithMany(p => p.InverseSdlReferenceSdlU)
                .HasForeignKey(d => d.SdlReferenceSdlUid)
                .HasConstraintName("fk_sales_document_line_reference_sdl_uid");

            entity
                .HasOne(d => d.SdlSdcU)
                .WithMany(p => p.SalesDocumentLine)
                .HasForeignKey(d => d.SdlSdcUid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_sales_document_line_sdc_uid");

            entity
                .HasOne(d => d.SdlTxeCodeNavigation)
                .WithMany(p => p.SalesDocumentLine)
                .HasForeignKey(d => d.SdlTxeCode)
                .HasConstraintName("fk_sales_document_line_txe_code");

            entity
                .HasOne(d => d.SdlTxr)
                .WithMany(p => p.SalesDocumentLine)
                .HasForeignKey(d => d.SdlTxrId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_sales_document_line_txr_id");

            entity
                .HasOne(d => d.SdlUomCodeNavigation)
                .WithMany(p => p.SalesDocumentLine)
                .HasForeignKey(d => d.SdlUomCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_sales_document_line_uom_code");
        });

        modelBuilder.Entity<SeaCurrentsInfo>(entity =>
        {
            entity.HasKey(e => e.SciId).HasName("pk_sea_currents_info");

            entity.ToTable("sea_currents_info", "fps", tb =>
                tb.HasComment(
                    "Correntes marítimas — Velocidade e direção das correntes e nível do mar por ponto/zona."
                )
            );

            entity.HasIndex(e => e.SciFiaId, "ix_sci_fia_id");

            entity.Property(e => e.SciId).HasComment("Identificador.").HasColumnName("sci_id");
            entity
                .Property(e => e.SciDirectionDeg)
                .HasComment("Direção da corrente (graus).")
                .HasColumnName("sci_direction_deg");
            entity
                .Property(e => e.SciFiaId)
                .HasComment("Zona de pesca.")
                .HasColumnName("sci_fia_id");
            entity
                .Property(e => e.SciIssuedAt)
                .HasComment("Instante de emissão.")
                .HasColumnName("sci_issued_at");
            entity
                .Property(e => e.SciLatitude)
                .HasPrecision(9, 6)
                .HasComment("Latitude.")
                .HasColumnName("sci_latitude");
            entity
                .Property(e => e.SciLongitude)
                .HasPrecision(9, 6)
                .HasComment("Longitude.")
                .HasColumnName("sci_longitude");
            entity
                .Property(e => e.SciSeaLevelM)
                .HasPrecision(5, 2)
                .HasComment("Nível do mar incluindo maré, relativo ao nível médio (m).")
                .HasColumnName("sci_sea_level_m");
            entity
                .Property(e => e.SciSource)
                .HasMaxLength(20)
                .HasDefaultValueSql("'OPEN_METEO'::character varying")
                .HasComment("Fonte dos dados.")
                .HasColumnName("sci_source");
            entity
                .Property(e => e.SciValidAt)
                .HasComment("Instante de validade.")
                .HasColumnName("sci_valid_at");
            entity
                .Property(e => e.SciVelocityKn)
                .HasPrecision(4, 2)
                .HasComment("Velocidade da corrente (nós).")
                .HasColumnName("sci_velocity_kn");

            entity
                .HasOne(d => d.SciFia)
                .WithMany(p => p.SeaCurrentsInfo)
                .HasForeignKey(d => d.SciFiaId)
                .HasConstraintName("fk_sea_currents_info_fia_id");
        });

        modelBuilder.Entity<SeaTidesInfo>(entity =>
        {
            entity.HasKey(e => e.StiId).HasName("pk_sea_tides_info");

            entity.ToTable("sea_tides_info", "fps", tb =>
                tb.HasComment(
                    "Marés — Previsões de preia-mar/baixa-mar por porto/estação, com índice de atividade do peixe (dados externos, guardados para histórico)."
                )
            );

            entity.HasIndex(e => e.StiPorId, "ix_sti_por_id");

            entity
                .HasIndex(
                    e => new
                    {
                        e.StiPorId,
                        e.StiEventAt,
                        e.StiSource,
                    },
                    "uq_sea_tides_info_por_id_event_at_source"
                )
                .IsUnique();

            entity.Property(e => e.StiId).HasComment("Identificador.").HasColumnName("sti_id");
            entity
                .Property(e => e.StiCoefficient)
                .HasComment("Coeficiente de maré.")
                .HasColumnName("sti_coefficient");
            entity
                .Property(e => e.StiEventAt)
                .HasComment("Data/hora da maré.")
                .HasColumnName("sti_event_at");
            entity
                .Property(e => e.StiEventType)
                .HasMaxLength(4)
                .HasComment("HIGH (preia-mar) ou LOW (baixa-mar).")
                .HasColumnName("sti_event_type");
            entity
                .Property(e => e.StiFishActivityIndex)
                .HasComment("Índice de atividade do peixe (0-100) quando fornecido pela fonte.")
                .HasColumnName("sti_fish_activity_index");
            entity
                .Property(e => e.StiHeightM)
                .HasPrecision(5, 2)
                .HasComment("Altura da maré em metros.")
                .HasColumnName("sti_height_m");
            entity
                .Property(e => e.StiMoonPhase)
                .HasMaxLength(15)
                .HasComment("Fase da lua.")
                .HasColumnName("sti_moon_phase");
            entity
                .Property(e => e.StiPorId)
                .HasComment("Porto/estação de referência.")
                .HasColumnName("sti_por_id");
            entity
                .Property(e => e.StiRetrievedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora da obtenção.")
                .HasColumnName("sti_retrieved_at");
            entity
                .Property(e => e.StiSource)
                .HasMaxLength(30)
                .HasComment("Fonte (ex.: TABUA_MARES, OPEN_METEO).")
                .HasColumnName("sti_source");

            entity
                .HasOne(d => d.StiPor)
                .WithMany(p => p.SeaTidesInfo)
                .HasForeignKey(d => d.StiPorId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_sea_tides_info_por_id");
        });

        modelBuilder.Entity<SigningKey>(entity =>
        {
            entity.HasKey(e => e.SgkId).HasName("pk_signing_key");

            entity.ToTable("signing_key", "fss", tb =>
                tb.HasComment(
                    "Chaves de assinatura — Metadados das chaves RSA (contribuinte e produtor de software). As chaves privadas residem num cofre/HSM, nunca na base de dados."
                )
            );

            entity
                .HasIndex(
                    e => new { e.SgkPurpose, e.SgkKeyVersion },
                    "uq_signing_key_purpose_key_version"
                )
                .IsUnique();

            entity.Property(e => e.SgkId).HasComment("Identificador.").HasColumnName("sgk_id");
            entity
                .Property(e => e.SgkCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("sgk_created_at");
            entity
                .Property(e => e.SgkCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("sgk_created_by");
            entity
                .Property(e => e.SgkKeyVersion)
                .HasComment("Versão da chave.")
                .HasColumnName("sgk_key_version");
            entity
                .Property(e => e.SgkPublicKeyPem)
                .HasComment("Chave pública em PEM.")
                .HasColumnName("sgk_public_key_pem");
            entity
                .Property(e => e.SgkPurpose)
                .HasMaxLength(20)
                .HasComment("Finalidade.")
                .HasColumnName("sgk_purpose");
            entity
                .Property(e => e.SgkRevokedAt)
                .HasComment("Revogação (chave comprometida ou substituída).")
                .HasColumnName("sgk_revoked_at");
            entity
                .Property(e => e.SgkRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("sgk_row_version");
            entity
                .Property(e => e.SgkUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("sgk_updated_at");
            entity
                .Property(e => e.SgkUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("sgk_updated_by");
            entity
                .Property(e => e.SgkValidFrom)
                .HasComment("Início de utilização.")
                .HasColumnName("sgk_valid_from");
            entity
                .Property(e => e.SgkVaultKeyRef)
                .HasMaxLength(200)
                .HasComment("Referência da chave privada no cofre de segredos/HSM.")
                .HasColumnName("sgk_vault_key_ref");
        });

        modelBuilder.Entity<SupplierInvoiceCheck>(entity =>
        {
            entity.HasKey(e => e.SicId).HasName("pk_supplier_invoice_check");

            entity.ToTable("supplier_invoice_check", "ems", tb =>
                tb.HasComment(
                    "Validação da fatura do fornecedor — Validação na AGT da fatura eletrónica do fornecedor associada a uma despesa (UC-EMS-10) e percentagem de IVA dedutível."
                )
            );

            entity.HasIndex(e => e.SicExpUid, "ix_sic_exp_uid");

            entity.HasIndex(e => e.SicExpUid, "uq_supplier_invoice_check_exp_uid").IsUnique();

            entity
                .Property(e => e.SicCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("sic_created_at");
            entity
                .Property(e => e.SicCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("sic_created_by");
            entity
                .Property(e => e.SicDeductibleTaxPct)
                .HasPrecision(5, 2)
                .HasComment("Percentagem de IVA dedutível.")
                .HasColumnName("sic_deductible_tax_pct");
            entity.Property(e => e.SicExpUid).HasComment("Despesa.").HasColumnName("sic_exp_uid");
            entity.Property(e => e.SicId).HasComment("Identificador.").HasColumnName("sic_id");
            entity
                .Property(e => e.SicResponse)
                .HasComment("Resposta da AGT.")
                .HasColumnType("json")
                .HasColumnName("sic_response");
            entity
                .Property(e => e.SicResult)
                .HasMaxLength(10)
                .HasComment("Resultado da validação.")
                .HasColumnName("sic_result");
            entity
                .Property(e => e.SicRowVersion)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("sic_row_version");
            entity
                .Property(e => e.SicUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("sic_updated_at");
            entity
                .Property(e => e.SicUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("sic_updated_by");
            entity
                .Property(e => e.SicValidatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) da validação.")
                .HasColumnName("sic_validated_at");

            entity
                .HasOne(d => d.SicExpU)
                .WithOne(p => p.SupplierInvoiceCheck)
                .HasForeignKey<SupplierInvoiceCheck>(d => d.SicExpUid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_supplier_invoice_check_exp_uid");
        });

        modelBuilder.Entity<SyncCheckpoint>(entity =>
        {
            entity.HasKey(e => e.SycId).HasName("pk_sync_checkpoint");

            entity.ToTable("sync_checkpoint", "plt", tb =>
                tb.HasComment(
                    "Pontos de sincronização — Última versão do CHANGE_LOG recebida por cada dispositivo e âmbito."
                )
            );

            entity.HasIndex(e => e.SycDevId, "ix_syc_dev_id");

            entity
                .HasIndex(e => new { e.SycDevId, e.SycScope }, "uq_sync_checkpoint_dev_id_scope")
                .IsUnique();

            entity.Property(e => e.SycId).HasComment("Identificador.").HasColumnName("syc_id");
            entity.Property(e => e.SycDevId).HasComment("Dispositivo.").HasColumnName("syc_dev_id");
            entity
                .Property(e => e.SycLastPulledChgId)
                .HasComment("Última versão recebida.")
                .HasColumnName("syc_last_pulled_chg_id");
            entity
                .Property(e => e.SycLastPushAt)
                .HasComment("Último envio.")
                .HasColumnName("syc_last_push_at");
            entity
                .Property(e => e.SycScope)
                .HasMaxLength(30)
                .HasComment("Âmbito da sincronização (ex.: FPS_VESSEL_1, FSS_POS).")
                .HasColumnName("syc_scope");
            entity
                .Property(e => e.SycAppVersion)
                .HasMaxLength(20)
                .HasComment("Versão da app no último contacto.")
                .HasColumnName("syc_app_version");
            entity
                .Property(e => e.SycLastSyncAt)
                .HasComment("Última sincronização (envio ou receção).")
                .HasColumnName("syc_last_sync_at");

            entity
                .HasOne(d => d.SycDev)
                .WithMany(p => p.SyncCheckpoint)
                .HasForeignKey(d => d.SycDevId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_sync_checkpoint_dev_id");
        });

        modelBuilder.Entity<SyncInbox>(entity =>
        {
            entity.HasKey(e => e.SyiMutationUid).HasName("pk_sync_inbox");

            entity.ToTable("sync_inbox", "plt", tb =>
                tb.HasComment(
                    "Caixa de entrada da sincronização — Mutações enviadas pelos dispositivos, com identificador gerado no cliente para processamento idempotente e registo de conflitos."
                )
            );

            entity.HasIndex(e => e.SyiDevId, "ix_syi_dev_id");

            entity
                .Property(e => e.SyiMutationUid)
                .ValueGeneratedNever()
                .HasComment("Identificador da mutação (gerado no dispositivo).")
                .HasColumnName("syi_mutation_uid");
            entity
                .Property(e => e.SyiBaseRowVersion)
                .HasComment("Versão da linha que o dispositivo conhecia (deteção de conflitos).")
                .HasColumnName("syi_base_row_version");
            entity
                .Property(e => e.SyiClientCreatedAt)
                .HasComment("Instante no dispositivo.")
                .HasColumnName("syi_client_created_at");
            entity
                .Property(e => e.SyiDevId)
                .HasComment("Dispositivo de origem.")
                .HasColumnName("syi_dev_id");
            entity
                .Property(e => e.SyiOperation)
                .HasMaxLength(1)
                .HasComment("I, U ou D.")
                .HasColumnName("syi_operation");
            entity
                .Property(e => e.SyiPayload)
                .HasComment("Dados enviados.")
                .HasColumnType("jsonb")
                .HasColumnName("syi_payload");
            entity
                .Property(e => e.SyiReceivedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Receção no servidor.")
                .HasColumnName("syi_received_at");
            entity
                .Property(e => e.SyiResult)
                .HasComment("Detalhe (regra violada, versão do servidor em conflito).")
                .HasColumnType("jsonb")
                .HasColumnName("syi_result");
            entity
                .Property(e => e.SyiRowKey)
                .HasMaxLength(64)
                .HasComment("Chave do registo.")
                .HasColumnName("syi_row_key");
            entity
                .Property(e => e.SyiStatus)
                .HasMaxLength(10)
                .HasDefaultValueSql("'RECEIVED'::character varying")
                .HasComment("Resultado.")
                .HasColumnName("syi_status");
            entity
                .Property(e => e.SyiTableName)
                .HasMaxLength(60)
                .HasComment("Tabela alvo.")
                .HasColumnName("syi_table_name");

            entity
                .HasOne(d => d.SyiDev)
                .WithMany(p => p.SyncInbox)
                .HasForeignKey(d => d.SyiDevId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_sync_inbox_dev_id");
        });

        modelBuilder.Entity<SystemParameter>(entity =>
        {
            entity.HasKey(e => e.ParCode).HasName("pk_system_parameter");

            entity.ToTable("system_parameter", "core", tb =>
                tb.HasComment(
                    "Parâmetros do sistema — Parâmetros configuráveis que substituem os 'X horas/dias/meses' das regras de negócio do relatório."
                )
            );

            entity.HasIndex(e => e.ParUomCode, "ix_par_uom_code");

            entity
                .Property(e => e.ParCode)
                .HasMaxLength(60)
                .HasComment("Código do parâmetro (ex.: FPS_CREW_MIN_REST_HOURS).")
                .HasColumnName("par_code");
            entity
                .Property(e => e.ParCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("par_created_at");
            entity
                .Property(e => e.ParCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("par_created_by");
            entity
                .Property(e => e.ParDataType)
                .HasMaxLength(10)
                .HasComment("Tipo de dados do valor.")
                .HasColumnName("par_data_type");
            entity
                .Property(e => e.ParDescription)
                .HasMaxLength(300)
                .HasComment("Descrição do parâmetro e da regra que o usa.")
                .HasColumnName("par_description");
            entity
                .Property(e => e.ParModule)
                .HasMaxLength(4)
                .HasComment("Subsistema (FPS, FSS, EMS, EMD, PLT).")
                .HasColumnName("par_module");
            entity
                .Property(e => e.ParRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("par_row_version");
            entity
                .Property(e => e.ParUomCode)
                .HasMaxLength(3)
                .HasComment("Unidade de medida do valor, quando aplicável.")
                .HasColumnName("par_uom_code");
            entity
                .Property(e => e.ParUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("par_updated_at");
            entity
                .Property(e => e.ParUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("par_updated_by");
            entity
                .Property(e => e.ParValue)
                .HasMaxLength(200)
                .HasComment("Valor do parâmetro (texto, convertido segundo DATA_TYPE).")
                .HasColumnName("par_value");

            entity
                .HasOne(d => d.ParUomCodeNavigation)
                .WithMany(p => p.SystemParameter)
                .HasForeignKey(d => d.ParUomCode)
                .HasConstraintName("fk_system_parameter_uom_code");
        });

        modelBuilder.Entity<TaxExemptionReason>(entity =>
        {
            entity.HasKey(e => e.TxeCode).HasName("pk_tax_exemption_reason");

            entity.ToTable("tax_exemption_reason", "fss", tb =>
                tb.HasComment(
                    "Motivos de isenção — Códigos de motivo de isenção de IVA a indicar nas linhas isentas (lista oficial AGT a carregar)."
                )
            );

            entity
                .Property(e => e.TxeCode)
                .HasMaxLength(5)
                .HasComment("Código AGT do motivo de isenção.")
                .HasColumnName("txe_code");
            entity
                .Property(e => e.TxeDescription)
                .HasMaxLength(300)
                .HasComment("Descrição.")
                .HasColumnName("txe_description");
            entity
                .Property(e => e.TxeIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("txe_is_active");
            entity
                .Property(e => e.TxeLegalBasis)
                .HasMaxLength(200)
                .HasComment("Norma legal aplicável.")
                .HasColumnName("txe_legal_basis");
        });

        modelBuilder.Entity<TaxRate>(entity =>
        {
            entity.HasKey(e => e.TxrId).HasName("pk_tax_rate");

            entity.ToTable("tax_rate", "fss", tb =>
                tb.HasComment(
                    "Taxas de imposto — Taxas de IVA/Imposto de Selo aplicáveis, com tipos e códigos conforme a especificação da faturação eletrónica AGT."
                )
            );

            entity.Property(e => e.TxrId).HasComment("Identificador.").HasColumnName("txr_id");
            entity
                .Property(e => e.TxrCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("txr_created_at");
            entity
                .Property(e => e.TxrCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("txr_created_by");
            entity
                .Property(e => e.TxrDescription)
                .HasMaxLength(150)
                .HasComment("Descrição (ex.: IVA taxa normal).")
                .HasColumnName("txr_description");
            entity
                .Property(e => e.TxrPercentage)
                .HasPrecision(7, 4)
                .HasComment("Taxa em percentagem.")
                .HasColumnName("txr_percentage");
            entity
                .Property(e => e.TxrRegion)
                .HasMaxLength(6)
                .HasDefaultValueSql("'AO'::character varying")
                .HasComment("Região fiscal (AO ou AO-CAB para Cabinda).")
                .HasColumnName("txr_region");
            entity
                .Property(e => e.TxrRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("txr_row_version");
            entity
                .Property(e => e.TxrTaxCode)
                .HasMaxLength(3)
                .HasComment("Código de taxa AGT.")
                .HasColumnName("txr_tax_code");
            entity
                .Property(e => e.TxrTaxType)
                .HasMaxLength(4)
                .HasComment("Tipo de imposto AGT.")
                .HasColumnName("txr_tax_type");
            entity
                .Property(e => e.TxrUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("txr_updated_at");
            entity
                .Property(e => e.TxrUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("txr_updated_by");
            entity
                .Property(e => e.TxrValidFrom)
                .HasComment("Início de vigência.")
                .HasColumnName("txr_valid_from");
            entity
                .Property(e => e.TxrValidTo)
                .HasComment("Fim de vigência.")
                .HasColumnName("txr_valid_to");
        });

        modelBuilder.Entity<UnitOfMeasure>(entity =>
        {
            entity.HasKey(e => e.UomCode).HasName("pk_unit_of_measure");

            entity.ToTable("unit_of_measure", "core", tb =>
                tb.HasComment(
                    "Unidades de medida — Unidades de medida usadas em vendas, despesas, combustível e distâncias."
                )
            );

            entity
                .Property(e => e.UomCode)
                .HasMaxLength(3)
                .HasComment(
                    "Código UN/ECE Rec. 20 (ex.: KGM quilograma, LTR litro, NMI milha náutica, HUR hora, BX caixa, H87 unidade)."
                )
                .HasColumnName("uom_code");
            entity
                .Property(e => e.UomIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("uom_is_active");
            entity
                .Property(e => e.UomName)
                .HasMaxLength(50)
                .HasComment("Nome da unidade em português.")
                .HasColumnName("uom_name");
            entity
                .Property(e => e.UomSymbol)
                .HasMaxLength(10)
                .HasComment("Símbolo de apresentação (ex.: kg, L, NM).")
                .HasColumnName("uom_symbol");
        });

        modelBuilder.Entity<UserCredential>(entity =>
        {
            entity.HasKey(e => e.UcrId).HasName("pk_user_credential");

            entity.ToTable("user_credential", "plt", tb =>
                tb.HasComment(
                    "Credenciais do utilizador — PIN do utilizador (bordo e supervisor do POS) e indicação do segundo fator ativo (UC-PLT-14). O segredo TOTP fica no Identity do catálogo."
                )
            );

            entity.HasIndex(e => e.UcrUsrId, "ix_ucr_usr_id");

            entity.HasIndex(e => e.UcrUsrId, "uq_user_credential_usr_id").IsUnique();

            entity
                .Property(e => e.UcrChangedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Última alteração.")
                .HasColumnName("ucr_changed_at");
            entity
                .Property(e => e.UcrCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("ucr_created_at");
            entity
                .Property(e => e.UcrCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("ucr_created_by");
            entity.Property(e => e.UcrId).HasComment("Identificador.").HasColumnName("ucr_id");
            entity
                .Property(e => e.UcrPinHash)
                .HasMaxLength(200)
                .HasComment("Hash do PIN (PBKDF2).")
                .HasColumnName("ucr_pin_hash");
            entity
                .Property(e => e.UcrRowVersion)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("ucr_row_version");
            entity
                .Property(e => e.UcrTwoFactorEnabled)
                .HasComment("Segundo fator ativo.")
                .HasColumnName("ucr_two_factor_enabled");
            entity
                .Property(e => e.UcrUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("ucr_updated_at");
            entity
                .Property(e => e.UcrUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("ucr_updated_by");
            entity.Property(e => e.UcrUsrId).HasComment("Utilizador.").HasColumnName("ucr_usr_id");

            entity
                .HasOne(d => d.UcrUsr)
                .WithOne(p => p.UserCredential)
                .HasForeignKey<UserCredential>(d => d.UcrUsrId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_user_credential_usr_id");
        });

        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.HasKey(e => e.UrsId).HasName("pk_user_role");

            entity.ToTable("user_role", "plt", tb =>
                tb.HasComment(
                    "Papéis do utilizador — Atribuição de papéis, opcionalmente restringida a uma embarcação."
                )
            );

            entity.HasIndex(e => e.UrsRolCode, "ix_urs_rol_code");

            entity.HasIndex(e => e.UrsUsrId, "ix_urs_usr_id");

            entity.HasIndex(e => e.UrsVslId, "ix_urs_vsl_id");

            entity.Property(e => e.UrsId).HasComment("Identificador.").HasColumnName("urs_id");
            entity
                .Property(e => e.UrsCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("urs_created_at");
            entity
                .Property(e => e.UrsCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("urs_created_by");
            entity
                .Property(e => e.UrsRolCode)
                .HasMaxLength(20)
                .HasComment("Papel.")
                .HasColumnName("urs_rol_code");
            entity
                .Property(e => e.UrsRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("urs_row_version");
            entity
                .Property(e => e.UrsUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("urs_updated_at");
            entity
                .Property(e => e.UrsUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("urs_updated_by");
            entity.Property(e => e.UrsUsrId).HasComment("Utilizador.").HasColumnName("urs_usr_id");
            entity
                .Property(e => e.UrsValidTo)
                .HasComment("Fim da atribuição (nulo = sem fim).")
                .HasColumnName("urs_valid_to");
            entity
                .Property(e => e.UrsVslId)
                .HasComment("Embarcação a que o papel se limita (nulo = todas).")
                .HasColumnName("urs_vsl_id");

            entity
                .HasOne(d => d.UrsRolCodeNavigation)
                .WithMany(p => p.UserRole)
                .HasForeignKey(d => d.UrsRolCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_user_role_rol_code");

            entity
                .HasOne(d => d.UrsUsr)
                .WithMany(p => p.UserRole)
                .HasForeignKey(d => d.UrsUsrId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_user_role_usr_id");

            entity
                .HasOne(d => d.UrsVsl)
                .WithMany(p => p.UserRole)
                .HasForeignKey(d => d.UrsVslId)
                .HasConstraintName("fk_user_role_vsl_id");
        });

        modelBuilder.Entity<Vessel>(entity =>
        {
            entity.HasKey(e => e.VslId).HasName("pk_vessel");

            entity.ToTable("vessel", "fps", tb =>
                tb.HasComment(
                    "Embarcação — Dados de registo, dimensões, capacidade e custo da embarcação. Chave substituta VSL_ID (o número IMO é opcional para navios de pesca < 100 GT e passa a atributo único)."
                )
            );

            entity.HasIndex(e => e.VslCopId, "ix_vsl_cop_id");

            entity.HasIndex(e => e.VslCostCurCode, "ix_vsl_cost_cur_code");

            entity.HasIndex(e => e.VslCowId, "ix_vsl_cow_id");

            entity.HasIndex(e => e.VslFlagCtrCode, "ix_vsl_flag_ctr_code");

            entity.HasIndex(e => e.VslMainFgtId, "ix_vsl_main_fgt_id");

            entity.HasIndex(e => e.VslPhotoAttUid, "ix_vsl_photo_att_uid");

            entity.HasIndex(e => e.VslRegistryPorId, "ix_vsl_registry_por_id");

            entity.HasIndex(e => e.VslVenId, "ix_vsl_ven_id");

            entity.HasIndex(e => e.VslVlcId, "ix_vsl_vlc_id");

            entity.HasIndex(e => e.VslVstId, "ix_vsl_vst_id");

            entity.HasIndex(e => e.VslImoNo, "uq_vessel_imo_no").IsUnique();

            entity.HasIndex(e => e.VslMmsi, "uq_vessel_mmsi").IsUnique();

            entity.HasIndex(e => e.VslRegistrationNo, "uq_vessel_registration_no").IsUnique();

            entity
                .Property(e => e.VslId)
                .HasComment("Identificador interno da embarcação.")
                .HasColumnName("vsl_id");
            entity
                .Property(e => e.VslBreadthM)
                .HasPrecision(6, 2)
                .HasComment("Boca (largura máxima) em metros.")
                .HasColumnName("vsl_breadth_m");
            entity
                .Property(e => e.VslBuilderName)
                .HasMaxLength(100)
                .HasComment("Estaleiro construtor.")
                .HasColumnName("vsl_builder_name");
            entity
                .Property(e => e.VslCallsign)
                .HasMaxLength(10)
                .HasComment("Indicativo internacional de chamada rádio (IRCS).")
                .HasColumnName("vsl_callsign");
            entity
                .Property(e => e.VslCopId)
                .HasComment("Operador atual.")
                .HasColumnName("vsl_cop_id");
            entity
                .Property(e => e.VslCostCurCode)
                .HasMaxLength(3)
                .HasDefaultValueSql("'EUR'::bpchar")
                .IsFixedLength()
                .HasComment("Moeda do custo total.")
                .HasColumnName("vsl_cost_cur_code");
            entity
                .Property(e => e.VslCowId)
                .HasComment("Proprietário registado.")
                .HasColumnName("vsl_cow_id");
            entity
                .Property(e => e.VslCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("vsl_created_at");
            entity
                .Property(e => e.VslCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("vsl_created_by");
            entity
                .Property(e => e.VslCrewCapacity)
                .HasComment("Lotação máxima de pessoas a bordo (tripulação + visitantes).")
                .HasColumnName("vsl_crew_capacity");
            entity
                .Property(e => e.VslDeadweightT)
                .HasPrecision(9, 2)
                .HasComment("Porte bruto em toneladas.")
                .HasColumnName("vsl_deadweight_t");
            entity
                .Property(e => e.VslDepthM)
                .HasPrecision(6, 2)
                .HasComment("Pontal em metros.")
                .HasColumnName("vsl_depth_m");
            entity
                .Property(e => e.VslEnginePowerKw)
                .HasPrecision(8, 2)
                .HasComment("Potência do motor principal em kW.")
                .HasColumnName("vsl_engine_power_kw");
            entity
                .Property(e => e.VslFishHoldCapacityM3)
                .HasPrecision(8, 2)
                .HasComment("Capacidade total dos porões de peixe em m³ (soma dos tanques).")
                .HasColumnName("vsl_fish_hold_capacity_m3");
            entity
                .Property(e => e.VslFlagCtrCode)
                .HasMaxLength(3)
                .HasDefaultValueSql("'AGO'::bpchar")
                .IsFixedLength()
                .HasComment("Bandeira (país de registo).")
                .HasColumnName("vsl_flag_ctr_code");
            entity
                .Property(e => e.VslGrossTonnage)
                .HasPrecision(9, 2)
                .HasComment("Arqueação bruta (GT).")
                .HasColumnName("vsl_gross_tonnage");
            entity
                .Property(e => e.VslHullMaterial)
                .HasMaxLength(20)
                .HasComment("Material do casco (STEEL, WOOD, FIBREGLASS, ALUMINIUM, OTHER).")
                .HasColumnName("vsl_hull_material");
            entity
                .Property(e => e.VslImoNo)
                .HasMaxLength(7)
                .IsFixedLength()
                .HasComment(
                    "Número IMO (7 dígitos com dígito de controlo). Opcional para embarcações não abrangidas."
                )
                .HasColumnName("vsl_imo_no");
            entity
                .Property(e => e.VslIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("vsl_is_active");
            entity
                .Property(e => e.VslLengthOverallM)
                .HasPrecision(6, 2)
                .HasComment("Comprimento fora a fora (LOA) em metros.")
                .HasColumnName("vsl_length_overall_m");
            entity
                .Property(e => e.VslMainFgtId)
                .HasComment("Arte de pesca principal (ISSCFG).")
                .HasColumnName("vsl_main_fgt_id");
            entity
                .Property(e => e.VslMmsi)
                .HasMaxLength(9)
                .IsFixedLength()
                .HasComment(
                    "Maritime Mobile Service Identity (9 dígitos; os 3 primeiros = MID do país)."
                )
                .HasColumnName("vsl_mmsi");
            entity
                .Property(e => e.VslName)
                .HasMaxLength(60)
                .HasComment("Nome da embarcação.")
                .HasColumnName("vsl_name");
            entity
                .Property(e => e.VslNetTonnage)
                .HasPrecision(9, 2)
                .HasComment("Arqueação líquida (NT).")
                .HasColumnName("vsl_net_tonnage");
            entity
                .Property(e => e.VslPhotoAttUid)
                .HasComment("Fotografia principal (anexo).")
                .HasColumnName("vsl_photo_att_uid");
            entity
                .Property(e => e.VslRegistrationNo)
                .HasMaxLength(30)
                .HasComment("Matrícula nacional atribuída pela autoridade marítima.")
                .HasColumnName("vsl_registration_no");
            entity
                .Property(e => e.VslRegistryPorId)
                .HasComment("Porto de registo.")
                .HasColumnName("vsl_registry_por_id");
            entity
                .Property(e => e.VslRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("vsl_row_version");
            entity
                .Property(e => e.VslTotalCost)
                .HasPrecision(18, 2)
                .HasComment("Custo total acumulado (aquisição/construção + eventos CAPEX).")
                .HasColumnName("vsl_total_cost");
            entity
                .Property(e => e.VslUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("vsl_updated_at");
            entity
                .Property(e => e.VslUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("vsl_updated_by");
            entity
                .Property(e => e.VslVenId)
                .HasComment("Tipo de motor principal.")
                .HasColumnName("vsl_ven_id");
            entity
                .Property(e => e.VslVlcId)
                .HasComment("Fase atual do ciclo de vida.")
                .HasColumnName("vsl_vlc_id");
            entity
                .Property(e => e.VslVstId)
                .HasComment("Tipo de embarcação (ISSCFV).")
                .HasColumnName("vsl_vst_id");
            entity
                .Property(e => e.VslYearBuilt)
                .HasComment(
                    "Ano de construção (1900 até ao ano corrente; limite superior validado na aplicação)."
                )
                .HasColumnName("vsl_year_built");

            entity
                .HasOne(d => d.VslCop)
                .WithMany(p => p.Vessel)
                .HasForeignKey(d => d.VslCopId)
                .HasConstraintName("fk_vessel_cop_id");

            entity
                .HasOne(d => d.VslCostCurCodeNavigation)
                .WithMany(p => p.Vessel)
                .HasForeignKey(d => d.VslCostCurCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_vessel_cost_cur_code");

            entity
                .HasOne(d => d.VslCow)
                .WithMany(p => p.Vessel)
                .HasForeignKey(d => d.VslCowId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_vessel_cow_id");

            entity
                .HasOne(d => d.VslFlagCtrCodeNavigation)
                .WithMany(p => p.Vessel)
                .HasForeignKey(d => d.VslFlagCtrCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_vessel_flag_ctr_code");

            entity
                .HasOne(d => d.VslMainFgt)
                .WithMany(p => p.Vessel)
                .HasForeignKey(d => d.VslMainFgtId)
                .HasConstraintName("fk_vessel_main_fgt_id");

            entity
                .HasOne(d => d.VslPhotoAttU)
                .WithMany(p => p.Vessel)
                .HasForeignKey(d => d.VslPhotoAttUid)
                .HasConstraintName("fk_vessel_photo_att_uid");

            entity
                .HasOne(d => d.VslRegistryPor)
                .WithMany(p => p.Vessel)
                .HasForeignKey(d => d.VslRegistryPorId)
                .HasConstraintName("fk_vessel_registry_por_id");

            entity
                .HasOne(d => d.VslVen)
                .WithMany(p => p.Vessel)
                .HasForeignKey(d => d.VslVenId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_vessel_ven_id");

            entity
                .HasOne(d => d.VslVlc)
                .WithMany(p => p.Vessel)
                .HasForeignKey(d => d.VslVlcId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_vessel_vlc_id");

            entity
                .HasOne(d => d.VslVst)
                .WithMany(p => p.Vessel)
                .HasForeignKey(d => d.VslVstId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_vessel_vst_id");
        });

        modelBuilder.Entity<VesselCertificate>(entity =>
        {
            entity.HasKey(e => e.VceId).HasName("pk_vessel_certificate");

            entity.ToTable("vessel_certificate", "fps", tb =>
                tb.HasComment(
                    "Licenças e certificados — Licenças de pesca e certificados da embarcação com validade (base das regras FPL-006 e FPL-007)."
                )
            );

            entity.HasIndex(e => e.VceAuthorizedFgtId, "ix_vce_authorized_fgt_id");

            entity.HasIndex(e => e.VceCetId, "ix_vce_cet_id");

            entity.HasIndex(e => e.VceDocumentAttUid, "ix_vce_document_att_uid");

            entity.HasIndex(e => e.VceFeeCurCode, "ix_vce_fee_cur_code");

            entity.HasIndex(e => e.VceVslId, "ix_vce_vsl_id");

            entity
                .Property(e => e.VceId)
                .HasComment("Identificador da licença/certificado.")
                .HasColumnName("vce_id");
            entity
                .Property(e => e.VceAuthorizedArea)
                .HasMaxLength(200)
                .HasComment("Zona/área autorizada, conforme licença.")
                .HasColumnName("vce_authorized_area");
            entity
                .Property(e => e.VceAuthorizedFgtId)
                .HasComment("Arte de pesca autorizada (licenças de pesca).")
                .HasColumnName("vce_authorized_fgt_id");
            entity
                .Property(e => e.VceCetId)
                .HasComment("Tipo de documento.")
                .HasColumnName("vce_cet_id");
            entity
                .Property(e => e.VceCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("vce_created_at");
            entity
                .Property(e => e.VceCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("vce_created_by");
            entity
                .Property(e => e.VceDocumentAttUid)
                .HasComment("Cópia digital do documento.")
                .HasColumnName("vce_document_att_uid");
            entity
                .Property(e => e.VceFeeAmount)
                .HasPrecision(18, 2)
                .HasComment("Custo da licença (gera despesa no EMS).")
                .HasColumnName("vce_fee_amount");
            entity
                .Property(e => e.VceFeeCurCode)
                .HasMaxLength(3)
                .IsFixedLength()
                .HasComment("Moeda do custo.")
                .HasColumnName("vce_fee_cur_code");
            entity
                .Property(e => e.VceIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("vce_is_active");
            entity
                .Property(e => e.VceIssueDate)
                .HasComment("Data de emissão.")
                .HasColumnName("vce_issue_date");
            entity
                .Property(e => e.VceIssuedBy)
                .HasMaxLength(100)
                .HasComment("Entidade emissora.")
                .HasColumnName("vce_issued_by");
            entity
                .Property(e => e.VceNumber)
                .HasMaxLength(50)
                .HasComment("Número da licença/certificado.")
                .HasColumnName("vce_number");
            entity
                .Property(e => e.VceRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("vce_row_version");
            entity
                .Property(e => e.VceUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("vce_updated_at");
            entity
                .Property(e => e.VceUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("vce_updated_by");
            entity
                .Property(e => e.VceValidFrom)
                .HasComment("Início da validade.")
                .HasColumnName("vce_valid_from");
            entity
                .Property(e => e.VceValidTo)
                .HasComment("Fim da validade.")
                .HasColumnName("vce_valid_to");
            entity.Property(e => e.VceVslId).HasComment("Embarcação.").HasColumnName("vce_vsl_id");

            entity
                .HasOne(d => d.VceAuthorizedFgt)
                .WithMany(p => p.VesselCertificate)
                .HasForeignKey(d => d.VceAuthorizedFgtId)
                .HasConstraintName("fk_vessel_certificate_authorized_fgt_id");

            entity
                .HasOne(d => d.VceCet)
                .WithMany(p => p.VesselCertificate)
                .HasForeignKey(d => d.VceCetId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_vessel_certificate_cet_id");

            entity
                .HasOne(d => d.VceDocumentAttU)
                .WithMany(p => p.VesselCertificate)
                .HasForeignKey(d => d.VceDocumentAttUid)
                .HasConstraintName("fk_vessel_certificate_document_att_uid");

            entity
                .HasOne(d => d.VceFeeCurCodeNavigation)
                .WithMany(p => p.VesselCertificate)
                .HasForeignKey(d => d.VceFeeCurCode)
                .HasConstraintName("fk_vessel_certificate_fee_cur_code");

            entity
                .HasOne(d => d.VceVsl)
                .WithMany(p => p.VesselCertificate)
                .HasForeignKey(d => d.VceVslId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_vessel_certificate_vsl_id");
        });

        modelBuilder.Entity<VesselEngineType>(entity =>
        {
            entity.HasKey(e => e.VenId).HasName("pk_vessel_engine_type");

            entity.ToTable("vessel_engine_type", "fps", tb =>
                tb.HasComment(
                    "Tipo de motor — Tipo de motor instalado. Prefixo corrigido de VET para VEN (colisão com Tipos de Eventos)."
                )
            );

            entity
                .Property(e => e.VenId)
                .HasComment("Identificador do tipo de motor.")
                .HasColumnName("ven_id");
            entity
                .Property(e => e.VenFuelType)
                .HasMaxLength(20)
                .HasComment("Combustível (DIESEL, GASOLINE, OTHER).")
                .HasColumnName("ven_fuel_type");
            entity
                .Property(e => e.VenIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("ven_is_active");
            entity
                .Property(e => e.VenName)
                .HasMaxLength(60)
                .HasComment("Designação (ex.: Diesel interior, Fora de borda a gasolina).")
                .HasColumnName("ven_name");
        });

        modelBuilder.Entity<VesselEquipment>(entity =>
        {
            entity.HasKey(e => e.VeqId).HasName("pk_vessel_equipment");

            entity.ToTable("vessel_equipment", "fps", tb =>
                tb.HasComment("Equipamento — Equipamentos instalados na embarcação.")
            );

            entity.HasIndex(e => e.VeqCurCode, "ix_veq_cur_code");

            entity.HasIndex(e => e.VeqFgtId, "ix_veq_fgt_id");

            entity.HasIndex(e => e.VeqVqtId, "ix_veq_vqt_id");

            entity.HasIndex(e => e.VeqVslId, "ix_veq_vsl_id");

            entity
                .Property(e => e.VeqId)
                .HasComment("Identificador do equipamento.")
                .HasColumnName("veq_id");
            entity
                .Property(e => e.VeqCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("veq_created_at");
            entity
                .Property(e => e.VeqCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("veq_created_by");
            entity
                .Property(e => e.VeqCurCode)
                .HasMaxLength(3)
                .IsFixedLength()
                .HasComment("Moeda do custo.")
                .HasColumnName("veq_cur_code");
            entity
                .Property(e => e.VeqFgtId)
                .HasComment("Arte de pesca (se o equipamento for uma rede/arte).")
                .HasColumnName("veq_fgt_id");
            entity
                .Property(e => e.VeqInstallDate)
                .HasComment("Data de instalação.")
                .HasColumnName("veq_install_date");
            entity
                .Property(e => e.VeqIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("veq_is_active");
            entity
                .Property(e => e.VeqManufacturer)
                .HasMaxLength(60)
                .HasComment("Fabricante.")
                .HasColumnName("veq_manufacturer");
            entity
                .Property(e => e.VeqModel)
                .HasMaxLength(60)
                .HasComment("Modelo.")
                .HasColumnName("veq_model");
            entity
                .Property(e => e.VeqName)
                .HasMaxLength(80)
                .HasComment("Designação do equipamento.")
                .HasColumnName("veq_name");
            entity
                .Property(e => e.VeqNextInspectionDate)
                .HasComment("Próxima inspeção obrigatória.")
                .HasColumnName("veq_next_inspection_date");
            entity
                .Property(e => e.VeqRemarks)
                .HasMaxLength(300)
                .HasComment("Observações.")
                .HasColumnName("veq_remarks");
            entity
                .Property(e => e.VeqRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("veq_row_version");
            entity
                .Property(e => e.VeqSerialNo)
                .HasMaxLength(60)
                .HasComment("Número de série.")
                .HasColumnName("veq_serial_no");
            entity
                .Property(e => e.VeqStatus)
                .HasMaxLength(12)
                .HasDefaultValueSql("'OPERATIONAL'::character varying")
                .HasComment("Estado (substitui os códigos 0,1,3,4 do relatório).")
                .HasColumnName("veq_status");
            entity
                .Property(e => e.VeqTotalCost)
                .HasPrecision(18, 2)
                .HasComment("Custo de aquisição e instalação.")
                .HasColumnName("veq_total_cost");
            entity
                .Property(e => e.VeqUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("veq_updated_at");
            entity
                .Property(e => e.VeqUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("veq_updated_by");
            entity
                .Property(e => e.VeqVqtId)
                .HasComment("Tipo de equipamento.")
                .HasColumnName("veq_vqt_id");
            entity
                .Property(e => e.VeqVslId)
                .HasComment("Embarcação onde está instalado.")
                .HasColumnName("veq_vsl_id");

            entity
                .HasOne(d => d.VeqCurCodeNavigation)
                .WithMany(p => p.VesselEquipment)
                .HasForeignKey(d => d.VeqCurCode)
                .HasConstraintName("fk_vessel_equipment_cur_code");

            entity
                .HasOne(d => d.VeqFgt)
                .WithMany(p => p.VesselEquipment)
                .HasForeignKey(d => d.VeqFgtId)
                .HasConstraintName("fk_vessel_equipment_fgt_id");

            entity
                .HasOne(d => d.VeqVqt)
                .WithMany(p => p.VesselEquipment)
                .HasForeignKey(d => d.VeqVqtId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_vessel_equipment_vqt_id");

            entity
                .HasOne(d => d.VeqVsl)
                .WithMany(p => p.VesselEquipment)
                .HasForeignKey(d => d.VeqVslId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_vessel_equipment_vsl_id");
        });

        modelBuilder.Entity<VesselEquipmentType>(entity =>
        {
            entity.HasKey(e => e.VqtId).HasName("pk_vessel_equipment_type");

            entity.ToTable("vessel_equipment_type", "fps", tb =>
                tb.HasComment(
                    "Tipo de equipamento — Tipos de equipamento por categoria (pesca, navegação, segurança, comunicação, propulsão, refrigeração)."
                )
            );

            entity
                .Property(e => e.VqtId)
                .HasComment("Identificador do tipo.")
                .HasColumnName("vqt_id");
            entity
                .Property(e => e.VqtCategory)
                .HasMaxLength(20)
                .HasComment("Categoria.")
                .HasColumnName("vqt_category");
            entity
                .Property(e => e.VqtIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("vqt_is_active");
            entity
                .Property(e => e.VqtName)
                .HasMaxLength(60)
                .HasComment("Designação (ex.: Sonar, GPS, Rádio VHF, Jangada salva-vidas).")
                .HasColumnName("vqt_name");
            entity
                .Property(e => e.VqtRequiresInspection)
                .HasComment(
                    "Se o equipamento tem inspeções periódicas obrigatórias (ex.: meios de salvação)."
                )
                .HasColumnName("vqt_requires_inspection");
        });

        modelBuilder.Entity<VesselEvents>(entity =>
        {
            entity.HasKey(e => e.VseUid).HasName("pk_vessel_events");

            entity.ToTable("vessel_events", "fps", tb =>
                tb.HasComment(
                    "Eventos da embarcação — Eventos e atividades na vida da embarcação, planeados ou não, com custo e duração."
                )
            );

            entity.HasIndex(e => e.VseCurCode, "ix_vse_cur_code");

            entity.HasIndex(e => e.VseFisUid, "ix_vse_fis_uid");

            entity.HasIndex(e => e.VseOriginDevId, "ix_vse_origin_dev_id");

            entity.HasIndex(e => e.VseVetId, "ix_vse_vet_id");

            entity.HasIndex(e => e.VseVlcId, "ix_vse_vlc_id");

            entity.HasIndex(e => e.VseVslId, "ix_vse_vsl_id");

            entity.HasIndex(e => new { e.VseVslId, e.VseStartAt }, "ix_vse_vsl_start");

            entity
                .Property(e => e.VseUid)
                .HasDefaultValueSql("uuidv7()")
                .HasComment("Identificador do evento (pode ser criado offline a bordo).")
                .HasColumnName("vse_uid");
            entity
                .Property(e => e.VseCostClass)
                .HasMaxLength(5)
                .HasDefaultValueSql("'OPEX'::character varying")
                .HasComment("CAPEX (soma ao custo da embarcação) ou OPEX (custo operacional).")
                .HasColumnName("vse_cost_class");
            entity
                .Property(e => e.VseCostImpact)
                .HasPrecision(18, 2)
                .HasComment("Custo do evento.")
                .HasColumnName("vse_cost_impact");
            entity
                .Property(e => e.VseCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("vse_created_at");
            entity
                .Property(e => e.VseCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("vse_created_by");
            entity
                .Property(e => e.VseCurCode)
                .HasMaxLength(3)
                .IsFixedLength()
                .HasComment("Moeda do custo.")
                .HasColumnName("vse_cur_code");
            entity
                .Property(e => e.VseDescription)
                .HasMaxLength(200)
                .HasComment("Descrição resumida.")
                .HasColumnName("vse_description");
            entity
                .Property(e => e.VseDetailedDescription)
                .HasComment("Descrição detalhada.")
                .HasColumnName("vse_detailed_description");
            entity.Property(e => e.VseEndAt).HasComment("Fim efetivo.").HasColumnName("vse_end_at");
            entity
                .Property(e => e.VseExtraData)
                .HasComment("Atributos adicionais definidos em EVENTS_TYPE_INFO.")
                .HasColumnType("jsonb")
                .HasColumnName("vse_extra_data");
            entity
                .Property(e => e.VseFisUid)
                .HasComment("Pesca durante a qual ocorreu (ex.: avaria no mar).")
                .HasColumnName("vse_fis_uid");
            entity
                .Property(e => e.VseIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("vse_is_deleted");
            entity
                .Property(e => e.VseIsPlanned)
                .HasComment("Se o evento foi planeado.")
                .HasColumnName("vse_is_planned");
            entity
                .Property(e => e.VseLatitude)
                .HasPrecision(9, 6)
                .HasComment("Latitude da ocorrência.")
                .HasColumnName("vse_latitude");
            entity
                .Property(e => e.VseLongitude)
                .HasPrecision(9, 6)
                .HasComment("Longitude da ocorrência.")
                .HasColumnName("vse_longitude");
            entity
                .Property(e => e.VseOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("vse_origin_dev_id");
            entity
                .Property(e => e.VsePlannedEnd)
                .HasComment("Fim planeado.")
                .HasColumnName("vse_planned_end");
            entity
                .Property(e => e.VsePlannedStart)
                .HasComment("Início planeado.")
                .HasColumnName("vse_planned_start");
            entity
                .Property(e => e.VseRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("vse_row_version");
            entity
                .Property(e => e.VseStartAt)
                .HasComment("Início efetivo.")
                .HasColumnName("vse_start_at");
            entity
                .Property(e => e.VseStatus)
                .HasMaxLength(12)
                .HasDefaultValueSql("'PLANNED'::character varying")
                .HasComment("Estado do evento.")
                .HasColumnName("vse_status");
            entity
                .Property(e => e.VseUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("vse_updated_at");
            entity
                .Property(e => e.VseUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("vse_updated_by");
            entity
                .Property(e => e.VseVetId)
                .HasComment("Tipo de evento.")
                .HasColumnName("vse_vet_id");
            entity
                .Property(e => e.VseVlcId)
                .HasComment("Fase do ciclo de vida em que o evento ocorreu.")
                .HasColumnName("vse_vlc_id");
            entity.Property(e => e.VseVslId).HasComment("Embarcação.").HasColumnName("vse_vsl_id");

            entity
                .HasOne(d => d.VseCurCodeNavigation)
                .WithMany(p => p.VesselEvents)
                .HasForeignKey(d => d.VseCurCode)
                .HasConstraintName("fk_vessel_events_cur_code");

            entity
                .HasOne(d => d.VseFisU)
                .WithMany(p => p.VesselEvents)
                .HasForeignKey(d => d.VseFisUid)
                .HasConstraintName("fk_vessel_events_fis_uid");

            entity
                .HasOne(d => d.VseOriginDev)
                .WithMany(p => p.VesselEvents)
                .HasForeignKey(d => d.VseOriginDevId)
                .HasConstraintName("fk_vessel_events_origin_dev_id");

            entity
                .HasOne(d => d.VseVet)
                .WithMany(p => p.VesselEvents)
                .HasForeignKey(d => d.VseVetId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_vessel_events_vet_id");

            entity
                .HasOne(d => d.VseVlc)
                .WithMany(p => p.VesselEvents)
                .HasForeignKey(d => d.VseVlcId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_vessel_events_vlc_id");

            entity
                .HasOne(d => d.VseVsl)
                .WithMany(p => p.VesselEvents)
                .HasForeignKey(d => d.VseVslId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_vessel_events_vsl_id");
        });

        modelBuilder.Entity<VesselEventsType>(entity =>
        {
            entity.HasKey(e => e.VetId).HasName("pk_vessel_events_type");

            entity.ToTable("vessel_events_type", "fps", tb =>
                tb.HasComment(
                    "Tipos de eventos — Tipos de eventos (instalação, licenciamento, manutenção, avaria, incidente, inspeção)."
                )
            );

            entity.HasIndex(e => e.VetDefaultVssId, "ix_vet_default_vss_id");

            entity
                .Property(e => e.VetId)
                .HasComment("Identificador do tipo.")
                .HasColumnName("vet_id");
            entity
                .Property(e => e.VetCategory)
                .HasMaxLength(20)
                .HasComment("Categoria.")
                .HasColumnName("vet_category");
            entity
                .Property(e => e.VetDefaultCostClass)
                .HasMaxLength(5)
                .HasDefaultValueSql("'OPEX'::character varying")
                .HasComment("Classificação de custo por defeito (CAPEX, OPEX, NONE).")
                .HasColumnName("vet_default_cost_class");
            entity
                .Property(e => e.VetDefaultVssId)
                .HasComment(
                    "Estado que o evento impõe à embarcação ao iniciar (ex.: avaria → Avariada)."
                )
                .HasColumnName("vet_default_vss_id");
            entity
                .Property(e => e.VetIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("vet_is_active");
            entity
                .Property(e => e.VetIsMaintenance)
                .HasComment("Se exige detalhe de manutenção (VESSEL_MAINTENANCE_EVENT).")
                .HasColumnName("vet_is_maintenance");
            entity
                .Property(e => e.VetName)
                .HasMaxLength(60)
                .HasComment("Designação.")
                .HasColumnName("vet_name");

            entity
                .HasOne(d => d.VetDefaultVss)
                .WithMany(p => p.VesselEventsType)
                .HasForeignKey(d => d.VetDefaultVssId)
                .HasConstraintName("fk_vessel_events_type_default_vss_id");
        });

        modelBuilder.Entity<VesselLifecycle>(entity =>
        {
            entity.HasKey(e => e.VlcId).HasName("pk_vessel_lifecycle");

            entity.ToTable("vessel_lifecycle", "fps", tb =>
                tb.HasComment(
                    "Ciclo de vida da embarcação — Fases do ciclo de vida (Desenho, Construção, Operação, Fim de vida), segundo Ang et al. (2017)."
                )
            );

            entity.HasIndex(e => e.VlcCode, "uq_vessel_lifecycle_code").IsUnique();

            entity
                .Property(e => e.VlcId)
                .HasComment("Identificador da fase.")
                .HasColumnName("vlc_id");
            entity
                .Property(e => e.VlcCode)
                .HasMaxLength(20)
                .HasComment("Código (DESIGN, CONSTRUCTION, OPERATION, END_OF_LIFE).")
                .HasColumnName("vlc_code");
            entity
                .Property(e => e.VlcNamePt)
                .HasMaxLength(50)
                .HasComment("Designação em português.")
                .HasColumnName("vlc_name_pt");
            entity
                .Property(e => e.VlcSeq)
                .HasComment("Ordem da fase no ciclo de vida.")
                .HasColumnName("vlc_seq");
        });

        modelBuilder.Entity<VesselLifecycleChange>(entity =>
        {
            entity.HasKey(e => e.VlccId).HasName("pk_vessel_lifecycle_change");

            entity.ToTable("vessel_lifecycle_change", "fps", tb =>
                tb.HasComment(
                    "Mudança de ciclo de vida — Transições entre fases do ciclo de vida (regra FPL-001)."
                )
            );

            entity.HasIndex(e => e.VlccFromVlcId, "ix_vlcc_from_vlc_id");

            entity.HasIndex(e => e.VlccToVlcId, "ix_vlcc_to_vlc_id");

            entity.HasIndex(e => e.VlccVslId, "ix_vlcc_vsl_id");

            entity
                .Property(e => e.VlccId)
                .HasComment("Identificador da transição.")
                .HasColumnName("vlcc_id");
            entity
                .Property(e => e.VlccChangedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora da transição.")
                .HasColumnName("vlcc_changed_at");
            entity
                .Property(e => e.VlccCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("vlcc_created_at");
            entity
                .Property(e => e.VlccCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("vlcc_created_by");
            entity
                .Property(e => e.VlccFromVlcId)
                .HasComment("Fase anterior.")
                .HasColumnName("vlcc_from_vlc_id");
            entity
                .Property(e => e.VlccReason)
                .HasMaxLength(300)
                .HasComment("Motivo/observações.")
                .HasColumnName("vlcc_reason");
            entity
                .Property(e => e.VlccRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("vlcc_row_version");
            entity
                .Property(e => e.VlccToVlcId)
                .HasComment("Nova fase.")
                .HasColumnName("vlcc_to_vlc_id");
            entity
                .Property(e => e.VlccUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("vlcc_updated_at");
            entity
                .Property(e => e.VlccUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("vlcc_updated_by");
            entity
                .Property(e => e.VlccVslId)
                .HasComment("Embarcação.")
                .HasColumnName("vlcc_vsl_id");

            entity
                .HasOne(d => d.VlccFromVlc)
                .WithMany(p => p.VesselLifecycleChangeVlccFromVlc)
                .HasForeignKey(d => d.VlccFromVlcId)
                .HasConstraintName("fk_vessel_lifecycle_change_from_vlc_id");

            entity
                .HasOne(d => d.VlccToVlc)
                .WithMany(p => p.VesselLifecycleChangeVlccToVlc)
                .HasForeignKey(d => d.VlccToVlcId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_vessel_lifecycle_change_to_vlc_id");

            entity
                .HasOne(d => d.VlccVsl)
                .WithMany(p => p.VesselLifecycleChange)
                .HasForeignKey(d => d.VlccVslId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_vessel_lifecycle_change_vsl_id");
        });

        modelBuilder.Entity<VesselMaintenanceEvent>(entity =>
        {
            entity.HasKey(e => e.VmeId).HasName("pk_vessel_maintenance_event");

            entity.ToTable("vessel_maintenance_event", "fps", tb =>
                tb.HasComment(
                    "Evento de manutenção — Informação específica de manutenções (extensão 1:1 de VESSEL_EVENTS)."
                )
            );

            entity.HasIndex(e => e.VmeLocationPorId, "ix_vme_location_por_id");

            entity.HasIndex(e => e.VmeOriginDevId, "ix_vme_origin_dev_id");

            entity.HasIndex(e => e.VmeResponsibleEmpId, "ix_vme_responsible_emp_id");

            entity.HasIndex(e => e.VmeSupplierCpyId, "ix_vme_supplier_cpy_id");

            entity.HasIndex(e => e.VmeVseUid, "ix_vme_vse_uid");

            entity.HasIndex(e => e.VmeVseUid, "uq_vessel_maintenance_event_vse_uid").IsUnique();

            entity
                .Property(e => e.VmeId)
                .HasComment("Identificador da manutenção.")
                .HasColumnName("vme_id");
            entity
                .Property(e => e.VmeCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("vme_created_at");
            entity
                .Property(e => e.VmeCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("vme_created_by");
            entity
                .Property(e => e.VmeEngineHours)
                .HasPrecision(10, 1)
                .HasComment("Horas de motor no momento da manutenção.")
                .HasColumnName("vme_engine_hours");
            entity
                .Property(e => e.VmeIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("vme_is_deleted");
            entity
                .Property(e => e.VmeLocationPorId)
                .HasComment("Local onde foi realizada.")
                .HasColumnName("vme_location_por_id");
            entity
                .Property(e => e.VmeMaintenanceType)
                .HasMaxLength(12)
                .HasComment("Tipo segundo EN 13306.")
                .HasColumnName("vme_maintenance_type");
            entity
                .Property(e => e.VmeNextDueDate)
                .HasComment("Data prevista da próxima manutenção preventiva.")
                .HasColumnName("vme_next_due_date");
            entity
                .Property(e => e.VmeNextDueEngineHours)
                .HasPrecision(10, 1)
                .HasComment("Horas de motor previstas para a próxima manutenção.")
                .HasColumnName("vme_next_due_engine_hours");
            entity
                .Property(e => e.VmeOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("vme_origin_dev_id");
            entity
                .Property(e => e.VmeResponsibleEmpId)
                .HasComment("Responsável técnico interno.")
                .HasColumnName("vme_responsible_emp_id");
            entity
                .Property(e => e.VmeResult)
                .HasMaxLength(10)
                .HasComment("Resultado.")
                .HasColumnName("vme_result");
            entity
                .Property(e => e.VmeRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("vme_row_version");
            entity
                .Property(e => e.VmeSupplierCpyId)
                .HasComment("Estaleiro/oficina responsável.")
                .HasColumnName("vme_supplier_cpy_id");
            entity
                .Property(e => e.VmeUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("vme_updated_at");
            entity
                .Property(e => e.VmeUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("vme_updated_by");
            entity
                .Property(e => e.VmeVseUid)
                .HasComment("Evento associado.")
                .HasColumnName("vme_vse_uid");
            entity
                .Property(e => e.VmeWorkOrderNo)
                .HasMaxLength(30)
                .HasComment("Número da ordem de trabalho.")
                .HasColumnName("vme_work_order_no");

            entity
                .HasOne(d => d.VmeLocationPor)
                .WithMany(p => p.VesselMaintenanceEvent)
                .HasForeignKey(d => d.VmeLocationPorId)
                .HasConstraintName("fk_vessel_maintenance_event_location_por_id");

            entity
                .HasOne(d => d.VmeOriginDev)
                .WithMany(p => p.VesselMaintenanceEvent)
                .HasForeignKey(d => d.VmeOriginDevId)
                .HasConstraintName("fk_vessel_maintenance_event_origin_dev_id");

            entity
                .HasOne(d => d.VmeResponsibleEmp)
                .WithMany(p => p.VesselMaintenanceEvent)
                .HasForeignKey(d => d.VmeResponsibleEmpId)
                .HasConstraintName("fk_vessel_maintenance_event_responsible_emp_id");

            entity
                .HasOne(d => d.VmeSupplierCpy)
                .WithMany(p => p.VesselMaintenanceEvent)
                .HasForeignKey(d => d.VmeSupplierCpyId)
                .HasConstraintName("fk_vessel_maintenance_event_supplier_cpy_id");

            entity
                .HasOne(d => d.VmeVseU)
                .WithOne(p => p.VesselMaintenanceEvent)
                .HasForeignKey<VesselMaintenanceEvent>(d => d.VmeVseUid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_vessel_maintenance_event_vse_uid");
        });

        modelBuilder.Entity<VesselMaintenanceEventDetails>(entity =>
        {
            entity.HasKey(e => e.VmedId).HasName("pk_vessel_maintenance_event_details");

            entity.ToTable("vessel_maintenance_event_details", "fps", tb =>
                tb.HasComment(
                    "Detalhes da manutenção — Linhas da manutenção: peças, materiais, mão-de-obra e serviços com custos."
                )
            );

            entity.HasIndex(e => e.VmedCurCode, "ix_vmed_cur_code");

            entity.HasIndex(e => e.VmedExpUid, "ix_vmed_exp_uid");

            entity.HasIndex(e => e.VmedOriginDevId, "ix_vmed_origin_dev_id");

            entity.HasIndex(e => e.VmedUomCode, "ix_vmed_uom_code");

            entity.HasIndex(e => e.VmedVeqId, "ix_vmed_veq_id");

            entity.HasIndex(e => e.VmedVmeId, "ix_vmed_vme_id");

            entity
                .HasIndex(
                    e => new { e.VmedVmeId, e.VmedLineNo },
                    "uq_vessel_maintenance_event_details_vme_id_line_no"
                )
                .IsUnique();

            entity
                .Property(e => e.VmedId)
                .HasComment("Identificador da linha.")
                .HasColumnName("vmed_id");
            entity
                .Property(e => e.VmedCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("vmed_created_at");
            entity
                .Property(e => e.VmedCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("vmed_created_by");
            entity
                .Property(e => e.VmedCurCode)
                .HasMaxLength(3)
                .HasDefaultValueSql("'AOA'::bpchar")
                .IsFixedLength()
                .HasComment("Moeda.")
                .HasColumnName("vmed_cur_code");
            entity
                .Property(e => e.VmedDescription)
                .HasMaxLength(200)
                .HasComment("Descrição do trabalho/material.")
                .HasColumnName("vmed_description");
            entity
                .Property(e => e.VmedExpUid)
                .HasComment("Despesa correspondente no EMS.")
                .HasColumnName("vmed_exp_uid");
            entity
                .Property(e => e.VmedIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("vmed_is_deleted");
            entity
                .Property(e => e.VmedItemType)
                .HasMaxLength(10)
                .HasComment("Tipo de item.")
                .HasColumnName("vmed_item_type");
            entity
                .Property(e => e.VmedLineNo)
                .HasComment("Número da linha.")
                .HasColumnName("vmed_line_no");
            entity
                .Property(e => e.VmedOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("vmed_origin_dev_id");
            entity
                .Property(e => e.VmedQuantity)
                .HasPrecision(14, 3)
                .HasDefaultValue(1m)
                .HasComment("Quantidade.")
                .HasColumnName("vmed_quantity");
            entity
                .Property(e => e.VmedRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("vmed_row_version");
            entity
                .Property(e => e.VmedTotalCost)
                .HasPrecision(18, 2)
                .HasComment("Custo total da linha (quantidade × custo unitário).")
                .HasColumnName("vmed_total_cost");
            entity
                .Property(e => e.VmedUnitCost)
                .HasPrecision(18, 2)
                .HasComment("Custo unitário.")
                .HasColumnName("vmed_unit_cost");
            entity
                .Property(e => e.VmedUomCode)
                .HasMaxLength(3)
                .HasDefaultValueSql("'H87'::character varying")
                .HasComment("Unidade de medida.")
                .HasColumnName("vmed_uom_code");
            entity
                .Property(e => e.VmedUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("vmed_updated_at");
            entity
                .Property(e => e.VmedUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("vmed_updated_by");
            entity
                .Property(e => e.VmedVeqId)
                .HasComment("Equipamento intervencionado.")
                .HasColumnName("vmed_veq_id");
            entity
                .Property(e => e.VmedVmeId)
                .HasComment("Manutenção.")
                .HasColumnName("vmed_vme_id");

            entity
                .HasOne(d => d.VmedCurCodeNavigation)
                .WithMany(p => p.VesselMaintenanceEventDetails)
                .HasForeignKey(d => d.VmedCurCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_vessel_maintenance_event_details_cur_code");

            entity
                .HasOne(d => d.VmedExpU)
                .WithMany(p => p.VesselMaintenanceEventDetails)
                .HasForeignKey(d => d.VmedExpUid)
                .HasConstraintName("fk_vessel_maintenance_event_details_exp_uid");

            entity
                .HasOne(d => d.VmedOriginDev)
                .WithMany(p => p.VesselMaintenanceEventDetails)
                .HasForeignKey(d => d.VmedOriginDevId)
                .HasConstraintName("fk_vessel_maintenance_event_details_origin_dev_id");

            entity
                .HasOne(d => d.VmedUomCodeNavigation)
                .WithMany(p => p.VesselMaintenanceEventDetails)
                .HasForeignKey(d => d.VmedUomCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_vessel_maintenance_event_details_uom_code");

            entity
                .HasOne(d => d.VmedVeq)
                .WithMany(p => p.VesselMaintenanceEventDetails)
                .HasForeignKey(d => d.VmedVeqId)
                .HasConstraintName("fk_vessel_maintenance_event_details_veq_id");

            entity
                .HasOne(d => d.VmedVme)
                .WithMany(p => p.VesselMaintenanceEventDetails)
                .HasForeignKey(d => d.VmedVmeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_vessel_maintenance_event_details_vme_id");
        });

        modelBuilder.Entity<VesselPartners>(entity =>
        {
            entity.HasKey(e => e.VspId).HasName("pk_vessel_partners");

            entity.ToTable("vessel_partners", "fps", tb =>
                tb.HasComment(
                    "Sócios da embarcação — Quotas atuais de cada sócio por embarcação (regras FPL-008 e FPL-009)."
                )
            );

            entity.HasIndex(e => e.VspCapitalCurCode, "ix_vsp_capital_cur_code");

            entity.HasIndex(e => e.VspCppId, "ix_vsp_cpp_id");

            entity.HasIndex(e => e.VspVslId, "ix_vsp_vsl_id");

            entity
                .HasIndex(e => new { e.VspVslId, e.VspCppId }, "ux_vsp_active_partner")
                .IsUnique()
                .HasFilter("vsp_is_active");

            entity
                .Property(e => e.VspId)
                .HasComment("Identificador da quota.")
                .HasColumnName("vsp_id");
            entity
                .Property(e => e.VspCapitalAmount)
                .HasPrecision(18, 2)
                .HasComment("Capital investido pelo sócio.")
                .HasColumnName("vsp_capital_amount");
            entity
                .Property(e => e.VspCapitalCurCode)
                .HasMaxLength(3)
                .IsFixedLength()
                .HasComment("Moeda do capital investido.")
                .HasColumnName("vsp_capital_cur_code");
            entity.Property(e => e.VspCppId).HasComment("Sócio.").HasColumnName("vsp_cpp_id");
            entity
                .Property(e => e.VspCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("vsp_created_at");
            entity
                .Property(e => e.VspCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("vsp_created_by");
            entity
                .Property(e => e.VspEndDate)
                .HasComment("Data de fim da participação (nulo = em vigor).")
                .HasColumnName("vsp_end_date");
            entity
                .Property(e => e.VspIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("vsp_is_active");
            entity
                .Property(e => e.VspRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("vsp_row_version");
            entity
                .Property(e => e.VspSharePercent)
                .HasPrecision(7, 4)
                .HasComment(
                    "Percentagem da participação (0 < x ≤ 100). A soma das quotas ativas de uma embarcação tem de ser 100% (FPL-009)."
                )
                .HasColumnName("vsp_share_percent");
            entity
                .Property(e => e.VspStartDate)
                .HasComment("Data de início da participação.")
                .HasColumnName("vsp_start_date");
            entity
                .Property(e => e.VspUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("vsp_updated_at");
            entity
                .Property(e => e.VspUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("vsp_updated_by");
            entity.Property(e => e.VspVslId).HasComment("Embarcação.").HasColumnName("vsp_vsl_id");

            entity
                .HasOne(d => d.VspCapitalCurCodeNavigation)
                .WithMany(p => p.VesselPartners)
                .HasForeignKey(d => d.VspCapitalCurCode)
                .HasConstraintName("fk_vessel_partners_capital_cur_code");

            entity
                .HasOne(d => d.VspCpp)
                .WithMany(p => p.VesselPartners)
                .HasForeignKey(d => d.VspCppId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_vessel_partners_cpp_id");

            entity
                .HasOne(d => d.VspVsl)
                .WithMany(p => p.VesselPartners)
                .HasForeignKey(d => d.VspVslId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_vessel_partners_vsl_id");
        });

        modelBuilder.Entity<VesselPartnersHistory>(entity =>
        {
            entity.HasKey(e => e.VphId).HasName("pk_vessel_partners_history");

            entity.ToTable("vessel_partners_history", "fps", tb =>
                tb.HasComment(
                    "Histórico de quotas dos sócios — Movimentos nas quotas: entrada/saída de sócios, transferências, aumentos de capital."
                )
            );

            entity.HasIndex(e => e.VphCounterpartyCppId, "ix_vph_counterparty_cpp_id");

            entity.HasIndex(e => e.VphCppId, "ix_vph_cpp_id");

            entity.HasIndex(e => e.VphCurCode, "ix_vph_cur_code");

            entity.HasIndex(e => e.VphDocumentAttUid, "ix_vph_document_att_uid");

            entity.HasIndex(e => e.VphVslId, "ix_vph_vsl_id");

            entity
                .Property(e => e.VphId)
                .HasComment("Identificador do movimento.")
                .HasColumnName("vph_id");
            entity
                .Property(e => e.VphAmount)
                .HasPrecision(18, 2)
                .HasComment("Valor envolvido (preço da transferência ou capital).")
                .HasColumnName("vph_amount");
            entity
                .Property(e => e.VphChangeType)
                .HasMaxLength(20)
                .HasComment("Tipo de movimento.")
                .HasColumnName("vph_change_type");
            entity
                .Property(e => e.VphCounterpartyCppId)
                .HasComment("Sócio contraparte numa transferência.")
                .HasColumnName("vph_counterparty_cpp_id");
            entity
                .Property(e => e.VphCppId)
                .HasComment("Sócio afetado.")
                .HasColumnName("vph_cpp_id");
            entity
                .Property(e => e.VphCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("vph_created_at");
            entity
                .Property(e => e.VphCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("vph_created_by");
            entity
                .Property(e => e.VphCurCode)
                .HasMaxLength(3)
                .IsFixedLength()
                .HasComment("Moeda do valor.")
                .HasColumnName("vph_cur_code");
            entity
                .Property(e => e.VphDocumentAttUid)
                .HasComment("Documento de suporte (acordo, escritura).")
                .HasColumnName("vph_document_att_uid");
            entity
                .Property(e => e.VphEffectiveDate)
                .HasComment("Data de eficácia do movimento.")
                .HasColumnName("vph_effective_date");
            entity
                .Property(e => e.VphNewPercent)
                .HasPrecision(7, 4)
                .HasComment("Percentagem após o movimento.")
                .HasColumnName("vph_new_percent");
            entity
                .Property(e => e.VphOldPercent)
                .HasPrecision(7, 4)
                .HasComment("Percentagem antes do movimento.")
                .HasColumnName("vph_old_percent");
            entity
                .Property(e => e.VphRemarks)
                .HasMaxLength(300)
                .HasComment("Observações.")
                .HasColumnName("vph_remarks");
            entity
                .Property(e => e.VphRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("vph_row_version");
            entity
                .Property(e => e.VphUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("vph_updated_at");
            entity
                .Property(e => e.VphUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("vph_updated_by");
            entity.Property(e => e.VphVslId).HasComment("Embarcação.").HasColumnName("vph_vsl_id");

            entity
                .HasOne(d => d.VphCounterpartyCpp)
                .WithMany(p => p.VesselPartnersHistoryVphCounterpartyCpp)
                .HasForeignKey(d => d.VphCounterpartyCppId)
                .HasConstraintName("fk_vessel_partners_history_counterparty_cpp_id");

            entity
                .HasOne(d => d.VphCpp)
                .WithMany(p => p.VesselPartnersHistoryVphCpp)
                .HasForeignKey(d => d.VphCppId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_vessel_partners_history_cpp_id");

            entity
                .HasOne(d => d.VphCurCodeNavigation)
                .WithMany(p => p.VesselPartnersHistory)
                .HasForeignKey(d => d.VphCurCode)
                .HasConstraintName("fk_vessel_partners_history_cur_code");

            entity
                .HasOne(d => d.VphDocumentAttU)
                .WithMany(p => p.VesselPartnersHistory)
                .HasForeignKey(d => d.VphDocumentAttUid)
                .HasConstraintName("fk_vessel_partners_history_document_att_uid");

            entity
                .HasOne(d => d.VphVsl)
                .WithMany(p => p.VesselPartnersHistory)
                .HasForeignKey(d => d.VphVslId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_vessel_partners_history_vsl_id");
        });

        modelBuilder.Entity<VesselPosition>(entity =>
        {
            entity.HasKey(e => e.VpoId).HasName("pk_vessel_position");

            entity.ToTable("vessel_position", "fps", tb =>
                tb.HasComment(
                    "Posições da embarcação — Trajeto (GPS do tablet ou AIS) com amostragem configurável para poupar dados."
                )
            );

            entity.HasIndex(e => e.VpoFisUid, "ix_vpo_fis_uid");

            entity.HasIndex(e => e.VpoVslId, "ix_vpo_vsl_id");

            entity.HasIndex(e => new { e.VpoVslId, e.VpoRecordedAt }, "ix_vpo_vsl_time");

            entity
                .HasIndex(e => e.VpoDeviceMutationUid, "uq_vessel_position_device_mutation_uid")
                .IsUnique();

            entity.Property(e => e.VpoId).HasComment("Identificador.").HasColumnName("vpo_id");
            entity
                .Property(e => e.VpoCogDeg)
                .HasPrecision(4, 1)
                .HasComment("Rumo sobre o fundo (graus).")
                .HasColumnName("vpo_cog_deg");
            entity
                .Property(e => e.VpoDeviceMutationUid)
                .HasComment("Identificador gerado no dispositivo (idempotência da sincronização).")
                .HasColumnName("vpo_device_mutation_uid");
            entity
                .Property(e => e.VpoFisUid)
                .HasComment("Pesca em curso.")
                .HasColumnName("vpo_fis_uid");
            entity
                .Property(e => e.VpoLatitude)
                .HasPrecision(9, 6)
                .HasComment("Latitude.")
                .HasColumnName("vpo_latitude");
            entity
                .Property(e => e.VpoLongitude)
                .HasPrecision(9, 6)
                .HasComment("Longitude.")
                .HasColumnName("vpo_longitude");
            entity
                .Property(e => e.VpoRecordedAt)
                .HasComment("Instante (UTC).")
                .HasColumnName("vpo_recorded_at");
            entity
                .Property(e => e.VpoSogKn)
                .HasPrecision(4, 1)
                .HasComment("Velocidade sobre o fundo (nós).")
                .HasColumnName("vpo_sog_kn");
            entity
                .Property(e => e.VpoSource)
                .HasMaxLength(10)
                .HasComment("Origem.")
                .HasColumnName("vpo_source");
            entity.Property(e => e.VpoVslId).HasComment("Embarcação.").HasColumnName("vpo_vsl_id");

            entity
                .HasOne(d => d.VpoFisU)
                .WithMany(p => p.VesselPosition)
                .HasForeignKey(d => d.VpoFisUid)
                .HasConstraintName("fk_vessel_position_fis_uid");

            entity
                .HasOne(d => d.VpoVsl)
                .WithMany(p => p.VesselPosition)
                .HasForeignKey(d => d.VpoVslId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_vessel_position_vsl_id");
        });

        modelBuilder.Entity<VesselStatus>(entity =>
        {
            entity.HasKey(e => e.VssId).HasName("pk_vessel_status");

            entity.ToTable("vessel_status", "fps", tb =>
                tb.HasComment(
                    "Estado da embarcação — Estados possíveis por fase de ciclo de vida (na Operação: Operacional, Avariada, Em manutenção, Inoperacional)."
                )
            );

            entity.HasIndex(e => e.VssVlcId, "ix_vss_vlc_id");

            entity.HasIndex(e => e.VssCode, "uq_vessel_status_code").IsUnique();

            entity
                .Property(e => e.VssId)
                .HasComment("Identificador do estado.")
                .HasColumnName("vss_id");
            entity
                .Property(e => e.VssAllowsFishing)
                .HasComment(
                    "Se TRUE, a embarcação pode ter pescas planeadas/iniciadas (regra FPL-002)."
                )
                .HasColumnName("vss_allows_fishing");
            entity
                .Property(e => e.VssCode)
                .HasMaxLength(20)
                .HasComment(
                    "Código (OPERATIONAL, BROKEN_DOWN, IN_MAINTENANCE, INOPERATIONAL, ...)."
                )
                .HasColumnName("vss_code");
            entity
                .Property(e => e.VssNamePt)
                .HasMaxLength(50)
                .HasComment("Designação em português.")
                .HasColumnName("vss_name_pt");
            entity
                .Property(e => e.VssVlcId)
                .HasComment("Fase do ciclo de vida em que o estado é válido.")
                .HasColumnName("vss_vlc_id");

            entity
                .HasOne(d => d.VssVlc)
                .WithMany(p => p.VesselStatus)
                .HasForeignKey(d => d.VssVlcId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_vessel_status_vlc_id");
        });

        modelBuilder.Entity<VesselStatusChange>(entity =>
        {
            entity.HasKey(e => e.VscId).HasName("pk_vessel_status_change");

            entity.ToTable("vessel_status_change", "fps", tb =>
                tb.HasComment(
                    "Mudança de estado da embarcação — Transições de estado (normalmente despoletadas por um evento: manutenção, avaria)."
                )
            );

            entity.HasIndex(e => e.VscFromVssId, "ix_vsc_from_vss_id");

            entity.HasIndex(e => e.VscOriginDevId, "ix_vsc_origin_dev_id");

            entity.HasIndex(e => e.VscToVssId, "ix_vsc_to_vss_id");

            entity.HasIndex(e => e.VscVseUid, "ix_vsc_vse_uid");

            entity.HasIndex(e => e.VscVslId, "ix_vsc_vsl_id");

            entity
                .Property(e => e.VscId)
                .HasComment("Identificador da transição.")
                .HasColumnName("vsc_id");
            entity
                .Property(e => e.VscChangedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora da transição.")
                .HasColumnName("vsc_changed_at");
            entity
                .Property(e => e.VscCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("vsc_created_at");
            entity
                .Property(e => e.VscCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("vsc_created_by");
            entity
                .Property(e => e.VscFromVssId)
                .HasComment("Estado anterior.")
                .HasColumnName("vsc_from_vss_id");
            entity
                .Property(e => e.VscIsDeleted)
                .HasComment(
                    "Marca de eliminação lógica (tombstone) propagada na sincronização offline."
                )
                .HasColumnName("vsc_is_deleted");
            entity
                .Property(e => e.VscOriginDevId)
                .HasComment("Dispositivo onde o registo foi criado.")
                .HasColumnName("vsc_origin_dev_id");
            entity
                .Property(e => e.VscReason)
                .HasMaxLength(300)
                .HasComment("Motivo.")
                .HasColumnName("vsc_reason");
            entity
                .Property(e => e.VscRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("vsc_row_version");
            entity
                .Property(e => e.VscToVssId)
                .HasComment("Novo estado.")
                .HasColumnName("vsc_to_vss_id");
            entity
                .Property(e => e.VscUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("vsc_updated_at");
            entity
                .Property(e => e.VscUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("vsc_updated_by");
            entity
                .Property(e => e.VscVseUid)
                .HasComment("Evento que despoletou a transição.")
                .HasColumnName("vsc_vse_uid");
            entity.Property(e => e.VscVslId).HasComment("Embarcação.").HasColumnName("vsc_vsl_id");

            entity
                .HasOne(d => d.VscFromVss)
                .WithMany(p => p.VesselStatusChangeVscFromVss)
                .HasForeignKey(d => d.VscFromVssId)
                .HasConstraintName("fk_vessel_status_change_from_vss_id");

            entity
                .HasOne(d => d.VscOriginDev)
                .WithMany(p => p.VesselStatusChange)
                .HasForeignKey(d => d.VscOriginDevId)
                .HasConstraintName("fk_vessel_status_change_origin_dev_id");

            entity
                .HasOne(d => d.VscToVss)
                .WithMany(p => p.VesselStatusChangeVscToVss)
                .HasForeignKey(d => d.VscToVssId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_vessel_status_change_to_vss_id");

            entity
                .HasOne(d => d.VscVseU)
                .WithMany(p => p.VesselStatusChange)
                .HasForeignKey(d => d.VscVseUid)
                .HasConstraintName("fk_vessel_status_change_vse_uid");

            entity
                .HasOne(d => d.VscVsl)
                .WithMany(p => p.VesselStatusChange)
                .HasForeignKey(d => d.VscVslId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_vessel_status_change_vsl_id");
        });

        modelBuilder.Entity<VesselTanksDetails>(entity =>
        {
            entity.HasKey(e => e.VtdId).HasName("pk_vessel_tanks_details");

            entity.ToTable("vessel_tanks_details", "fps", tb =>
                tb.HasComment(
                    "Detalhes dos tanques — Tanques/porões da embarcação, dimensões e tipo de conservação."
                )
            );

            entity.HasIndex(e => e.VtdVslId, "ix_vtd_vsl_id");

            entity
                .Property(e => e.VtdId)
                .HasComment("Identificador do tanque.")
                .HasColumnName("vtd_id");
            entity
                .Property(e => e.VtdCreatedAt)
                .HasDefaultValueSql("now()")
                .HasComment("Data/hora (UTC) de criação do registo.")
                .HasColumnName("vtd_created_at");
            entity
                .Property(e => e.VtdCreatedBy)
                .HasComment("Utilizador que criou o registo.")
                .HasColumnName("vtd_created_by");
            entity
                .Property(e => e.VtdHeightM)
                .HasPrecision(6, 2)
                .HasComment("Altura em metros.")
                .HasColumnName("vtd_height_m");
            entity
                .Property(e => e.VtdIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("vtd_is_active");
            entity
                .Property(e => e.VtdKgPerM3)
                .HasPrecision(8, 2)
                .HasComment(
                    "Fator de conversão volume→peso usado na estimativa de produção (específico do tanque e conservação)."
                )
                .HasColumnName("vtd_kg_per_m3");
            entity
                .Property(e => e.VtdLengthM)
                .HasPrecision(6, 2)
                .HasComment("Comprimento em metros.")
                .HasColumnName("vtd_length_m");
            entity
                .Property(e => e.VtdName)
                .HasMaxLength(40)
                .HasComment("Designação (ex.: Porão 1 BB).")
                .HasColumnName("vtd_name");
            entity
                .Property(e => e.VtdPreservation)
                .HasMaxLength(10)
                .HasDefaultValueSql("'NONE'::character varying")
                .HasComment(
                    "Conservação: NONE, ICE (gelo), RSW (água do mar refrigerada), CSW (água do mar arrefecida), FREEZER."
                )
                .HasColumnName("vtd_preservation");
            entity
                .Property(e => e.VtdRowVersion)
                .HasDefaultValue(1)
                .HasComment("Versão da linha para controlo de concorrência otimista.")
                .HasColumnName("vtd_row_version");
            entity
                .Property(e => e.VtdTankType)
                .HasMaxLength(12)
                .HasComment("Tipo de tanque.")
                .HasColumnName("vtd_tank_type");
            entity
                .Property(e => e.VtdUpdatedAt)
                .HasComment("Data/hora (UTC) da última alteração.")
                .HasColumnName("vtd_updated_at");
            entity
                .Property(e => e.VtdUpdatedBy)
                .HasComment("Utilizador que fez a última alteração.")
                .HasColumnName("vtd_updated_by");
            entity
                .Property(e => e.VtdVolumeM3)
                .HasPrecision(8, 3)
                .HasComment("Volume útil em m³ (medido ou calculado).")
                .HasColumnName("vtd_volume_m3");
            entity.Property(e => e.VtdVslId).HasComment("Embarcação.").HasColumnName("vtd_vsl_id");
            entity
                .Property(e => e.VtdWidthM)
                .HasPrecision(6, 2)
                .HasComment("Largura em metros.")
                .HasColumnName("vtd_width_m");

            entity
                .HasOne(d => d.VtdVsl)
                .WithMany(p => p.VesselTanksDetails)
                .HasForeignKey(d => d.VtdVslId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_vessel_tanks_details_vsl_id");
        });

        modelBuilder.Entity<VesselType>(entity =>
        {
            entity.HasKey(e => e.VstId).HasName("pk_vessel_type");

            entity.ToTable("vessel_type", "fps", tb =>
                tb.HasComment(
                    "Tipo de embarcação — Classificação do tipo de embarcação de pesca (ex.: cercador com retenida)."
                )
            );

            entity
                .Property(e => e.VstId)
                .HasComment("Identificador do tipo.")
                .HasColumnName("vst_id");
            entity
                .Property(e => e.VstIsActive)
                .HasDefaultValue(true)
                .HasComment("Indica se o registo está ativo (desativação lógica para auditoria).")
                .HasColumnName("vst_is_active");
            entity
                .Property(e => e.VstIsscfvAbbrev)
                .HasMaxLength(5)
                .HasComment("Abreviatura padrão ISSCFV.")
                .HasColumnName("vst_isscfv_abbrev");
            entity
                .Property(e => e.VstIsscfvCode)
                .HasMaxLength(10)
                .HasComment("Código ISSCFV (FAO CWP).")
                .HasColumnName("vst_isscfv_code");
            entity
                .Property(e => e.VstName)
                .HasMaxLength(80)
                .HasComment("Designação em português.")
                .HasColumnName("vst_name");
        });

        modelBuilder.Entity<VwCrewActivity>(entity =>
        {
            entity.HasNoKey().ToView("vw_crew_activity", "fps");

            entity.Property(e => e.DaysAtSea).HasColumnName("days_at_sea");
            entity.Property(e => e.EmpFullName).HasMaxLength(150).HasColumnName("emp_full_name");
            entity.Property(e => e.EmpId).HasColumnName("emp_id");
            entity.Property(e => e.HoursAtSea).HasColumnName("hours_at_sea");
            entity.Property(e => e.Month).HasColumnName("month");
            entity.Property(e => e.Trips).HasColumnName("trips");
        });

        modelBuilder.Entity<VwExpenseCost>(entity =>
        {
            entity.HasNoKey().ToView("vw_expense_cost", "ems");

            entity.Property(e => e.CostAoa).HasColumnName("cost_aoa");
            entity.Property(e => e.DeductibleVatAoa).HasColumnName("deductible_vat_aoa");
            entity
                .Property(e => e.ExpAmountAoa)
                .HasPrecision(18, 2)
                .HasColumnName("exp_amount_aoa");
            entity.Property(e => e.ExpCctId).HasColumnName("exp_cct_id");
            entity.Property(e => e.ExpCode).HasMaxLength(20).HasColumnName("exp_code");
            entity.Property(e => e.ExpCostClass).HasMaxLength(5).HasColumnName("exp_cost_class");
            entity.Property(e => e.ExpCsuId).HasColumnName("exp_csu_id");
            entity
                .Property(e => e.ExpCurCode)
                .HasMaxLength(3)
                .IsFixedLength()
                .HasColumnName("exp_cur_code");
            entity.Property(e => e.ExpExcId).HasColumnName("exp_exc_id");
            entity.Property(e => e.ExpExpenseDate).HasColumnName("exp_expense_date");
            entity.Property(e => e.ExpFisUid).HasColumnName("exp_fis_uid");
            entity
                .Property(e => e.ExpGrossAmount)
                .HasPrecision(18, 2)
                .HasColumnName("exp_gross_amount");
            entity.Property(e => e.ExpStatus).HasMaxLength(10).HasColumnName("exp_status");
            entity.Property(e => e.ExpUid).HasColumnName("exp_uid");
            entity.Property(e => e.ExpVslId).HasColumnName("exp_vsl_id");
            entity.Property(e => e.PaidAmount).HasColumnName("paid_amount");
        });

        modelBuilder.Entity<VwFleetStatus>(entity =>
        {
            entity.HasNoKey().ToView("vw_fleet_status", "fps");

            entity
                .Property(e => e.LastPreventiveMaintenance)
                .HasColumnName("last_preventive_maintenance");
            entity.Property(e => e.NextMaintenanceDue).HasColumnName("next_maintenance_due");
            entity.Property(e => e.NextRequiredDocExpiry).HasColumnName("next_required_doc_expiry");
            entity.Property(e => e.VslId).HasColumnName("vsl_id");
            entity.Property(e => e.VslName).HasMaxLength(60).HasColumnName("vsl_name");
            entity
                .Property(e => e.VslRegistrationNo)
                .HasMaxLength(30)
                .HasColumnName("vsl_registration_no");
            entity.Property(e => e.VssAllowsFishing).HasColumnName("vss_allows_fishing");
            entity.Property(e => e.VssCode).HasMaxLength(20).HasColumnName("vss_code");
            entity.Property(e => e.VssNamePt).HasMaxLength(50).HasColumnName("vss_name_pt");
        });

        modelBuilder.Entity<VwLandingBalance>(entity =>
        {
            entity.HasNoKey().ToView("vw_landing_balance", "fss");

            entity.Property(e => e.CrewBoxes).HasColumnName("crew_boxes");
            entity.Property(e => e.LandedBoxes).HasPrecision(7, 1).HasColumnName("landed_boxes");
            entity.Property(e => e.LndCode).HasMaxLength(20).HasColumnName("lnd_code");
            entity.Property(e => e.LndLandedAt).HasColumnName("lnd_landed_at");
            entity.Property(e => e.LndUid).HasColumnName("lnd_uid");
            entity.Property(e => e.OtherBoxes).HasColumnName("other_boxes");
            entity.Property(e => e.PrdId).HasColumnName("prd_id");
            entity.Property(e => e.RemainingBoxes).HasColumnName("remaining_boxes");
            entity.Property(e => e.SoldBoxes).HasColumnName("sold_boxes");
            entity.Property(e => e.SupportBoatBoxes).HasColumnName("support_boat_boxes");
        });

        modelBuilder.Entity<VwOpenItems>(entity =>
        {
            entity.HasNoKey().ToView("vw_open_items", "fss");

            entity.Property(e => e.BuyUid).HasColumnName("buy_uid");
            entity.Property(e => e.CreditedAmount).HasColumnName("credited_amount");
            entity.Property(e => e.DaysOverdue).HasColumnName("days_overdue");
            entity.Property(e => e.OpenAmount).HasColumnName("open_amount");
            entity.Property(e => e.PaidAmount).HasColumnName("paid_amount");
            entity.Property(e => e.SdcDocumentDate).HasColumnName("sdc_document_date");
            entity.Property(e => e.SdcDocumentNo).HasMaxLength(60).HasColumnName("sdc_document_no");
            entity.Property(e => e.SdcDueDate).HasColumnName("sdc_due_date");
            entity
                .Property(e => e.SdcGrossTotal)
                .HasPrecision(18, 2)
                .HasColumnName("sdc_gross_total");
            entity.Property(e => e.SdcUid).HasColumnName("sdc_uid");
        });

        modelBuilder.Entity<VwReceivablesAging>(entity =>
        {
            entity.HasNoKey().ToView("vw_receivables_aging", "fss");

            entity.Property(e => e.AvailableCredit).HasColumnName("available_credit");
            entity.Property(e => e.BuyCode).HasMaxLength(15).HasColumnName("buy_code");
            entity
                .Property(e => e.BuyCreditLimit)
                .HasPrecision(18, 2)
                .HasColumnName("buy_credit_limit");
            entity.Property(e => e.BuyFullName).HasMaxLength(150).HasColumnName("buy_full_name");
            entity.Property(e => e.BuyUid).HasColumnName("buy_uid");
            entity.Property(e => e.NotDue).HasColumnName("not_due");
            entity.Property(e => e.Overdue130).HasColumnName("overdue_1_30");
            entity.Property(e => e.Overdue3160).HasColumnName("overdue_31_60");
            entity.Property(e => e.Overdue6190).HasColumnName("overdue_61_90");
            entity.Property(e => e.Overdue90Plus).HasColumnName("overdue_90_plus");
            entity.Property(e => e.TotalOpen).HasColumnName("total_open");
        });

        modelBuilder.Entity<VwTripEconomics>(entity =>
        {
            entity.HasNoKey().ToView("vw_trip_economics", "emd");

            entity.Property(e => e.CpueKgPerDay).HasColumnName("cpue_kg_per_day");
            entity.Property(e => e.DaysAtSea).HasColumnName("days_at_sea");
            entity.Property(e => e.DirectCosts).HasColumnName("direct_costs");
            entity.Property(e => e.EstCatchKg).HasColumnName("est_catch_kg");
            entity.Property(e => e.FisCode).HasMaxLength(20).HasColumnName("fis_code");
            entity.Property(e => e.FisUid).HasColumnName("fis_uid");
            entity.Property(e => e.FisVslId).HasColumnName("fis_vsl_id");
            entity.Property(e => e.FuelLitres).HasColumnName("fuel_litres");
            entity.Property(e => e.Margin).HasColumnName("margin");
            entity.Property(e => e.MarginPct).HasColumnName("margin_pct");
            entity.Property(e => e.RevenueNet).HasColumnName("revenue_net");
            entity.Property(e => e.TripDate).HasColumnName("trip_date");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
