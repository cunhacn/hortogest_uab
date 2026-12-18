/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using Testcontainers.MySql;

namespace HortoGest.Api.Tests.Support;

/// <summary>
/// Servidor MySQL efémero (Testcontainers, imagem mysql:8.4) para correr a suíte de integração sem instalar nada (requer
/// Docker). Se <c>HORTOGEST_TEST_CS</c> estiver definida usa-se esse servidor em vez do contentor.
/// </summary>
public static class MySqlContainer
{
    private static string? _server;
    private static readonly object Gate = new();

    public static readonly string Password = TestPassword.New();

    /// <summary>Ligação ao servidor (sem base).</summary>
    public static string Server
    {
        get
        {
            lock (Gate)
            {
                if (_server is not null)
                    return _server;
                var c = new MySqlBuilder("mysql:8.4")
                    .WithUsername("root")
                    .WithPassword(Password)
                    .Build();
                c.StartAsync().GetAwaiter().GetResult();
                _server = new MySqlConnector.MySqlConnectionStringBuilder(c.GetConnectionString())
                {
                    Database = "",
                }.ConnectionString;
                return _server;
            }
        }
    }
}
