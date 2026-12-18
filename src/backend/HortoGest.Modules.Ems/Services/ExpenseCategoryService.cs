/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Ownership;

namespace HortoGest.Modules.Ems.Services;

/// <summary>UC-EMS-05a — categorias de despesa (ems.EXPENSE_CATEGORY, EMS-RF-005): os endpoints de manutenção confirmam as alterações com <see cref="OwnerService.CommitAsync"/>.</summary>
[UseCase("UC-EMS-05a")]
[Owns(typeof(ExpenseCategory))]
public sealed class ExpenseCategoryService(HortoGestDbContext db) : OwnerService(db) { }
