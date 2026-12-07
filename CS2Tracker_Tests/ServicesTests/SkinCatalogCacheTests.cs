using CS2Tracker_Core.Services;
using CS2Tracker_Data.Context;
using CS2Tracker_Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using CS2Tracker_MVC.Services;

namespace CS2Tracker_Tests.ServicesTests;

public class SkinCatalogCacheTests
{
    [Fact]
    public async Task LoadAsync_PopulatesCaseInsensitiveNames()
    {
        var databaseName = Guid.NewGuid().ToString();
        var services = new ServiceCollection();
        services.AddDbContext<CS2TrackerContext>(options => options.UseInMemoryDatabase(databaseName));
        await using var provider = services.BuildServiceProvider();
        await using (var scope = provider.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<CS2TrackerContext>();
            context.SkinCatalog.Add(new SkinCatalog { Name = "AK-47 | Redline" });
            await context.SaveChangesAsync();
        }

        var cache = new SkinCatalogCache(provider.GetRequiredService<IServiceScopeFactory>());
        await cache.LoadAsync();

        Assert.True(cache.Names.Contains("ak-47 | redline"));
    }
}
