using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace EFCoreDapper.Bulk
{
    public interface IEFCoreBulkService
    {
        Task InsertAsync<T>(IEnumerable<T> items, BulkOptions? options = null, CancellationToken ct = default) where T : class;
        Task UpdateAsync<T>(IEnumerable<T> items, BulkOptions? options = null, CancellationToken ct = default) where T : class;
        Task DeleteAsync<T>(IEnumerable<T> itemsToDelete, BulkOptions? options = null, CancellationToken ct = default) where T : class;
        Task UpsertAsync<T>(IEnumerable<T> items, Func<T, object> keySelector, BulkOptions? options = null, CancellationToken ct = default) where T : class;
    }
}
