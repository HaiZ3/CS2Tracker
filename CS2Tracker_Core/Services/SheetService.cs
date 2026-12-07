using CS2Tracker_Common.Enums;
using CS2Tracker_Common.Responses;
using CS2Tracker_Core.Interfaces.IServices;
using CS2Tracker_Data.Context;
using CS2Tracker_DTOs.SharedDTOs;
using CS2Tracker_DTOs.SharedDTOs.EntriesDTOs;
using CS2Tracker_DTOs.SharedDTOs.EntriesDTOs.MarketPricesDTOs.SingleItemDTOs;
using CS2Tracker_DTOs.SharedDTOs.SheetDTOs;
using CS2Tracker_Models;
using Microsoft.EntityFrameworkCore;
using static CS2Tracker_Common.ErrorMessages.SheetErrorMessages;

namespace CS2Tracker_Core.Services
{
    public class SheetService : ISheetService
    {
        private readonly CS2TrackerContext _context;
        private readonly IMarketplacePriceService _marketplacePriceService;
        public SheetService(CS2TrackerContext context, IMarketplacePriceService marketplacePriceService)
        {
            _context = context;
            _marketplacePriceService = marketplacePriceService;
        }
        public async Task<ServiceResultGeneric<Sheet>> GetSheetById(string userId, int sheetId)
        {
            Sheet? sheet = await _context.Sheets.FirstOrDefaultAsync(s => s.Id == sheetId && s.UserId == userId);

            if (sheet == null)
            {
                return ServiceResultGeneric<Sheet>.Fail(SheetNotFound);
            }

            return ServiceResultGeneric<Sheet>.Ok(sheet);
        }
        public async Task<ServiceResult> CreateSheetAsync(string userId, string name, SheetType sheetType)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return ServiceResult.Fail(SheetNameIsEmpty);
            }

            Sheet sheet = new Sheet(userId, name, sheetType);

            await _context.Sheets.AddAsync(sheet);
            await _context.SaveChangesAsync();

            return ServiceResult.Ok();
        }

        public async Task<ServiceResult> DeleteSheetAsync(string userId, int sheetId)
        {
            Sheet? sheet = await _context.Sheets.FirstOrDefaultAsync(s => s.Id == sheetId && s.UserId == userId);
            if (sheet == null)
            {
                return ServiceResult.Fail(SheetNotFound);
            }

            _context.Sheets.Remove(sheet);
            await _context.SaveChangesAsync();

            return ServiceResult.Ok();
        }

        public async Task<ServiceResult> EditSheetAsync(string userId, SheetEditDTO sheetDTO)
        {
            Sheet? sheet = await _context.Sheets.FirstOrDefaultAsync(s => s.Id == sheetDTO.Id && s.UserId == userId);
            if (sheet == null)
            {
                return ServiceResult.Fail(SheetNotFound);
            }

            sheet.Name = sheetDTO.Name.Trim();
            sheet.SheetType = Enum.Parse<SheetType>(sheetDTO.Type);

            await _context.SaveChangesAsync();

            return ServiceResult.Ok();
        }

        public async Task<ServiceResultGeneric<SheetEditDTO>> GetSheetForEditAsync(string userId, int sheetId)
        {
            Sheet? res = await _context.Sheets.FirstOrDefaultAsync(s => s.Id == sheetId && s.UserId == userId);

            if (res == null)
            {
                return ServiceResultGeneric<SheetEditDTO>.Fail(SheetNotFound);
            }

            SheetEditDTO sheet = new SheetEditDTO
            {
                Id = res.Id,
                Name = res.Name,
                Type = res.SheetType.ToString()
            };


            return ServiceResultGeneric<SheetEditDTO>.Ok(sheet);
        }

        public async Task<ServiceResultGeneric<ICollection<SheetDisplayDTO>>> GetSheetsIdsByUserId(string userId)
        {
            ICollection<SheetDisplayDTO>? sheets = await _context.Sheets.Where(s => s.UserId == userId).Select(x => new SheetDisplayDTO
            {
                Name = x.Name,
                Entries = x.Entries.Count,
                CreatedAt = x.CreatedAt,
                Type = x.SheetType.ToString(),
                UpdatedAt = x.UpdatedAt,
                Id = x.Id

            }).ToListAsync();

            return ServiceResultGeneric<ICollection<SheetDisplayDTO>>.Ok(sheets);
        }

        public async Task<ServiceResultGeneric<SheetDisplayWithEntriesDTO>> GetSheetDetailsById(
            string userId, int sheetId, int page, int pageSize, string? search = null, EntryStatus? status = null)
        {
            Sheet? sheet = await _context.Sheets
                .FirstOrDefaultAsync(s => s.Id == sheetId && s.UserId == userId);

            if (sheet == null)
            {
                return ServiceResultGeneric<SheetDisplayWithEntriesDTO>.Fail(SheetNotFound);
            }

            // Allocation denominator uses the whole sheet, regardless of filters
            decimal totalCapitalInOpenEntries = await _context.Entries
                .Where(e => e.SheetId == sheetId && e.Status == EntryStatus.Open)
                .SumAsync(e => e.BuyPrice * e.Quantity);

            var validNames = await _context.Entries
                .Where(e => e.SheetId == sheetId)
                .Include(e => e.SkinInfo)
                .ToListAsync();

            if (!string.IsNullOrWhiteSpace(search))
            {
                string term = search.Trim();
                validNames = validNames.Where(e => e.MarketHashName.Contains(term)).ToList();
            }

            if (status.HasValue)
            {
                validNames = validNames.Where(e => e.Status == status.Value).ToList();
            }

            int totalCount = validNames.Count;

            var entries = validNames
                .OrderBy(e => e.Status)
                .ThenByDescending(e => e.BuyPrice)
                .ThenByDescending(e => e.DateBought)
                .ThenBy(e => e.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var rows = await BuildEntryRowsAsync(entries, totalCapitalInOpenEntries);

            var paged = new PagedResult<EntryDisplayDTO>
            {
                Items = rows,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };

            var dto = new SheetDisplayWithEntriesDTO(
                sheet.Id, sheet.Name, sheet.SheetType.ToString(), sheet.CreatedAt, sheet.UpdatedAt, paged);

            return ServiceResultGeneric<SheetDisplayWithEntriesDTO>.Ok(dto);
        }

        private async Task<List<EntryDisplayDTO>> BuildEntryRowsAsync(List<Entry> entries, decimal totalCapitalInOpenEntries)
        {
            var rows = entries.Select(e => new EntryDisplayDTO(
                e.Id,
                e.MarketHashName,
                e.Quantity,
                e.Status.ToString(),
                e.Profit,
                e.Return,
                e.DateBought,
                e.DateSold,
                e.HoldDays,
                e.BuyPrice,
                e.SellPrice,
                null,
                null)).ToList();

            var openRows = rows
                .Where(r => r.Status == EntryStatus.Open.ToString())
                .ToList();

            // Warm the cache for this page's skins in one call
            await _marketplacePriceService.GetSkinsMarketPlacePrices(openRows.Select(r => r.Name).Distinct().ToArray());

            foreach (var row in openRows)
            {
                decimal capital = row.BuyPrice * row.Quantity;

                decimal allocation = 0;
                if (totalCapitalInOpenEntries > 0)
                {
                    allocation = capital / totalCapitalInOpenEntries;
                }
                row.Allocation = allocation;

                var res = await _marketplacePriceService.GetSkinMarketplacePrice(row.Name);

                if (res.Success)
                {
                    row.YouPinPrice = res.Data!.Prices.Youpin?.Ask;
                    row.CsFloatPrice = res.Data!.Prices.Csfloat?.Ask;
                    row.YouPinUrl = res.Data!.Links?.Youpin;
                    row.CsFloatUrl = res.Data!.Links?.Csfloat;
                }
            }

            return rows;
        }
    }
}
