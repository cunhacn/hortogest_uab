/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Modules.Emd;
using HortoGest.Modules.Ems;
using HortoGest.Modules.Fps;
using HortoGest.Modules.Fss;
using HortoGest.Platform;
using HortoGest.Worker.Jobs;
using Quartz;

// Worker HortoGest (ADR-012): tarefas periódicas e publicação do outbox, separado da API para escalar e falhar de forma independente.
var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddPlatform(builder.Configuration, web: false);
builder.Services.AddFps(builder.Configuration);
builder.Services.AddFss(builder.Configuration);
builder.Services.AddEms();
builder.Services.AddEmd();

// fuso resolvido de forma portátil (Windows sem ICU não conhece "Africa/Luanda")
var tz = HortoGest.Domain.Shared.TimeZones.Find(builder.Configuration["HortoGest:TimeZone"]);
builder.Services.AddQuartz(q =>
{
    void Job<T>(string name, string cron)
        where T : IJob
    {
        var key = new JobKey(name);
        q.AddJob<T>(key, j => j.StoreDurably());
        q.AddTrigger(t =>
            t.ForJob(key)
                .WithIdentity(name + ".trigger")
                .WithCronSchedule(cron, c => c.InTimeZone(tz))
        );
    }
    Job<OutboxJob>("plt.outbox", "0/10 * * * * ?"); // a cada 10 s
    Job<CancelOverduePendingJob>("fps.cancel-overdue", "0 0/15 * * * ?"); // FPL-005
    Job<WeatherJob>("fps.weather", "0 5 * * * ?"); // FPS-RF-006 (hora a hora)
    Job<ExpiryAlertsJob>("fps.expiry-alerts", "0 0 7 * * ?"); // FPS-RF-001.f, FPL-010 (diário, 07:00)
    Job<AgtJob>("fss.agt", "0 0/2 * * * ?"); // FSSR-005: comunicação à AGT a cada 2 min
    Job<CreditBlockJob>("fss.credit-block", "0 30 6 * * ?"); // FSSR-003 (diário, 06:30)
    Job<ReconcileReminderJob>("fss.reconcile", "0 0 8 * * ?"); // FSSR-010 (diário, 08:00)
    Job<EmsDailyJob>("ems.daily", "0 15 6 * * ?"); // EMS-RF-006 recorrentes, despesas sugeridas, vencimentos (diário, 06:15)
    Job<EmdRecalcJob>("emd.recalc", "0 40 5 * * ?"); // UC-EMD-08 instantâneos dos indicadores (diário, 05:40)
    Job<EmdAlertsJob>("emd.alerts", "0 50 5 * * ?"); // UC-EMD-06 alertas das metas (diário, 05:50)
});
builder.Services.AddQuartzHostedService(o => o.WaitForJobsToComplete = true);
builder.Build().Run();
