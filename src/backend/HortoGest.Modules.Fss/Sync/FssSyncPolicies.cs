/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Platform.Sync;
using HortoGest.Platform.Sync.Contracts;

namespace HortoGest.Modules.Fss.Sync;

/// <summary>Tabelas que o POS recebe e envia (FSS-RN-003). Documentos e recibos chegam por comandos completos (cabeçalho + linhas + pagamentos).</summary>
public sealed class FssSyncPolicies : IConfigureSyncRegistry
{
    public void Configure(SyncRegistry r)
    {
        const string P = FssModule.Pos;
        static HashSet<string> Cols(params string[] c) => [.. c];
        r.Add(
            new SyncTablePolicy(
                "BUYER",
                P,
                "IU",
                Cols(
                    "buy_code",
                    "buy_full_name",
                    "buy_nickname",
                    "buy_sex",
                    "buy_tax_id",
                    "buy_idt_id",
                    "buy_id_doc_no",
                    "buy_phone1",
                    "buy_phone2",
                    "buy_market_name"
                ),
                null,
                null,
                Global: true
            )
        );
        r.Add(new SyncTablePolicy("PRODUCT_PRICE", P, "", null, null, null, Global: true));
        r.Add(new SyncTablePolicy("LANDING", P, "", null, null, null, Global: true));
        r.Add(
            new SyncTablePolicy(
                "SALES_DOCUMENT",
                P,
                "",
                null,
                null,
                null,
                DeviceColumn: "sdc_origin_dev_id"
            )
        );
        r.Add(
            new SyncTablePolicy(
                "PAYMENT",
                P,
                "",
                null,
                null,
                null,
                DeviceColumn: "pay_origin_dev_id"
            )
        );
        // v2: certificação recebida para leitura e impressões enviadas pelo POS (UC-FSS-14, em nome do PrintService)
        r.Add(
            new SyncTablePolicy(
                "DOCUMENT_CERTIFICATION",
                P,
                "",
                null,
                null,
                null,
                DeviceColumn: "dce_origin_dev_id"
            )
        );
        r.Add(
            new SyncTablePolicy(
                "PRINT_RECORD",
                P,
                "I",
                null,
                null,
                null,
                ParentDevice: new("prr_sdc_uid", "SALES_DOCUMENT", "sdc_origin_dev_id")
            )
        );
        r.Add(
            new SyncTablePolicy(
                "CASH_SESSION",
                P,
                "IU",
                Cols(
                    "css_dev_id",
                    "css_operator_usr_id",
                    "css_lnd_uid",
                    "css_opened_at",
                    "css_opening_float",
                    "css_closed_at",
                    "css_counted_cash",
                    "css_status",
                    "css_remarks"
                ),
                null,
                null,
                DeviceColumn: "css_dev_id"
            )
        );
        r.Add(
            new SyncTablePolicy(
                "CASH_MOVEMENT",
                P,
                "I",
                null,
                null,
                null,
                ParentDevice: new("csm_css_uid", "CASH_SESSION", "css_dev_id")
            )
        );
    }
}
