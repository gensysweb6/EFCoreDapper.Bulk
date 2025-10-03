using EFCoreDapper.Bulk;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;

namespace efcore_sample
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var host = Host.CreateDefaultBuilder(args)
                .ConfigureServices((hostContext, services) =>
                {
                    services.AddDbContext<SampleDbContext>(options =>
                        options.UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=EFCoreDapper.Bulk.Sample;Trusted_Connection=True;MultipleActiveResultSets=true"));

                    services.AddBulkServices<SampleDbContext>(options =>
                    {
                        options.BatchSize = 5000;
                    });
                })
                .Build();

            using (var scope = host.Services.CreateScope())
            {
                var services = scope.ServiceProvider;
                var dbContext = services.GetRequiredService<SampleDbContext>();
                var bulkService = services.GetRequiredService<IBulkService>();

                await dbContext.Database.EnsureDeletedAsync();
                await dbContext.Database.EnsureCreatedAsync();

                var items = new List<SampleEntity>();
                for (int i = 0; i < 100000; i++)
                {
                    items.Add(new SampleEntity { Name = $"Name {i}" });
                }

                var stopwatch = Stopwatch.StartNew();
                await bulkService.InsertAsync(items);
                stopwatch.Stop();

                Console.WriteLine($"Inserted 100,000 records in {stopwatch.ElapsedMilliseconds}ms");
            }
        }
    }

    public class SampleDbContext : DbContext
    {
        public DbSet<SampleEntity> SampleEntities { get; set; }

        public SampleDbContext(DbContextOptions<SampleDbContext> options) : base(options)
        {
        }
    }

    public class SampleEntity
    {
        public int Id { get; set; }
        public string? Name { get; set; }
    }
}