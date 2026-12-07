using System.Data;
using Microsoft.Data.SqlClient;
using SGBU.Domain.Interfaces;

namespace SGBU.Data.Persistence;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly SqlConnection _connection;
    private SqlTransaction? _transaction;
    private bool _disposed;

    public UnitOfWork(string connectionString)
    {
        _connection = new SqlConnection(connectionString);
        _connection.Open();
    }

    public SqlConnection Connection => _connection;
    public SqlTransaction? Transaction => _transaction;

    public void BeginTransaction()
    {
        _transaction ??= _connection.BeginTransaction(IsolationLevel.ReadCommitted);
    }

    public void Commit()
    {
        _transaction?.Commit();
        _transaction?.Dispose();
        _transaction = null;
    }

    public void Rollback()
    {
        _transaction?.Rollback();
        _transaction?.Dispose();
        _transaction = null;
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _transaction?.Dispose();
            if (_connection.State == ConnectionState.Open)
                _connection.Close();
            _connection.Dispose();
            _disposed = true;
        }
    }
}
