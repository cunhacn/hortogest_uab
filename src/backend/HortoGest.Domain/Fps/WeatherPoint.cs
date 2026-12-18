/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Domain.Fps;

/// <summary>Previsão meteorológica de um ponto: vento e rajada em nós, ondas em metros.</summary>
public sealed record WeatherPoint(DateTime At, decimal Wind, decimal Wave, decimal? Gust);
