using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Nhaxuong.MODEL.Entities
{
    public class FinanceChannel
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty; // MoMo, VNPay, Shopee, POS, Ví Khác

        [Required]
        [MaxLength(50)]
        public string Code { get; set; } = string.Empty;

        [MaxLength(30)]
        public string Color { get; set; } = "#0d9488";

        public string? ImageUrl { get; set; }

        public bool IsTwoTierDiscount { get; set; } = false; // true cho POS (chi trước + hoàn lại)

        public string? DiscountPresetsJson { get; set; } // JSON mảng gợi ý nhanh VD: [1.17, 1.2, 1.35]

        public string? RefundPresetsJson { get; set; } // JSON mảng gợi ý hoàn lại VD: [0.8, 0.83, 0.9]

        public int SortOrder { get; set; } = 0;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class FinanceStore
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        public int ChannelId { get; set; }

        [Required]
        [MaxLength(150)]
        public string Name { get; set; } = string.Empty; // VD: TAP HOA HN

        [MaxLength(500)]
        public string? Description { get; set; }

        public string? ImageUrl { get; set; }

        public double DefaultPreDiscountPercent { get; set; } = 0;

        public double DefaultRefundDiscountPercent { get; set; } = 0;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class FinanceDailyLedger
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [MaxLength(20)]
        public string Date { get; set; } = string.Empty; // yyyy-MM-dd

        public long Capital { get; set; } = 0; // Vốn đầu ngày

        public long HeldCapital { get; set; } = 0; // Vốn ngâm

        [MaxLength(500)]
        public string? HeldNote { get; set; } // Ghi chú ngâm ở đâu (MoMo, VNPay, POS...)

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class FinanceBill
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [MaxLength(20)]
        public string Date { get; set; } = string.Empty; // yyyy-MM-dd

        public int ChannelId { get; set; }

        [MaxLength(100)]
        public string ChannelName { get; set; } = string.Empty;

        public int? StoreId { get; set; }

        [MaxLength(150)]
        public string StoreName { get; set; } = string.Empty;

        public string? StoreImageUrl { get; set; }

        public long Amount { get; set; } // Số tiền chi

        public double PreDiscountPercent { get; set; } // % giảm giá (hoặc % chi trước của POS)

        public long PreDiscountAmount { get; set; }

        public double RefundDiscountPercent { get; set; } // % hoàn lại (POS)

        public long RefundDiscountAmount { get; set; }

        public long TotalDiscountAmount { get; set; } // PreDiscountAmount + RefundDiscountAmount

        public bool IsRecovered { get; set; } = false; // Đã bấm nút Lấy lại vốn chưa

        public long RecoveredAmount { get; set; } = 0;

        public DateTime? RecoveredAt { get; set; }

        public bool IsDiscountCollected { get; set; } = false; // Đã lấy được tiền giảm giá chưa

        [MaxLength(500)]
        public string? DiscountNote { get; set; } // Ghi chú giảm giá chưa lấy VD: "phúc thiếu"

        public DateTime? DiscountCollectedAt { get; set; }

        [MaxLength(500)]
        public string? Note { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class FinanceOtherExpense
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [MaxLength(20)]
        public string Date { get; set; } = string.Empty; // yyyy-MM-dd

        public long Amount { get; set; } = 0;

        [MaxLength(500)]
        public string Note { get; set; } = string.Empty; // VD: Tuấn mượn

        public bool IsReturned { get; set; } = false; // Đã trả lại chưa

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
