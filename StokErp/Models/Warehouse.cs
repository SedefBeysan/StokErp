using System.ComponentModel.DataAnnotations;

namespace StokErp.Models
{
    public class Warehouse
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty; // Depo Adı (Örn: Ana Depo)

        [MaxLength(200)]
        public string? Location { get; set; } // Şehir / Raf / Adres bilgisi

        // İlişki: Bir depoda birden fazla stok hareketi gerçekleşebilir
        public ICollection<StockMovement> StockMovements { get; set; } = new List<StockMovement>();
    }
}