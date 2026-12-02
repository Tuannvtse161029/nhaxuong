using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Nhaxuong.MODEL.Entities
{
    public class UploadedAsset
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [MaxLength(255)]
        public string FileName { get; set; } = string.Empty;

        [Required]
        [MaxLength(30)]
        public string Category { get; set; } = "3d"; // "image" or "3d"

        [Required]
        [MaxLength(100)]
        public string ContentType { get; set; } = "application/octet-stream";

        public string? TextContent { get; set; }

        public byte[]? BinaryData { get; set; }

        public long Size { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
