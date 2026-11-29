using System.Configuration;
using System.Data;
using Oracle.ManagedDataAccess.Client;
using Fin.Core.Common;

namespace Fin.Data.Oracle
{
    public sealed class OracleConnectionFactory
    {
        private readonly string _connectionString;

        public OracleConnectionFactory()
            : this(ConfigurationManager.ConnectionStrings[AppConstants.ConnectionStringName]?.ConnectionString)
        {
        }

        public OracleConnectionFactory(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ConfigurationErrorsException(
                    "Connection string '" + AppConstants.ConnectionStringName + "' is missing or empty.");
            }

            _connectionString = connectionString;
        }

        public OracleConnection Create()
        {
            return new OracleConnection(_connectionString);
        }

        public IDbConnection CreateDbConnection()
        {
            return Create();
        }
    }
}
