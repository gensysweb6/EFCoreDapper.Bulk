using Dapper;
using EFCoreDapper.Bulk;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;

namespace dapper_sample
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var connectionString = "Server=192.168.99.207;Database=testdb;User ID=sa;Password=Asd@1234@#@;Trusted_Connection=False;MultipleActiveResultSets=true;TrustServerCertificate=True;Integrated Security=False";

            using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync();

                try
                {
                    await connection.ExecuteAsync("DROP TABLE SampleEntities");
                }
                catch {{ }}

                try
                {
                    await connection.ExecuteAsync("CREATE TABLE SampleEntities (Id INT PRIMARY KEY IDENTITY, Name NVARCHAR(MAX),crDate DATETIME DEFAULT GETDATE() )");

                    var service = new DapperBulkService(connection);

                    var items = new List<SampleEntity>();
                    for (int i = 0; i < 100000; i++)
                    {
                        items.Add(new SampleEntity { Name = $"Name {i}" });
                    }

                    var stopwatch = Stopwatch.StartNew();
                    await service.InsertAsync(items, new BulkOptions { TableName = "SampleEntities" });
                    stopwatch.Stop();

                    Console.WriteLine($"Inserted 100,000 records in {stopwatch.ElapsedMilliseconds}ms");

                    try
                    {
                        await connection.ExecuteAsync("DROP TABLE SampleEntities");
                        await connection.ExecuteAsync("CREATE TABLE SampleEntities (Id INT PRIMARY KEY IDENTITY, Name NVARCHAR(MAX),crDate DATETIME DEFAULT GETDATE() )");
                    }
                    catch { { } }

                    var stopwatch1 = Stopwatch.StartNew();
                    for (int i = 0; i < 100000; i++)
                    {
                        await connection.ExecuteAsync("INSERT INTO SampleEntities (Name) VALUES (@Name)", new { Name = $"Name {i}" });
                    }
                    stopwatch1.Stop();
                    Console.WriteLine($"Inserted 100,000 records in {stopwatch1.ElapsedMilliseconds}ms");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error: {ex.Message}");
                }
               
            }
        }
    }

    public class SampleEntity
    {
        public int Id { get; set; }
        public string? Name { get; set; }
    }
}