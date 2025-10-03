
using EFCore.BulkExtensions;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace EFCoreDapper.Bulk
{
    public class EFCoreBulkService : IEFCoreBulkService
    {
        private readonly DbContext _dbContext;

        public EFCoreBulkService(DbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public Task DeleteAsync<T>(IEnumerable<T> itemsToDelete, BulkOptions? options = null, CancellationToken ct = default) where T : class
        {
            return _dbContext.BulkDeleteAsync(itemsToDelete, cancellationToken: ct);
        }

        public Task InsertAsync<T>(IEnumerable<T> items, BulkOptions? options = null, CancellationToken ct = default) where T : class
        {
            return _dbContext.BulkInsertAsync(items, cancellationToken: ct);
        }

        public Task UpdateAsync<T>(IEnumerable<T> items, BulkOptions? options = null, CancellationToken ct = default) where T : class
        {
            return _dbContext.BulkUpdateAsync(items, cancellationToken: ct);
        }

        public Task UpsertAsync<T>(IEnumerable<T> items, Func<T, object> keySelector, BulkOptions? options = null, CancellationToken ct = default) where T : class
        {
            // The keySelector is not used in the EF Core implementation because EFCore.BulkExtensions
            // automatically uses the primary key information from the DbContext.
            return _dbContext.BulkInsertOrUpdateAsync(items, cancellationToken: ct);
        }
    }
}
