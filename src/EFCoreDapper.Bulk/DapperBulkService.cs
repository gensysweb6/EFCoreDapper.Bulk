using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace EFCoreDapper.Bulk
{
    public class DapperBulkService : IBulkService
    {
        private readonly IDbConnection _dbConnection;

        public DapperBulkService(IDbConnection dbConnection)
        {
            _dbConnection = dbConnection;
        }

        private List<string> GetKeyColumnNames<T>(BulkOptions options)
        {
            // Prioritize PrimaryKeyColumns if provided
            if (options.PrimaryKeyColumns.Any())
            {
                return options.PrimaryKeyColumns;
            }

            // Fallback to [BulkKey] attribute
            var keyProperties = typeof(T).GetProperties()
                                         .Where(p => p.GetCustomAttributes(typeof(BulkKeyAttribute), true).Any())
                                         .ToList();

            if (keyProperties.Any())
            {
                return keyProperties.Select(p => GetColumnName(p)).ToList();
            }

            // Fallback to single PrimaryKey string
            if (!string.IsNullOrEmpty(options.PrimaryKey))
            {
                return new List<string> { options.PrimaryKey };
            }

            throw new ArgumentException("Primary key(s) must be specified in BulkOptions (PrimaryKey or PrimaryKeyColumns) or using BulkKey attribute for Dapper operations.");
        }

        public async Task DeleteAsync<T>(IEnumerable<T> itemsToDelete, BulkOptions? options = null, CancellationToken ct = default) where T : class
        {
            var connection = _dbConnection as SqlConnection;
            if (connection == null)
            {
                throw new ArgumentException("IDbConnection is not a SqlConnection.");
            }

            options ??= new BulkOptions();

            if (string.IsNullOrEmpty(options.TableName))
            {
                throw new ArgumentException("TableName must be specified in BulkOptions for Dapper implementation.");
            }

            var keyColumnNames = GetKeyColumnNames<T>(options);
            if (!keyColumnNames.Any())
            {
                throw new ArgumentException("No primary key columns defined for DeleteAsync. Specify PrimaryKey, PrimaryKeyColumns, or use [BulkKey] attribute.");
            }

            var tempTableName = $"#{Guid.NewGuid().ToString("N")}";
            SqlTransaction? transaction = null;

            if (options.UseTransaction)
            {
                transaction = connection.BeginTransaction();
            }

            try
            {
                using (var command = connection.CreateCommand())
                {
                    command.Transaction = transaction;
                    var tempTableColumnDefinitions = string.Join(", ", keyColumnNames.Select(k => $"[{k}] NVARCHAR(MAX)"));
                    command.CommandText = $"CREATE TABLE {tempTableName} ({tempTableColumnDefinitions});";
                    await command.ExecuteNonQueryAsync(ct);
                }

                using (var bulkCopy = new SqlBulkCopy(connection, SqlBulkCopyOptions.Default, transaction))
                {
                    bulkCopy.DestinationTableName = tempTableName;
                    var keyProperties = typeof(T).GetProperties().Where(p => keyColumnNames.Contains(GetColumnName(p))).ToList();
                    foreach (var property in keyProperties)
                    {
                        bulkCopy.ColumnMappings.Add(property.Name, GetColumnName(property));
                    }
                    using (var reader = new EnumerableDataReader<T>(itemsToDelete, keyProperties))
                    {
                        await bulkCopy.WriteToServerAsync(reader, ct);
                    }
                }

                using (var command = connection.CreateCommand())
                {
                    command.Transaction = transaction;
                    var joinConditions = string.Join(" AND ", keyColumnNames.Select(k => $"t.[{k}] = temp.[{k}]"));
                    command.CommandText = $"DELETE t FROM {options.TableName} t INNER JOIN {tempTableName} temp ON {joinConditions};";
                    await command.ExecuteNonQueryAsync(ct);
                }

                if (transaction != null)
                {
                    await transaction.CommitAsync(ct);
                }
            }
            catch
            {
                if (transaction != null)
                {
                    await transaction.RollbackAsync(ct);
                }
                throw;
            }
            finally
            {
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = $"DROP TABLE {tempTableName};";
                    await command.ExecuteNonQueryAsync(ct);
                }
            }
        }

        private string GetColumnName(PropertyInfo property)
        {
            var bulkColumnAttribute = property.GetCustomAttribute<BulkColumnAttribute>();
            if (bulkColumnAttribute != null)
            {
                return bulkColumnAttribute.Name;
            }
            return property.Name;
        }

        public async Task InsertAsync<T>(IEnumerable<T> items, BulkOptions? options = null, CancellationToken ct = default) where T : class
        {
            var connection = _dbConnection as SqlConnection;
            if (connection == null)
            {
                throw new ArgumentException("IDbConnection is not a SqlConnection.");
            }

            options ??= new BulkOptions();

            if (string.IsNullOrEmpty(options.TableName))
            {
                throw new ArgumentException("TableName must be specified in BulkOptions for Dapper implementation.");
            }

            SqlTransaction? transaction = null;

            if (options.UseTransaction)
            {
                transaction = connection.BeginTransaction();
            }

            try
            {
                using var bulkCopy = new SqlBulkCopy(connection, SqlBulkCopyOptions.Default, transaction);
                bulkCopy.DestinationTableName = options.TableName;

                var properties = typeof(T).GetProperties().Where(p => !p.GetCustomAttributes(typeof(BulkIgnoreAttribute), true).Any()).ToList();

                foreach (var property in properties)
                {
                    bulkCopy.ColumnMappings.Add(property.Name, GetColumnName(property));
                }

                using (var reader = new EnumerableDataReader<T>(items, properties))
                {
                    await bulkCopy.WriteToServerAsync(reader, ct);
                }

                if (transaction != null)
                {
                    await transaction.CommitAsync(ct);
                }
            }
            catch
            {
                if (transaction != null)
                {
                    await transaction.RollbackAsync(ct);
                }
                throw;
            }
        }

        public async Task UpdateAsync<T>(IEnumerable<T> items, BulkOptions? options = null, CancellationToken ct = default) where T : class
        {
            var connection = _dbConnection as SqlConnection;
            if (connection == null)
            {
                throw new ArgumentException("IDbConnection is not a SqlConnection.");
            }

            options ??= new BulkOptions();

            if (string.IsNullOrEmpty(options.TableName))
            {
                throw new ArgumentException("TableName must be specified in BulkOptions for Dapper implementation.");
            }

            var keyColumnNames = GetKeyColumnNames<T>(options);
            if (!keyColumnNames.Any())
            {
                throw new ArgumentException("No primary key columns defined for UpdateAsync. Specify PrimaryKey, PrimaryKeyColumns, or use [BulkKey] attribute.");
            }

            var tempTableName = $"#{Guid.NewGuid().ToString("N")}";

            var properties = typeof(T).GetProperties().Where(p => !p.GetCustomAttributes(typeof(BulkIgnoreAttribute), true).Any()).ToList();

            SqlTransaction? transaction = null;

            if (options.UseTransaction)
            {
                transaction = connection.BeginTransaction();
            }

            try
            {
                using (var command = connection.CreateCommand())
                {
                    command.Transaction = transaction;
                    var columnDefinitions = string.Join(",", properties.Select(p => $"[{GetColumnName(p)}] NVARCHAR(MAX)")); // Assuming NVARCHAR(MAX) for all columns, should be configurable
                    command.CommandText = $"CREATE TABLE {tempTableName} ({columnDefinitions});";
                    await command.ExecuteNonQueryAsync(ct);
                }

                using (var bulkCopy = new SqlBulkCopy(connection, SqlBulkCopyOptions.Default, transaction))
                {
                    bulkCopy.DestinationTableName = tempTableName;
                    foreach (var property in properties)
                    {
                        bulkCopy.ColumnMappings.Add(property.Name, GetColumnName(property));
                    }
                    using (var reader = new EnumerableDataReader<T>(items, properties))
                    {
                        await bulkCopy.WriteToServerAsync(reader, ct);
                    }
                }

                using (var command = connection.CreateCommand())
                {
                    command.Transaction = transaction;
                    var updateSet = string.Join(",", properties.Where(p => !keyColumnNames.Contains(GetColumnName(p))).Select(p => $"t.[{GetColumnName(p)}] = s.[{GetColumnName(p)}]"));
                    var joinConditions = string.Join(" AND ", keyColumnNames.Select(k => $"t.[{k}] = s.[{k}]"));
                    command.CommandText = $"UPDATE t SET {updateSet} FROM {options.TableName} t INNER JOIN {tempTableName} s ON {joinConditions};";
                    await command.ExecuteNonQueryAsync(ct);
                }

                if (transaction != null)
                {
                    await transaction.CommitAsync(ct);
                }
            }
            catch
            {
                if (transaction != null)
                {
                    await transaction.RollbackAsync(ct);
                }
                throw;
            }
            finally
            {
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = $"DROP TABLE {tempTableName};";
                    await command.ExecuteNonQueryAsync(ct);
                }
            }
        }

        public async Task UpsertAsync<T>(IEnumerable<T> items, Func<T, object> keySelector, BulkOptions? options = null, CancellationToken ct = default) where T : class
        {
            var connection = _dbConnection as SqlConnection;
            if (connection == null)
            {
                throw new ArgumentException("IDbConnection is not a SqlConnection.");
            }

            options ??= new BulkOptions();

            if (string.IsNullOrEmpty(options.TableName))
            {
                throw new ArgumentException("TableName must be specified in BulkOptions for Dapper implementation.");
            }

            var keyColumnNames = GetKeyColumnNames<T>(options);
            if (!keyColumnNames.Any())
            {
                throw new ArgumentException("No primary key columns defined for UpsertAsync. Specify PrimaryKey, PrimaryKeyColumns, or use [BulkKey] attribute.");
            }

            var tempTableName = $"#{Guid.NewGuid().ToString("N")}";

            var properties = typeof(T).GetProperties().Where(p => !p.GetCustomAttributes(typeof(BulkIgnoreAttribute), true).Any()).ToList();

            SqlTransaction? transaction = null;

            if (options.UseTransaction)
            {
                transaction = connection.BeginTransaction();
            }

            try
            {
                using (var command = connection.CreateCommand())
                {
                    command.Transaction = transaction;
                    var columnDefinitions = string.Join(",", properties.Select(p => $"[{GetColumnName(p)}] NVARCHAR(MAX)")); // Assuming NVARCHAR(MAX) for all columns, should be configurable
                    command.CommandText = $"CREATE TABLE {tempTableName} ({columnDefinitions});";
                    await command.ExecuteNonQueryAsync(ct);
                }

                using (var bulkCopy = new SqlBulkCopy(connection, SqlBulkCopyOptions.Default, transaction))
                {
                    bulkCopy.DestinationTableName = tempTableName;
                    foreach (var property in properties)
                    {
                        bulkCopy.ColumnMappings.Add(property.Name, GetColumnName(property));
                    }
                    using (var reader = new EnumerableDataReader<T>(items, properties))
                    {
                        await bulkCopy.WriteToServerAsync(reader, ct);
                    }
                }

                using (var command = connection.CreateCommand())
                {
                    command.Transaction = transaction;
                    var updateSet = string.Join(",", properties.Where(p => !keyColumnNames.Contains(GetColumnName(p))).Select(p => $"t.[{GetColumnName(p)}] = s.[{GetColumnName(p)}]"));
                    var insertColumns = string.Join(",", properties.Select(p => $"[{GetColumnName(p)}]"));
                    var insertValues = string.Join(",", properties.Select(p => $"s.[{GetColumnName(p)}]"));

                    var mergeOnConditions = string.Join(" AND ", keyColumnNames.Select(k => $"t.[{k}] = s.[{k}]"));

                    command.CommandText = $"MERGE {options.TableName} AS t " +
                                        $"USING {tempTableName} AS s " +
                                        $"ON ({mergeOnConditions}) " +
                                        "WHEN MATCHED THEN " +
                                        $"UPDATE SET {updateSet} " +
                                        "WHEN NOT MATCHED THEN " +
                                        $"INSERT ({insertColumns}) VALUES ({insertValues});";

                    await command.ExecuteNonQueryAsync(ct);
                }

                if (transaction != null)
                {
                    await transaction.CommitAsync(ct);
                }
            }
            catch
            {
                if (transaction != null)
                {
                    await transaction.RollbackAsync(ct);
                }
                throw;
            }
            finally
            {
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = $"DROP TABLE {tempTableName};";
                    await command.ExecuteNonQueryAsync(ct);
                }
            }
        }
    }
}