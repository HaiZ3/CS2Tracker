using CS2Tracker_Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CS2Tracker_Data.Configurations
{
    public class EntryConfiguration : IEntityTypeConfiguration<Entry>
    {
        public void Configure(EntityTypeBuilder<Entry> builder)
        {
            builder
              .HasOne(s => s.Sheet)
              .WithMany(e => e.Entries)
              .HasForeignKey(s => s.SheetId);
        }
    }
}
