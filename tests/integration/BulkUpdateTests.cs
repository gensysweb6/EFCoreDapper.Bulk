using Dapper;
using EFCoreDapper.Bulk;
using Microsoft.Data.SqlClient;

namespace integration
{
    [TestClass]
    public class BulkUpdateTests
    {
        private string _connectionString = "Server=192.168.99.207;Database=testdb;User ID=sa;Password=Asd@1234@#@;Trusted_Connection=False;MultipleActiveResultSets=true;TrustServerCertificate=True;Integrated Security=False";

        [TestInitialize]
        public async Task TestInitialize()
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                try
                {
                    await connection.ExecuteAsync("DROP TABLE BulkUpdateTestEntities");
                }
                catch { /* Table might not exist, ignore error */ }

                await connection.ExecuteAsync("CREATE TABLE BulkUpdateTestEntities (Id INT PRIMARY KEY IDENTITY, Name NVARCHAR(MAX))");
            }
        }

        [TestMethod]
        public async Task BulkUpdateAsync_UpdatesExistingRecords()
        {
            // Arrange
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var service = new DapperBulkService(connection);

                var initialItems = new List<TestEntity>();
                for (int i = 1; i <= 10; i++)
                {
                    initialItems.Add(new TestEntity { Id = i, Name = $"Initial Name {i}" });
                }
                await service.InsertAsync(initialItems, new BulkOptions { TableName = "BulkUpdateTestEntities" });

                var itemsToUpdate = new List<TestEntity>();
                for (int i = 1; i <= 5; i++) // Update first 5 items
                {
                    itemsToUpdate.Add(new TestEntity { Id = i, Name = $"Updated Name {i}" });
                }

                // Act
                await service.UpdateAsync(itemsToUpdate, new BulkOptions { TableName = "BulkUpdateTestEntities", PrimaryKey = "Id" });

                // Assert
                var updatedRecords = (await connection.QueryAsync<TestEntity>("SELECT * FROM BulkUpdateTestEntities ORDER BY Id")).ToList();

                Assert.AreEqual(10, updatedRecords.Count);
                for (int i = 0; i < 5; i++)
                {
                    Assert.AreEqual($"Updated Name {i + 1}", updatedRecords[i].Name);
                }
                for (int i = 5; i < 10; i++)
                {
                    Assert.AreEqual($"Initial Name {i + 1}", updatedRecords[i].Name);
                }
            }
        }

    }
}
