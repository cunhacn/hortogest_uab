/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Data.Common;

namespace HortoGest.Infrastructure.Persistence;

/// <summary>
/// Base de dados MySQL concreta: cadeia de ligação (já com a base), nome da base e versão do servidor (o provider do EF Core
/// precisa dela para gerar SQL compatível; omissão: 8.4).
/// </summary>
public sealed record DatabaseTarget(
    string ConnectionString,
    string DatabaseName,
    string? ServerVersion = null
)
{
    public override string ToString() => $"MySQL · {DatabaseName}";

    /// <summary>A cadeia de ligação sem a palavra-passe (para registos e mensagens).</summary>
    public string Redacted
    {
        get
        {
            var b = new DbConnectionStringBuilder { ConnectionString = ConnectionString };
            foreach (var k in new[] { "Password", "Pwd", "password", "pwd" })
                if (b.ContainsKey(k))
                    b[k] = "***";
            return b.ConnectionString;
        }
    }
}
