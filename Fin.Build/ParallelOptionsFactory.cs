using System;
using System.Configuration;
using System.Threading.Tasks;
using Fin.Core.Common;

namespace Fin.Build
{
    public static class ParallelOptionsFactory
    {
        public static ParallelOptions Create()
        {
            var maxDegree = Environment.ProcessorCount;
            var raw = ConfigurationManager.AppSettings[AppConstants.ConfigMaxDegreeOfParallelism];
            if (!string.IsNullOrWhiteSpace(raw) && int.TryParse(raw, out var configured) && configured > 0)
            {
                maxDegree = configured;
            }

            return new ParallelOptions
            {
                MaxDegreeOfParallelism = maxDegree
            };
        }
    }
}
