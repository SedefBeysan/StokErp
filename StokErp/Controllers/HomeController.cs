using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StokErp.Data;
using StokErp.Models;

namespace StokErp.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;

        public HomeController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var products = await _context.Products
                .Include(p => p.StockMovements)
                .AsNoTracking()
                .ToListAsync();

            var warehouses = await _context.Warehouses
                .AsNoTracking()
                .ToListAsync();

            var movements = await _context.StockMovements
                .Include(m => m.Product)
                .Include(m => m.Warehouse)
                .AsNoTracking()
                .OrderByDescending(m => m.MovementDate)
                .ToListAsync();

            // 1. Kritik stok seviyesindeki ürünleri belirle
            var criticalProducts = new List<CriticalProductItem>();
            foreach (var p in products)
            {
                var giris = p.StockMovements.Where(m => m.MovementType == "Giris").Sum(m => m.Quantity);
                var cikis = p.StockMovements.Where(m => m.MovementType == "Cikis").Sum(m => m.Quantity);
                var mevcutStok = giris - cikis;

                if (mevcutStok <= p.CriticalStockLevel)
                {
                    criticalProducts.Add(new CriticalProductItem
                    {
                        SKU = p.SKU,
                        Name = p.Name,
                        Unit = p.Unit,
                        CurrentStock = mevcutStok,
                        CriticalLevel = p.CriticalStockLevel
                    });
                }
            }

            // 2. Depo bazlý stok daðýlýmýný hesapla
            var warehouseStocks = movements
                .GroupBy(m => new
                {
                    m.WarehouseId,
                    WarehouseName = m.Warehouse?.Name ?? "-",
                    m.ProductId,
                    ProductSKU = m.Product?.SKU ?? "-",
                    ProductName = m.Product?.Name ?? "-",
                    Unit = m.Product?.Unit ?? "Adet"
                })
                .Select(g => new WarehouseStockItem
                {
                    WarehouseName = g.Key.WarehouseName,
                    ProductSKU = g.Key.ProductSKU,
                    ProductName = g.Key.ProductName,
                    Unit = g.Key.Unit,
                    StockQuantity = g.Where(x => x.MovementType == "Giris").Sum(x => x.Quantity)
                                  - g.Where(x => x.MovementType == "Cikis").Sum(x => x.Quantity)
                })
                .Where(x => x.StockQuantity > 0)
                .OrderBy(x => x.WarehouseName)
                .ThenBy(x => x.ProductName)
                .ToList();

            // 3. Net stok deðerini hesapla (Giriþ tutarlarý - Çýkýþ tutarlarý)
            var totalGirisValue = movements
                .Where(m => m.MovementType == "Giris")
                .Sum(m => m.Quantity * m.UnitPrice);

            var totalCikisValue = movements
                .Where(m => m.MovementType == "Cikis")
                .Sum(m => m.Quantity * m.UnitPrice);

            var viewModel = new DashboardViewModel
            {
                TotalProducts = products.Count,
                TotalWarehouses = warehouses.Count,
                TotalStockValue = totalGirisValue - totalCikisValue,
                CriticalProductCount = criticalProducts.Count,
                CriticalProducts = criticalProducts,
                WarehouseStocks = warehouseStocks,
                RecentMovements = movements.Take(5).ToList()
            };

            return View(viewModel);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}