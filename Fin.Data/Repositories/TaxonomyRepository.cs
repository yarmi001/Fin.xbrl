using System;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Oracle.ManagedDataAccess.Client;
using Fin.Core.Interfaces;
using Fin.Core.Models;
using System.Data.Common;

namespace Fin.Data.Repositories
{
    public sealed class TaxonomyRepository : ITaxonomyRepository
    {
        private readonly OracleConnection _connection;
        private readonly OracleTransaction _transaction;

        public TaxonomyRepository(OracleConnection connection, OracleTransaction transaction)
        {
            _connection = connection ?? throw new ArgumentNullException(nameof(connection));
            _transaction = transaction;
        }

        public async Task<Taxonomy> GetByIdAsync(long id, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            using (var cmd = CreateCommand("FIN_XBRL.PKG_XBRL_EXPORT.P_GET_TAXONOMY"))
            {
                cmd.Parameters.Add("p_id", OracleDbType.Int64, id, ParameterDirection.Input);
                cmd.Parameters.Add("o_cursor", OracleDbType.RefCursor, ParameterDirection.Output);

                await EnsureOpenAsync(ct).ConfigureAwait(false);
                using (var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false))
                {
                    if (!await reader.ReadAsync(ct).ConfigureAwait(false))
                        return null;
                    return MapTaxonomy(reader);
                }
            }
        }

        public async Task<Taxonomy> GetByCodeAsync(string code, CancellationToken ct)
        {
            if (code == null) throw new ArgumentNullException(nameof(code));
            ct.ThrowIfCancellationRequested();

            using (var cmd = CreateCommand("FIN_XBRL.PKG_XBRL_EXPORT.P_GET_TAXONOMY_BY_CODE"))
            {
                cmd.Parameters.Add("p_code", OracleDbType.Varchar2, code, ParameterDirection.Input);
                cmd.Parameters.Add("o_cursor", OracleDbType.RefCursor, ParameterDirection.Output);

                await EnsureOpenAsync(ct).ConfigureAwait(false);
                using (var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false))
                {
                    if (!await reader.ReadAsync(ct).ConfigureAwait(false))
                        return null;
                    return MapTaxonomy(reader);
                }
            }
        }

        public async Task<Taxonomy> GetWithElementsAsync(long id, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            var taxonomy = await GetByIdAsync(id, ct).ConfigureAwait(false);
            if (taxonomy == null) return null;

            using (var cmd = CreateCommand("FIN_XBRL.PKG_XBRL_EXPORT.P_GET_ELEMENTS"))
            {
                cmd.Parameters.Add("p_taxonomy_id", OracleDbType.Int64, id, ParameterDirection.Input);
                cmd.Parameters.Add("o_cursor", OracleDbType.RefCursor, ParameterDirection.Output);

                await EnsureOpenAsync(ct).ConfigureAwait(false);
                using (var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false))
                {
                    while (await reader.ReadAsync(ct).ConfigureAwait(false))
                    {
                        taxonomy.Elements.Add(new TaxonomyElement
                        {
                            Id = reader.GetInt64(reader.GetOrdinal("ID")),
                            TaxonomyId = reader.GetInt64(reader.GetOrdinal("TAXONOMY_ID")),
                            Name = reader.GetString(reader.GetOrdinal("NAME")),
                            QName = reader.GetString(reader.GetOrdinal("QNAME")),
                            TypeName = reader.IsDBNull(reader.GetOrdinal("TYPE_NAME"))
                                ? null
                                : reader.GetString(reader.GetOrdinal("TYPE_NAME")),
                            PeriodType = reader.IsDBNull(reader.GetOrdinal("PERIOD_TYPE"))
                                ? null
                                : reader.GetString(reader.GetOrdinal("PERIOD_TYPE")),
                            Balance = reader.IsDBNull(reader.GetOrdinal("BALANCE"))
                                ? null
                                : reader.GetString(reader.GetOrdinal("BALANCE")),
                            IsAbstract = Convert.ToInt32(reader.GetDecimal(reader.GetOrdinal("IS_ABSTRACT"))) == 1,
                            IsNillable = Convert.ToInt32(reader.GetDecimal(reader.GetOrdinal("IS_NILLABLE"))) == 1,
                            SubstitutionGroup = reader.IsDBNull(reader.GetOrdinal("SUBSTITUTION_GROUP"))
                                ? null
                                : reader.GetString(reader.GetOrdinal("SUBSTITUTION_GROUP"))
                        });
                    }
                }
            }

            return taxonomy;
        }

        private OracleCommand CreateCommand(string procedureName)
        {
            var cmd = _connection.CreateCommand();
            cmd.BindByName = true;
            cmd.CommandText = procedureName;
            cmd.CommandType = CommandType.StoredProcedure;
            if (_transaction != null) cmd.Transaction = _transaction;
            return cmd;
        }

        private async Task EnsureOpenAsync(CancellationToken ct)
        {
            if (_connection.State != ConnectionState.Open)
                await _connection.OpenAsync(ct).ConfigureAwait(false);
        }

        private static Taxonomy MapTaxonomy(DbDataReader reader)
        {
            return new Taxonomy
            {
                Id = reader.GetInt64(reader.GetOrdinal("ID")),
                Code = reader.GetString(reader.GetOrdinal("CODE")),
                Name = reader.GetString(reader.GetOrdinal("NAME")),
                Version = reader.GetString(reader.GetOrdinal("VERSION")),
                EntryPointUri = reader.GetString(reader.GetOrdinal("ENTRY_POINT_URI")),
                NamespaceUri = reader.GetString(reader.GetOrdinal("NAMESPACE_URI")),
                NamespacePrefix = reader.GetString(reader.GetOrdinal("NAMESPACE_PREFIX")),
                EffectiveFrom = reader.GetDateTime(reader.GetOrdinal("EFFECTIVE_FROM"))
            };
        }
    }
}
