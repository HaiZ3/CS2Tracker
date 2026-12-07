using CS2Tracker_Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace CS2Tracker_Data.Configurations
{
    public class SkinCatalogConfiguration : IEntityTypeConfiguration<SkinCatalog>
    {
        public void Configure(EntityTypeBuilder<SkinCatalog> builder)
        {
            builder.HasIndex(c => c.Name)
                .IsUnique();
        }
    }
}
