using Dapper;
using EFCoreDapper.Bulk;
using Microsoft.Data.SqlClient;

namespace integration
{
    [TestClass]
    public class BulkInsertTests
    {
        string _connectionString = "Server=192.168.99.207;Database=testdb;User ID=sa;Password=Asd@1234@#@;Trusted_Connection=False;MultipleActiveResultSets=true;TrustServerCertificate=True;Integrated Security=False";
        public BulkInsertTests()
        {

        }

        [TestInitialize]
        public async Task TestInitialize()
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                try
                {
                    await connection.ExecuteAsync("DROP TABLE BulkInsertTestEntities");
                }
                catch { /* Table might not exist, ignore error */ }

                await connection.ExecuteAsync("CREATE TABLE BulkInsertTestEntities (Id INT PRIMARY KEY IDENTITY, Name NVARCHAR(MAX))");
            }
        }

        [TestMethod]
        public async Task Dapper_Bulk_Insert_Should_Insert_All_Items()
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                var service = new DapperBulkService(connection);

                var items = new List<TestEntity>();
                for (int i = 0; i < 10000; i++)
                {
                    items.Add(new TestEntity { Name = $"Name {i}" });
                }

                await service.InsertAsync(items, new BulkOptions { TableName = "BulkInsertTestEntities" });

                var count = await connection.QuerySingleAsync<int>("SELECT COUNT(*) FROM BulkInsertTestEntities");
                Assert.AreEqual(10000, count);
            }
        }

    }
}