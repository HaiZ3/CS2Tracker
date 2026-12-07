using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using CS2Tracker_Models;

namespace CS2Tracker_Data.Context
{
    public class CS2TrackerContext : IdentityDbContext
    {
        public CS2TrackerContext(DbContextOptions<CS2TrackerContext> options)
            : base(options)
        {
        }

        public DbSet<Sheet> Sheets { get; set; }
        public DbSet<Entry> Entries { get; set; }
        public DbSet<SkinInfo> SkinInfos { get; set; }
        public DbSet<SkinCatalog> SkinCatalog { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.ApplyConfigurationsFromAssembly(typeof(CS2TrackerContext).Assembly);
;
            foreach (var property in modelBuilder.Model
                .GetEntityTypes()
                .SelectMany(t => t.GetProperties())
                .Where(p => p.ClrType == typeof(decimal) || p.ClrType == typeof(decimal?)))
            {
                property.SetPrecision(18);
                property.SetScale(4);
            }
        }
    }
}
