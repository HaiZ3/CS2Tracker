using CS2Tracker_Data.Context;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Data;
using System.Text.Json;

namespace CS2Tracker_Core.Services
{
    public sealed class SkinCatalogSeeder(CS2TrackerContext db, IConfiguration configuration)
    {
        public async Task SeedAsync(CancellationToken cancellationToken = default)
        {
            if (await db.SkinCatalog.AnyAsync(cancellationToken))
            {
                Console.WriteLine("SkinCatalog already has rows.");
                return;
            }

            var path = Path.Combine(AppContext.BaseDirectory, "CS2_skins_names.json");
            if (!File.Exists(path))
            {
                Console.WriteLine($"Skin catalog file not found at: {path}");
                return;
            }

            var json = await File.ReadAllTextAsync(path, cancellationToken);
            var names = JsonSerializer.Deserialize<List<string>>(json) ?? [];

            if (names.Count == 0)
            {
                Console.WriteLine("CS2_skins_names.json is empty.");
                return;
            }

            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

            var table = new DataTable();
            table.Columns.Add("Id", typeof(int));
            table.Columns.Add("Name", typeof(string));

            for (int i = 0; i < names.Count; i++)
            {
                table.Rows.Add(i + 1, names[i]);
            }

            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);

            using var bulkCopy = new SqlBulkCopy(connection)
            {
                DestinationTableName = "SkinCatalog",
                BatchSize = 10000,
                BulkCopyTimeout = 60
            };
            bulkCopy.ColumnMappings.Add("Id", "Id");
            bulkCopy.ColumnMappings.Add("Name", "Name");

            await bulkCopy.WriteToServerAsync(table, cancellationToken);
            Console.WriteLine("Skin catalog added!");
        }
    }
}