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

namespace Fin.Data.Repositories
{
    public sealed class ValidationRuleRepository : IValidationRuleRepository
    {
        private readonly OracleConnection _connection;
        private readonly OracleTransaction _transaction;

        public ValidationRuleRepository(OracleConnection connection, OracleTransaction transaction)
        {
            _connection = connection ?? throw new ArgumentNullException(nameof(connection));
            _transaction = transaction;
        }

        public async Task<IReadOnlyList<ValidationRule>> GetActiveRulesAsync(long? taxonomyId, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            var list = new List<ValidationRule>();

            using (var cmd = CreateCommand("FIN_XBRL.PKG_VALIDATION.P_GET_ACTIVE_RULES"))
            {
                var pTax = cmd.Parameters.Add("p_taxonomy_id", OracleDbType.Int64, ParameterDirection.Input);
                pTax.Value = taxonomyId.HasValue ? (object)taxonomyId.Value : DBNull.Value;
                cmd.Parameters.Add("o_cursor", OracleDbType.RefCursor, ParameterDirection.Output);

                await EnsureOpenAsync(ct).ConfigureAwait(false);
                using (var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false))
                {
                    while (await reader.ReadAsync(ct).ConfigureAwait(false))
                    {
                        list.Add(new ValidationRule
                        {
                            Id = reader.GetInt64(reader.GetOrdinal("ID")),
                            Code = reader.GetString(reader.GetOrdinal("CODE")),
                            Name = reader.GetString(reader.GetOrdinal("NAME")),
                            Expression = reader.GetString(reader.GetOrdinal("EXPRESSION")),
                            RuleType = reader.GetString(reader.GetOrdinal("RULE_TYPE")),
                            Severity = (ValidationSeverity)Convert.ToInt32(reader.GetDecimal(reader.GetOrdinal("SEVERITY"))),
                            FormCode = reader.IsDBNull(reader.GetOrdinal("FORM_CODE"))
                                ? null
                                : reader.GetString(reader.GetOrdinal("FORM_CODE")),
                            DependsOn = reader.IsDBNull(reader.GetOrdinal("DEPENDS_ON"))
                                ? null
                                : reader.GetString(reader.GetOrdinal("DEPENDS_ON")),
                            IsActive = Convert.ToInt32(reader.GetDecimal(reader.GetOrdinal("IS_ACTIVE"))) == 1,
                            Priority = Convert.ToInt32(reader.GetDecimal(reader.GetOrdinal("PRIORITY")))
                        });
                    }
                }
            }

            return list;
        }

        public async Task SaveResultAsync(ValidationResult result, CancellationToken ct)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            ct.ThrowIfCancellationRequested();

            long resultId;
            using (var cmd = CreateCommand("FIN_XBRL.PKG_VALIDATION.P_SAVE_RESULT"))
            {
                cmd.Parameters.Add("p_report_id", OracleDbType.Int64, result.ReportId, ParameterDirection.Input);
                cmd.Parameters.Add("p_job_id", OracleDbType.Raw, result.JobId.ToByteArray(), ParameterDirection.Input);
                cmd.Parameters.Add("p_executed_at", OracleDbType.TimeStamp, result.ExecutedAt, ParameterDirection.Input);
                cmd.Parameters.Add("p_is_valid", OracleDbType.Int32, result.IsValid ? 1 : 0, ParameterDirection.Input);
                var oId = cmd.Parameters.Add("o_id", OracleDbType.Int64, ParameterDirection.Output);

                await EnsureOpenAsync(ct).ConfigureAwait(false);
                await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
                resultId = Convert.ToInt64(((OracleDecimal)oId.Value).Value);
                result.Id = resultId;
            }

            if (result.Findings == null) return;

            foreach (var finding in result.Findings)
            {
                ct.ThrowIfCancellationRequested();
                using (var cmd = CreateCommand("FIN_XBRL.PKG_VALIDATION.P_SAVE_FINDING"))
                {
                    cmd.Parameters.Add("p_result_id", OracleDbType.Int64, resultId, ParameterDirection.Input);
                    cmd.Parameters.Add("p_rule_id", OracleDbType.Int64, finding.RuleId, ParameterDirection.Input);
                    cmd.Parameters.Add("p_rule_code", OracleDbType.Varchar2, finding.RuleCode, ParameterDirection.Input);
                    cmd.Parameters.Add("p_message", OracleDbType.Varchar2, finding.Message, ParameterDirection.Input);
                    cmd.Parameters.Add("p_severity", OracleDbType.Int32, (int)finding.Severity, ParameterDirection.Input);
                    cmd.Parameters.Add("p_form_code", OracleDbType.Varchar2, (object)finding.FormCode ?? DBNull.Value, ParameterDirection.Input);
                    cmd.Parameters.Add("p_cell_ref", OracleDbType.Varchar2, (object)finding.CellRef ?? DBNull.Value, ParameterDirection.Input);
                    cmd.Parameters.Add("o_id", OracleDbType.Int64, ParameterDirection.Output);

                    await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
                }
            }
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
    }
}
