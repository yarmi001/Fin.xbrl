using System;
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
    public sealed class BuildJobRepository : IBuildJobRepository
    {
        private readonly OracleConnection _connection;
        private readonly OracleTransaction _transaction;

        public BuildJobRepository(OracleConnection connection, OracleTransaction transaction)
        {
            _connection = connection ?? throw new ArgumentNullException(nameof(connection));
            _transaction = transaction;
        }

        public async Task<BuildJob> GetByJobIdAsync(Guid jobId, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            const string sql = @"
SELECT id, job_id, report_id, job_type, status, created_at, started_at, finished_at,
       created_by, error_message, node_id, attempt, payload_json
  FROM FIN_XBRL.build_job
 WHERE job_id = :p_job_id";

            using (var cmd = CreateTextCommand(sql))
            {
                cmd.Parameters.Add("p_job_id", OracleDbType.Raw, jobId.ToByteArray(), ParameterDirection.Input);
                await EnsureOpenAsync(ct).ConfigureAwait(false);
                using (var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false))
                {
                    if (!await reader.ReadAsync(ct).ConfigureAwait(false))
                        return null;
                    return Map(reader);
                }
            }
        }

        public async Task<long> InsertAsync(BuildJob job, CancellationToken ct)
        {
            if (job == null) throw new ArgumentNullException(nameof(job));
            ct.ThrowIfCancellationRequested();

            const string sql = @"
INSERT INTO FIN_XBRL.build_job (
    id, job_id, report_id, job_type, status, created_at, created_by, node_id, attempt, payload_json
) VALUES (
    FIN_XBRL.seq_build_job.NEXTVAL, :p_job_id, :p_report_id, :p_job_type, :p_status,
    SYSTIMESTAMP, :p_created_by, :p_node_id, :p_attempt, :p_payload_json
) RETURNING id INTO :o_id";

            using (var cmd = CreateTextCommand(sql))
            {
                cmd.Parameters.Add("p_job_id", OracleDbType.Raw, job.JobId.ToByteArray(), ParameterDirection.Input);
                cmd.Parameters.Add("p_report_id", OracleDbType.Int64, job.ReportId, ParameterDirection.Input);
                cmd.Parameters.Add("p_job_type", OracleDbType.Varchar2, job.JobType, ParameterDirection.Input);
                cmd.Parameters.Add("p_status", OracleDbType.Int32, (int)job.Status, ParameterDirection.Input);
                cmd.Parameters.Add("p_created_by", OracleDbType.Varchar2, (object)job.CreatedBy ?? DBNull.Value, ParameterDirection.Input);
                cmd.Parameters.Add("p_node_id", OracleDbType.Varchar2, (object)job.NodeId ?? DBNull.Value, ParameterDirection.Input);
                cmd.Parameters.Add("p_attempt", OracleDbType.Int32, job.Attempt, ParameterDirection.Input);
                cmd.Parameters.Add("p_payload_json", OracleDbType.Clob, (object)job.PayloadJson ?? DBNull.Value, ParameterDirection.Input);
                var oId = cmd.Parameters.Add("o_id", OracleDbType.Int64, ParameterDirection.Output);

                await EnsureOpenAsync(ct).ConfigureAwait(false);
                await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);

                var id = Convert.ToInt64(((OracleDecimal)oId.Value).Value);
                job.Id = id;
                return id;
            }
        }

        public async Task<bool> TryMarkRunningAsync(Guid jobId, string nodeId, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            const string sql = @"
UPDATE FIN_XBRL.build_job
   SET status = :p_running,
       started_at = SYSTIMESTAMP,
       node_id = :p_node_id,
       attempt = attempt + 1
 WHERE job_id = :p_job_id
   AND status IN (:p_pending)";

            using (var cmd = CreateTextCommand(sql))
            {
                cmd.Parameters.Add("p_running", OracleDbType.Int32, (int)BuildJobStatus.Running, ParameterDirection.Input);
                cmd.Parameters.Add("p_node_id", OracleDbType.Varchar2, (object)nodeId ?? DBNull.Value, ParameterDirection.Input);
                cmd.Parameters.Add("p_job_id", OracleDbType.Raw, jobId.ToByteArray(), ParameterDirection.Input);
                cmd.Parameters.Add("p_pending", OracleDbType.Int32, (int)BuildJobStatus.Pending, ParameterDirection.Input);

                await EnsureOpenAsync(ct).ConfigureAwait(false);
                var affected = await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
                return affected > 0;
            }
        }

        public async Task MarkFinishedAsync(Guid jobId, BuildJobStatus status, string errorMessage, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            const string sql = @"
UPDATE FIN_XBRL.build_job
   SET status = :p_status,
       finished_at = SYSTIMESTAMP,
       error_message = :p_error_message
 WHERE job_id = :p_job_id";

            using (var cmd = CreateTextCommand(sql))
            {
                cmd.Parameters.Add("p_status", OracleDbType.Int32, (int)status, ParameterDirection.Input);
                cmd.Parameters.Add("p_error_message", OracleDbType.Varchar2, (object)errorMessage ?? DBNull.Value, ParameterDirection.Input);
                cmd.Parameters.Add("p_job_id", OracleDbType.Raw, jobId.ToByteArray(), ParameterDirection.Input);

                await EnsureOpenAsync(ct).ConfigureAwait(false);
                await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
            }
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

        private static BuildJob Map(DbDataReader reader)
        {
            var payloadOrd = reader.GetOrdinal("PAYLOAD_JSON");
            string payload = null;
            if (!reader.IsDBNull(payloadOrd))
            {
                payload = Convert.ToString(reader.GetValue(payloadOrd));
            }

            return new BuildJob
            {
                Id = reader.GetInt64(reader.GetOrdinal("ID")),
                JobId = new Guid((byte[])reader.GetValue(reader.GetOrdinal("JOB_ID"))),
                ReportId = reader.GetInt64(reader.GetOrdinal("REPORT_ID")),
                JobType = reader.GetString(reader.GetOrdinal("JOB_TYPE")),
                Status = (BuildJobStatus)Convert.ToInt32(reader.GetDecimal(reader.GetOrdinal("STATUS"))),
                CreatedAt = reader.GetDateTime(reader.GetOrdinal("CREATED_AT")),
                StartedAt = reader.IsDBNull(reader.GetOrdinal("STARTED_AT"))
                    ? (DateTime?)null
                    : reader.GetDateTime(reader.GetOrdinal("STARTED_AT")),
                FinishedAt = reader.IsDBNull(reader.GetOrdinal("FINISHED_AT"))
                    ? (DateTime?)null
                    : reader.GetDateTime(reader.GetOrdinal("FINISHED_AT")),
                CreatedBy = reader.IsDBNull(reader.GetOrdinal("CREATED_BY"))
                    ? null
                    : reader.GetString(reader.GetOrdinal("CREATED_BY")),
                ErrorMessage = reader.IsDBNull(reader.GetOrdinal("ERROR_MESSAGE"))
                    ? null
                    : reader.GetString(reader.GetOrdinal("ERROR_MESSAGE")),
                NodeId = reader.IsDBNull(reader.GetOrdinal("NODE_ID"))
                    ? null
                    : reader.GetString(reader.GetOrdinal("NODE_ID")),
                Attempt = Convert.ToInt32(reader.GetDecimal(reader.GetOrdinal("ATTEMPT"))),
                PayloadJson = payload
            };
        }
    }
}
