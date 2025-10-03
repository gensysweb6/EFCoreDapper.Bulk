using EFCoreDapper.Bulk;
using Microsoft.EntityFrameworkCore;

namespace integration
{
    [TestClass]
    public class EFCoreBulkTests
    {
        string _connectionString = "Server=192.168.99.207;Database=testdb;User ID=sa;Password=Asd@1234@#@;Trusted_Connection=False;MultipleActiveResultSets=true;TrustServerCertificate=True;Integrated Security=False";

        [TestInitialize]
        public async Task TestInitialize()
        {
            using (var context = new TestDbContext(_connectionString))
            {
                await context.Database.ExecuteSqlRawAsync("IF OBJECT_ID('EFCoreTestEntities', 'U') IS NOT NULL DROP TABLE EFCoreTestEntities");
                await context.Database.ExecuteSqlRawAsync("CREATE TABLE EFCoreTestEntities (Id INT PRIMARY KEY IDENTITY, Name NVARCHAR(MAX))");
            }
        }

        [TestMethod]
        public async Task EFCore_Bulk_Insert_Should_Insert_All_Items()
        {
            using (var context = new TestDbContext(_connectionString))
            {
                var service = new EFCoreBulkService(context);

                var items = new List<TestEntity>();
                for (int i = 0; i < 10000; i++)
                {
                    items.Add(new TestEntity { Name = $"Name {i}" });
                }

                await service.InsertAsync(items);

                var count = await context.TestEntities.CountAsync();
                Assert.AreEqual(10000, count);
            }
        }

        [TestMethod]
        public async Task EFCore_Bulk_Update_Should_Update_All_Items()
        {
            using (var context = new TestDbContext(_connectionString))
            {
                var service = new EFCoreBulkService(context);

                var items = new List<TestEntity>();
                for (int i = 0; i < 100; i++)
                {
                    items.Add(new TestEntity { Name = $"Name {i}" });
                }
                await service.InsertAsync(items);

                var itemsToUpdate = await context.TestEntities.ToListAsync();
                foreach (var item in itemsToUpdate)
                {
                    item.Name = $"Updated {item.Name}";
                }
                await service.UpdateAsync(itemsToUpdate);

                var updatedCount = await context.TestEntities.CountAsync(e => e.Name.StartsWith("Updated"));
                Assert.AreEqual(100, updatedCount);
            }
        }

        [TestMethod]
        public async Task EFCore_Bulk_Delete_Should_Delete_All_Items()
        {
            using (var context = new TestDbContext(_connectionString))
            {
                var service = new EFCoreBulkService(context);

                var items = new List<TestEntity>();
                for (int i = 0; i < 100; i++)
                {
                    items.Add(new TestEntity { Name = $"Name {i}" });
                }
                await service.InsertAsync(items);

                var itemsToDelete = await context.TestEntities.ToListAsync();

                await service.DeleteAsync(itemsToDelete);

                var count = await context.TestEntities.CountAsync();
                Assert.AreEqual(0, count);
            }
        }

        [TestMethod]
        public async Task EFCore_Bulk_Upsert_Should_Insert_And_Update_Items()
        {
            using (var context = new TestDbContext(_connectionString))
            {
                var service = new EFCoreBulkService(context);

                var existingItems = new List<TestEntity>();
                for (int i = 0; i < 100; i++)
                {
                    existingItems.Add(new TestEntity { Name = $"Name {i}" });
                }
                await service.InsertAsync(existingItems);

                var upsertItems = new List<TestEntity>();
                var itemsToUpdate = await context.TestEntities.Take(50).ToListAsync();

                // Update first 50
                foreach (var item in itemsToUpdate)
                {
                    item.Name = $"Updated {item.Name}";
                    upsertItems.Add(item);
                }
                // Add 50 new ones
                for (int i = 100; i < 150; i++)
                {
                    upsertItems.Add(new TestEntity { Name = $"Name {i}" });
                }

                await service.UpsertAsync(upsertItems, item => item.Id);

                var totalCount = await context.TestEntities.CountAsync();
                var updatedCount = await context.TestEntities.CountAsync(e => e.Name.StartsWith("Updated"));

                Assert.AreEqual(150, totalCount);
                Assert.AreEqual(50, updatedCount);
            }
        }
    }
}