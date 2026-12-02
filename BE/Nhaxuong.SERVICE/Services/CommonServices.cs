using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Nhaxuong.MODEL.Configurations;
using Nhaxuong.MODEL.Entities;
using Nhaxuong.SERVICE.DTOs.Request;
using Nhaxuong.SERVICE.DTOs.Response;

namespace Nhaxuong.SERVICE.Services
{
    public interface ICategoryService
    {
        Task<List<CategoryDto>> GetAllAsync();
        Task<CategoryDto> CreateAsync(CreateCategoryRequest request);
        Task<CategoryDto> UpdateAsync(int id, CreateCategoryRequest request);
        Task<bool> DeleteAsync(string codeOrId);
        Task<bool> DeleteAsync(int id);
    }

    public class CategoryService : ICategoryService
    {
        private readonly AppDbContext _context;
        private static readonly object _catLock = new();
        private static List<CategoryDto>? _categoryStore;
        private static readonly string DataFilePath;

        static CategoryService()
        {
            var dataDir = Path.Combine(AppContext.BaseDirectory, "App_Data");
            if (!Directory.Exists(dataDir))
            {
                try { Directory.CreateDirectory(dataDir); } catch { }
            }
            DataFilePath = Path.Combine(dataDir, "categories_store.json");
        }

        public CategoryService(AppDbContext context)
        {
            _context = context;
        }

        private static List<CategoryDto> GetStore()
        {
            lock (_catLock)
            {
                if (_categoryStore != null) return _categoryStore;

                if (File.Exists(DataFilePath))
                {
                    try
                    {
                        var json = File.ReadAllText(DataFilePath);
                        if (!string.IsNullOrWhiteSpace(json))
                        {
                            var list = JsonSerializer.Deserialize<List<CategoryDto>>(json);
                            if (list != null && list.Count > 0)
                            {
                                _categoryStore = list;
                                return _categoryStore;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[CategoryService] Read error: {ex.Message}");
                    }
                }

                _categoryStore = GetDefaultCategories();
                SaveStoreNoLock(_categoryStore);
                return _categoryStore;
            }
        }

        private static void SaveStoreNoLock(List<CategoryDto> list)
        {
            try
            {
                var json = JsonSerializer.Serialize(list, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(DataFilePath, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[CategoryService] Save error: {ex.Message}");
            }
        }

        public async Task<List<CategoryDto>> GetAllAsync()
        {
            try
            {
                var dbCats = await _context.Categories.AsNoTracking().OrderBy(c => c.Id).ToListAsync();
                var existingCodes = new HashSet<string>(dbCats.Select(c => c.Code.ToUpper()));
                bool added = false;
                foreach (var def in DbPersistenceHelper.GetDefaultCategoryEntities())
                {
                    if (!existingCodes.Contains(def.Code.ToUpper()))
                    {
                        def.CreatedAt = DateTime.UtcNow;
                        await DbPersistenceHelper.SyncSequenceAsync(_context, "Categories");
                        await _context.Categories.AddAsync(def);
                        added = true;
                    }
                }
                if (added)
                {
                    await _context.SaveChangesAsync();
                    dbCats = await _context.Categories.AsNoTracking().OrderBy(c => c.Id).ToListAsync();
                }

                DbPersistenceHelper.MarkConnected();
                var dtos = dbCats.Select(c => new CategoryDto
                {
                    Id = c.Id,
                    Code = c.Code,
                    Name = c.Name,
                    Icon = c.Icon,
                    Desc = c.Desc,
                    Active = c.Active,
                    DbPersisted = true
                }).ToList();
                lock (_catLock)
                {
                    _categoryStore = dtos;
                    SaveStoreNoLock(dtos);
                }
                return dtos;
            }
            catch (Exception ex)
            {
                DbPersistenceHelper.MarkDisconnected(ex);
                var store = GetStore();
                return new List<CategoryDto>(store);
            }
        }

        public async Task<CategoryDto> CreateAsync(CreateCategoryRequest request)
        {
            var code = string.IsNullOrWhiteSpace(request.Code)
                ? "CAT_" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                : request.Code.Trim().ToUpper();

            var dto = new CategoryDto
            {
                Id = 0,
                Code = code,
                Name = request.Name,
                Icon = string.IsNullOrWhiteSpace(request.Icon) ? "Warehouse" : request.Icon,
                Desc = request.Desc ?? string.Empty,
                Active = request.Active
            };

            try
            {
                var existsDb = await _context.Categories.AnyAsync(c => c.Code.ToUpper() == code);
                if (existsDb)
                {
                    throw new InvalidOperationException($"Danh mục với mã '{code}' đã tồn tại.");
                }

                var entity = new Category
                {
                    Code = dto.Code,
                    Name = dto.Name,
                    Icon = dto.Icon,
                    Desc = dto.Desc,
                    Active = dto.Active,
                    CreatedAt = DateTime.UtcNow
                };
                try
                {
                    await _context.Categories.AddAsync(entity);
                    await _context.SaveChangesAsync();
                }
                catch (Exception insEx) when (DbPersistenceHelper.IsUniqueIdViolation(insEx))
                {
                    _context.Entry(entity).State = EntityState.Detached;
                    await DbPersistenceHelper.SyncSequenceAsync(_context, "Categories");
                    entity = new Category
                    {
                        Code = dto.Code,
                        Name = dto.Name,
                        Icon = dto.Icon,
                        Desc = dto.Desc,
                        Active = dto.Active,
                        CreatedAt = DateTime.UtcNow
                    };
                    await _context.Categories.AddAsync(entity);
                    await _context.SaveChangesAsync();
                }

                dto.Id = entity.Id;
                dto.DbPersisted = true;
                DbPersistenceHelper.MarkConnected();
                var store = GetStore();
                lock (_catLock)
                {
                    store.RemoveAll(c => c.Id == dto.Id || c.Code == dto.Code);
                    store.Add(dto);
                    SaveStoreNoLock(store);
                }
                return dto;
            }
            catch (InvalidOperationException)
            {
                throw;
            }
            catch (Exception ex)
            {
                DbPersistenceHelper.MarkDisconnected(ex);
                var store = GetStore();
                if (store.Any(c => c.Code.Equals(code, StringComparison.OrdinalIgnoreCase)))
                {
                    throw new InvalidOperationException($"Danh mục với mã '{code}' đã tồn tại.");
                }
                lock (_catLock)
                {
                    dto.Id = (store.Count > 0 ? store.Max(c => c.Id) : 8) + 1;
                    dto.DbPersisted = false;
                    dto.PersistenceWarning = $"Database offline: {DbPersistenceHelper.LastDatabaseError}";
                    store.Add(dto);
                    SaveStoreNoLock(store);
                }
                return dto;
            }
        }

        public async Task<CategoryDto> UpdateAsync(int id, CreateCategoryRequest request)
        {
            var store = GetStore();
            try
            {
                var entity = await _context.Categories.FirstOrDefaultAsync(c => c.Id == id);
                DbPersistenceHelper.MarkConnected();
                if (entity == null) throw new KeyNotFoundException($"Không tìm thấy danh mục với mã id {id}");

                entity.Name = request.Name;
                if (!string.IsNullOrWhiteSpace(request.Icon)) entity.Icon = request.Icon;
                if (request.Desc != null) entity.Desc = request.Desc;
                entity.Active = request.Active;
                await _context.SaveChangesAsync();

                var dto = new CategoryDto
                {
                    Id = entity.Id,
                    Code = entity.Code,
                    Name = entity.Name,
                    Icon = entity.Icon,
                    Desc = entity.Desc,
                    Active = entity.Active,
                    DbPersisted = true
                };
                lock (_catLock)
                {
                    var idx = store.FindIndex(c => c.Id == id);
                    if (idx >= 0) store[idx] = dto; else store.Add(dto);
                    SaveStoreNoLock(store);
                }
                return dto;
            }
            catch (KeyNotFoundException)
            {
                throw;
            }
            catch (Exception ex)
            {
                DbPersistenceHelper.MarkDisconnected(ex);
                var item = store.FirstOrDefault(c => c.Id == id)
                    ?? throw new KeyNotFoundException($"Không tìm thấy danh mục với mã id {id}");
                item.Name = request.Name;
                if (!string.IsNullOrWhiteSpace(request.Icon)) item.Icon = request.Icon;
                if (request.Desc != null) item.Desc = request.Desc;
                item.Active = request.Active;
                item.DbPersisted = false;
                item.PersistenceWarning = $"Database offline: {DbPersistenceHelper.LastDatabaseError}";
                lock (_catLock) { SaveStoreNoLock(store); }
                return item;
            }
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var store = GetStore();
            try
            {
                var entity = await _context.Categories.FirstOrDefaultAsync(c => c.Id == id);
                DbPersistenceHelper.MarkConnected();
                if (entity == null) return false;
                _context.Categories.Remove(entity);
                await _context.SaveChangesAsync();
                lock (_catLock) { store.RemoveAll(c => c.Id == id); SaveStoreNoLock(store); }
                return true;
            }
            catch (Exception ex)
            {
                DbPersistenceHelper.MarkDisconnected(ex);
                var item = store.FirstOrDefault(c => c.Id == id);
                if (item == null) return false;
                lock (_catLock) { store.Remove(item); SaveStoreNoLock(store); }
                return true;
            }
        }

        public async Task<bool> DeleteAsync(string codeOrId)
        {
            if (int.TryParse(codeOrId, out var id))
            {
                return await DeleteAsync(id);
            }

            var store = GetStore();
            var normalizedCode = codeOrId.Trim().ToUpper();
            try
            {
                var entity = await _context.Categories.FirstOrDefaultAsync(c => c.Code.ToUpper() == normalizedCode);
                DbPersistenceHelper.MarkConnected();
                if (entity == null) return false;
                _context.Categories.Remove(entity);
                await _context.SaveChangesAsync();
                lock (_catLock) { store.RemoveAll(c => c.Code.ToUpper() == normalizedCode); SaveStoreNoLock(store); }
                return true;
            }
            catch (Exception ex)
            {
                DbPersistenceHelper.MarkDisconnected(ex);
                var item = store.FirstOrDefault(c => c.Code.ToUpper() == normalizedCode);
                if (item == null) return false;
                lock (_catLock) { store.Remove(item); SaveStoreNoLock(store); }
                return true;
            }
        }

        private static List<CategoryDto> GetDefaultCategories()
        {
            return new List<CategoryDto>
            {
                new() { Id = 1, Code = "BAN_KHUNG_XUONG", Name = "Bán Khung Nhà Xưởng", Icon = "Warehouse", Desc = "Khung nhà xưởng tiền chế, kết cấu Zamil khẩu độ lớn", Active = true },
                new() { Id = 2, Code = "COT_KEO", Name = "Cột Kèo & Dầm Thép", Icon = "Layers", Desc = "Cột dầm H, I, kèo mái, hệ giằng, xà gồ Z và C mạ kẽm", Active = true },
                new() { Id = 3, Code = "THEP_HINH_I", Name = "Thép Hình I (I 200, I 300, I 500)", Icon = "Grid", Desc = "Thép hình đúc I 200, I 300, I 500 cắt theo quy cách tiêu chuẩn", Active = true },
                new() { Id = 4, Code = "TON_LOP_VACH", Name = "Tôn (Tôn Lợp & Tôn Vách)", Icon = "FileText", Desc = "Tôn lợp mái 5 sóng, 9 sóng, tôn chống nóng PU và tôn vách bao che", Active = true },
                new() { Id = 5, Code = "TON_SAN_DECK", Name = "Tôn Sàn (Decking)", Icon = "LayoutGrid", Desc = "Tôn sàn Deck H50W1000 mạ kẽm cuộn đúc bê tông sàn nhà kho", Active = true },
                new() { Id = 6, Code = "ONG_PCCC", Name = "Ống Phòng Cháy Chữa Cháy (PCCC)", Icon = "ShieldAlert", Desc = "Ống thép hàn đen, ống mạ kẽm PCCC tiêu chuẩn ASTM/BS", Active = true },
                new() { Id = 7, Code = "THANH_LY_XUONG", Name = "Thanh Lý Trọn Gói Nhà Xưởng", Icon = "Truck", Desc = "Thu mua thanh lý và bàn giao trọn gói nhà xưởng cũ tại công trình", Active = true },
                new() { Id = 8, Code = "THIET_KE_3D", Name = "Xem Thiết Kế 3D Nhà Xưởng", Icon = "Box", Desc = "Bản vẽ 2D AutoCAD & Mô hình 3D tương tác 360°, tra cứu theo kích thước và kết cấu", Active = true }
            };
        }
    }

    public interface ISubscriberService
    {
        Task<List<SubscriberDto>> GetAllAsync();
        Task<SubscriberDto> CreateAsync(CreateSubscriberRequest request);
    }

    public class SubscriberService : ISubscriberService
    {
        private readonly AppDbContext _context;
        private static readonly object _subLock = new();
        private static List<SubscriberDto>? _subStore;
        private static readonly string DataFilePath;

        static SubscriberService()
        {
            var dataDir = Path.Combine(AppContext.BaseDirectory, "App_Data");
            DataFilePath = Path.Combine(dataDir, "subscribers_store.json");
        }

        public SubscriberService(AppDbContext context)
        {
            _context = context;
        }

        private static List<SubscriberDto> GetStore()
        {
            lock (_subLock)
            {
                if (_subStore != null) return _subStore;

                if (File.Exists(DataFilePath))
                {
                    try
                    {
                        var json = File.ReadAllText(DataFilePath);
                        if (!string.IsNullOrWhiteSpace(json))
                        {
                            var list = JsonSerializer.Deserialize<List<SubscriberDto>>(json);
                            if (list != null && list.Count > 0)
                            {
                                _subStore = list;
                                return _subStore;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[SubscriberService] Read error: {ex.Message}");
                    }
                }

                _subStore = new List<SubscriberDto>
                {
                    new() { Id = "sub-1", Name = "Công Ty Cơ Khí & Xây Dựng Nam Phát", Email = "namphat.invest@gmail.com", Phone = "0903123456", Channel = "email", Status = "Đang Nhận Tin", Time = DateTime.UtcNow.ToString("HH:mm dd/MM/yyyy") },
                    new() { Id = "sub-2", Name = "Đặng Minh Quân (Nhà Thầu KCN Sóng Thần)", Email = "quan.dang@logistics.vn", Phone = "0918765432", Channel = "hotline", Status = "Đang Nhận Tin", Time = DateTime.UtcNow.ToString("HH:mm dd/MM/yyyy") }
                };
                return _subStore;
            }
        }

        private static void SaveStoreNoLock(List<SubscriberDto> list)
        {
            try
            {
                var json = JsonSerializer.Serialize(list, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(DataFilePath, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[SubscriberService] Save error: {ex.Message}");
            }
        }

        public async Task<List<SubscriberDto>> GetAllAsync()
        {
            try
            {
                var dbSubs = await _context.Subscribers.AsNoTracking().OrderByDescending(s => s.CreatedAt).ToListAsync();
                if (dbSubs.Count == 0)
                {
                    var defaults = new List<Subscriber>
                    {
                        new() { Id = "sub-1", Name = "Công Ty Cơ Khí & Xây Dựng Nam Phát", Email = "namphat.invest@gmail.com", Phone = "0903123456", Channel = "email", Status = "Đang Nhận Tin", CreatedAt = DateTime.UtcNow },
                        new() { Id = "sub-2", Name = "Đặng Minh Quân (Nhà Thầu KCN Sóng Thần)", Email = "quan.dang@logistics.vn", Phone = "0918765432", Channel = "hotline", Status = "Đang Nhận Tin", CreatedAt = DateTime.UtcNow }
                    };
                    await _context.Subscribers.AddRangeAsync(defaults);
                    await _context.SaveChangesAsync();
                    dbSubs = defaults;
                }

                DbPersistenceHelper.MarkConnected();
                var dtos = dbSubs.Select(s => new SubscriberDto
                {
                    Id = s.Id,
                    Name = s.Name,
                    Email = s.Email,
                    Phone = s.Phone,
                    Channel = s.Channel,
                    Status = s.Status,
                    Time = s.CreatedAt.ToString("HH:mm dd/MM/yyyy"),
                    DbPersisted = true
                }).ToList();
                lock (_subLock)
                {
                    _subStore = dtos;
                    SaveStoreNoLock(dtos);
                }
                return dtos;
            }
            catch (Exception ex)
            {
                DbPersistenceHelper.MarkDisconnected(ex);
                var store = GetStore();
                return new List<SubscriberDto>(store);
            }
        }

        public async Task<SubscriberDto> CreateAsync(CreateSubscriberRequest request)
        {
            var dto = new SubscriberDto
            {
                Id = "sub-" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                Name = string.IsNullOrWhiteSpace(request.Name) ? "Khách Hàng Quan Tâm" : request.Name,
                Email = request.Email,
                Phone = request.Phone,
                Channel = string.IsNullOrWhiteSpace(request.Channel) ? "email" : request.Channel,
                Status = "Đang Nhận Tin",
                Time = DateTime.UtcNow.ToString("HH:mm dd/MM/yyyy")
            };

            try
            {
                var entity = new Subscriber
                {
                    Id = dto.Id,
                    Name = dto.Name,
                    Email = dto.Email,
                    Phone = dto.Phone,
                    Channel = dto.Channel,
                    Status = dto.Status,
                    CreatedAt = DateTime.UtcNow
                };
                await _context.Subscribers.AddAsync(entity);
                await _context.SaveChangesAsync();
                dto.DbPersisted = true;
                DbPersistenceHelper.MarkConnected();
            }
            catch (Exception ex)
            {
                DbPersistenceHelper.MarkDisconnected(ex);
                dto.DbPersisted = false;
                dto.PersistenceWarning = $"Database offline: {DbPersistenceHelper.LastDatabaseError}";
            }

            var store = GetStore();
            lock (_subLock)
            {
                store.RemoveAll(s => s.Id == dto.Id);
                store.Insert(0, dto);
                SaveStoreNoLock(store);
            }

            return dto;
        }
    }

    public interface INoticeService
    {
        Task<List<NoticeDto>> GetAllAsync();
        Task<NoticeDto> CreateAsync(CreateNoticeRequest request);
        Task<bool> DeleteAsync(int id);
        Task<bool> DeleteAsync(string id);
        Task<string> GetActiveTickerAsync();
        Task<string> UpdateActiveTickerAsync(string text);
    }

    public class NoticeService : INoticeService
    {
        private readonly AppDbContext _context;
        private static readonly object _noticeLock = new();
        private static List<NoticeDto>? _noticeStore;
        private static string _activeTicker = "Tổng kho khung xưởng & sắt thép tại Dĩ An - Bình Dương & Lâm Đồng. Xem mô hình 3D kết cấu 360° trực tuyến!";
        private static readonly string DataFilePath;
        private const string TickerSettingKey = "ActiveTicker";

        static NoticeService()
        {
            var dataDir = Path.Combine(AppContext.BaseDirectory, "App_Data");
            DataFilePath = Path.Combine(dataDir, "notices_store.json");
        }

        public NoticeService(AppDbContext context)
        {
            _context = context;
        }

        private static List<NoticeDto> GetStore()
        {
            lock (_noticeLock)
            {
                if (_noticeStore != null) return _noticeStore;

                if (File.Exists(DataFilePath))
                {
                    try
                    {
                        var json = File.ReadAllText(DataFilePath);
                        if (!string.IsNullOrWhiteSpace(json))
                        {
                            var list = JsonSerializer.Deserialize<List<NoticeDto>>(json);
                            if (list != null && list.Count > 0)
                            {
                                _noticeStore = list;
                                return _noticeStore;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[NoticeService] Read error: {ex.Message}");
                    }
                }

                _noticeStore = new List<NoticeDto>
                {
                    new() { Id = 1, Title = "Hạ thủy lô thép I300 và I500 tại ICD Tân Cảng Dĩ An", Content = "Tổng kho vừa nhập về 150 tấn thép hình đúc chuẩn Posco sẵn sàng cấp dự án.", Badge = "Mới Về", Active = true, CreatedAt = "10:00 Hôm nay" },
                    new() { Id = 2, Title = "Cập nhật bản vẽ 3D tương tác xưởng Zamil 24x84m", Content = "Khách hàng có thể quét mã hoặc xem mô hình kết cấu 3D trực tiếp trên di động.", Badge = "Công Nghệ", Active = true, CreatedAt = "14:30 Hôm qua" }
                };
                return _noticeStore;
            }
        }

        private static void SaveStoreNoLock(List<NoticeDto> list)
        {
            try
            {
                var json = JsonSerializer.Serialize(list, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(DataFilePath, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[NoticeService] Save error: {ex.Message}");
            }
        }

        public async Task<List<NoticeDto>> GetAllAsync()
        {
            try
            {
                var dbNotices = await _context.Notices.AsNoTracking().OrderByDescending(n => n.Id).ToListAsync();
                if (dbNotices.Count == 0)
                {
                    await DbPersistenceHelper.SyncSequenceAsync(_context, "Notices");
                    var defaults = new List<NoticeItem>
                    {
                        new() { Title = "Hạ thủy lô thép I300 và I500 tại ICD Tân Cảng Dĩ An", Content = "Tổng kho vừa nhập về 150 tấn thép hình đúc chuẩn Posco sẵn sàng cấp dự án.", Badge = "Mới Về", Active = true, CreatedAt = DateTime.UtcNow.ToString("yyyy-MM-dd") },
                        new() { Title = "Cập nhật bản vẽ 3D tương tác xưởng Zamil 24x84m", Content = "Khách hàng có thể quét mã hoặc xem mô hình kết cấu 3D trực tiếp trên di động.", Badge = "Công Nghệ", Active = true, CreatedAt = DateTime.UtcNow.ToString("yyyy-MM-dd") }
                    };
                    await _context.Notices.AddRangeAsync(defaults);
                    await _context.SaveChangesAsync();
                    dbNotices = await _context.Notices.AsNoTracking().OrderByDescending(n => n.Id).ToListAsync();
                }

                DbPersistenceHelper.MarkConnected();
                var dtos = dbNotices.Select(n => new NoticeDto
                {
                    Id = n.Id,
                    Title = n.Title,
                    Content = n.Content,
                    Badge = n.Badge,
                    Active = n.Active,
                    CreatedAt = n.CreatedAt,
                    DbPersisted = true
                }).ToList();
                lock (_noticeLock)
                {
                    _noticeStore = dtos;
                    SaveStoreNoLock(dtos);
                }
                return dtos;
            }
            catch (Exception ex)
            {
                DbPersistenceHelper.MarkDisconnected(ex);
                var store = GetStore();
                return new List<NoticeDto>(store);
            }
        }

        public async Task<NoticeDto> CreateAsync(CreateNoticeRequest request)
        {
            var dto = new NoticeDto
            {
                Id = 0,
                Title = request.Title,
                Content = request.Content,
                Badge = string.IsNullOrWhiteSpace(request.Badge) ? "Thông Báo" : request.Badge,
                Active = request.Active,
                CreatedAt = DateTime.UtcNow.ToString("HH:mm dd/MM/yyyy")
            };

            try
            {
                NoticeItem BuildEntity() => new NoticeItem
                {
                    Title = dto.Title,
                    Content = dto.Content,
                    Badge = dto.Badge,
                    Active = dto.Active,
                    CreatedAt = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm")
                };

                var entity = BuildEntity();
                try
                {
                    await _context.Notices.AddAsync(entity);
                    await _context.SaveChangesAsync();
                }
                catch (Exception insEx) when (DbPersistenceHelper.IsUniqueIdViolation(insEx))
                {
                    _context.Entry(entity).State = EntityState.Detached;
                    await DbPersistenceHelper.SyncSequenceAsync(_context, "Notices");
                    entity = BuildEntity();
                    await _context.Notices.AddAsync(entity);
                    await _context.SaveChangesAsync();
                }

                dto.Id = entity.Id;
                dto.DbPersisted = true;
                DbPersistenceHelper.MarkConnected();

                var store = GetStore();
                lock (_noticeLock)
                {
                    store.RemoveAll(n => n.Id == dto.Id);
                    store.Insert(0, dto);
                    SaveStoreNoLock(store);
                }
                return dto;
            }
            catch (Exception ex)
            {
                DbPersistenceHelper.MarkDisconnected(ex);
                var store = GetStore();
                lock (_noticeLock)
                {
                    dto.Id = (store.Count > 0 ? store.Max(n => n.Id) : 10) + 1;
                    dto.DbPersisted = false;
                    dto.PersistenceWarning = $"Database offline: {DbPersistenceHelper.LastDatabaseError}";
                    store.Insert(0, dto);
                    SaveStoreNoLock(store);
                }
                return dto;
            }
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var store = GetStore();
            try
            {
                var entity = await _context.Notices.FirstOrDefaultAsync(n => n.Id == id);
                DbPersistenceHelper.MarkConnected();
                if (entity == null) return false;
                _context.Notices.Remove(entity);
                await _context.SaveChangesAsync();
                lock (_noticeLock) { store.RemoveAll(n => n.Id == id); SaveStoreNoLock(store); }
                return true;
            }
            catch (Exception ex)
            {
                DbPersistenceHelper.MarkDisconnected(ex);
                var item = store.FirstOrDefault(n => n.Id == id);
                if (item == null) return false;
                lock (_noticeLock) { store.Remove(item); SaveStoreNoLock(store); }
                return true;
            }
        }

        public async Task<bool> DeleteAsync(string id)
        {
            if (int.TryParse(id, out var intId))
            {
                return await DeleteAsync(intId);
            }
            return false;
        }

        public async Task<string> GetActiveTickerAsync()
        {
            try
            {
                var setting = await _context.AppSettings.AsNoTracking().FirstOrDefaultAsync(s => s.Key == TickerSettingKey);
                DbPersistenceHelper.MarkConnected();
                if (setting != null && !string.IsNullOrWhiteSpace(setting.Value))
                {
                    _activeTicker = setting.Value;
                }
            }
            catch (Exception ex)
            {
                DbPersistenceHelper.MarkDisconnected(ex);
            }
            return _activeTicker;
        }

        public async Task<string> UpdateActiveTickerAsync(string text)
        {
            if (!string.IsNullOrWhiteSpace(text))
            {
                _activeTicker = text.Trim();
                try
                {
                    var setting = await _context.AppSettings.FirstOrDefaultAsync(s => s.Key == TickerSettingKey);
                    if (setting == null)
                    {
                        await _context.AppSettings.AddAsync(new AppSetting
                        {
                            Key = TickerSettingKey,
                            Value = _activeTicker,
                            UpdatedAt = DateTime.UtcNow
                        });
                    }
                    else
                    {
                        setting.Value = _activeTicker;
                        setting.UpdatedAt = DateTime.UtcNow;
                    }
                    await _context.SaveChangesAsync();
                    DbPersistenceHelper.MarkConnected();
                }
                catch (Exception ex)
                {
                    DbPersistenceHelper.MarkDisconnected(ex);
                }
            }
            return _activeTicker;
        }
    }
}
