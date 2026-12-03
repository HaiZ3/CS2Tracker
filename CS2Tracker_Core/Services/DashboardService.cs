using CS2Tracker_Common.Enums;
using CS2Tracker_Common.Responses;
using CS2Tracker_Core.Interfaces.IServices;
using CS2Tracker_Data.Context;
using CS2Tracker_DTOs.SharedDTOs.DashBoardDTOs;
using CS2Tracker_Models;
using Microsoft.EntityFrameworkCore;

namespace CS2Tracker_Core.Services
{
    public class DashboardService : IDashboardService
    {
        private readonly CS2TrackerContext _context;
        private readonly IMarketplacePriceService _marketplacePriceService;

        public DashboardService(CS2TrackerContext context,IMarketplacePriceService marketplacePriceService)
        {
            _context = context;
            _marketplacePriceService = marketplacePriceService;
        }

        public async Task<ServiceResultGeneric<DashBoardSummaryDTO>> GetSheetDashboardAsync(string userId)
        {
            List<Sheet> sheets = await _context.Sheets
                .Include(s => s.Entries)
                .ThenInclude(e => e.SkinInfo)
                .Where(s => s.UserId == userId)
                .ToListAsync();

            var allEntries = sheets.SelectMany(s => s.Entries).ToList();
            var openEntries = allEntries.Where(e => e.Status == EntryStatus.Open).ToList();
            var closedEntries = allEntries.Where(e => e.Status == EntryStatus.Closed).ToList();

            decimal openCapital = openEntries.Sum(e => e.BuyPrice * e.Quantity);
            decimal realizedProfit = closedEntries.Sum(e => e.Profit.GetValueOrDefault());
            decimal closedCost = closedEntries.Sum(e => e.BuyPrice * e.Quantity);
            int wins = closedEntries.Count(e => e.Profit > 0);

            decimal weightedReturn = 0;
            if (closedCost > 0)
            {
                weightedReturn = realizedProfit / closedCost;
            }

            decimal winRate = 0;
            if (closedEntries.Count > 0)
            {
                winRate = (decimal)wins / closedEntries.Count;
            }

            var unrealizedProfitRes = await GetUnrealizedProfitAsync(openEntries);
            decimal unrealizedProfit = 0;

            if (unrealizedProfitRes.Success)
            {
                unrealizedProfit = unrealizedProfitRes.Data;
            }


            var summary = new DashBoardSummaryDTO
            {
                TotalProfit = realizedProfit,
                TotalCapitalInOpenEntries = openCapital,
                TotalUnrealizedProfit = unrealizedProfit,
                OpenEntries = openEntries.Count,
                WeightedReturn = weightedReturn,
                WinRate = winRate,
                Sheets = sheets.Select(s => BuildSheetRow(s, openCapital).Data).ToList()
            };

            return ServiceResultGeneric<DashBoardSummaryDTO>.Ok(summary);
        }

        private ServiceResultGeneric<DashboardSheetDTO> BuildSheetRow(Sheet sheet, decimal totalOpenCapital)
        {
            var openCapital = sheet.Entries
                .Where(e => e.Status == EntryStatus.Open)
                .Sum(e => e.BuyPrice * e.Quantity);

            decimal allocation = 0;
            if (totalOpenCapital > 0)
            {
                allocation = openCapital / totalOpenCapital;
            }

            var res = new DashboardSheetDTO
            {
                Id = sheet.Id,
                Name = sheet.Name,
                RealizedProfit = sheet.Entries
                    .Where(e => e.Status == EntryStatus.Closed)
                    .Sum(e => e.Profit.GetValueOrDefault()),
                OpenEntries = sheet.Entries.Count(e => e.Status == EntryStatus.Open),
                CapitalInOpenEntries = openCapital,
                Allocation = allocation
            };

            return ServiceResultGeneric<DashboardSheetDTO>.Ok(res);
        }
        private async Task<ServiceResultGeneric<decimal>> GetUnrealizedProfitAsync(List<Entry> entries)
        {
            decimal unrealizedProfit = 0;
            foreach (Entry entry in entries)
            {
                var res = await _marketplacePriceService.GetSkinMarketplacePrice(entry.MarketHashName);
                if (res.Success)
                {
                    decimal youpin = Math.Abs(res.Data.Prices.Youpin?.Ask ?? 0) - entry.BuyPrice;
                    decimal csfloat = Math.Abs(res.Data.Prices.Csfloat?.Ask ?? 0) - entry.BuyPrice;

                    decimal higherPrice = Math.Max(youpin, csfloat);
                    unrealizedProfit += higherPrice;
                }
            }
            return ServiceResultGeneric<decimal>.Ok(unrealizedProfit);
        }
    }
}
