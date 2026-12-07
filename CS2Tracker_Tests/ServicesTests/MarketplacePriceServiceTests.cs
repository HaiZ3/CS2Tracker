using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CS2Tracker_Core.Services;
using CS2Tracker_DTOs.SharedDTOs.EntriesDTOs.MarketPricesDTOs.SingleItemDTOs;
using Microsoft.Extensions.Caching.Memory;

namespace CS2Tracker_Tests.ServicesTests;

public class MarketplacePriceServiceTests
{
    [Fact]
    public async Task GetSkinMarketplacePrice_ReturnsCachedValueWithoutHttpCall()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var cached = Price("AK-47 | Redline", 123, 120);
        cache.Set("marketplace-price:AK-47 | Redline", cached);
        var handler = new RecordingHandler(_ => throw new InvalidOperationException("HTTP should not be called"));
        var service = new MarketplacePriceService(new HttpClient(handler), cache);

        var result = await service.GetSkinMarketplacePrice("AK-47 | Redline");

        Assert.True(result.Success);
        Assert.Same(cached, result.Data);
        Assert.Equal(0, handler.CallCount);
    }

    [Fact]
    public async Task GetSkinMarketplacePrice_CachesSuccessfulResponse()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var handler = new RecordingHandler(_ => JsonResponse(Price("AK-47 | Redline", 123, 120)));
        var service = new MarketplacePriceService(new HttpClient(handler), cache);

        var result = await service.GetSkinMarketplacePrice("AK-47 | Redline");
        var second = await service.GetSkinMarketplacePrice("AK-47 | Redline");

        Assert.True(result.Success);
        Assert.Equal(123, result.Data!.Prices.Youpin.Ask);
        Assert.True(second.Success);
        Assert.Equal(1, handler.CallCount);
    }

    [Fact]
    public async Task GetSkinMarketplacePrice_ReturnsFailureForHttpError()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new MarketplacePriceService(new HttpClient(new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.BadGateway))), cache);

        var result = await service.GetSkinMarketplacePrice("missing");

        Assert.False(result.Success);
        Assert.Equal("unsuccessful response", result.ErrorMessage);
    }

    private static SkinPriceSingleDTO Price(string name, decimal youpin, decimal csfloat) => new()
    {
        Name = name,
        Prices = new SkinPriceSinglePricesDTO
        {
            Youpin = new SkinPriceSingleMarketplacePriceDTO { Ask = youpin },
            Csfloat = new SkinPriceSingleMarketplacePriceDTO { Ask = csfloat }
        }
    };

    private static HttpResponseMessage JsonResponse(object value) => new(HttpStatusCode.OK)
    {
        Content = JsonContent.Create(value)
    };

    private sealed class RecordingHandler(Func<HttpRequestMessage, HttpResponseMessage> responseFactory) : HttpMessageHandler
    {
        public int CallCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            CallCount++;
            return Task.FromResult(responseFactory(request));
        }
    }
}
