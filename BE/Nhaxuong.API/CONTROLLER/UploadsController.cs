using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nhaxuong.MODEL.Configurations;
using Nhaxuong.MODEL.Entities;

namespace Nhaxuong.API.CONTROLLER
{
    [ApiController]
    [Route("api/uploads")]
    [Route("uploads")]
    public class UploadsController : ControllerBase
    {
        private readonly IWebHostEnvironment _env;
        private readonly AppDbContext _context;

        public UploadsController(IWebHostEnvironment env, AppDbContext context)
        {
            _env = env;
            _context = context;
        }

        /// <summary>
        /// Tải lên hình ảnh banner, thumbnail, gallery
        /// </summary>
        [HttpPost("image")]
        public async Task<IActionResult> UploadImage(IFormFile? file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new { message = "Vui lòng chọn file hình ảnh hợp lệ" });
            }

            try
            {
                var uploadsDir = Path.Combine(_env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot"), "uploads");
                if (!Directory.Exists(uploadsDir))
                {
                    Directory.CreateDirectory(uploadsDir);
                }

                var fileName = $"{Guid.NewGuid():N}_{Path.GetFileName(file.FileName)}";
                var filePath = Path.Combine(uploadsDir, fileName);

                using var ms = new MemoryStream();
                await file.CopyToAsync(ms);
                var bytes = ms.ToArray();
                await System.IO.File.WriteAllBytesAsync(filePath, bytes);

                var ext = Path.GetExtension(fileName).ToLowerInvariant();
                var contentType = ext switch
                {
                    ".jpg" or ".jpeg" => "image/jpeg",
                    ".png" => "image/png",
                    ".webp" => "image/webp",
                    ".gif" => "image/gif",
                    ".svg" => "image/svg+xml",
                    _ => "application/octet-stream"
                };

                try
                {
                    await _context.UploadedAssets.AddAsync(new UploadedAsset
                    {
                        FileName = fileName,
                        Category = "image",
                        ContentType = contentType,
                        BinaryData = bytes,
                        Size = bytes.LongLength,
                        CreatedAt = DateTime.UtcNow
                    });
                    await _context.SaveChangesAsync();
                }
                catch { }

                var url = $"/uploads/{fileName}";
                return Ok(new { url, fileName, size = file.Length });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Lỗi khi tải file: " + ex.Message });
            }
        }

        /// <summary>
        /// Xem / tải hình ảnh đã upload
        /// </summary>
        [HttpGet("{fileName}")]
        public async Task<IActionResult> GetImage(string fileName)
        {
            var uploadsDir = Path.Combine(_env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot"), "uploads");
            if (!Directory.Exists(uploadsDir)) Directory.CreateDirectory(uploadsDir);
            var filePath = Path.Combine(uploadsDir, fileName);

            var ext = Path.GetExtension(fileName).ToLowerInvariant();
            var contentType = ext switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".webp" => "image/webp",
                ".gif" => "image/gif",
                ".svg" => "image/svg+xml",
                _ => "application/octet-stream"
            };

            if (System.IO.File.Exists(filePath))
            {
                return PhysicalFile(filePath, contentType);
            }

            var altPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", fileName);
            if (System.IO.File.Exists(altPath))
            {
                return PhysicalFile(altPath, contentType);
            }

            // Fallback: Khôi phục từ Database PostgreSQL nếu container vừa khởi động lại
            try
            {
                var dbAsset = await _context.UploadedAssets.AsNoTracking()
                    .FirstOrDefaultAsync(a => a.FileName == fileName && a.Category == "image");
                if (dbAsset?.BinaryData != null && dbAsset.BinaryData.Length > 0)
                {
                    try { await System.IO.File.WriteAllBytesAsync(filePath, dbAsset.BinaryData); } catch { }
                    return File(dbAsset.BinaryData, dbAsset.ContentType);
                }
            }
            catch { }

            return NotFound(new { message = "Không tìm thấy file: " + fileName });
        }

        /// <summary>
        /// Xem / nhúng mô hình 3D tương tác
        /// </summary>
        [HttpGet("3d/{fileName}")]
        public async Task<IActionResult> GetModel3D(string fileName)
        {
            try
            {
                var baseDir = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
                var uploadsDir = Path.Combine(baseDir, "uploads", "3d");
                if (!Directory.Exists(uploadsDir))
                {
                    Directory.CreateDirectory(uploadsDir);
                }
                var filePath = Path.GetFullPath(Path.Combine(uploadsDir, fileName));

                // 1. Kiểm tra file tại đường dẫn chính thức wwwroot/uploads/3d
                if (System.IO.File.Exists(filePath))
                {
                    var ext = Path.GetExtension(fileName).ToLowerInvariant();
                    if (ext == ".html" || ext == ".htm")
                    {
                        var html = await System.IO.File.ReadAllTextAsync(filePath);
                        if (html.Contains("Gemini AI Engine") || !html.Contains("roofPurlinGroup"))
                        {
                            double w = 24; double l = 84;
                            var dimMatch = System.Text.RegularExpressions.Regex.Match(fileName, @"(\d{1,3})x(\d{1,3})");
                            if (dimMatch.Success)
                            {
                                if (double.TryParse(dimMatch.Groups[1].Value, out var pw)) w = pw;
                                if (double.TryParse(dimMatch.Groups[2].Value, out var pl)) l = pl;
                            }
                            html = Nhaxuong.SERVICE.Services.Ai3DService.GenerateFallbackThreeJsHtml(w, l);
                            try { await System.IO.File.WriteAllTextAsync(filePath, html, System.Text.Encoding.UTF8); } catch {}
                        }
                        return Content(html, "text/html; charset=utf-8");
                    }
                    return PhysicalFile(filePath, ext == ".glb" ? "model/gltf-binary" : "application/octet-stream");
                }

                // 2. Kiểm tra các đường dẫn phụ (relative to current directory hoặc app base)
                var altPath = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "3d", fileName));
                if (System.IO.File.Exists(altPath))
                {
                    var ext = Path.GetExtension(fileName).ToLowerInvariant();
                    if (ext == ".html" || ext == ".htm")
                    {
                        var html = await System.IO.File.ReadAllTextAsync(altPath);
                        return Content(html, "text/html; charset=utf-8");
                    }
                    return PhysicalFile(altPath, ext == ".glb" ? "model/gltf-binary" : "application/octet-stream");
                }

                var appDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "wwwroot", "uploads", "3d", fileName));
                if (System.IO.File.Exists(appDir))
                {
                    var ext = Path.GetExtension(fileName).ToLowerInvariant();
                    if (ext == ".html" || ext == ".htm")
                    {
                        var html = await System.IO.File.ReadAllTextAsync(appDir);
                        return Content(html, "text/html; charset=utf-8");
                    }
                    return PhysicalFile(appDir, ext == ".glb" ? "model/gltf-binary" : "application/octet-stream");
                }

                // 3. Khôi phục file 3D (HTML hoặc GLB) từ PostgreSQL nếu container Render vừa khởi động lại
                try
                {
                    var dbAsset = await _context.UploadedAssets.AsNoTracking()
                        .FirstOrDefaultAsync(a => a.FileName == fileName && a.Category == "3d");
                    if (dbAsset != null)
                    {
                        if (!string.IsNullOrEmpty(dbAsset.TextContent))
                        {
                            try { await System.IO.File.WriteAllTextAsync(filePath, dbAsset.TextContent, System.Text.Encoding.UTF8); } catch { }
                            return Content(dbAsset.TextContent, "text/html; charset=utf-8");
                        }
                        if (dbAsset.BinaryData != null && dbAsset.BinaryData.Length > 0)
                        {
                            try { await System.IO.File.WriteAllBytesAsync(filePath, dbAsset.BinaryData); } catch { }
                            return File(dbAsset.BinaryData, dbAsset.ContentType);
                        }
                    }
                }
                catch { }

                // 4. Fallback: nếu là file HTML 3D tự sinh chưa kịp lưu DB, phân tích kích thước và sinh lại
                var fileExt = Path.GetExtension(fileName).ToLowerInvariant();
                if (fileExt == ".html" || fileExt == ".htm")
                {
                    double w = 24;
                    double l = 84;
                    var dimMatch = System.Text.RegularExpressions.Regex.Match(fileName, @"(\d{1,3})x(\d{1,3})");
                    if (dimMatch.Success)
                    {
                        if (double.TryParse(dimMatch.Groups[1].Value, out var pw)) w = pw;
                        if (double.TryParse(dimMatch.Groups[2].Value, out var pl)) l = pl;
                    }

                    var fallbackHtml = Nhaxuong.SERVICE.Services.Ai3DService.GenerateFallbackThreeJsHtml(w, l);
                    try
                    {
                        await System.IO.File.WriteAllTextAsync(filePath, fallbackHtml, System.Text.Encoding.UTF8);
                    }
                    catch { }

                    return Content(fallbackHtml, "text/html; charset=utf-8");
                }

                return NotFound(new { message = "Không tìm thấy file 3D: " + fileName });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Lỗi đọc file 3D: " + ex.Message });
            }
        }

        /// <summary>
        /// Tải lên mô hình 3D tương tác (File HTML hoặc GLB)
        /// </summary>
        [HttpPost("model3d")]
        [HttpPost("3d")]
        public async Task<IActionResult> UploadModel3D(IFormFile? file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new { message = "Vui lòng chọn file HTML mô hình 3D hợp lệ" });
            }

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (ext != ".html" && ext != ".htm" && ext != ".glb")
            {
                return BadRequest(new { message = "Định dạng file không được hỗ trợ! Mô hình 3D phải là file HTML (.html hoặc .htm) hoặc GLB (.glb)." });
            }

            try
            {
                var baseDir = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
                var uploadsDir = Path.Combine(baseDir, "uploads", "3d");
                if (!Directory.Exists(uploadsDir))
                {
                    Directory.CreateDirectory(uploadsDir);
                }

                var fileName = $"{Guid.NewGuid():N}_{Path.GetFileName(file.FileName)}";
                var filePath = Path.GetFullPath(Path.Combine(uploadsDir, fileName));

                using var ms = new MemoryStream();
                await file.CopyToAsync(ms);
                var bytes = ms.ToArray();
                await System.IO.File.WriteAllBytesAsync(filePath, bytes);

                var altDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "3d");
                if (altDir != uploadsDir)
                {
                    try
                    {
                        if (!Directory.Exists(altDir)) Directory.CreateDirectory(altDir);
                        await System.IO.File.WriteAllBytesAsync(Path.Combine(altDir, fileName), bytes);
                    }
                    catch { }
                }

                // Lưu đồng thời vào PostgreSQL UploadedAssets để không mất file khi Render restart
                try
                {
                    var isHtml = ext == ".html" || ext == ".htm";
                    await _context.UploadedAssets.AddAsync(new UploadedAsset
                    {
                        FileName = fileName,
                        Category = "3d",
                        ContentType = isHtml ? "text/html; charset=utf-8" : "model/gltf-binary",
                        TextContent = isHtml ? System.Text.Encoding.UTF8.GetString(bytes) : null,
                        BinaryData = isHtml ? null : bytes,
                        Size = bytes.LongLength,
                        CreatedAt = DateTime.UtcNow
                    });
                    await _context.SaveChangesAsync();
                }
                catch { }

                var url = $"/uploads/3d/{fileName}";
                return Ok(new { url, fileName, size = file.Length });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Lỗi khi tải file mô hình 3D HTML: " + ex.Message });
            }
        }
    }
}
