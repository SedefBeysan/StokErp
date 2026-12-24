using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StokErp.Models
{
    public class StockMovement
    {
        public int Id { get; set; }

        // Hangi Ürün? (Foreign Key)
        public int ProductId { get; set; }
        public Product? Product { get; set; }

        // Hangi Depo? (Foreign Key)
        public int WarehouseId { get; set; }
        public Warehouse? Warehouse { get; set; }

        [Required]
        [MaxLength(20)]
        public string MovementType { get; set; } = "Giris"; // "Giris" veya "Cikis"

        [Column(TypeName = "decimal(18,2)")]
        public decimal Quantity { get; set; } // Miktar

        [Column(TypeName = "decimal(18,2)")]
        public decimal UnitPrice { get; set; } // Birim Fiyat

        [MaxLength(50)]
        public string? DocumentNo { get; set; } // İrsaliye / Fatura No

        [MaxLength(250)]
        public string? Note { get; set; } // Açıklama

        public DateTime MovementDate { get; set; } = DateTime.UtcNow;
    }
}