using Dapper;
using EFCoreDapper.Bulk;
using Microsoft.Data.SqlClient;

namespace integration
{
    [TestClass]
    public class BulkDeleteTests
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
                    await connection.ExecuteAsync("DROP TABLE BulkDeleteTestEntities");
                }
                catch { /* Table might not exist, ignore error */ }

                await connection.ExecuteAsync("CREATE TABLE BulkDeleteTestEntities (Id INT PRIMARY KEY IDENTITY, Name NVARCHAR(MAX))");
            }
        }


        [TestMethod]
        public async Task BulkDeleteAsync_DeletesSpecifiedRecords()
        {
            // Arrange
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var service = new DapperBulkService(connection);

                var initialItems = new List<TestEntity>();
                for (int i = 1; i <= 10; i++)
                {
                    initialItems.Add(new TestEntity { Id = i, Name = $"Name {i}" });
                }
                await service.InsertAsync(initialItems, new BulkOptions { TableName = "BulkDeleteTestEntities" });

                var keysToDelete = new List<TestEntity> { 
                    new TestEntity { Id = 1 },
                    new TestEntity { Id = 3 },
                    new TestEntity { Id = 5 }
                }; // Delete items with Id 1, 3, 5

                // Act
                await service.DeleteAsync<TestEntity>(keysToDelete, new BulkOptions { TableName = "BulkDeleteTestEntities", PrimaryKey = "Id" });

                // Assert
                var remainingRecords = (await connection.QueryAsync<TestEntity>("SELECT * FROM BulkDeleteTestEntities ORDER BY Id")).ToList();

                Assert.AreEqual(7, remainingRecords.Count);
                CollectionAssert.DoesNotContain(remainingRecords.Select(x => x.Id).ToList(), 1);
                CollectionAssert.DoesNotContain(remainingRecords.Select(x => x.Id).ToList(), 3);
                CollectionAssert.DoesNotContain(remainingRecords.Select(x => x.Id).ToList(), 5);
            }
        }

    }
}
