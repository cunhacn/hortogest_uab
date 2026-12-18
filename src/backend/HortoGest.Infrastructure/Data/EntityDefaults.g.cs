/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
// <auto-gerado> por tools/gen_entity_defaults.py — não editar à mão.

namespace HortoGest.Infrastructure.Data.Entities.Core
{
    public partial class AdminSubdivision
    {
        public AdminSubdivision()
        {
            SubIsActive = true;
        }
    }

    public partial class Attachment
    {
        public Attachment()
        {
            AttUploadStatus = "PENDING";
            AttIsDeleted = false;
        }
    }

    public partial class Bank
    {
        public Bank()
        {
            BnkCtrCode = "AGO";
            BnkIsActive = true;
        }
    }

    public partial class BankAccount
    {
        public BankAccount()
        {
            BkaCurCode = "AOA";
            BkaIsPrimary = false;
            BkaIsActive = true;
        }
    }

    public partial class Company
    {
        public Company()
        {
            CpyPartyType = 'O';
            CpyCtrCode = "AGO";
            CpyIsActive = true;
        }
    }

    public partial class Country
    {
        public Country()
        {
            CtrIsActive = true;
        }
    }

    public partial class Currency
    {
        public Currency()
        {
            CurMinorUnit = 2;
            CurIsActive = true;
        }
    }

    public partial class ExchangeRate
    {
        public ExchangeRate()
        {
            ExrSource = "BNA";
        }
    }

    public partial class IdDocumentType
    {
        public IdDocumentType()
        {
            IdtIsActive = true;
        }
    }

    public partial class Port
    {
        public Port()
        {
            PorCtrCode = "AGO";
            PorIsActive = true;
        }
    }

    public partial class PortType
    {
        public PortType()
        {
            PtyIsActive = true;
        }
    }

    public partial class UnitOfMeasure
    {
        public UnitOfMeasure()
        {
            UomIsActive = true;
        }
    }
}

namespace HortoGest.Infrastructure.Data.Entities.Emd
{
    public partial class Dashboard
    {
        public Dashboard()
        {
            DshIsShared = false;
            DshIsDefault = false;
        }
    }

    public partial class KpiDefinition
    {
        public KpiDefinition()
        {
            KpiIsActive = true;
        }
    }
}

namespace HortoGest.Infrastructure.Data.Entities.Ems
{
    public partial class ApprovalRule
    {
        public ApprovalRule()
        {
            AprMinAmountAoa = 0m;
            AprApprovalLevel = 1;
            AprIsActive = true;
        }
    }

    public partial class CompanySupplier
    {
        public CompanySupplier()
        {
            CsuPaymentTermDays = 0;
            CsuIsActive = true;
        }
    }

    public partial class CostCenter
    {
        public CostCenter()
        {
            CctIsActive = true;
        }
    }

    public partial class Expense
    {
        public Expense()
        {
            ExpSupplierDocType = "FT";
            ExpTaxAmount = 0m;
            ExpCurCode = "AOA";
            ExpExchangeRate = 1m;
            ExpCostClass = "OPEX";
            ExpSubmissionRound = 0;
            ExpOrigin = "MANUAL";
            ExpIsDeleted = false;
        }
    }

    public partial class ExpenseApproval
    {
        public ExpenseApproval()
        {
            EapIsFinal = false;
        }
    }

    public partial class ExpenseCategory
    {
        public ExpenseCategory()
        {
            ExcDefaultCostClass = "OPEX";
            ExcRequiresVessel = false;
            ExcRequiresFishing = false;
            ExcRequiresReceipt = true;
            ExcIsCommonTripCost = true;
            ExcIsActive = true;
        }
    }

    public partial class ExpensePayment
    {
        public ExpensePayment()
        {
            EpyIsDeleted = false;
        }
    }

    public partial class RecurringExpense
    {
        public RecurringExpense()
        {
            RexCurCode = "AOA";
            RexIsActive = true;
        }
    }

    public partial class EmployeeAdvance
    {
        public EmployeeAdvance()
        {
            EadIsDeleted = false;
        }
    }

    public partial class IrtBracket
    {
        public IrtBracket()
        {
            ItbFixedAoa = 0m;
            ItbExcessOverAoa = 0m;
        }
    }

    public partial class PayrollItem
    {
        public PayrollItem()
        {
            PyiTaxableAmount = 0m;
            PyiInssEmployee = 0m;
            PyiInssEmployer = 0m;
            PyiIrtAmount = 0m;
        }
    }

    public partial class PayrollRun
    {
        public PayrollRun()
        {
            PyrTotalEmployerInss = 0m;
            PyrStatus = "DRAFT";
            PyrTotalGross = 0m;
            PyrTotalNet = 0m;
        }
    }

    public partial class ProfitDistribution
    {
        public ProfitDistribution()
        {
            PdsRetainedAoa = 0m;
            PdsStatus = "DRAFT";
        }
    }

    public partial class SupplierInvoiceCheck
    {
        public SupplierInvoiceCheck()
        {
            SicDeductibleTaxPct = 0m;
        }
    }
}

namespace HortoGest.Infrastructure.Data.Entities.Fps
{
    public partial class CertificateType
    {
        public CertificateType()
        {
            CetRequiredForFishing = false;
            CetRenewalLeadDays = 30;
            CetIsActive = true;
        }
    }

    public partial class CompanyOperator
    {
        public CompanyOperator()
        {
            CopIsActive = true;
        }
    }

    public partial class CompanyOwner
    {
        public CompanyOwner()
        {
            CowIsActive = true;
        }
    }

    public partial class CompanyPartner
    {
        public CompanyPartner()
        {
            CppIsActive = true;
        }
    }

    public partial class EventsTypeInfo
    {
        public EventsTypeInfo()
        {
            EtiIsRequired = false;
            EtiSeq = 0;
            EtiIsActive = true;
        }
    }

    public partial class FishingGearType
    {
        public FishingGearType()
        {
            FgtIsActive = true;
        }
    }

    public partial class Vessel
    {
        public Vessel()
        {
            VslFlagCtrCode = "AGO";
            VslTotalCost = 0m;
            VslCostCurCode = "EUR";
            VslIsActive = true;
        }
    }

    public partial class VesselCertificate
    {
        public VesselCertificate()
        {
            VceIsActive = true;
        }
    }

    public partial class VesselEngineType
    {
        public VesselEngineType()
        {
            VenIsActive = true;
        }
    }

    public partial class VesselEquipment
    {
        public VesselEquipment()
        {
            VeqTotalCost = 0m;
            VeqStatus = "OPERATIONAL";
            VeqIsActive = true;
        }
    }

    public partial class VesselEquipmentType
    {
        public VesselEquipmentType()
        {
            VqtRequiresInspection = false;
            VqtIsActive = true;
        }
    }

    public partial class VesselEvents
    {
        public VesselEvents()
        {
            VseIsPlanned = false;
            VseStatus = "PLANNED";
            VseCostImpact = 0m;
            VseCostClass = "OPEX";
            VseIsDeleted = false;
        }
    }

    public partial class VesselEventsType
    {
        public VesselEventsType()
        {
            VetIsMaintenance = false;
            VetDefaultCostClass = "OPEX";
            VetIsActive = true;
        }
    }

    public partial class VesselMaintenanceEvent
    {
        public VesselMaintenanceEvent()
        {
            VmeIsDeleted = false;
        }
    }

    public partial class VesselMaintenanceEventDetails
    {
        public VesselMaintenanceEventDetails()
        {
            VmedQuantity = 1m;
            VmedUomCode = "H87";
            VmedUnitCost = 0m;
            VmedTotalCost = 0m;
            VmedCurCode = "AOA";
            VmedIsDeleted = false;
        }
    }

    public partial class VesselPartners
    {
        public VesselPartners()
        {
            VspIsActive = true;
        }
    }

    public partial class VesselPartnersHistory
    {
        public VesselPartnersHistory()
        {
            VphOldPercent = 0m;
            VphNewPercent = 0m;
        }
    }

    public partial class VesselStatus
    {
        public VesselStatus()
        {
            VssAllowsFishing = false;
        }
    }

    public partial class VesselStatusChange
    {
        public VesselStatusChange()
        {
            VscIsDeleted = false;
        }
    }

    public partial class VesselTanksDetails
    {
        public VesselTanksDetails()
        {
            VtdPreservation = "NONE";
            VtdIsActive = true;
        }
    }

    public partial class VesselType
    {
        public VesselType()
        {
            VstIsActive = true;
        }
    }

    public partial class Employee
    {
        public Employee()
        {
            EmpSex = 0;
            EmpNationalityCtrCode = "AGO";
            EmpStatus = "ACTIVE";
            EmpBaseSalary = 0m;
            EmpSalaryCurCode = "AOA";
            EmpIsActive = true;
        }
    }

    public partial class EmployeeAbsence
    {
        public EmployeeAbsence()
        {
            EabIsDeleted = false;
        }
    }

    public partial class EmployeeJobCategory
    {
        public EmployeeJobCategory()
        {
            EjcIsCrew = true;
            EjcCanBeMaster = false;
            EjcDefaultSharePoints = 1m;
            EjcIsActive = true;
        }
    }

    public partial class EmployeeType
    {
        public EmployeeType()
        {
            EptIsActive = true;
        }
    }

    public partial class Boats
    {
        public Boats()
        {
            BtsIsActive = true;
        }
    }

    public partial class ClimateInfo
    {
        public ClimateInfo()
        {
            CliIsObserved = false;
        }
    }

    public partial class Fish
    {
        public Fish()
        {
            FshIsPelagic = true;
            FshIsActive = true;
        }
    }

    public partial class FishFamily
    {
        public FishFamily()
        {
            FsfIsActive = true;
        }
    }

    public partial class Fishing
    {
        public Fishing()
        {
            FisIsDeleted = false;
        }
    }

    public partial class FishingArea
    {
        public FishingArea()
        {
            FiaFaoAreaCode = "47";
            FiaIsActive = true;
        }
    }

    public partial class FishingCrew
    {
        public FishingCrew()
        {
            FscIsDeleted = false;
        }
    }

    public partial class FishingDetails
    {
        public FishingDetails()
        {
            FsdIsDeleted = false;
        }
    }

    public partial class FishingOperation
    {
        public FishingOperation()
        {
            FopEstimatedCatchKg = 0m;
            FopResult = "SUCCESS";
            FopIsDeleted = false;
        }
    }

    public partial class FishingProductionAllocations
    {
        public FishingProductionAllocations()
        {
            FpaBoxes = 0m;
            FpaIsDeleted = false;
        }
    }

    public partial class FishingSupportBoats
    {
        public FishingSupportBoats()
        {
            FsbPaymentType = "FISH";
            FsbAgreedAmount = 0m;
            FsbCurCode = "AOA";
            FsbAgreedBoxes = 0m;
            FsbIsDeleted = false;
        }
    }

    public partial class FishingTanksVolumes
    {
        public FishingTanksVolumes()
        {
            FtvIsDeleted = false;
        }
    }

    public partial class FishingVisitor
    {
        public FishingVisitor()
        {
            FsvIsDeleted = false;
        }
    }

    public partial class SeaCurrentsInfo
    {
        public SeaCurrentsInfo()
        {
            SciSource = "OPEN_METEO";
        }
    }

    public partial class FishingDeparture
    {
        public FishingDeparture()
        {
            FdpIsDeleted = false;
        }
    }

    public partial class DepartureAttendance
    {
        public DepartureAttendance()
        {
            DatPresent = true;
            DatLastMinute = false;
            DatIsDeleted = false;
        }
    }

    public partial class FishingCompletion
    {
        public FishingCompletion()
        {
            FcmIsDeleted = false;
        }
    }

    public partial class FishingCancellation
    {
        public FishingCancellation()
        {
            FcnSource = "MANUAL";
            FcnIsDeleted = false;
        }
    }
}

namespace HortoGest.Infrastructure.Data.Entities.Fss
{
    public partial class Buyer
    {
        public Buyer()
        {
            BuySex = 0;
            BuyIsActive = true;
            BuyIsDeleted = false;
        }
    }

    public partial class InvoiceSeries
    {
        public InvoiceSeries()
        {
            SerEstablishmentNo = "SEDE";
            SerIsContingency = false;
            SerFirstNo = 1;
            SerStatus = "REQUESTED";
        }
    }

    public partial class Payment
    {
        public Payment()
        {
            PayCurCode = "AOA";
            PayStatus = "CONFIRMED";
            PayIsDeleted = false;
        }
    }

    public partial class PaymentAllocation
    {
        public PaymentAllocation()
        {
            PalIsDeleted = false;
        }
    }

    public partial class PaymentMethod
    {
        public PaymentMethod()
        {
            PmtRequiresReference = false;
            PmtIsCash = false;
            PmtIsActive = true;
        }
    }

    public partial class Product
    {
        public Product()
        {
            PrdPresentation = "FRESH_WHOLE";
            PrdUomCode = "BX";
            PrdIsActive = true;
        }
    }

    public partial class ProductPrice
    {
        public ProductPrice()
        {
            PrcCurCode = "AOA";
            PrcIsDeleted = false;
        }
    }

    public partial class SalesDocument
    {
        public SalesDocument()
        {
            SdcCustomerCountry = "AO";
            SdcPaymentTerms = "CASH";
            SdcCurCode = "AOA";
            SdcIsDeleted = false;
        }
    }

    public partial class SalesDocumentLine
    {
        public SalesDocumentLine()
        {
            SdlDiscountAmount = 0m;
            SdlSettlementAmount = 0m;
            SdlIsDeleted = false;
        }
    }

    public partial class TaxExemptionReason
    {
        public TaxExemptionReason()
        {
            TxeIsActive = true;
        }
    }

    public partial class TaxRate
    {
        public TaxRate()
        {
            TxrRegion = "AO";
        }
    }

    public partial class Landing
    {
        public Landing()
        {
            LndIsDeleted = false;
        }
    }

    public partial class LandingItem
    {
        public LandingItem()
        {
            LniIsDeleted = false;
        }
    }

    public partial class CashMovement
    {
        public CashMovement()
        {
            CsmIsDeleted = false;
        }
    }

    public partial class CashSession
    {
        public CashSession()
        {
            CssOpeningFloat = 0m;
            CssStatus = "OPEN";
            CssIsDeleted = false;
        }
    }

    public partial class AgtSubmission
    {
        public AgtSubmission()
        {
            AgsValidationStatus = "SENT";
        }
    }

    public partial class AgtSubmissionDocument
    {
        public AgtSubmissionDocument()
        {
            AgdResult = "PENDING";
        }
    }

    public partial class BuyerCredit
    {
        public BuyerCredit()
        {
            BcrIsDeleted = false;
        }
    }

    public partial class LotClosure
    {
        public LotClosure()
        {
            LclIsDeleted = false;
        }
    }

    public partial class LotClosureItem
    {
        public LotClosureItem()
        {
            LciIsDeleted = false;
        }
    }

    public partial class DocumentCertification
    {
        public DocumentCertification()
        {
            DceIsContingency = false;
            DceIsDeleted = false;
        }
    }

    public partial class PrintRecord
    {
        public PrintRecord()
        {
            PrrChannel = "POS";
            PrrIsDeleted = false;
        }
    }
}

namespace HortoGest.Infrastructure.Data.Entities.Plt
{
    public partial class AppUser
    {
        public AppUser()
        {
            UsrLocale = "pt-AO";
            UsrTimeZone = "Africa/Luanda";
            UsrIsActive = true;
        }
    }

    public partial class Device
    {
        public Device()
        {
            DevIsActive = true;
        }
    }

    public partial class ExternalApiConfig
    {
        public ExternalApiConfig()
        {
            ExaPollIntervalMin = 180;
            ExaIsActive = true;
        }
    }

    public partial class Notification
    {
        public Notification()
        {
            NtfSeverity = "INFO";
            NtfStatus = "QUEUED";
        }
    }

    public partial class OutboxMessage
    {
        public OutboxMessage()
        {
            ObxAttempts = 0;
        }
    }

    public partial class SyncCheckpoint
    {
        public SyncCheckpoint()
        {
            SycLastPulledChgId = 0;
        }
    }

    public partial class SyncInbox
    {
        public SyncInbox()
        {
            SyiStatus = "RECEIVED";
        }
    }

    public partial class UserCredential
    {
        public UserCredential()
        {
            UcrTwoFactorEnabled = false;
        }
    }

    public partial class BackupRecord
    {
        public BackupRecord()
        {
            BkrResult = "RUNNING";
        }
    }
}

namespace HortoGest.Infrastructure.Data.Entities
{
    internal static class EntityDefaultsIndex
    {
        /// <summary>Propriedades cujo DEFAULT é aplicado pelo construtor (o EF não deve usar o DEFAULT da BD).</summary>
        public static readonly (string Entity, string Property)[] Properties =
        [
            ("AdminSubdivision", "SubIsActive"),
            ("Attachment", "AttUploadStatus"),
            ("Attachment", "AttIsDeleted"),
            ("Bank", "BnkCtrCode"),
            ("Bank", "BnkIsActive"),
            ("BankAccount", "BkaCurCode"),
            ("BankAccount", "BkaIsPrimary"),
            ("BankAccount", "BkaIsActive"),
            ("Company", "CpyPartyType"),
            ("Company", "CpyCtrCode"),
            ("Company", "CpyIsActive"),
            ("Country", "CtrIsActive"),
            ("Currency", "CurMinorUnit"),
            ("Currency", "CurIsActive"),
            ("ExchangeRate", "ExrSource"),
            ("IdDocumentType", "IdtIsActive"),
            ("Port", "PorCtrCode"),
            ("Port", "PorIsActive"),
            ("PortType", "PtyIsActive"),
            ("UnitOfMeasure", "UomIsActive"),
            ("AppUser", "UsrLocale"),
            ("AppUser", "UsrTimeZone"),
            ("AppUser", "UsrIsActive"),
            ("Device", "DevIsActive"),
            ("ExternalApiConfig", "ExaPollIntervalMin"),
            ("ExternalApiConfig", "ExaIsActive"),
            ("Notification", "NtfSeverity"),
            ("Notification", "NtfStatus"),
            ("OutboxMessage", "ObxAttempts"),
            ("SyncCheckpoint", "SycLastPulledChgId"),
            ("SyncInbox", "SyiStatus"),
            ("UserCredential", "UcrTwoFactorEnabled"),
            ("BackupRecord", "BkrResult"),
            ("CertificateType", "CetRequiredForFishing"),
            ("CertificateType", "CetRenewalLeadDays"),
            ("CertificateType", "CetIsActive"),
            ("CompanyOperator", "CopIsActive"),
            ("CompanyOwner", "CowIsActive"),
            ("CompanyPartner", "CppIsActive"),
            ("EventsTypeInfo", "EtiIsRequired"),
            ("EventsTypeInfo", "EtiSeq"),
            ("EventsTypeInfo", "EtiIsActive"),
            ("FishingGearType", "FgtIsActive"),
            ("Vessel", "VslFlagCtrCode"),
            ("Vessel", "VslTotalCost"),
            ("Vessel", "VslCostCurCode"),
            ("Vessel", "VslIsActive"),
            ("VesselCertificate", "VceIsActive"),
            ("VesselEngineType", "VenIsActive"),
            ("VesselEquipment", "VeqTotalCost"),
            ("VesselEquipment", "VeqStatus"),
            ("VesselEquipment", "VeqIsActive"),
            ("VesselEquipmentType", "VqtRequiresInspection"),
            ("VesselEquipmentType", "VqtIsActive"),
            ("VesselEvents", "VseIsPlanned"),
            ("VesselEvents", "VseStatus"),
            ("VesselEvents", "VseCostImpact"),
            ("VesselEvents", "VseCostClass"),
            ("VesselEvents", "VseIsDeleted"),
            ("VesselEventsType", "VetIsMaintenance"),
            ("VesselEventsType", "VetDefaultCostClass"),
            ("VesselEventsType", "VetIsActive"),
            ("VesselMaintenanceEvent", "VmeIsDeleted"),
            ("VesselMaintenanceEventDetails", "VmedQuantity"),
            ("VesselMaintenanceEventDetails", "VmedUomCode"),
            ("VesselMaintenanceEventDetails", "VmedUnitCost"),
            ("VesselMaintenanceEventDetails", "VmedTotalCost"),
            ("VesselMaintenanceEventDetails", "VmedCurCode"),
            ("VesselMaintenanceEventDetails", "VmedIsDeleted"),
            ("VesselPartners", "VspIsActive"),
            ("VesselPartnersHistory", "VphOldPercent"),
            ("VesselPartnersHistory", "VphNewPercent"),
            ("VesselStatus", "VssAllowsFishing"),
            ("VesselStatusChange", "VscIsDeleted"),
            ("VesselTanksDetails", "VtdPreservation"),
            ("VesselTanksDetails", "VtdIsActive"),
            ("VesselType", "VstIsActive"),
            ("Employee", "EmpSex"),
            ("Employee", "EmpNationalityCtrCode"),
            ("Employee", "EmpStatus"),
            ("Employee", "EmpBaseSalary"),
            ("Employee", "EmpSalaryCurCode"),
            ("Employee", "EmpIsActive"),
            ("EmployeeAbsence", "EabIsDeleted"),
            ("EmployeeJobCategory", "EjcIsCrew"),
            ("EmployeeJobCategory", "EjcCanBeMaster"),
            ("EmployeeJobCategory", "EjcDefaultSharePoints"),
            ("EmployeeJobCategory", "EjcIsActive"),
            ("EmployeeType", "EptIsActive"),
            ("Boats", "BtsIsActive"),
            ("ClimateInfo", "CliIsObserved"),
            ("Fish", "FshIsPelagic"),
            ("Fish", "FshIsActive"),
            ("FishFamily", "FsfIsActive"),
            ("Fishing", "FisIsDeleted"),
            ("FishingArea", "FiaFaoAreaCode"),
            ("FishingArea", "FiaIsActive"),
            ("FishingCrew", "FscIsDeleted"),
            ("FishingDetails", "FsdIsDeleted"),
            ("FishingOperation", "FopEstimatedCatchKg"),
            ("FishingOperation", "FopResult"),
            ("FishingOperation", "FopIsDeleted"),
            ("FishingProductionAllocations", "FpaBoxes"),
            ("FishingProductionAllocations", "FpaIsDeleted"),
            ("FishingSupportBoats", "FsbPaymentType"),
            ("FishingSupportBoats", "FsbAgreedAmount"),
            ("FishingSupportBoats", "FsbCurCode"),
            ("FishingSupportBoats", "FsbAgreedBoxes"),
            ("FishingSupportBoats", "FsbIsDeleted"),
            ("FishingTanksVolumes", "FtvIsDeleted"),
            ("FishingVisitor", "FsvIsDeleted"),
            ("SeaCurrentsInfo", "SciSource"),
            ("FishingDeparture", "FdpIsDeleted"),
            ("DepartureAttendance", "DatPresent"),
            ("DepartureAttendance", "DatLastMinute"),
            ("DepartureAttendance", "DatIsDeleted"),
            ("FishingCompletion", "FcmIsDeleted"),
            ("FishingCancellation", "FcnSource"),
            ("FishingCancellation", "FcnIsDeleted"),
            ("Buyer", "BuySex"),
            ("Buyer", "BuyIsActive"),
            ("Buyer", "BuyIsDeleted"),
            ("InvoiceSeries", "SerEstablishmentNo"),
            ("InvoiceSeries", "SerIsContingency"),
            ("InvoiceSeries", "SerFirstNo"),
            ("InvoiceSeries", "SerStatus"),
            ("Payment", "PayCurCode"),
            ("Payment", "PayStatus"),
            ("Payment", "PayIsDeleted"),
            ("PaymentAllocation", "PalIsDeleted"),
            ("PaymentMethod", "PmtRequiresReference"),
            ("PaymentMethod", "PmtIsCash"),
            ("PaymentMethod", "PmtIsActive"),
            ("Product", "PrdPresentation"),
            ("Product", "PrdUomCode"),
            ("Product", "PrdIsActive"),
            ("ProductPrice", "PrcCurCode"),
            ("ProductPrice", "PrcIsDeleted"),
            ("SalesDocument", "SdcCustomerCountry"),
            ("SalesDocument", "SdcPaymentTerms"),
            ("SalesDocument", "SdcCurCode"),
            ("SalesDocument", "SdcIsDeleted"),
            ("SalesDocumentLine", "SdlDiscountAmount"),
            ("SalesDocumentLine", "SdlSettlementAmount"),
            ("SalesDocumentLine", "SdlIsDeleted"),
            ("TaxExemptionReason", "TxeIsActive"),
            ("TaxRate", "TxrRegion"),
            ("Landing", "LndIsDeleted"),
            ("LandingItem", "LniIsDeleted"),
            ("CashMovement", "CsmIsDeleted"),
            ("CashSession", "CssOpeningFloat"),
            ("CashSession", "CssStatus"),
            ("CashSession", "CssIsDeleted"),
            ("AgtSubmission", "AgsValidationStatus"),
            ("AgtSubmissionDocument", "AgdResult"),
            ("BuyerCredit", "BcrIsDeleted"),
            ("LotClosure", "LclIsDeleted"),
            ("LotClosureItem", "LciIsDeleted"),
            ("DocumentCertification", "DceIsContingency"),
            ("DocumentCertification", "DceIsDeleted"),
            ("PrintRecord", "PrrChannel"),
            ("PrintRecord", "PrrIsDeleted"),
            ("ApprovalRule", "AprMinAmountAoa"),
            ("ApprovalRule", "AprApprovalLevel"),
            ("ApprovalRule", "AprIsActive"),
            ("CompanySupplier", "CsuPaymentTermDays"),
            ("CompanySupplier", "CsuIsActive"),
            ("CostCenter", "CctIsActive"),
            ("Expense", "ExpSupplierDocType"),
            ("Expense", "ExpTaxAmount"),
            ("Expense", "ExpCurCode"),
            ("Expense", "ExpExchangeRate"),
            ("Expense", "ExpCostClass"),
            ("Expense", "ExpSubmissionRound"),
            ("Expense", "ExpOrigin"),
            ("Expense", "ExpIsDeleted"),
            ("ExpenseApproval", "EapIsFinal"),
            ("ExpenseCategory", "ExcDefaultCostClass"),
            ("ExpenseCategory", "ExcRequiresVessel"),
            ("ExpenseCategory", "ExcRequiresFishing"),
            ("ExpenseCategory", "ExcRequiresReceipt"),
            ("ExpenseCategory", "ExcIsCommonTripCost"),
            ("ExpenseCategory", "ExcIsActive"),
            ("ExpensePayment", "EpyIsDeleted"),
            ("RecurringExpense", "RexCurCode"),
            ("RecurringExpense", "RexIsActive"),
            ("EmployeeAdvance", "EadIsDeleted"),
            ("IrtBracket", "ItbFixedAoa"),
            ("IrtBracket", "ItbExcessOverAoa"),
            ("PayrollItem", "PyiTaxableAmount"),
            ("PayrollItem", "PyiInssEmployee"),
            ("PayrollItem", "PyiInssEmployer"),
            ("PayrollItem", "PyiIrtAmount"),
            ("PayrollRun", "PyrTotalEmployerInss"),
            ("PayrollRun", "PyrStatus"),
            ("PayrollRun", "PyrTotalGross"),
            ("PayrollRun", "PyrTotalNet"),
            ("ProfitDistribution", "PdsRetainedAoa"),
            ("ProfitDistribution", "PdsStatus"),
            ("SupplierInvoiceCheck", "SicDeductibleTaxPct"),
            ("Dashboard", "DshIsShared"),
            ("Dashboard", "DshIsDefault"),
            ("KpiDefinition", "KpiIsActive"),
        ];
    }
}
