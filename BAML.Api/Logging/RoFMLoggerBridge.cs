using Microsoft.Extensions.Logging;
using RoFMLogger;

namespace BAML.Api.Logging
{
    /// <summary>
    /// Bridges ILogger&lt;T&gt; (used by controllers) onto the RoFMLogger instance,
    /// so controller log output lands in the same rolling log files as everything else.
    /// </summary>
    public sealed class RoFMLoggerBridge<T> : ILogger<T>
    {
        private readonly IRollingFileMemoryLogger _logger;

        public RoFMLoggerBridge(IRollingFileMemoryLogger logger)
        {
            this._logger = logger;
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            var message = formatter(state, exception);
            if (exception != null)
            {
                message = $"{message} | Exception: {exception}";
            }

            switch (logLevel)
            {
                case LogLevel.Error or LogLevel.Critical:
                    this._logger.LogError(message);
                    break;
                case LogLevel.Warning:
                    this._logger.LogWarning(message);
                    break;
                default:
                    this._logger.LogInfo(message);
                    break;
            }
        }
    }
}