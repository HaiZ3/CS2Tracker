using CS2Tracker_Data.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CS2Tracker_MVC.Services
{
    public sealed class SkinCatalogCache(IServiceScopeFactory scopeFactory)
    {
        private IReadOnlySet<string> _names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public IReadOnlySet<string> Names => _names;

        public async Task LoadAsync()
        {
            using var scope = scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<CS2TrackerContext>();

            var names = await context.SkinCatalog
                .AsNoTracking()
                .Select(s => s.Name)
                .ToListAsync();

            _names = names.ToHashSet(StringComparer.OrdinalIgnoreCase);
        }
    }
}