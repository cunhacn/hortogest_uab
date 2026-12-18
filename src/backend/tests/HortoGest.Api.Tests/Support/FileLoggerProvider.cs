/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using Microsoft.Extensions.Logging;

namespace HortoGest.Api.Tests.Support;

/// <summary>Registo dos erros do servidor durante os testes (bin/.../api-tests.log).</summary>
public sealed class FileLoggerProvider(string path) : ILoggerProvider
{
    private static readonly Lock Gate = new();

    public ILogger CreateLogger(string category) => new L(path, category);

    public void Dispose() { }

    private sealed class L(string path, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel level) => level >= LogLevel.Warning;

        public void Log<TState>(
            LogLevel level,
            EventId id,
            TState state,
            Exception? ex,
            Func<TState, Exception?, string> fmt
        )
        {
            if (!IsEnabled(level))
                return;
            lock (Gate)
                File.AppendAllText(
                    path,
                    $"{DateTime.Now:HH:mm:ss} {level} {category}: {fmt(state, ex)}\n{ex}\n"
                );
        }
    }
}
