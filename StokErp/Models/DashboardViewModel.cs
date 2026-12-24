namespace StokErp.Models
{
    public class DashboardViewModel
    {
        public int TotalProducts { get; set; }
        public int TotalWarehouses { get; set; }
        public decimal TotalStockValue { get; set; }
        public int CriticalProductCount { get; set; }

        public List<CriticalProductItem> CriticalProducts { get; set; } = new();
        public List<WarehouseStockItem> WarehouseStocks { get; set; } = new();
        public List<StockMovement> RecentMovements { get; set; } = new();
    }

    public class CriticalProductItem
    {
        public string SKU { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public decimal CurrentStock { get; set; }
        public int CriticalLevel { get; set; }
    }

    public class WarehouseStockItem
    {
        public string WarehouseName { get; set; } = string.Empty;
        public string ProductSKU { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public decimal StockQuantity { get; set; }
    }
}