using CS2Tracker_Common.Enums;
using CS2Tracker_Core.Interfaces.IServices;
using CS2Tracker_Core.Services;
using CS2Tracker_DTOs.SharedDTOs.EntriesDTOs;
using CS2Tracker_DTOs.SharedDTOs.SkinInfoDTOs;
using CS2Tracker_Models;
using Moq;

namespace CS2Tracker_Tests.ServicesTests;

public class EntryServiceTests
{
    [Fact]
    public async Task AddEntryAsync_AddsEntryForExistingSheet()
    {
        await using var context = ServiceTestHelpers.CreateContext();
        var sheet = new Sheet("user-1", "Inventory", SheetType.Investment);
        context.Sheets.Add(sheet);
        await context.SaveChangesAsync();
        var sheets = new Mock<ISheetService>();
        sheets.Setup(x => x.GetSheetById("user-1", sheet.Id)).ReturnsAsync(CS2Tracker_Common.Responses.ServiceResultGeneric<Sheet>.Ok(sheet));
        var service = new EntryService(context, sheets.Object, Mock.Of<IMarketplacePriceService>());
        var request = new CreateEntryDTO(DateTime.UtcNow.AddDays(-2), 100, sheet.Id, new SkinInfoRequestDTO("AK-47 | Redline", null, SkinVariant.Unknown, SkinCondition.Unknown));

        var result = await service.AddEntryAsync("user-1", request);

        Assert.True(result.Success);
        Assert.Single(context.Entries);
        Assert.Equal("AK-47 | Redline", context.Entries.Single().MarketHashName);
    }

    [Fact]
    public async Task CloseEntryAsync_RejectsOpenEntryBeforeTradeHold()
    {
        await using var context = ServiceTestHelpers.CreateContext();
        var sheet = new Sheet("user-1", "Inventory", SheetType.Investment);
        var entry = new Entry { Id = 1, Sheet = sheet, SheetId = 1, MarketHashName = "AK-47 | Redline", BuyPrice = 100, DateBought = DateTime.UtcNow.AddDays(-1), Status = EntryStatus.Open };
        context.Sheets.Add(sheet);
        context.Entries.Add(entry);
        await context.SaveChangesAsync();
        var service = new EntryService(context, Mock.Of<ISheetService>(), Mock.Of<IMarketplacePriceService>());

        var result = await service.CloseEntryAsync("user-1", new CloseEntryDTO { EntryId = entry.Id, DateSold = DateTime.UtcNow, SellPrice = 120 });

        Assert.False(result.Success);
        Assert.Contains("trade hold", result.ErrorMessage);
    }

    [Fact]
    public async Task EditAndCancelEntryAsync_UpdateAndRemoveEntry()
    {
        await using var context = ServiceTestHelpers.CreateContext();
        var sheet = new Sheet("user-1", "Inventory", SheetType.Investment);
        var entry = new Entry { Sheet = sheet, SheetId = 1, MarketHashName = "AK-47 | Redline", BuyPrice = 100, DateBought = DateTime.UtcNow.AddDays(-2), Status = EntryStatus.Open };
        context.Sheets.Add(sheet);
        context.Entries.Add(entry);
        await context.SaveChangesAsync();
        var service = new EntryService(context, Mock.Of<ISheetService>(), Mock.Of<IMarketplacePriceService>());

        var edit = await service.EditEntryAsync("user-1", new EditEntryDTO(entry.Id, DateTime.UtcNow.AddDays(-3), 110));
        var cancel = await service.CancelEntryAsync("user-1", entry.Id);

        Assert.True(edit.Success);
        Assert.True(cancel.Success);
        Assert.Empty(context.Entries);
    }
}
