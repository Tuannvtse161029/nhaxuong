using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Nhaxuong.MODEL.Configurations;
using Nhaxuong.MODEL.Entities;

namespace Nhaxuong.SERVICE.Services
{
    public static class DbPersistenceHelper
    {
        private static readonly object _statusLock = new();
        public static bool IsDatabaseConnected { get; private set; }
        public static string? LastDatabaseError { get; private set; }
        public static DateTime LastCheckedUtc { get; private set; } = DateTime.UtcNow;

        public static void MarkConnected()
        {
            lock (_statusLock)
            {
                IsDatabaseConnected = true;
                LastDatabaseError = null;
                LastCheckedUtc = DateTime.UtcNow;
            }
        }

        public static void MarkDisconnected(Exception ex)
        {
            var raw = ex.InnerException?.Message ?? ex.Message;
            var sanitized = Regex.Replace(raw, @"(Password|Pwd)=([^;]+)", "$1=***", RegexOptions.IgnoreCase);
            lock (_statusLock)
            {
                IsDatabaseConnected = false;
                LastDatabaseError = sanitized;
                LastCheckedUtc = DateTime.UtcNow;
            }
        }

        public static List<Category> GetDefaultCategoryEntities()
        {
            return new List<Category>
            {
                new() { Code = "BAN_KHUNG_XUONG", Name = "Bán Khung Nhà Xưởng", Icon = "Warehouse", Desc = "Khung nhà xưởng tiền chế, kết cấu Zamil khẩu độ lớn", Active = true },
                new() { Code = "COT_KEO", Name = "Cột Kèo & Dầm Thép", Icon = "Layers", Desc = "Cột dầm H, I, kèo mái, hệ giằng, xà gồ Z và C mạ kẽm", Active = true },
                new() { Code = "THEP_HINH_I", Name = "Thép Hình I (I 200, I 300, I 500)", Icon = "Grid", Desc = "Thép hình đúc I 200, I 300, I 500 cắt theo quy cách tiêu chuẩn", Active = true },
                new() { Code = "TON_LOP_VACH", Name = "Tôn (Tôn Lợp & Tôn Vách)", Icon = "FileText", Desc = "Tôn lợp mái 5 sóng, 9 sóng, tôn chống nóng PU và tôn vách bao che", Active = true },
                new() { Code = "TON_SAN_DECK", Name = "Tôn Sàn (Decking)", Icon = "LayoutGrid", Desc = "Tôn sàn Deck H50W1000 mạ kẽm cuộn đúc bê tông sàn nhà kho", Active = true },
                new() { Code = "ONG_PCCC", Name = "Ống Phòng Cháy Chữa Cháy (PCCC)", Icon = "ShieldAlert", Desc = "Ống thép hàn đen, ống mạ kẽm PCCC tiêu chuẩn ASTM/BS", Active = true },
                new() { Code = "THANH_LY_XUONG", Name = "Thanh Lý Trọn Gói Nhà Xưởng", Icon = "Truck", Desc = "Thu mua thanh lý và bàn giao trọn gói nhà xưởng cũ tại công trình", Active = true },
                new() { Code = "THIET_KE_3D", Name = "Xem Thiết Kế 3D Nhà Xưởng", Icon = "Box", Desc = "Bản vẽ 2D AutoCAD & Mô hình 3D tương tác 360°, tra cứu theo kích thước và kết cấu", Active = true }
            };
        }

        public static async Task SyncSequenceAsync(AppDbContext db, string tableName)
        {
            try
            {
                var sql = $@"
                    SELECT setval(
                        pg_get_serial_sequence('""{tableName}""', 'Id'),
                        GREATEST(COALESCE((SELECT MAX(""Id"") FROM ""{tableName}""), 0), 1),
                        (SELECT COUNT(*) FROM ""{tableName}"") > 0
                    );";
                await db.Database.ExecuteSqlRawAsync(sql);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DbPersistenceHelper] Sequence sync warning for {tableName}: {ex.Message}");
            }
        }

        public static bool IsUniqueIdViolation(Exception ex)
        {
            var msg = (ex.InnerException?.Message ?? ex.Message) ?? "";
            return msg.Contains("23505") || msg.Contains("PK_Properties") || msg.Contains("PK_Categories") || msg.Contains("PK_Notices");
        }

        public static async Task EnsureSchemaAndSeedAsync(AppDbContext db)
        {
            await db.Database.ExecuteSqlRawAsync(@"
                ALTER TABLE ""Properties"" ADD COLUMN IF NOT EXISTS ""StockStatus"" VARCHAR(50) DEFAULT 'IN_STOCK';
                ALTER TABLE ""Properties"" ADD COLUMN IF NOT EXISTS ""StorageLocation"" VARCHAR(50) DEFAULT 'AT_YARD';
                ALTER TABLE ""Properties"" ADD COLUMN IF NOT EXISTS ""City"" VARCHAR(100);
                ALTER TABLE ""Properties"" ADD COLUMN IF NOT EXISTS ""District"" VARCHAR(100);
                ALTER TABLE ""Properties"" ADD COLUMN IF NOT EXISTS ""Length"" DOUBLE PRECISION;
                ALTER TABLE ""Properties"" ADD COLUMN IF NOT EXISTS ""Width"" DOUBLE PRECISION;
                ALTER TABLE ""Properties"" ADD COLUMN IF NOT EXISTS ""StructureType"" VARCHAR(100);
                ALTER TABLE ""Properties"" ADD COLUMN IF NOT EXISTS ""HasCrane"" BOOLEAN DEFAULT FALSE;
                ALTER TABLE ""Properties"" ADD COLUMN IF NOT EXISTS ""CraneCapacity"" VARCHAR(100);
                ALTER TABLE ""Properties"" ADD COLUMN IF NOT EXISTS ""Drawing2DUrl"" TEXT;
                ALTER TABLE ""Properties"" ADD COLUMN IF NOT EXISTS ""GalleryJson"" TEXT;

                CREATE TABLE IF NOT EXISTS ""AppSettings"" (
                    ""Key"" VARCHAR(100) PRIMARY KEY,
                    ""Value"" TEXT NOT NULL DEFAULT '',
                    ""UpdatedAt"" TIMESTAMPTZ NOT NULL DEFAULT NOW()
                );

                CREATE TABLE IF NOT EXISTS ""UploadedAssets"" (
                    ""Id"" INTEGER GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,
                    ""FileName"" VARCHAR(255) NOT NULL UNIQUE,
                    ""Category"" VARCHAR(30) NOT NULL DEFAULT '3d',
                    ""ContentType"" VARCHAR(100) NOT NULL DEFAULT 'application/octet-stream',
                    ""TextContent"" TEXT NULL,
                    ""BinaryData"" BYTEA NULL,
                    ""Size"" BIGINT NOT NULL DEFAULT 0,
                    ""CreatedAt"" TIMESTAMPTZ NOT NULL DEFAULT NOW()
                );

                CREATE TABLE IF NOT EXISTS ""FinanceChannels"" (
                    ""Id"" INTEGER GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,
                    ""Name"" VARCHAR(100) NOT NULL,
                    ""Code"" VARCHAR(50) NOT NULL,
                    ""Color"" VARCHAR(30) NOT NULL DEFAULT '#0d9488',
                    ""ImageUrl"" TEXT NULL,
                    ""IsTwoTierDiscount"" BOOLEAN NOT NULL DEFAULT FALSE,
                    ""DiscountPresetsJson"" TEXT NULL,
                    ""RefundPresetsJson"" TEXT NULL,
                    ""SortOrder"" INTEGER NOT NULL DEFAULT 0,
                    ""CreatedAt"" TIMESTAMPTZ NOT NULL DEFAULT NOW()
                );

                CREATE TABLE IF NOT EXISTS ""FinanceStores"" (
                    ""Id"" INTEGER GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,
                    ""ChannelId"" INTEGER NOT NULL,
                    ""Name"" VARCHAR(150) NOT NULL,
                    ""Description"" VARCHAR(500) NULL,
                    ""ImageUrl"" TEXT NULL,
                    ""DefaultPreDiscountPercent"" DOUBLE PRECISION NOT NULL DEFAULT 0,
                    ""DefaultRefundDiscountPercent"" DOUBLE PRECISION NOT NULL DEFAULT 0,
                    ""CreatedAt"" TIMESTAMPTZ NOT NULL DEFAULT NOW()
                );

                CREATE TABLE IF NOT EXISTS ""FinanceDailyLedgers"" (
                    ""Id"" INTEGER GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,
                    ""Date"" VARCHAR(20) NOT NULL UNIQUE,
                    ""Capital"" BIGINT NOT NULL DEFAULT 0,
                    ""HeldCapital"" BIGINT NOT NULL DEFAULT 0,
                    ""HeldNote"" VARCHAR(500) NULL,
                    ""UpdatedAt"" TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                    ""CreatedAt"" TIMESTAMPTZ NOT NULL DEFAULT NOW()
                );

                CREATE TABLE IF NOT EXISTS ""FinanceBills"" (
                    ""Id"" INTEGER GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,
                    ""Date"" VARCHAR(20) NOT NULL,
                    ""ChannelId"" INTEGER NOT NULL,
                    ""ChannelName"" VARCHAR(100) NOT NULL DEFAULT '',
                    ""StoreId"" INTEGER NULL,
                    ""StoreName"" VARCHAR(150) NOT NULL DEFAULT '',
                    ""StoreImageUrl"" TEXT NULL,
                    ""Amount"" BIGINT NOT NULL DEFAULT 0,
                    ""PreDiscountPercent"" DOUBLE PRECISION NOT NULL DEFAULT 0,
                    ""PreDiscountAmount"" BIGINT NOT NULL DEFAULT 0,
                    ""RefundDiscountPercent"" DOUBLE PRECISION NOT NULL DEFAULT 0,
                    ""RefundDiscountAmount"" BIGINT NOT NULL DEFAULT 0,
                    ""TotalDiscountAmount"" BIGINT NOT NULL DEFAULT 0,
                    ""IsRecovered"" BOOLEAN NOT NULL DEFAULT FALSE,
                    ""RecoveredAmount"" BIGINT NOT NULL DEFAULT 0,
                    ""RecoveredAt"" TIMESTAMPTZ NULL,
                    ""IsDiscountCollected"" BOOLEAN NOT NULL DEFAULT FALSE,
                    ""DiscountNote"" VARCHAR(500) NULL,
                    ""DiscountCollectedAt"" TIMESTAMPTZ NULL,
                    ""Note"" VARCHAR(500) NULL,
                    ""CreatedAt"" TIMESTAMPTZ NOT NULL DEFAULT NOW()
                );

                ALTER TABLE ""FinanceBills"" ADD COLUMN IF NOT EXISTS ""IsDiscountCollected"" BOOLEAN NOT NULL DEFAULT FALSE;
                ALTER TABLE ""FinanceBills"" ADD COLUMN IF NOT EXISTS ""DiscountNote"" VARCHAR(500) NULL;
                ALTER TABLE ""FinanceBills"" ADD COLUMN IF NOT EXISTS ""DiscountCollectedAt"" TIMESTAMPTZ NULL;

                UPDATE ""FinanceChannels""
                SET ""IsTwoTierDiscount"" = TRUE,
                    ""RefundPresetsJson"" = CASE WHEN COALESCE(""RefundPresetsJson"", '') IN ('', '[]') THEN '[0.8,0.83,0.9]' ELSE ""RefundPresetsJson"" END
                WHERE UPPER(""Code"") = 'VNPAY' AND ""IsTwoTierDiscount"" = FALSE;

                CREATE TABLE IF NOT EXISTS ""FinanceOtherExpenses"" (
                    ""Id"" INTEGER GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,
                    ""Date"" VARCHAR(20) NOT NULL,
                    ""Amount"" BIGINT NOT NULL DEFAULT 0,
                    ""Note"" VARCHAR(500) NOT NULL DEFAULT '',
                    ""IsReturned"" BOOLEAN NOT NULL DEFAULT FALSE,
                    ""CreatedAt"" TIMESTAMPTZ NOT NULL DEFAULT NOW()
                );
            ");

            await SyncSequenceAsync(db, "Categories");
            await SyncSequenceAsync(db, "Properties");
            await SyncSequenceAsync(db, "Notices");
            await SyncSequenceAsync(db, "Users");
            await SyncSequenceAsync(db, "FinanceChannels");
            await SyncSequenceAsync(db, "FinanceStores");
            await SyncSequenceAsync(db, "FinanceDailyLedgers");
            await SyncSequenceAsync(db, "FinanceBills");
            await SyncSequenceAsync(db, "FinanceOtherExpenses");

            // Ensure all 8 default Categories exist in PostgreSQL so ForeignKey never fails
            var existingCodes = await db.Categories.Select(c => c.Code.ToUpper()).ToListAsync();
            var existingSet = new HashSet<string>(existingCodes);
            bool addedCat = false;
            foreach (var cat in GetDefaultCategoryEntities())
            {
                if (!existingSet.Contains(cat.Code.ToUpper()))
                {
                    cat.CreatedAt = DateTime.UtcNow;
                    await db.Categories.AddAsync(cat);
                    addedCat = true;
                }
            }
            if (addedCat)
            {
                await db.SaveChangesAsync();
            }

            MarkConnected();
        }
    }
}
