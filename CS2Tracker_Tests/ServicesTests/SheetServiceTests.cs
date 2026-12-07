using CS2Tracker_Common.Enums;
using CS2Tracker_Core.Services;
using CS2Tracker_DTOs.SharedDTOs.SheetDTOs;
using CS2Tracker_Tests.ServicesTests;
using Moq;

namespace CS2Tracker_Tests.ServicesTests;

public class SheetServiceTests
{
    [Fact]
    public async Task CreateSheetAsync_RejectsBlankName()
    {
        await using var context = ServiceTestHelpers.CreateContext();
        var service = new SheetService(context, Mock.Of<CS2Tracker_Core.Interfaces.IServices.IMarketplacePriceService>());

        var result = await service.CreateSheetAsync("user-1", "  ", SheetType.Investment);

        Assert.False(result.Success);
        Assert.Equal("Sheet name is required.", result.ErrorMessage);
    }

    [Fact]
    public async Task SheetCrud_OnlyReturnsTheRequestedUsersSheet()
    {
        await using var context = ServiceTestHelpers.CreateContext();
        context.Sheets.Add(new CS2Tracker_Models.Sheet("user-1", "Inventory", SheetType.Investment));
        context.Sheets.Add(new CS2Tracker_Models.Sheet("user-2", "Other", SheetType.Investment));
        await context.SaveChangesAsync();
        var id = context.Sheets.Single(s => s.UserId == "user-1").Id;
        var service = new SheetService(context, Mock.Of<CS2Tracker_Core.Interfaces.IServices.IMarketplacePriceService>());

        var found = await service.GetSheetById("user-1", id);
        var wrongUser = await service.GetSheetById("user-2", id);
        var edit = await service.EditSheetAsync("user-1", new SheetEditDTO { Id = id, Name = "  Renamed  ", Type = SheetType.Investment.ToString() });

        Assert.True(found.Success);
        Assert.False(wrongUser.Success);
        Assert.True(edit.Success);
        Assert.Equal("Renamed", (await service.GetSheetById("user-1", id)).Data!.Name);
        Assert.Equal(SheetType.Investment, (await service.GetSheetById("user-1", id)).Data!.SheetType);
    }

    [Fact]
    public async Task GetSheetsIdsByUserId_ReturnsEntryCounts()
    {
        await using var context = ServiceTestHelpers.CreateContext();
        var sheet = new CS2Tracker_Models.Sheet("user-1", "Inventory", SheetType.Investment);
        sheet.Entries = new List<CS2Tracker_Models.Entry>
        {
            new() { MarketHashName = "AK-47 | Redline", BuyPrice = 10, DateBought = DateTime.UtcNow }
        };
        context.Sheets.Add(sheet);
        await context.SaveChangesAsync();
        var service = new SheetService(context, Mock.Of<CS2Tracker_Core.Interfaces.IServices.IMarketplacePriceService>());

        var result = await service.GetSheetsIdsByUserId("user-1");

        Assert.True(result.Success);
        Assert.Single(result.Data!);
        Assert.Equal(1, result.Data!.Single().Entries);
    }
}
