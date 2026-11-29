using System;
using System.Collections.Concurrent;
using Fin.Contracts.Dto;
using Fin.Core.Interfaces;
using Fin.Data.Logging;
using Fin.Data.Oracle;

namespace Fin.Api.Rest
{
    public sealed class AppServices
    {
        private static readonly Lazy<AppServices> LazyInstance =
            new Lazy<AppServices>(() => new AppServices());

        public static AppServices Instance => LazyInstance.Value;

        public ILogger Logger { get; }
        public Func<IUnitOfWork> UnitOfWorkFactory { get; }
        public ConcurrentDictionary<long, ValidationResultDto> ValidationResults { get; }

        private AppServices()
        {
            Logger = new NLogLogger("Fin.Api.Rest");
            UnitOfWorkFactory = () => new OracleUnitOfWork(new OracleConnectionFactory());
            ValidationResults = new ConcurrentDictionary<long, ValidationResultDto>();
        }
    }
}
