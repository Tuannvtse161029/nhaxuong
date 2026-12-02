using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Nhaxuong.MODEL.Configurations;
using Nhaxuong.MODEL.Entities;
using Nhaxuong.SERVICE.DTOs;

namespace Nhaxuong.SERVICE.Services
{
    public interface IFinanceService
    {
        Task<FinanceOverviewResponse> GetOverviewAsync(string date, string? month = null);
        Task<FinanceDailyLedgerDto> UpdateDailyLedgerAsync(UpdateDailyLedgerRequest request);
        Task<FinanceBillDto> CreateBillAsync(CreateFinanceBillRequest request);
        Task<FinanceBillDto> UpdateBillAsync(int billId, UpdateFinanceBillRequest request);
        Task<FinanceBillDto> RecoverBillAsync(int billId, RecoverBillRequest? request);
        Task<FinanceBillDto> CollectDiscountAsync(int billId, CollectDiscountRequest? request);
        Task<bool> DeleteBillAsync(int billId);
        Task<FinanceOtherExpenseDto> CreateOtherExpenseAsync(CreateOtherExpenseRequest request);
        Task<FinanceOtherExpenseDto> ToggleOtherExpenseReturnAsync(int id);
        Task<bool> DeleteOtherExpenseAsync(int id);
        Task<FinanceChannelDto> UpsertChannelAsync(int? id, UpsertFinanceChannelRequest request);
        Task<bool> DeleteChannelAsync(int id);
        Task<FinanceStoreDto> UpsertStoreAsync(int? id, UpsertFinanceStoreRequest request);
        Task<bool> DeleteStoreAsync(int id);
    }

    public class FinanceService : IFinanceService
    {
        private readonly AppDbContext _context;

        public FinanceService(AppDbContext context)
        {
            _context = context;
        }

        private static List<double> ParsePresets(string? json, List<double> fallback)
        {
            if (string.IsNullOrWhiteSpace(json)) return fallback;
            try
            {
                var parsed = JsonSerializer.Deserialize<List<double>>(json);
                return parsed != null && parsed.Count > 0 ? parsed : fallback;
            }
            catch
            {
                return fallback;
            }
        }

        private async Task EnsureDefaultChannelsSeededAsync()
        {
            if (await _context.FinanceChannels.AnyAsync()) return;

            await DbPersistenceHelper.SyncSequenceAsync(_context, "FinanceChannels");
            await DbPersistenceHelper.SyncSequenceAsync(_context, "FinanceStores");

            var defaults = new List<FinanceChannel>
            {
                new()
                {
                    Name = "MoMo",
                    Code = "MOMO",
                    Color = "#d82d8b",
                    IsTwoTierDiscount = false,
                    DiscountPresetsJson = JsonSerializer.Serialize(new[] { 1.0, 2.0, 3.0, 5.0 }),
                    RefundPresetsJson = JsonSerializer.Serialize(Array.Empty<double>()),
                    SortOrder = 1
                },
                new()
                {
                    Name = "VNPay",
                    Code = "VNPAY",
                    Color = "#0284c7",
                    IsTwoTierDiscount = true,
                    DiscountPresetsJson = JsonSerializer.Serialize(new[] { 1.17, 1.2, 1.35 }),
                    RefundPresetsJson = JsonSerializer.Serialize(new[] { 0.8, 0.83, 0.9 }),
                    SortOrder = 2
                },
                new()
                {
                    Name = "Shopee",
                    Code = "SHOPEE",
                    Color = "#ea580c",
                    IsTwoTierDiscount = false,
                    DiscountPresetsJson = JsonSerializer.Serialize(new[] { 1.5, 2.5, 4.0, 5.0 }),
                    RefundPresetsJson = JsonSerializer.Serialize(Array.Empty<double>()),
                    SortOrder = 3
                },
                new()
                {
                    Name = "POS",
                    Code = "POS",
                    Color = "#16a34a",
                    IsTwoTierDiscount = true,
                    DiscountPresetsJson = JsonSerializer.Serialize(new[] { 1.17, 1.2, 1.35 }),
                    RefundPresetsJson = JsonSerializer.Serialize(new[] { 0.8, 0.83, 0.9 }),
                    SortOrder = 4
                },
                new()
                {
                    Name = "Ví Khác",
                    Code = "OTHER_WALLET",
                    Color = "#7c3aed",
                    IsTwoTierDiscount = false,
                    DiscountPresetsJson = JsonSerializer.Serialize(new[] { 1.0, 2.0, 5.0 }),
                    RefundPresetsJson = JsonSerializer.Serialize(Array.Empty<double>()),
                    SortOrder = 5
                }
            };

            await _context.FinanceChannels.AddRangeAsync(defaults);
            await _context.SaveChangesAsync();

            // Seed sample stores for MoMo, VNPay, POS
            var momo = defaults.First(c => c.Code == "MOMO");
            var vnpay = defaults.First(c => c.Code == "VNPAY");
            var pos = defaults.First(c => c.Code == "POS");

            var stores = new List<FinanceStore>
            {
                new() { ChannelId = momo.Id, Name = "TAP HOA HN", Description = "Cửa hàng Tạp Hóa Hà Nội - MoMo 01", DefaultPreDiscountPercent = 5.0 },
                new() { ChannelId = momo.Id, Name = "Cửa Hàng MoMo 02", Description = "Điểm giao dịch MoMo 02", DefaultPreDiscountPercent = 3.0 },
                new() { ChannelId = momo.Id, Name = "Cửa Hàng MoMo 03", Description = "Điểm giao dịch MoMo 03", DefaultPreDiscountPercent = 2.0 },
                new() { ChannelId = vnpay.Id, Name = "VNPay Store 01", Description = "Cửa hàng VNPay QR 01 (Chi trước + Hoàn lại)", DefaultPreDiscountPercent = 1.35, DefaultRefundDiscountPercent = 0.83 },
                new() { ChannelId = vnpay.Id, Name = "VNPay Store 02", Description = "Cửa hàng VNPay QR 02 (Chi trước + Hoàn lại)", DefaultPreDiscountPercent = 1.2, DefaultRefundDiscountPercent = 0.83 },
                new() { ChannelId = pos.Id, Name = "Máy POS 01", Description = "POS quẹt thẻ 01 (Chi trước + Hoàn lại)", DefaultPreDiscountPercent = 1.35, DefaultRefundDiscountPercent = 0.83 }
            };

            await _context.FinanceStores.AddRangeAsync(stores);
            await _context.SaveChangesAsync();
        }

        private async Task<FinanceDailyLedger> GetOrCreateLedgerWithCarryoverAsync(string date)
        {
            var ledger = await _context.FinanceDailyLedgers.FirstOrDefaultAsync(l => l.Date == date);
            if (ledger != null) return ledger;

            long carriedCapital = 0;
            long carriedHeld = 0;
            string? carriedHeldNote = null;

            var prevLedger = await _context.FinanceDailyLedgers
                .AsNoTracking()
                .Where(l => string.Compare(l.Date, date) < 0)
                .OrderByDescending(l => l.Date)
                .FirstOrDefaultAsync();

            if (prevLedger != null)
            {
                var prevBills = await _context.FinanceBills
                    .AsNoTracking()
                    .Where(b => b.Date == prevLedger.Date)
                    .ToListAsync();

                var prevOther = await _context.FinanceOtherExpenses
                    .AsNoTracking()
                    .Where(e => e.Date == prevLedger.Date && !e.IsReturned)
                    .SumAsync(e => (long?)e.Amount) ?? 0;

                var prevSpent = prevBills.Sum(b => b.Amount);
                var prevRecovered = prevBills.Sum(b => b.RecoveredAmount);
                carriedCapital = prevLedger.Capital - prevSpent + prevRecovered - prevOther;
                carriedHeld = prevLedger.HeldCapital;
                carriedHeldNote = prevLedger.HeldNote;
            }

            await DbPersistenceHelper.SyncSequenceAsync(_context, "FinanceDailyLedgers");
            ledger = new FinanceDailyLedger
            {
                Date = date,
                Capital = carriedCapital,
                HeldCapital = carriedHeld,
                HeldNote = carriedHeldNote,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            await _context.FinanceDailyLedgers.AddAsync(ledger);
            await _context.SaveChangesAsync();
            return ledger;
        }

        private static (long pre, long twoTierRefund, long momoRefund) SplitCollectedDiscountByChannel(
            FinanceBill b,
            Dictionary<int, FinanceChannel>? channelMap = null)
        {
            var code = (channelMap != null && channelMap.TryGetValue(b.ChannelId, out var ch)
                ? ch.Code
                : b.ChannelName).Trim().ToUpperInvariant();

            if (code.Contains("MOMO"))
            {
                return (0, 0, b.TotalDiscountAmount);
            }

            if (code.Contains("VNPAY") || code.Contains("POS"))
            {
                return (b.PreDiscountAmount, b.RefundDiscountAmount, 0);
            }

            return (b.PreDiscountAmount, 0, b.RefundDiscountAmount);
        }

        private static FinanceDailyLedgerDto ComputeDaySummary(
            FinanceDailyLedger ledger,
            List<FinanceBill> dayBills,
            List<FinanceOtherExpense>? dayOtherExpenses = null,
            Dictionary<int, FinanceChannel>? channelMap = null)
        {
            var spent = dayBills.Sum(b => b.Amount);
            var recovered = dayBills.Sum(b => b.RecoveredAmount);
            var otherExp = (dayOtherExpenses ?? new List<FinanceOtherExpense>()).Where(e => !e.IsReturned).Sum(e => e.Amount);
            var collectedBills = dayBills.Where(b => b.IsDiscountCollected).ToList();
            var pendingBills = dayBills.Where(b => !b.IsDiscountCollected && b.TotalDiscountAmount > 0).ToList();
            long preDisc = 0;
            long twoTierRefDisc = 0;
            long refDisc = 0;
            foreach (var b in collectedBills)
            {
                var (p, ttr, r) = SplitCollectedDiscountByChannel(b, channelMap);
                preDisc += p;
                twoTierRefDisc += ttr;
                refDisc += r;
            }
            // Giảm giá đã lấy = Hoàn lại MoMo + Vốn hoàn lại (VNPay + POS)
            var totDisc = twoTierRefDisc + refDisc;

            return new FinanceDailyLedgerDto
            {
                Date = ledger.Date,
                Capital = ledger.Capital,
                HeldCapital = ledger.HeldCapital,
                HeldNote = ledger.HeldNote,
                TotalSpent = spent,
                TotalRecovered = recovered,
                NegativeCapital = spent - recovered,
                RemainingCapital = ledger.Capital - spent + recovered - otherExp,
                TotalPreDiscount = preDisc,
                TotalTwoTierRefundDiscount = twoTierRefDisc,
                TotalRefundDiscount = refDisc,
                TotalDiscount = totDisc,
                TotalPendingDiscount = pendingBills.Sum(b => b.TotalDiscountAmount),
                PendingDiscountBillCount = pendingBills.Count,
                TotalOtherExpense = otherExp,
                OtherExpenseCount = dayOtherExpenses?.Count ?? 0,
                BillCount = dayBills.Count
            };
        }

        private static List<ChannelPieSliceDto> BuildPieBreakdown(
            List<FinanceBill> bills,
            Dictionary<int, FinanceChannel> channelMap)
        {
            var total = bills.Sum(b => b.Amount);
            return bills
                .GroupBy(b => b.ChannelId)
                .Select(g =>
                {
                    var ch = channelMap.TryGetValue(g.Key, out var found) ? found : null;
                    var amt = g.Sum(x => x.Amount);
                    return new ChannelPieSliceDto
                    {
                        ChannelId = g.Key,
                        ChannelName = ch?.Name ?? g.First().ChannelName,
                        Color = ch?.Color ?? "#0d9488",
                        TotalAmount = amt,
                        TotalDiscount = g.Where(x => x.IsDiscountCollected).Sum(x => x.TotalDiscountAmount),
                        BillCount = g.Count(),
                        Percentage = total > 0 ? Math.Round(amt * 100.0 / total, 1) : 0
                    };
                })
                .OrderByDescending(x => x.TotalAmount)
                .ToList();
        }

        public async Task<FinanceOverviewResponse> GetOverviewAsync(string date, string? month = null)
        {
            var cleanDate = string.IsNullOrWhiteSpace(date) ? DateTime.UtcNow.AddHours(7).ToString("yyyy-MM-dd") : date.Trim();
            var cleanMonth = !string.IsNullOrWhiteSpace(month) ? month.Trim() : cleanDate.Substring(0, 7);

            await EnsureDefaultChannelsSeededAsync();

            var channels = await _context.FinanceChannels.AsNoTracking().OrderBy(c => c.SortOrder).ThenBy(c => c.Id).ToListAsync();
            var stores = await _context.FinanceStores.AsNoTracking().OrderBy(s => s.Id).ToListAsync();
            var channelMap = channels.ToDictionary(c => c.Id);

            var ledger = await GetOrCreateLedgerWithCarryoverAsync(cleanDate);

            var dayBills = await _context.FinanceBills
                .AsNoTracking()
                .Where(b => b.Date == cleanDate)
                .OrderByDescending(b => b.Id)
                .ToListAsync();

            var monthBills = await _context.FinanceBills
                .AsNoTracking()
                .Where(b => b.Date.StartsWith(cleanMonth))
                .ToListAsync();

            var allLedgers = await _context.FinanceDailyLedgers
                .AsNoTracking()
                .OrderByDescending(l => l.Date)
                .Take(31)
                .ToListAsync();

            var recentBills = await _context.FinanceBills
                .AsNoTracking()
                .Where(b => allLedgers.Select(l => l.Date).Contains(b.Date))
                .ToListAsync();

            var dayOtherExpenses = await _context.FinanceOtherExpenses
                .AsNoTracking()
                .Where(e => e.Date == cleanDate)
                .OrderByDescending(e => e.Id)
                .ToListAsync();

            var monthOtherExpenses = await _context.FinanceOtherExpenses
                .AsNoTracking()
                .Where(e => e.Date.StartsWith(cleanMonth))
                .ToListAsync();

            var recentOtherExpenses = await _context.FinanceOtherExpenses
                .AsNoTracking()
                .Where(e => allLedgers.Select(l => l.Date).Contains(e.Date))
                .ToListAsync();

            var billsByDate = recentBills.GroupBy(b => b.Date).ToDictionary(g => g.Key, g => g.ToList());
            var otherByDate = recentOtherExpenses.GroupBy(e => e.Date).ToDictionary(g => g.Key, g => g.ToList());

            var history = allLedgers.Select(l =>
            {
                var list = billsByDate.TryGetValue(l.Date, out var bList) ? bList : new List<FinanceBill>();
                var oList = otherByDate.TryGetValue(l.Date, out var oFound) ? oFound : new List<FinanceOtherExpense>();
                return ComputeDaySummary(l, list, oList, channelMap);
            }).ToList();

            var channelDtos = channels.Select(c => new FinanceChannelDto
            {
                Id = c.Id,
                Name = c.Name,
                Code = c.Code,
                Color = c.Color,
                ImageUrl = c.ImageUrl,
                IsTwoTierDiscount = c.IsTwoTierDiscount,
                DiscountPresets = ParsePresets(c.DiscountPresetsJson, new List<double> { 1.0, 2.0, 5.0 }),
                RefundPresets = ParsePresets(c.RefundPresetsJson, new List<double> { 0.8, 0.83, 0.9 }),
                SortOrder = c.SortOrder,
                Stores = stores.Where(s => s.ChannelId == c.Id).Select(s => new FinanceStoreDto
                {
                    Id = s.Id,
                    ChannelId = s.ChannelId,
                    Name = s.Name,
                    Description = s.Description,
                    ImageUrl = s.ImageUrl,
                    DefaultPreDiscountPercent = s.DefaultPreDiscountPercent,
                    DefaultRefundDiscountPercent = s.DefaultRefundDiscountPercent
                }).ToList()
            }).ToList();

            var billDtos = dayBills.Select(b => MapBillDto(b, channelMap)).ToList();

            var monthSpent = monthBills.Sum(b => b.Amount);
            var monthRecovered = monthBills.Sum(b => b.RecoveredAmount);
            var monthCollectedBills = monthBills.Where(b => b.IsDiscountCollected).ToList();
            var monthPendingBills = monthBills
                .Where(b => !b.IsDiscountCollected && b.TotalDiscountAmount > 0)
                .OrderByDescending(b => b.Date)
                .ThenByDescending(b => b.Id)
                .ToList();

            long monthPreDisc = 0;
            long monthTwoTierRefDisc = 0;
            long monthRefDisc = 0;
            foreach (var b in monthCollectedBills)
            {
                var (p, ttr, r) = SplitCollectedDiscountByChannel(b, channelMap);
                monthPreDisc += p;
                monthTwoTierRefDisc += ttr;
                monthRefDisc += r;
            }

            return new FinanceOverviewResponse
            {
                Date = cleanDate,
                Month = cleanMonth,
                Ledger = ComputeDaySummary(ledger, dayBills, dayOtherExpenses, channelMap),
                Bills = billDtos,
                Channels = channelDtos,
                DayBreakdown = BuildPieBreakdown(dayBills, channelMap),
                MonthBreakdown = BuildPieBreakdown(monthBills, channelMap),
                MonthTotalSpent = monthSpent,
                MonthTotalRecovered = monthRecovered,
                MonthNegativeCapital = monthSpent - monthRecovered,
                MonthTotalPreDiscount = monthPreDisc,
                MonthTotalTwoTierRefundDiscount = monthTwoTierRefDisc,
                MonthTotalRefundDiscount = monthRefDisc,
                MonthTotalDiscount = monthTwoTierRefDisc + monthRefDisc,
                MonthTotalPendingDiscount = monthPendingBills.Sum(b => b.TotalDiscountAmount),
                MonthPendingDiscountBillCount = monthPendingBills.Count,
                MonthTotalOtherExpense = monthOtherExpenses.Where(e => !e.IsReturned).Sum(e => e.Amount),
                MonthBillCount = monthBills.Count,
                PendingDiscountBills = monthPendingBills.Select(b => MapBillDto(b, channelMap)).ToList(),
                OtherExpenses = dayOtherExpenses.Select(e => new FinanceOtherExpenseDto
                {
                    Id = e.Id,
                    Date = e.Date,
                    Amount = e.Amount,
                    Note = e.Note,
                    IsReturned = e.IsReturned,
                    CreatedAt = e.CreatedAt.AddHours(7).ToString("HH:mm dd/MM")
                }).ToList(),
                History = history
            };
        }

        private static FinanceBillDto MapBillDto(FinanceBill b, Dictionary<int, FinanceChannel> channelMap)
        {
            var color = channelMap.TryGetValue(b.ChannelId, out var ch) ? ch.Color : "#0d9488";
            return new FinanceBillDto
            {
                Id = b.Id,
                Date = b.Date,
                ChannelId = b.ChannelId,
                ChannelName = b.ChannelName,
                ChannelColor = color,
                StoreId = b.StoreId,
                StoreName = b.StoreName,
                StoreImageUrl = b.StoreImageUrl,
                Amount = b.Amount,
                PreDiscountPercent = b.PreDiscountPercent,
                PreDiscountAmount = b.PreDiscountAmount,
                RefundDiscountPercent = b.RefundDiscountPercent,
                RefundDiscountAmount = b.RefundDiscountAmount,
                TotalDiscountAmount = b.TotalDiscountAmount,
                IsRecovered = b.IsRecovered,
                RecoveredAmount = b.RecoveredAmount,
                RecoveredAt = b.RecoveredAt?.AddHours(7).ToString("HH:mm dd/MM"),
                IsDiscountCollected = b.IsDiscountCollected,
                DiscountNote = b.DiscountNote,
                DiscountCollectedAt = b.DiscountCollectedAt?.AddHours(7).ToString("HH:mm dd/MM"),
                Note = b.Note,
                CreatedAt = b.CreatedAt.AddHours(7).ToString("HH:mm dd/MM")
            };
        }

        public async Task<FinanceDailyLedgerDto> UpdateDailyLedgerAsync(UpdateDailyLedgerRequest request)
        {
            var ledger = await GetOrCreateLedgerWithCarryoverAsync(request.Date.Trim());
            ledger.Capital = request.Capital;
            ledger.HeldCapital = request.HeldCapital;
            ledger.HeldNote = request.HeldNote;
            ledger.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            var dayBills = await _context.FinanceBills.AsNoTracking().Where(b => b.Date == ledger.Date).ToListAsync();
            var dayOther = await _context.FinanceOtherExpenses.AsNoTracking().Where(e => e.Date == ledger.Date).ToListAsync();
            return ComputeDaySummary(ledger, dayBills, dayOther);
        }

        public async Task<FinanceBillDto> CreateBillAsync(CreateFinanceBillRequest request)
        {
            if (request.Amount <= 0) throw new ArgumentException("Số tiền chi phải lớn hơn 0.");

            var cleanDate = string.IsNullOrWhiteSpace(request.Date) ? DateTime.UtcNow.AddHours(7).ToString("yyyy-MM-dd") : request.Date.Trim();
            await GetOrCreateLedgerWithCarryoverAsync(cleanDate);

            var channel = await _context.FinanceChannels.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.ChannelId)
                ?? throw new KeyNotFoundException("Không tìm thấy kênh/sản phẩm chi.");

            FinanceStore? store = null;
            if (request.StoreId.HasValue && request.StoreId.Value > 0)
            {
                store = await _context.FinanceStores.AsNoTracking().FirstOrDefaultAsync(s => s.Id == request.StoreId.Value);
            }

            var preAmt = (long)Math.Round(request.Amount * (request.PreDiscountPercent / 100.0), MidpointRounding.AwayFromZero);
            var refundAmt = (long)Math.Round(request.Amount * (request.RefundDiscountPercent / 100.0), MidpointRounding.AwayFromZero);
            var totalDiscount = preAmt + refundAmt;

            await DbPersistenceHelper.SyncSequenceAsync(_context, "FinanceBills");
            var bill = new FinanceBill
            {
                Date = cleanDate,
                ChannelId = channel.Id,
                ChannelName = channel.Name,
                StoreId = store?.Id,
                StoreName = store?.Name ?? (string.IsNullOrWhiteSpace(request.StoreName) ? channel.Name : request.StoreName.Trim()),
                StoreImageUrl = store?.ImageUrl ?? channel.ImageUrl,
                Amount = request.Amount,
                PreDiscountPercent = request.PreDiscountPercent,
                PreDiscountAmount = preAmt,
                RefundDiscountPercent = request.RefundDiscountPercent,
                RefundDiscountAmount = refundAmt,
                TotalDiscountAmount = totalDiscount,
                IsRecovered = false,
                RecoveredAmount = 0,
                Note = request.Note,
                CreatedAt = DateTime.UtcNow
            };

            await _context.FinanceBills.AddAsync(bill);
            await _context.SaveChangesAsync();

            var map = new Dictionary<int, FinanceChannel> { { channel.Id, channel } };
            return MapBillDto(bill, map);
        }

        public async Task<FinanceBillDto> UpdateBillAsync(int billId, UpdateFinanceBillRequest request)
        {
            if (request.Amount <= 0) throw new ArgumentException("Số tiền chi phải lớn hơn 0.");

            var bill = await _context.FinanceBills.FirstOrDefaultAsync(b => b.Id == billId)
                ?? throw new KeyNotFoundException($"Không tìm thấy bill #{billId}");

            var preAmt = (long)Math.Round(request.Amount * (request.PreDiscountPercent / 100.0), MidpointRounding.AwayFromZero);
            var refundAmt = (long)Math.Round(request.Amount * (request.RefundDiscountPercent / 100.0), MidpointRounding.AwayFromZero);

            bill.Amount = request.Amount;
            bill.PreDiscountPercent = request.PreDiscountPercent;
            bill.PreDiscountAmount = preAmt;
            bill.RefundDiscountPercent = request.RefundDiscountPercent;
            bill.RefundDiscountAmount = refundAmt;
            bill.TotalDiscountAmount = preAmt + refundAmt;
            bill.Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();

            if (bill.RecoveredAmount > bill.Amount)
            {
                bill.RecoveredAmount = bill.Amount;
            }
            bill.IsRecovered = bill.RecoveredAmount >= bill.Amount;

            await _context.SaveChangesAsync();
            var ch = await _context.FinanceChannels.AsNoTracking().FirstOrDefaultAsync(c => c.Id == bill.ChannelId);
            var map = ch != null ? new Dictionary<int, FinanceChannel> { { ch.Id, ch } } : new Dictionary<int, FinanceChannel>();
            return MapBillDto(bill, map);
        }

        public async Task<FinanceBillDto> RecoverBillAsync(int billId, RecoverBillRequest? request)
        {
            var bill = await _context.FinanceBills.FirstOrDefaultAsync(b => b.Id == billId)
                ?? throw new KeyNotFoundException($"Không tìm thấy bill #{billId}");

            if (request?.Undo == true)
            {
                bill.IsRecovered = false;
                bill.RecoveredAmount = 0;
                bill.RecoveredAt = null;
            }
            else
            {
                long newRecovered;
                if (request?.RecoveredAmount.HasValue == true && request.RecoveredAmount.Value > 0)
                {
                    newRecovered = request.AddToExisting
                        ? bill.RecoveredAmount + request.RecoveredAmount.Value
                        : request.RecoveredAmount.Value;
                }
                else
                {
                    newRecovered = bill.Amount;
                }

                bill.RecoveredAmount = Math.Min(bill.Amount, Math.Max(0, newRecovered));
                bill.IsRecovered = bill.RecoveredAmount >= bill.Amount;
                bill.RecoveredAt = bill.RecoveredAmount > 0 ? DateTime.UtcNow : null;
            }

            await _context.SaveChangesAsync();
            var ch = await _context.FinanceChannels.AsNoTracking().FirstOrDefaultAsync(c => c.Id == bill.ChannelId);
            var map = ch != null ? new Dictionary<int, FinanceChannel> { { ch.Id, ch } } : new Dictionary<int, FinanceChannel>();
            return MapBillDto(bill, map);
        }

        public async Task<FinanceBillDto> CollectDiscountAsync(int billId, CollectDiscountRequest? request)
        {
            var bill = await _context.FinanceBills.FirstOrDefaultAsync(b => b.Id == billId)
                ?? throw new KeyNotFoundException($"Không tìm thấy bill #{billId}");

            if (request != null)
            {
                bill.IsDiscountCollected = request.IsCollected;
                bill.DiscountCollectedAt = request.IsCollected ? DateTime.UtcNow : null;
                if (request.DiscountNote != null)
                {
                    bill.DiscountNote = string.IsNullOrWhiteSpace(request.DiscountNote)
                        ? null
                        : request.DiscountNote.Trim();
                }
            }

            await _context.SaveChangesAsync();
            var ch = await _context.FinanceChannels.AsNoTracking().FirstOrDefaultAsync(c => c.Id == bill.ChannelId);
            var map = ch != null ? new Dictionary<int, FinanceChannel> { { ch.Id, ch } } : new Dictionary<int, FinanceChannel>();
            return MapBillDto(bill, map);
        }

        public async Task<bool> DeleteBillAsync(int billId)
        {
            var bill = await _context.FinanceBills.FirstOrDefaultAsync(b => b.Id == billId);
            if (bill == null) return false;
            _context.FinanceBills.Remove(bill);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<FinanceOtherExpenseDto> CreateOtherExpenseAsync(CreateOtherExpenseRequest request)
        {
            if (request.Amount <= 0) throw new ArgumentException("Số tiền chi phí khác phải lớn hơn 0.");
            var cleanDate = string.IsNullOrWhiteSpace(request.Date)
                ? DateTime.UtcNow.AddHours(7).ToString("yyyy-MM-dd")
                : request.Date.Trim();

            await GetOrCreateLedgerWithCarryoverAsync(cleanDate);
            await DbPersistenceHelper.SyncSequenceAsync(_context, "FinanceOtherExpenses");

            var entity = new FinanceOtherExpense
            {
                Date = cleanDate,
                Amount = request.Amount,
                Note = (request.Note ?? string.Empty).Trim(),
                IsReturned = false,
                CreatedAt = DateTime.UtcNow
            };

            await _context.FinanceOtherExpenses.AddAsync(entity);
            await _context.SaveChangesAsync();

            return new FinanceOtherExpenseDto
            {
                Id = entity.Id,
                Date = entity.Date,
                Amount = entity.Amount,
                Note = entity.Note,
                IsReturned = entity.IsReturned,
                CreatedAt = entity.CreatedAt.AddHours(7).ToString("HH:mm dd/MM")
            };
        }

        public async Task<FinanceOtherExpenseDto> ToggleOtherExpenseReturnAsync(int id)
        {
            var entity = await _context.FinanceOtherExpenses.FirstOrDefaultAsync(e => e.Id == id)
                ?? throw new KeyNotFoundException($"Không tìm thấy khoản chi khác #{id}");
            entity.IsReturned = !entity.IsReturned;
            await _context.SaveChangesAsync();

            return new FinanceOtherExpenseDto
            {
                Id = entity.Id,
                Date = entity.Date,
                Amount = entity.Amount,
                Note = entity.Note,
                IsReturned = entity.IsReturned,
                CreatedAt = entity.CreatedAt.AddHours(7).ToString("HH:mm dd/MM")
            };
        }

        public async Task<bool> DeleteOtherExpenseAsync(int id)
        {
            var entity = await _context.FinanceOtherExpenses.FirstOrDefaultAsync(e => e.Id == id);
            if (entity == null) return false;
            _context.FinanceOtherExpenses.Remove(entity);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<FinanceChannelDto> UpsertChannelAsync(int? id, UpsertFinanceChannelRequest request)
        {
            FinanceChannel entity;
            if (id.HasValue && id.Value > 0)
            {
                entity = await _context.FinanceChannels.FirstOrDefaultAsync(c => c.Id == id.Value)
                    ?? throw new KeyNotFoundException("Không tìm thấy danh mục sản phẩm.");
            }
            else
            {
                await DbPersistenceHelper.SyncSequenceAsync(_context, "FinanceChannels");
                entity = new FinanceChannel
                {
                    SortOrder = (await _context.FinanceChannels.CountAsync()) + 1,
                    CreatedAt = DateTime.UtcNow
                };
                await _context.FinanceChannels.AddAsync(entity);
            }

            entity.Name = request.Name.Trim();
            entity.Code = string.IsNullOrWhiteSpace(request.Code) ? entity.Name.ToUpper().Replace(" ", "_") : request.Code.Trim().ToUpper();
            if (!string.IsNullOrWhiteSpace(request.Color)) entity.Color = request.Color.Trim();
            if (request.ImageUrl != null) entity.ImageUrl = request.ImageUrl;
            entity.IsTwoTierDiscount = request.IsTwoTierDiscount;
            if (request.DiscountPresets != null)
            {
                entity.DiscountPresetsJson = JsonSerializer.Serialize(request.DiscountPresets);
            }
            if (request.RefundPresets != null)
            {
                entity.RefundPresetsJson = JsonSerializer.Serialize(request.RefundPresets);
            }

            await _context.SaveChangesAsync();

            var stores = await _context.FinanceStores.AsNoTracking().Where(s => s.ChannelId == entity.Id).ToListAsync();
            return new FinanceChannelDto
            {
                Id = entity.Id,
                Name = entity.Name,
                Code = entity.Code,
                Color = entity.Color,
                ImageUrl = entity.ImageUrl,
                IsTwoTierDiscount = entity.IsTwoTierDiscount,
                DiscountPresets = ParsePresets(entity.DiscountPresetsJson, new List<double> { 1.0, 2.0, 5.0 }),
                RefundPresets = ParsePresets(entity.RefundPresetsJson, new List<double> { 0.8, 0.83, 0.9 }),
                SortOrder = entity.SortOrder,
                Stores = stores.Select(s => new FinanceStoreDto
                {
                    Id = s.Id,
                    ChannelId = s.ChannelId,
                    Name = s.Name,
                    Description = s.Description,
                    ImageUrl = s.ImageUrl,
                    DefaultPreDiscountPercent = s.DefaultPreDiscountPercent,
                    DefaultRefundDiscountPercent = s.DefaultRefundDiscountPercent
                }).ToList()
            };
        }

        public async Task<bool> DeleteChannelAsync(int id)
        {
            var ch = await _context.FinanceChannels.FirstOrDefaultAsync(c => c.Id == id);
            if (ch == null) return false;
            var stores = await _context.FinanceStores.Where(s => s.ChannelId == id).ToListAsync();
            _context.FinanceStores.RemoveRange(stores);
            _context.FinanceChannels.Remove(ch);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<FinanceStoreDto> UpsertStoreAsync(int? id, UpsertFinanceStoreRequest request)
        {
            FinanceStore entity;
            if (id.HasValue && id.Value > 0)
            {
                entity = await _context.FinanceStores.FirstOrDefaultAsync(s => s.Id == id.Value)
                    ?? throw new KeyNotFoundException("Không tìm thấy cửa hàng.");
            }
            else
            {
                await DbPersistenceHelper.SyncSequenceAsync(_context, "FinanceStores");
                entity = new FinanceStore { CreatedAt = DateTime.UtcNow };
                await _context.FinanceStores.AddAsync(entity);
            }

            entity.ChannelId = request.ChannelId;
            entity.Name = request.Name.Trim();
            entity.Description = request.Description;
            if (request.ImageUrl != null) entity.ImageUrl = request.ImageUrl;
            entity.DefaultPreDiscountPercent = request.DefaultPreDiscountPercent;
            entity.DefaultRefundDiscountPercent = request.DefaultRefundDiscountPercent;

            await _context.SaveChangesAsync();

            return new FinanceStoreDto
            {
                Id = entity.Id,
                ChannelId = entity.ChannelId,
                Name = entity.Name,
                Description = entity.Description,
                ImageUrl = entity.ImageUrl,
                DefaultPreDiscountPercent = entity.DefaultPreDiscountPercent,
                DefaultRefundDiscountPercent = entity.DefaultRefundDiscountPercent
            };
        }

        public async Task<bool> DeleteStoreAsync(int id)
        {
            var s = await _context.FinanceStores.FirstOrDefaultAsync(x => x.Id == id);
            if (s == null) return false;
            _context.FinanceStores.Remove(s);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
