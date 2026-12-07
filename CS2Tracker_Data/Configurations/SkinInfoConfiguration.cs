using CS2Tracker_Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using System.Text;

namespace CS2Tracker_Data.Configurations
{
    public class SkinInfoConfiguration : IEntityTypeConfiguration<SkinInfo>
    {
        public void Configure(EntityTypeBuilder<SkinInfo> builder)
        {
            builder
             .HasOne(s => s.Entry)
             .WithOne(e => e.SkinInfo)
             .HasForeignKey<SkinInfo>(s => s.EntryId)
             .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
