using Microsoft.EntityFrameworkCore;

namespace integration
{
    public class TestDbContext : DbContext
    {
        private readonly string _connectionString;

        public TestDbContext(string connectionString)
        {
            _connectionString = connectionString;
        }

        public DbSet<TestEntity> TestEntities { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlServer(_connectionString);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<TestEntity>().ToTable("EFCoreTestEntities");
        }
    }
}
