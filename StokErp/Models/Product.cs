using System.ComponentModel.DataAnnotations;

namespace StokErp.Models
{
    public class Product
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string SKU { get; set; } = string.Empty; // Stok Kodu (Örn: PRD-001)

        [Required]
        [MaxLength(150)]
        public string Name { get; set; } = string.Empty; // Ürün Adı

        [Required]
        [MaxLength(20)]
        public string Unit { get; set; } = "Adet"; // Birim (Adet, Kg, Metre)

        public int CriticalStockLevel { get; set; } = 10; // Kritik Stok Uyarı Sınırı

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // İlişki: Bir ürünün birden fazla stok hareketi olabilir
        public ICollection<StockMovement> StockMovements { get; set; } = new List<StockMovement>();
    }
}