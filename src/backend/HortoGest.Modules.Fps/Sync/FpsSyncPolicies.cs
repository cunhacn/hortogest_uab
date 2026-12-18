/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Platform.Sync;
using HortoGest.Platform.Sync.Contracts;

namespace HortoGest.Modules.Fps.Sync;

/// <summary>Tabelas que a app de bordo (TABLET) recebe e pode alterar (ADR-006); cada escrita é feita em nome do serviço dono (ADR-PLT-05).</summary>
public sealed class FpsSyncPolicies : IConfigureSyncRegistry
{
    public void Configure(SyncRegistry r)
    {
        const string T = "TABLET";
        static HashSet<string> Cols(params string[] c) => new(c, StringComparer.OrdinalIgnoreCase);
        // a pesca e a escala chegam ao tablet só para leitura; as alterações v1 (estado, presenças) são convertidas em factos
        // pelos tratamentos próprios (FishingV1Handler, FishingCrewV1Handler — ADR-054)
        r.Add(new SyncTablePolicy("FISHING", T, "", null, "fis_vsl_id", null));
        r.Add(new SyncTablePolicy("FISHING_CREW", T, "", null, null, "fsc_fis_uid"));
        // v2: factos da execução, enviados por comando (DepartureSyncHandler, CompletionSyncHandler) e recebidos para leitura
        r.Add(new SyncTablePolicy("FISHING_DEPARTURE", T, "", null, null, "fdp_fis_uid"));
        r.Add(new SyncTablePolicy("FISHING_COMPLETION", T, "", null, null, "fcm_fis_uid"));
        r.Add(new SyncTablePolicy("FISHING_CANCELLATION", T, "", null, null, "fcn_fis_uid"));
        r.Add(new SyncTablePolicy("FISHING_VISITOR", T, "IUD", null, null, "fsv_fis_uid"));
        r.Add(
            new SyncTablePolicy(
                "FISHING_SUPPORT_BOATS",
                T,
                "U",
                Cols("fsb_skipper_name", "fsb_crew_count"),
                null,
                "fsb_fis_uid"
            )
        );
        r.Add(new SyncTablePolicy("FISHING_DETAILS", T, "IU", null, null, "fsd_fis_uid"));
        r.Add(new SyncTablePolicy("FISHING_OPERATION", T, "IUD", null, null, "fop_fis_uid"));
        r.Add(new SyncTablePolicy("FISHING_TANKS_VOLUMES", T, "IUD", null, null, "ftv_fis_uid"));
        r.Add(
            new SyncTablePolicy(
                "FISHING_PRODUCTION_ALLOCATIONS",
                T,
                "IUD",
                null,
                null,
                "fpa_fis_uid"
            )
        );
        r.Add(
            new SyncTablePolicy(
                "VESSEL_EVENTS",
                T,
                "I",
                Cols(
                    "vse_vsl_id",
                    "vse_vet_id",
                    "vse_vlc_id",
                    "vse_description",
                    "vse_detailed_description",
                    "vse_status",
                    "vse_start_at",
                    "vse_fis_uid",
                    "vse_latitude",
                    "vse_longitude",
                    "vse_cost_class"
                ),
                "vse_vsl_id",
                null
            )
        );
        r.Add(new SyncTablePolicy("VESSEL_POSITION", T, "I", null, "vpo_vsl_id", null));
    }
}
