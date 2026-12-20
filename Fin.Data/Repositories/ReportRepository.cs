using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;
using Fin.Core.Enums;
using Fin.Core.Interfaces;
using Fin.Core.Models;
using System.Data.Common;

namespace Fin.Data.Repositories
{
    public sealed class ReportRepository : IReportRepository
    {
        private readonly OracleConnection _connection;
        private readonly OracleTransaction _transaction;

        public ReportRepository(OracleConnection connection, OracleTransaction transaction)
        {
            _connection = connection ?? throw new ArgumentNullException(nameof(connection));
            _transaction = transaction;
        }

        public async Task<Report> GetByIdAsync(long id, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            using (var cmd = CreateCommand("FIN_XBRL.PKG_REPORT_BUILD.P_GET_REPORT"))
            {
                cmd.Parameters.Add("p_id", OracleDbType.Int64, id, ParameterDirection.Input);
                cmd.Parameters.Add("o_cursor", OracleDbType.RefCursor, ParameterDirection.Output);

                await EnsureOpenAsync(ct).ConfigureAwait(false);
                using (var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false))
                {
                    if (!await reader.ReadAsync(ct).ConfigureAwait(false))
                        return null;
                    return MapReport(reader, includeNav: true);
                }
            }
        }

        public async Task<Report> GetByExternalIdAsync(Guid externalId, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            using (var cmd = CreateCommand("FIN_XBRL.PKG_REPORT_BUILD.P_GET_REPORT_BY_EXTERNAL"))
            {
                cmd.Parameters.Add("p_external_id", OracleDbType.Raw, externalId.ToByteArray(), ParameterDirection.Input);
                cmd.Parameters.Add("o_cursor", OracleDbType.RefCursor, ParameterDirection.Output);

                await EnsureOpenAsync(ct).ConfigureAwait(false);
                using (var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false))
                {
                    if (!await reader.ReadAsync(ct).ConfigureAwait(false))
                        return null;
                    return MapReport(reader, includeNav: true);
                }
            }
        }

        public async Task<IReadOnlyList<Report>> ListAsync(long? entityId, long? periodId, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            var list = new List<Report>();
            using (var cmd = CreateCommand("FIN_XBRL.PKG_REPORT_BUILD.P_LIST_REPORTS"))
            {
                var pEntity = cmd.Parameters.Add("p_entity_id", OracleDbType.Int64, ParameterDirection.Input);
                pEntity.Value = entityId.HasValue ? (object)entityId.Value : DBNull.Value;
                var pPeriod = cmd.Parameters.Add("p_period_id", OracleDbType.Int64, ParameterDirection.Input);
                pPeriod.Value = periodId.HasValue ? (object)periodId.Value : DBNull.Value;
                cmd.Parameters.Add("o_cursor", OracleDbType.RefCursor, ParameterDirection.Output);

                await EnsureOpenAsync(ct).ConfigureAwait(false);
                using (var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false))
                {
                    while (await reader.ReadAsync(ct).ConfigureAwait(false))
                    {
                        list.Add(MapReport(reader, includeNav: false));
                    }
                }
            }
            return list;
        }

        public async Task<long> InsertAsync(Report report, CancellationToken ct)
        {
            if (report == null) throw new ArgumentNullException(nameof(report));
            ct.ThrowIfCancellationRequested();

            using (var cmd = CreateCommand("FIN_XBRL.PKG_REPORT_BUILD.P_INSERT_REPORT"))
            {
                cmd.Parameters.Add("p_external_id", OracleDbType.Raw, report.ExternalId.ToByteArray(), ParameterDirection.Input);
                cmd.Parameters.Add("p_code", OracleDbType.Varchar2, report.Code, ParameterDirection.Input);
                cmd.Parameters.Add("p_title", OracleDbType.Varchar2, report.Title, ParameterDirection.Input);
                cmd.Parameters.Add("p_entity_id", OracleDbType.Int64, report.EntityId, ParameterDirection.Input);
                cmd.Parameters.Add("p_period_id", OracleDbType.Int64, report.PeriodId, ParameterDirection.Input);
                cmd.Parameters.Add("p_taxonomy_id", OracleDbType.Int64, report.TaxonomyId, ParameterDirection.Input);
                cmd.Parameters.Add("p_status", OracleDbType.Int32, (int)report.Status, ParameterDirection.Input);
                cmd.Parameters.Add("p_created_by", OracleDbType.Varchar2, (object)report.CreatedBy ?? DBNull.Value, ParameterDirection.Input);
                var oId = cmd.Parameters.Add("o_id", OracleDbType.Int64, ParameterDirection.Output);

                await EnsureOpenAsync(ct).ConfigureAwait(false);
                await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);

                var id = Convert.ToInt64(((OracleDecimal)oId.Value).Value);
                report.Id = id;
                return id;
            }
        }

        public async Task UpdateStatusAsync(long reportId, ReportStatus status, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            using (var cmd = CreateCommand("FIN_XBRL.PKG_REPORT_BUILD.P_UPDATE_STATUS"))
            {
                cmd.Parameters.Add("p_id", OracleDbType.Int64, reportId, ParameterDirection.Input);
                cmd.Parameters.Add("p_status", OracleDbType.Int32, (int)status, ParameterDirection.Input);

                await EnsureOpenAsync(ct).ConfigureAwait(false);
                await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
            }
        }

        public async Task SaveFormCellsAsync(long formId, IReadOnlyList<ReportCell> cells, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            // Per-row insert loop (UDT nested table optional; keeps ManagedDataAccess binding simple)
            using (var del = CreateTextCommand("DELETE FROM FIN_XBRL.report_cell WHERE form_id = :p_form_id"))
            {
                del.Parameters.Add("p_form_id", OracleDbType.Int64, formId, ParameterDirection.Input);
                await EnsureOpenAsync(ct).ConfigureAwait(false);
                await del.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
            }

            if (cells == null || cells.Count == 0) return;

            foreach (var cell in cells)
            {
                ct.ThrowIfCancellationRequested();
                using (var cmd = CreateTextCommand(@"
INSERT INTO FIN_XBRL.report_cell (
    id, form_id, row_code, column_code, concept_qname,
    numeric_value, string_value, decimals, unit_ref, context_ref, is_nil
) VALUES (
    FIN_XBRL.seq_report_cell.NEXTVAL, :p_form_id, :p_row_code, :p_column_code, :p_concept_qname,
    :p_numeric_value, :p_string_value, :p_decimals, :p_unit_ref, :p_context_ref, :p_is_nil
)"))
                {
                    cmd.Parameters.Add("p_form_id", OracleDbType.Int64, formId, ParameterDirection.Input);
                    cmd.Parameters.Add("p_row_code", OracleDbType.Varchar2, cell.RowCode, ParameterDirection.Input);
                    cmd.Parameters.Add("p_column_code", OracleDbType.Varchar2, cell.ColumnCode, ParameterDirection.Input);
                    cmd.Parameters.Add("p_concept_qname", OracleDbType.Varchar2, (object)cell.ConceptQName ?? DBNull.Value, ParameterDirection.Input);
                    cmd.Parameters.Add("p_numeric_value", OracleDbType.Decimal, cell.NumericValue.HasValue ? (object)cell.NumericValue.Value : DBNull.Value, ParameterDirection.Input);
                    cmd.Parameters.Add("p_string_value", OracleDbType.Varchar2, (object)cell.StringValue ?? DBNull.Value, ParameterDirection.Input);
                    cmd.Parameters.Add("p_decimals", OracleDbType.Int32, cell.Decimals.HasValue ? (object)cell.Decimals.Value : DBNull.Value, ParameterDirection.Input);
                    cmd.Parameters.Add("p_unit_ref", OracleDbType.Varchar2, (object)cell.UnitRef ?? DBNull.Value, ParameterDirection.Input);
                    cmd.Parameters.Add("p_context_ref", OracleDbType.Varchar2, (object)cell.ContextRef ?? DBNull.Value, ParameterDirection.Input);
                    cmd.Parameters.Add("p_is_nil", OracleDbType.Int32, cell.IsNil ? 1 : 0, ParameterDirection.Input);
                    await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
                }
            }
        }

        public async Task<IReadOnlyList<ReportForm>> GetFormsWithCellsAsync(long reportId, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            var formsById = new Dictionary<long, ReportForm>();
            var order = new List<ReportForm>();

            using (var cmd = CreateCommand("FIN_XBRL.PKG_REPORT_BUILD.P_GET_FORMS_CELLS"))
            {
                cmd.Parameters.Add("p_report_id", OracleDbType.Int64, reportId, ParameterDirection.Input);
                cmd.Parameters.Add("o_cursor", OracleDbType.RefCursor, ParameterDirection.Output);

                await EnsureOpenAsync(ct).ConfigureAwait(false);
                using (var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false))
                {
                    while (await reader.ReadAsync(ct).ConfigureAwait(false))
                    {
                        var formId = reader.GetInt64(reader.GetOrdinal("FORM_ID"));
                        ReportForm form;
                        if (!formsById.TryGetValue(formId, out form))
                        {
                            form = new ReportForm
                            {
                                Id = formId,
                                ReportId = reader.GetInt64(reader.GetOrdinal("REPORT_ID")),
                                FormCode = reader.GetString(reader.GetOrdinal("FORM_CODE")),
                                Title = reader.GetString(reader.GetOrdinal("FORM_TITLE")),
                                Ordinal = Convert.ToInt32(reader.GetDecimal(reader.GetOrdinal("ORDINAL")))
                            };
                            formsById[formId] = form;
                            order.Add(form);
                        }

                        var cellOrd = reader.GetOrdinal("CELL_ID");
                        if (!reader.IsDBNull(cellOrd))
                        {
                            form.Cells.Add(MapCell(reader, formId));
                        }
                    }
                }
            }

            return order;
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

        private OracleCommand CreateTextCommand(string sql)
        {
            var cmd = _connection.CreateCommand();
            cmd.BindByName = true;
            cmd.CommandText = sql;
            cmd.CommandType = CommandType.Text;
            if (_transaction != null) cmd.Transaction = _transaction;
            return cmd;
        }

        private async Task EnsureOpenAsync(CancellationToken ct)
        {
            if (_connection.State != ConnectionState.Open)
                await _connection.OpenAsync(ct).ConfigureAwait(false);
        }

        private static Report MapReport(DbDataReader reader, bool includeNav)
        {
            var report = new Report
            {
                Id = reader.GetInt64(reader.GetOrdinal("ID")),
                ExternalId = ReadGuid(reader, "EXTERNAL_ID"),
                Code = reader.GetString(reader.GetOrdinal("CODE")),
                Title = reader.GetString(reader.GetOrdinal("TITLE")),
                EntityId = reader.GetInt64(reader.GetOrdinal("ENTITY_ID")),
                PeriodId = reader.GetInt64(reader.GetOrdinal("PERIOD_ID")),
                TaxonomyId = reader.GetInt64(reader.GetOrdinal("TAXONOMY_ID")),
                Status = (ReportStatus)Convert.ToInt32(reader.GetDecimal(reader.GetOrdinal("STATUS"))),
                CreatedAt = reader.GetDateTime(reader.GetOrdinal("CREATED_AT")),
                UpdatedAt = reader.IsDBNull(reader.GetOrdinal("UPDATED_AT"))
                    ? (DateTime?)null
                    : reader.GetDateTime(reader.GetOrdinal("UPDATED_AT")),
                CreatedBy = reader.IsDBNull(reader.GetOrdinal("CREATED_BY"))
                    ? null
                    : reader.GetString(reader.GetOrdinal("CREATED_BY"))
            };

            if (includeNav)
            {
                report.Entity = new Entity
                {
                    Id = report.EntityId,
                    Code = reader.GetString(reader.GetOrdinal("ENTITY_CODE")),
                    Name = reader.GetString(reader.GetOrdinal("ENTITY_NAME")),
                    Inn = GetStringOrNull(reader, "INN"),
                    Ogrn = GetStringOrNull(reader, "OGRN"),
                    IdentifierScheme = GetStringOrNull(reader, "IDENTIFIER_SCHEME"),
                    IsActive = Convert.ToInt32(reader.GetDecimal(reader.GetOrdinal("IS_ACTIVE"))) == 1
                };
                report.Period = new Period
                {
                    Id = report.PeriodId,
                    Code = reader.GetString(reader.GetOrdinal("PERIOD_CODE")),
                    StartDate = reader.GetDateTime(reader.GetOrdinal("START_DATE")),
                    EndDate = reader.GetDateTime(reader.GetOrdinal("END_DATE")),
                    IsInstant = Convert.ToInt32(reader.GetDecimal(reader.GetOrdinal("IS_INSTANT"))) == 1
                };
                report.Taxonomy = new Taxonomy
                {
                    Id = report.TaxonomyId,
                    Code = reader.GetString(reader.GetOrdinal("TAXONOMY_CODE")),
                    Name = reader.GetString(reader.GetOrdinal("TAXONOMY_NAME")),
                    Version = reader.GetString(reader.GetOrdinal("VERSION")),
                    EntryPointUri = reader.GetString(reader.GetOrdinal("ENTRY_POINT_URI")),
                    NamespaceUri = reader.GetString(reader.GetOrdinal("NAMESPACE_URI")),
                    NamespacePrefix = reader.GetString(reader.GetOrdinal("NAMESPACE_PREFIX")),
                    EffectiveFrom = reader.GetDateTime(reader.GetOrdinal("EFFECTIVE_FROM"))
                };
            }

            return report;
        }

        private static ReportCell MapCell(DbDataReader reader, long formId)
        {
            return new ReportCell
            {
                Id = reader.GetInt64(reader.GetOrdinal("CELL_ID")),
                FormId = formId,
                RowCode = reader.GetString(reader.GetOrdinal("ROW_CODE")),
                ColumnCode = reader.GetString(reader.GetOrdinal("COLUMN_CODE")),
                ConceptQName = GetStringOrNull(reader, "CONCEPT_QNAME"),
                NumericValue = reader.IsDBNull(reader.GetOrdinal("NUMERIC_VALUE"))
                    ? (decimal?)null
                    : reader.GetDecimal(reader.GetOrdinal("NUMERIC_VALUE")),
                StringValue = GetStringOrNull(reader, "STRING_VALUE"),
                Decimals = reader.IsDBNull(reader.GetOrdinal("DECIMALS"))
                    ? (int?)null
                    : Convert.ToInt32(reader.GetDecimal(reader.GetOrdinal("DECIMALS"))),
                UnitRef = GetStringOrNull(reader, "UNIT_REF"),
                ContextRef = GetStringOrNull(reader, "CONTEXT_REF"),
                IsNil = Convert.ToInt32(reader.GetDecimal(reader.GetOrdinal("IS_NIL"))) == 1
            };
        }

        private static Guid ReadGuid(DbDataReader reader, string column)
        {
            var ord = reader.GetOrdinal(column);
            var bytes = (byte[])reader.GetValue(ord);
            return new Guid(bytes);
        }

        private static string GetStringOrNull(DbDataReader reader, string column)
        {
            var ord = reader.GetOrdinal(column);
            return reader.IsDBNull(ord) ? null : reader.GetString(ord);
        }
    }
}
