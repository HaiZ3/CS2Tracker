using CS2Tracker_Common.Enums;
using CS2Tracker_Common.Responses;
using CS2Tracker_Core.Interfaces.IServices;
using CS2Tracker_Core.Services;
using CS2Tracker_DTOs.SharedDTOs.EntriesDTOs.MarketPricesDTOs.SingleItemDTOs;
using CS2Tracker_Models;
using Moq;

namespace CS2Tracker_Tests.ServicesTests;

public class DashboardServiceTests
{
    [Fact]
    public async Task GetSheetDashboardAsync_CalculatesProfitReturnAndUnrealizedProfit()
    {
        await using var context = ServiceTestHelpers.CreateContext();
        var sheet = new Sheet("user-1", "Portfolio", SheetType.Investment);
        sheet.Entries = new List<Entry>
        {
            new() { Id = 1, MarketHashName = "Closed", Status = EntryStatus.Closed, BuyPrice = 10, SellPrice = 15, Quantity = 1, DateBought = DateTime.UtcNow.AddDays(-10), Sheet = sheet },
            new() { Id = 2, MarketHashName = "Open", Status = EntryStatus.Open, BuyPrice = 20, Quantity = 2, DateBought = DateTime.UtcNow, Sheet = sheet }
        };
        context.Sheets.Add(sheet);
        await context.SaveChangesAsync();

        var prices = new Mock<IMarketplacePriceService>();
        prices.Setup(x => x.GetSkinMarketplacePrice("Open"))
            .ReturnsAsync(ServiceResultGeneric<SkinPriceSingleDTO>.Ok(new SkinPriceSingleDTO
            {
                Prices = new SkinPriceSinglePricesDTO
                {
                    Youpin = new SkinPriceSingleMarketplacePriceDTO { Ask = 30 },
                    Csfloat = new SkinPriceSingleMarketplacePriceDTO { Ask = 25 }
                }
            }));
        var service = new DashboardService(context, prices.Object);

        var result = await service.GetSheetDashboardAsync("user-1");

        Assert.True(result.Success);
        Assert.Equal(5, result.Data!.TotalProfit);
        Assert.Equal(40, result.Data.TotalCapitalInOpenEntries);
        Assert.Equal(10, result.Data.TotalUnrealizedProfit);
        Assert.Equal(0.5m, result.Data.WeightedReturn);
        Assert.Equal(1, result.Data.OpenEntries);
        Assert.Equal(1, result.Data.Sheets.Count);
        Assert.Equal(1, result.Data.Sheets.Single().OpenEntries);
    }

    [Fact]
    public async Task GetSheetDashboardAsync_UsesZeroesWhenNoEntriesExist()
    {
        await using var context = ServiceTestHelpers.CreateContext();
        context.Sheets.Add(new Sheet("user-1", "Empty", SheetType.Arbitrage));
        await context.SaveChangesAsync();
        var service = new DashboardService(context, Mock.Of<IMarketplacePriceService>());

        var result = await service.GetSheetDashboardAsync("user-1");

        Assert.True(result.Success);
        Assert.Equal(0, result.Data!.WeightedReturn);
        Assert.Equal(0, result.Data.WinRate);
        Assert.Single(result.Data.Sheets);
    }
}
