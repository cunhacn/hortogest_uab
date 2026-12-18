/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using Microsoft.AspNetCore.Authorization;

namespace HortoGest.Platform.Security;

public static class Policies
{
    public const string Mfa = "mfa"; // autenticado e com 2FA ativo
    public const string Admin = "admin";
    public const string FpsRead = "fps.read";
    public const string FpsWrite = "fps.write"; // embarcações, eventos, pessoal, planeamento
    public const string FpsPartners = "fps.partners";
    public const string FpsOnboard = "fps.onboard"; // operações de bordo (mestre)
    public const string FssRead = "fss.read"; // consulta de vendas, compradores, relatórios
    public const string FssSell = "fss.sell"; // vender, receber, desembarques, caixa
    public const string FssFinance = "fss.finance"; // anular, notas de crédito, verificar caixa, reconciliar
    public const string FssCredit = "fss.credit"; // autorizar crédito e preços (Direção)
    public const string FssFiscal = "fss.fiscal"; // séries AGT, chaves, SAF-T
    public const string EmsRead = "ems.read"; // consultar despesas, remunerações, resultados e relatórios
    public const string EmsRegister = "ems.register"; // registar e submeter despesas (qualquer perfil operacional)
    public const string EmsFinance = "ems.finance"; // pagar, fornecedores, remunerações, adiantamentos, AGT, recorrentes
    public const string EmsManagement = "ems.management"; // aprovar remunerações e distribuição de resultados
    public const string EmsConfig = "ems.config"; // categorias, centros de custo, regras de aprovação, tabela do IRT
    public const string EmdRead = "emd.read"; // painel, séries, comparações, painéis e alertas dos indicadores
    public const string EmdConfig = "emd.config"; // catálogo de indicadores, metas e recálculo

    public static void Configure(AuthorizationOptions o)
    {
        AuthorizationPolicyBuilder Base() =>
            new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .RequireClaim(Claims.Mfa, "true");
        o.AddPolicy(Mfa, Base().Build());
        o.AddPolicy(Admin, Base().RequireRole(Roles.Admin).Build());
        o.AddPolicy(
            FpsRead,
            Base()
                .RequireRole(
                    Roles.Admin,
                    Roles.Management,
                    Roles.FleetManager,
                    Roles.Master,
                    Roles.Finance,
                    Roles.Accountant,
                    Roles.SalesOperator
                )
                .Build()
        );
        o.AddPolicy(FpsWrite, Base().RequireRole(Roles.Management, Roles.FleetManager).Build());
        o.AddPolicy(FpsPartners, Base().RequireRole(Roles.Management).Build());
        o.AddPolicy(
            FpsOnboard,
            Base().RequireRole(Roles.Master, Roles.FleetManager, Roles.Management).Build()
        );
        o.AddPolicy(
            FssRead,
            Base()
                .RequireRole(
                    Roles.Admin,
                    Roles.Management,
                    Roles.SalesOperator,
                    Roles.Finance,
                    Roles.Accountant
                )
                .Build()
        );
        o.AddPolicy(
            FssSell,
            Base().RequireRole(Roles.Management, Roles.SalesOperator, Roles.Finance).Build()
        );
        o.AddPolicy(FssFinance, Base().RequireRole(Roles.Management, Roles.Finance).Build());
        o.AddPolicy(FssCredit, Base().RequireRole(Roles.Management).Build());
        o.AddPolicy(
            FssFiscal,
            Base().RequireRole(Roles.Admin, Roles.Accountant, Roles.Finance).Build()
        );
        o.AddPolicy(
            EmsRead,
            Base()
                .RequireRole(
                    Roles.Admin,
                    Roles.Management,
                    Roles.Finance,
                    Roles.Accountant,
                    Roles.FleetManager
                )
                .Build()
        );
        o.AddPolicy(
            EmsRegister,
            Base()
                .RequireRole(
                    Roles.Management,
                    Roles.Finance,
                    Roles.FleetManager,
                    Roles.Master,
                    Roles.SalesOperator
                )
                .Build()
        );
        o.AddPolicy(EmsFinance, Base().RequireRole(Roles.Management, Roles.Finance).Build());
        o.AddPolicy(EmsManagement, Base().RequireRole(Roles.Management).Build());
        o.AddPolicy(
            EmsConfig,
            Base().RequireRole(Roles.Admin, Roles.Management, Roles.Finance).Build()
        );
        o.AddPolicy(
            EmdRead,
            Base()
                .RequireRole(
                    Roles.Admin,
                    Roles.Management,
                    Roles.Finance,
                    Roles.Accountant,
                    Roles.FleetManager
                )
                .Build()
        );
        o.AddPolicy(EmdConfig, Base().RequireRole(Roles.Admin, Roles.Management).Build());
    }
}
