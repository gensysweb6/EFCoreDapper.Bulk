# EFCoreDapper.Bulk - Dapper Focused Documentation

## Project Overview
A high-performance bulk operations library that provides efficient Insert, Update, Delete, and Upsert operations specifically for Dapper. Built for scenarios requiring high-volume data processing with optimal performance on SQL Server.

## Features
- 🚀 **High Performance**: Bulk operations dramatically reduce database round-trips.
- ⚙️ **Flexible Configuration**: Customizable batch sizes, transaction control, and retry policies.
- 🔒 **Type Safety**: Strongly-typed operations with attribute-based configuration.
- 🛡️ **Robust Error Handling**: Built-in retry mechanisms and transaction support.
- 📊 **Batch Processing**: Configurable batch sizes to optimize memory and performance.

## Quickstart

### Installation
Install the [EFCoreDapper.Bulk](https://www.nuget.org/packages/EFCoreDapper.Bulk) package from NuGet:

```bash
dotnet add package EFCoreDapper.Bulk
dotnet add package Dapper
dotnet add package Microsoft.Data.SqlClient
```

### Dapper Example

#### 1. Define Your Entity
```csharp
using EFCoreDapper.Bulk;

public class SampleEntity
{
    [BulkKey] // Marks this property as the primary key (optional, can be set in BulkOptions)
    public int Id { get; set; }
    
    public string Name { get; set; }
    
    [BulkColumn("EmailAddress")] // Custom column mapping (optional)
    public string Email { get; set; }
    
    [BulkIgnore] // Exclude from bulk operations (optional)
    public string InternalData { get; set; }
    
    public DateTime CreatedAt { get; set; }
}
```

#### 2. Perform Bulk Operations
```csharp
using Dapper;
using EFCoreDapper.Bulk;
using Microsoft.Data.SqlClient;
using System.Collections.Generic;
using System.Threading.Tasks;

public class Program
{
    public static async Task Main(string[] args)
    {
        var connectionString = "Server=(localdb)\mssqllocaldb;Database=EFCoreDapper.Bulk.Sample;Trusted_Connection=True;MultipleActiveResultSets=true";

        using (var connection = new SqlConnection(connectionString))
        {
            await connection.OpenAsync();

            // Create bulk service instance
            var service = new DapperBulkService(connection);

            // Prepare data
            var items = new List<SampleEntity>();
            for (int i = 0; i < 100000; i++)
            {
                items.Add(new SampleEntity { 
                    Name = $"Name {i}", 
                    Email = $"user{i}@example.com",
                    CreatedAt = DateTime.UtcNow 
                });
            }

            // Bulk Insert
            await service.InsertAsync(items, new BulkOptions { 
                TableName = "SampleEntities",
                BatchSize = 5000,
                UseTransaction = true
            });

            // Bulk Update
            var itemsToUpdate = items.Take(1000).ToList();
            foreach (var item in itemsToUpdate)
            {
                item.Name = $"Updated {item.Name}";
            }
            await service.UpdateAsync(itemsToUpdate, new BulkOptions { 
                TableName = "SampleEntities", 
                PrimaryKey = "Id" 
            });

            // Bulk Delete
            var keysToDelete = items.Skip(5000).Take(1000).Select(x => (object)x.Id);
            await service.DeleteAsync<SampleEntity>(keysToDelete, new BulkOptions { 
                TableName = "SampleEntities", 
                PrimaryKey = "Id" 
            });

            // Bulk Upsert (Insert or Update)
            var mixedItems = GetMixedItems(); // Assume this method returns a mix of new and existing entities
            await service.UpsertAsync(mixedItems, item => item.Id, new BulkOptions { 
                TableName = "SampleEntities", 
                PrimaryKey = "Id" 
            });
        }
    }

    // Example of a method to get mixed items for Upsert
    private static List<SampleEntity> GetMixedItems()
    {
        var list = new List<SampleEntity>();
        // Add some existing items (e.g., Id = 1, 2, 3)
        list.Add(new SampleEntity { Id = 1, Name = "Existing User 1 Updated", Email = "existing1_updated@example.com", CreatedAt = DateTime.UtcNow });
        list.Add(new SampleEntity { Id = 2, Name = "Existing User 2 Updated", Email = "existing2_updated@example.com", CreatedAt = DateTime.UtcNow });
        // Add some new items (Id = 0 or not set, assuming DB generates Id)
        list.Add(new SampleEntity { Name = "New User 1", Email = "new1@example.com", CreatedAt = DateTime.UtcNow });
        list.Add(new SampleEntity { Name = "New User 2", Email = "new2@example.com", CreatedAt = DateTime.UtcNow });
        return list;
    }
}
```

## Configuration

### BulkOptions Class

Customize bulk operations with the `BulkOptions` class:

```csharp
public class BulkOptions
{
    /// <summary>
    /// Number of records to process per batch (default: 1000)
    /// Higher values = more memory, lower values = more round-trips
    /// </summary>
    public int BatchSize { get; set; } = 1000;
    
    /// <summary>
    /// Use temporary tables for merge operations (default: true)
    /// Improves performance for large datasets
    /// </summary>
    public bool UseTempTable { get; set; } = true;
    
    /// <summary>
    /// Wrap operations in a transaction (default: true)
    /// Ensures atomicity of bulk operations
    /// </summary>
    public bool UseTransaction { get; set; } = true;
    
    /// <summary>
    /// Command timeout in seconds (default: 120)
    /// </summary>
    public int CommandTimeoutSeconds { get; set; } = 120;
    
    /// <summary>
    /// Retry policy for transient errors
    /// </summary>
    public RetryPolicy? Retry { get; set; }
    
    /// <summary>
    /// Table name (required for Dapper)
    /// </summary>
    public string? TableName { get; set; }
    
    /// <summary>
    /// Primary key column name (required for Update/Delete/Upsert operations)
    /// </summary>
    public string? PrimaryKey { get; set; }
}
```

### RetryPolicy Configuration

Handle transient database errors with retry policies:

```csharp
var options = new BulkOptions
{
    Retry = new RetryPolicy
    {
        MaxRetryCount = 3,
        RetryInterval = TimeSpan.FromSeconds(2),
        ExponentialBackoff = true
    }
};

await service.InsertAsync(items, options);
```

## API Reference

### IBulkService Interface

```csharp
public interface IBulkService
{
    /// <summary>
    /// Bulk insert a collection of entities
    /// </summary>
    Task InsertAsync<T>(IEnumerable<T> items, BulkOptions? options = null, CancellationToken ct = default);
    
    /// <summary>
    /// Bulk update a collection of entities
    /// Requires primary key to be specified via attributes or BulkOptions
    /// </summary>
    Task UpdateAsync<T>(IEnumerable<T> items, BulkOptions? options = null, CancellationToken ct = default);
    
    /// <summary>
    /// Bulk delete entities by their primary keys
    /// </summary>
    Task DeleteAsync<T>(IEnumerable<object> keys, BulkOptions? options = null, CancellationToken ct = default);
    
    /// <summary>
    /// Bulk upsert (insert or update) a collection of entities
    /// </summary>
    Task UpsertAsync<T>(IEnumerable<T> items, Func<T, object> keySelector, BulkOptions? options = null, CancellationToken ct = default);
}
```

### Custom Attributes

These attributes can be used on your entity properties to control how bulk operations are performed.

#### `[BulkKey]` Attribute
Marks a property as the primary key for bulk operations. If not specified, `BulkOptions.PrimaryKey` must be set.

```csharp
public class Product
{
    [BulkKey]
    public int ProductId { get; set; }
    public string Name { get; set; }
}
```

#### `[BulkColumn("columnName")]` Attribute
Specifies a custom column name in the database if it differs from the property name.

```csharp
public class User
{
    [BulkKey]
    public int Id { get; set; }
    
    [BulkColumn("FullName")]
    public string Name { get; set; }
    
    [BulkColumn("EmailAddress")]
    public string Email { get; set; }
}
```

#### `[BulkIgnore]` Attribute
Excludes a property from all bulk operations (insert, update, upsert).

```csharp
public class Order
{
    [BulkKey]
    public int OrderId { get; set; }
    public decimal Amount { get; set; }
    
    [BulkIgnore]
    public string AuditData { get; set; } // Won't be included in bulk operations
}
```

## Performance Considerations

### Batch Size Optimization
- **Small datasets (< 10,000 records)**: Use default batch size (1000)
- **Medium datasets (10,000 - 100,000 records)**: Increase to 2000-5000
- **Large datasets (> 100,000 records)**: Test with 5000-10000, monitor memory usage

### Memory Management
- Bulk operations load data into memory - monitor your application's memory usage
- For extremely large datasets, consider processing in smaller chunks
- Use streaming or pagination for datasets that don't fit in memory

### Transaction Strategy
- **UseTransaction = true**: Recommended for atomic operations
- **UseTransaction = false**: Can improve performance for non-critical data
- Always test with your specific workload and data size

## Error Handling and Retry

### Built-in Retry Mechanism
```csharp
var retryPolicy = new RetryPolicy
{
    MaxRetryCount = 5,
    RetryInterval = TimeSpan.FromSeconds(1),
    ExponentialBackoff = true // Doubles interval after each retry
};

var options = new BulkOptions { Retry = retryPolicy };
await service.InsertAsync(largeDataset, options);
```

### Exception Handling
```csharp
try
{
    await service.InsertAsync(largeDataset, options);
}
catch (SqlException ex) when (ex.Number == 1205) // Deadlock
{
    // Handle deadlock specifically
    Console.WriteLine($"Deadlock detected, retrying... {ex.Message}");
    await Task.Delay(1000);
    // Consider a more robust retry mechanism or re-throw if retries are exhausted
    await service.InsertAsync(largeDataset, options); 
}
catch (Exception ex)
{
    // Log and handle other exceptions
    Console.WriteLine($"Bulk operation failed: {ex.Message}");
}
```

## Best Practices

### 1. Connection Management
- Ensure proper `using` statements for `IDbConnection` to manage connections and pooling effectively.

### 2. Data Validation
- Validate data before bulk operations to avoid partial failures.
- Consider using database constraints for data integrity.

### 3. Monitoring
- Monitor performance with logging and metrics.
- Set appropriate timeouts based on expected data volume.

### 4. Testing
- Test with representative data volumes.
- Include integration tests with a real database.
- Monitor memory usage during performance tests.

## Migration Scenarios

### From Dapper Individual Inserts
```csharp
// Before: Individual insert statements (slow for large datasets)
foreach (var item in items)
{
    await connection.ExecuteAsync("INSERT INTO Table (...) VALUES (...)", item);
}

// After: Bulk insert (high performance)
var bulkService = new DapperBulkService(connection);
await bulkService.InsertAsync(items, new BulkOptions { TableName = "Table" });
```

## Supported Databases

- SQL Server (Primary support)
- Other databases with SQL Server compatibility mode
- Future versions may include additional database providers

## Contributing

We welcome contributions! Please see our [Contributing Guide](CONTRIBUTING.md) for details.

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## Support

- **Issues**: [GitHub Issues](https://github.com/your-repo/issues)
- **Documentation**: [Wiki](https://github.com/your-repo/wiki)
- **Questions**: [Discussions](https://github.com/your-repo/discussions)

## Release Notes

See [CHANGELOG.md](CHANGELOG.md) for version history and changes.

## Building and Running the Dapper Sample

To build and run the Dapper sample project:

1.  Navigate to the `samples/dapper-sample` directory:
    ```bash
    cd samples/dapper-sample
    ```
2.  Restore NuGet packages:
    ```bash
    dotnet restore
    ```
3.  Build the project:
    ```bash
    dotnet build
    ```
4.  Run the project:
    ```bash
    dotnet run
    ```
    **Note:** You might need to update the connection string in `samples/dapper-sample/Program.cs` to point to your SQL Server instance.
