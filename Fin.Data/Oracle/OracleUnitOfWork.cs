using System;
using System.Threading;
using System.Threading.Tasks;
using Oracle.ManagedDataAccess.Client;
using Fin.Core.Interfaces;
using Fin.Data.Repositories;

namespace Fin.Data.Oracle
{
    public sealed class OracleUnitOfWork : IUnitOfWork
    {
        private readonly OracleConnection _connection;
        private OracleTransaction _transaction;
        private bool _disposed;

        private IReportRepository _reports;
        private IBuildJobRepository _buildJobs;
        private IValidationRuleRepository _validationRules;
        private ITaxonomyRepository _taxonomies;

        public OracleUnitOfWork(OracleConnectionFactory factory)
        {
            if (factory == null) throw new ArgumentNullException(nameof(factory));
            _connection = factory.Create();
        }

        public OracleUnitOfWork(OracleConnection connection)
        {
            _connection = connection ?? throw new ArgumentNullException(nameof(connection));
        }

        internal OracleConnection Connection => _connection;
        internal OracleTransaction Transaction => _transaction;

        public IReportRepository Reports
        {
            get
            {
                EnsureOpen();
                return _reports ?? (_reports = new ReportRepository(_connection, _transaction));
            }
        }

        public IBuildJobRepository BuildJobs
        {
            get
            {
                EnsureOpen();
                return _buildJobs ?? (_buildJobs = new BuildJobRepository(_connection, _transaction));
            }
        }

        public IValidationRuleRepository ValidationRules
        {
            get
            {
                EnsureOpen();
                return _validationRules ?? (_validationRules = new ValidationRuleRepository(_connection, _transaction));
            }
        }

        public ITaxonomyRepository Taxonomies
        {
            get
            {
                EnsureOpen();
                return _taxonomies ?? (_taxonomies = new TaxonomyRepository(_connection, _transaction));
            }
        }

        public async Task CommitAsync(CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            if (_transaction != null)
            {
                await Task.Run(() => _transaction.Commit(), ct).ConfigureAwait(false);
                _transaction.Dispose();
                _transaction = null;
                ResetRepos();
            }
        }

        public async Task RollbackAsync(CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            if (_transaction != null)
            {
                await Task.Run(() => _transaction.Rollback(), ct).ConfigureAwait(false);
                _transaction.Dispose();
                _transaction = null;
                ResetRepos();
            }
        }

        public async Task BeginAsync(CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            await EnsureOpenAsync(ct).ConfigureAwait(false);
            if (_transaction == null)
            {
                _transaction = _connection.BeginTransaction();
                ResetRepos();
            }
        }

        private void EnsureOpen()
        {
            if (_connection.State != System.Data.ConnectionState.Open)
            {
                _connection.Open();
            }
            if (_transaction == null)
            {
                _transaction = _connection.BeginTransaction();
                ResetRepos();
            }
        }

        private async Task EnsureOpenAsync(CancellationToken ct)
        {
            if (_connection.State != System.Data.ConnectionState.Open)
            {
                await _connection.OpenAsync(ct).ConfigureAwait(false);
            }
        }

        private void ResetRepos()
        {
            _reports = null;
            _buildJobs = null;
            _validationRules = null;
            _taxonomies = null;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            try
            {
                if (_transaction != null)
                {
                    try { _transaction.Rollback(); } catch { /* ignore */ }
                    _transaction.Dispose();
                    _transaction = null;
                }
            }
            finally
            {
                _connection.Dispose();
            }
        }
    }
}
