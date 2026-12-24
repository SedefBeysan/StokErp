using System.ComponentModel.DataAnnotations;

namespace StokErp.Models
{
    public class TransferViewModel
    {
        [Required(ErrorMessage = "Lütfen transfer edilecek ürünü seçin.")]
        public int ProductId { get; set; }

        [Required(ErrorMessage = "Lütfen kaynak depoyu seçin.")]
        public int SourceWarehouseId { get; set; }

        [Required(ErrorMessage = "Lütfen hedef depoyu seçin.")]
        public int TargetWarehouseId { get; set; }

        [Required(ErrorMessage = "Lütfen miktar girin.")]
        [Range(0.01, double.MaxValue, ErrorMessage = "Transfer miktarı 0'dan büyük olmalıdır.")]
        public decimal Quantity { get; set; }

        [MaxLength(50)]
        public string? DocumentNo { get; set; }

        [MaxLength(120)]
        public string? Note { get; set; }
    }
}