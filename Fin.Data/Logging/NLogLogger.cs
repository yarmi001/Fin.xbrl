using System;
using Fin.Core.Interfaces;
using NLog;
using ILogger = Fin.Core.Interfaces.ILogger;

namespace Fin.Data.Logging
{
    public sealed class NLogLogger : ILogger
    {
        private readonly Logger _logger;

        public NLogLogger()
            : this(LogManager.GetCurrentClassLogger())
        {
        }

        public NLogLogger(string name)
            : this(LogManager.GetLogger(name))
        {
        }

        public NLogLogger(Logger logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void Debug(string message)
        {
            _logger.Debug(message);
        }

        public void Info(string message)
        {
            _logger.Info(message);
        }

        public void Warn(string message)
        {
            _logger.Warn(message);
        }

        public void Error(string message, Exception ex = null)
        {
            if (ex != null)
                _logger.Error(ex, message);
            else
                _logger.Error(message);
        }
    }
}
