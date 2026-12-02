namespace Nhaxuong.SERVICE.DTOs
{
    public class FinanceChannelDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string Color { get; set; } = "#0d9488";
        public string? ImageUrl { get; set; }
        public bool IsTwoTierDiscount { get; set; }
        public List<double> DiscountPresets { get; set; } = new();
        public List<double> RefundPresets { get; set; } = new();
        public int SortOrder { get; set; }
        public List<FinanceStoreDto> Stores { get; set; } = new();
    }

    public class UpsertFinanceChannelRequest
    {
        public string Name { get; set; } = string.Empty;
        public string? Code { get; set; }
        public string? Color { get; set; }
        public string? ImageUrl { get; set; }
        public bool IsTwoTierDiscount { get; set; }
        public List<double>? DiscountPresets { get; set; }
        public List<double>? RefundPresets { get; set; }
    }

    public class FinanceStoreDto
    {
        public int Id { get; set; }
        public int ChannelId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? ImageUrl { get; set; }
        public double DefaultPreDiscountPercent { get; set; }
        public double DefaultRefundDiscountPercent { get; set; }
    }

    public class UpsertFinanceStoreRequest
    {
        public int ChannelId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? ImageUrl { get; set; }
        public double DefaultPreDiscountPercent { get; set; }
        public double DefaultRefundDiscountPercent { get; set; }
    }

    public class FinanceDailyLedgerDto
    {
        public string Date { get; set; } = string.Empty;
        public long Capital { get; set; }
        public long HeldCapital { get; set; }
        public string? HeldNote { get; set; }
        public long TotalSpent { get; set; }
        public long TotalRecovered { get; set; }
        public long NegativeCapital { get; set; } // TotalSpent - TotalRecovered
        public long RemainingCapital { get; set; } // Capital - TotalSpent + TotalRecovered
        public long TotalPreDiscount { get; set; }
        public long TotalTwoTierRefundDiscount { get; set; }
        public long TotalRefundDiscount { get; set; }
        public long TotalDiscount { get; set; }
        public long TotalPendingDiscount { get; set; }
        public int PendingDiscountBillCount { get; set; }
        public long TotalOtherExpense { get; set; }
        public int OtherExpenseCount { get; set; }
        public int BillCount { get; set; }
    }

    public class UpdateDailyLedgerRequest
    {
        public string Date { get; set; } = string.Empty;
        public long Capital { get; set; }
        public long HeldCapital { get; set; }
        public string? HeldNote { get; set; }
    }

    public class FinanceBillDto
    {
        public int Id { get; set; }
        public string Date { get; set; } = string.Empty;
        public int ChannelId { get; set; }
        public string ChannelName { get; set; } = string.Empty;
        public string ChannelColor { get; set; } = "#0d9488";
        public int? StoreId { get; set; }
        public string StoreName { get; set; } = string.Empty;
        public string? StoreImageUrl { get; set; }
        public long Amount { get; set; }
        public double PreDiscountPercent { get; set; }
        public long PreDiscountAmount { get; set; }
        public double RefundDiscountPercent { get; set; }
        public long RefundDiscountAmount { get; set; }
        public long TotalDiscountAmount { get; set; }
        public bool IsRecovered { get; set; }
        public long RecoveredAmount { get; set; }
        public string? RecoveredAt { get; set; }
        public bool IsDiscountCollected { get; set; }
        public string? DiscountNote { get; set; }
        public string? DiscountCollectedAt { get; set; }
        public string? Note { get; set; }
        public string CreatedAt { get; set; } = string.Empty;
    }

    public class CreateFinanceBillRequest
    {
        public string Date { get; set; } = string.Empty;
        public int ChannelId { get; set; }
        public int? StoreId { get; set; }
        public string? StoreName { get; set; }
        public long Amount { get; set; }
        public double PreDiscountPercent { get; set; }
        public double RefundDiscountPercent { get; set; }
        public string? Note { get; set; }
    }

    public class UpdateFinanceBillRequest
    {
        public long Amount { get; set; }
        public double PreDiscountPercent { get; set; }
        public double RefundDiscountPercent { get; set; }
        public string? Note { get; set; }
    }

    public class RecoverBillRequest
    {
        public long? RecoveredAmount { get; set; }
        public bool AddToExisting { get; set; } = false;
        public bool Undo { get; set; }
    }

    public class CollectDiscountRequest
    {
        public bool IsCollected { get; set; }
        public string? DiscountNote { get; set; }
    }

    public class FinanceOtherExpenseDto
    {
        public int Id { get; set; }
        public string Date { get; set; } = string.Empty;
        public long Amount { get; set; }
        public string Note { get; set; } = string.Empty;
        public bool IsReturned { get; set; }
        public string CreatedAt { get; set; } = string.Empty;
    }

    public class CreateOtherExpenseRequest
    {
        public string Date { get; set; } = string.Empty;
        public long Amount { get; set; }
        public string Note { get; set; } = string.Empty;
    }

    public class ChannelPieSliceDto
    {
        public int ChannelId { get; set; }
        public string ChannelName { get; set; } = string.Empty;
        public string Color { get; set; } = "#0d9488";
        public long TotalAmount { get; set; }
        public long TotalDiscount { get; set; }
        public int BillCount { get; set; }
        public double Percentage { get; set; }
    }

    public class FinanceOverviewResponse
    {
        public string Date { get; set; } = string.Empty;
        public string Month { get; set; } = string.Empty;
        public FinanceDailyLedgerDto Ledger { get; set; } = new();
        public List<FinanceBillDto> Bills { get; set; } = new();
        public List<FinanceChannelDto> Channels { get; set; } = new();
        public List<ChannelPieSliceDto> DayBreakdown { get; set; } = new();
        public List<ChannelPieSliceDto> MonthBreakdown { get; set; } = new();
        public long MonthTotalSpent { get; set; }
        public long MonthTotalRecovered { get; set; }
        public long MonthNegativeCapital { get; set; }
        public long MonthTotalPreDiscount { get; set; }
        public long MonthTotalTwoTierRefundDiscount { get; set; }
        public long MonthTotalRefundDiscount { get; set; }
        public long MonthTotalDiscount { get; set; }
        public long MonthTotalPendingDiscount { get; set; }
        public int MonthPendingDiscountBillCount { get; set; }
        public long MonthTotalOtherExpense { get; set; }
        public int MonthBillCount { get; set; }
        public List<FinanceBillDto> PendingDiscountBills { get; set; } = new();
        public List<FinanceOtherExpenseDto> OtherExpenses { get; set; } = new();
        public List<FinanceDailyLedgerDto> History { get; set; } = new();
    }
}
