using CS2Tracker_Data.Context;
using Microsoft.EntityFrameworkCore;

namespace CS2Tracker_Tests.ServicesTests;

internal static class ServiceTestHelpers
{
    public static CS2TrackerContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<CS2TrackerContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new CS2TrackerContext(options);
    }
}
