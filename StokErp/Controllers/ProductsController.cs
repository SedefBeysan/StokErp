using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StokErp.Data;
using StokErp.Models;

namespace StokErp.Controllers
{
    public class ProductsController : Controller
    {
        private readonly AppDbContext _context;

        public ProductsController(AppDbContext context)
        {
            _context = context;
        }

        // 1. Ürün Listesi + Arama & Durum Filtresi (GET: /Products)
        public async Task<IActionResult> Index(string? search, string? status)
        {
            var products = await GetFilteredProductsAsync(search, status);

            ViewBag.Search = search;
            ViewBag.Status = status;
            ViewBag.StatusList = new SelectList(new[]
            {
                new { Value = "critical", Text = "Kritik Stok" },
                new { Value = "sufficient", Text = "Yeterli" }
            }, "Value", "Text", status);

            return View(products);
        }

        // 2. Filtrelenmiş Ürün Listesini CSV/Excel Olarak İndirme (GET: /Products/ExportCsv)
        public async Task<IActionResult> ExportCsv(string? search, string? status)
        {
            var products = await GetFilteredProductsAsync(search, status);
            var trCulture = CultureInfo.GetCultureInfo("tr-TR");
            var sb = new StringBuilder();

            sb.AppendLine("Stok Kodu (SKU);Ürün Adı;Mevcut Stok;Birim;Kritik Sınır;Durum");

            foreach (var item in products)
            {
                var giris = item.StockMovements.Where(m => m.MovementType == "Giris").Sum(m => m.Quantity);
                var cikis = item.StockMovements.Where(m => m.MovementType == "Cikis").Sum(m => m.Quantity);
                var mevcutStok = giris - cikis;
                var durum = mevcutStok <= item.CriticalStockLevel ? "Kritik Stok" : "Yeterli";

                sb.AppendLine(string.Join(";",
                    EscapeCsv(item.SKU),
                    EscapeCsv(item.Name),
                    mevcutStok.ToString("0.##", trCulture),
                    EscapeCsv(item.Unit),
                    item.CriticalStockLevel.ToString(),
                    durum
                ));
            }

            // UTF-8 BOM: Türkçe karakterlerin (ş, ğ, ı, İ, ö, ü, ç) Excel'de bozulmaması için
            var bytes = Encoding.UTF8.GetPreamble()
                .Concat(Encoding.UTF8.GetBytes(sb.ToString()))
                .ToArray();

            var fileName = $"urunler_{DateTime.Now:yyyyMMdd_HHmm}.csv";
            return File(bytes, "text/csv; charset=utf-8", fileName);
        }

        // 3. Yeni Ürün Ekleme Formu (GET: /Products/Create)
        public IActionResult Create()
        {
            return View();
        }

        // 4. Yeni Ürünü Kaydetme (POST: /Products/Create)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Product product)
        {
            var skuToCheck = product.SKU?.Trim() ?? string.Empty;
            bool skuExists = await _context.Products.AnyAsync(p => p.SKU == skuToCheck);
            if (skuExists)
            {
                ModelState.AddModelError("SKU", "Bu stok kodu (SKU) sistemde zaten kayıtlı.");
            }

            if (ModelState.IsValid)
            {
                product.SKU = skuToCheck;
                product.Name = product.Name.Trim();
                product.CreatedAt = DateTime.UtcNow;
                _context.Products.Add(product);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Ürün kartı başarıyla oluşturuldu.";
                return RedirectToAction(nameof(Index));
            }

            return View(product);
        }

        // 5. Ürün Düzenleme Formu (GET: /Products/Edit/5)
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound();
            }
            return View(product);
        }

        // 6. Ürün Güncelleme İşlemi (POST: /Products/Edit/5)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Product product)
        {
            if (id != product.Id)
            {
                return NotFound();
            }

            var skuToCheck = product.SKU?.Trim() ?? string.Empty;
            bool skuExists = await _context.Products.AnyAsync(p => p.SKU == skuToCheck && p.Id != id);
            if (skuExists)
            {
                ModelState.AddModelError("SKU", "Bu stok kodu (SKU) başka bir üründe zaten kayıtlı.");
            }

            if (product.CriticalStockLevel < 0)
            {
                ModelState.AddModelError("CriticalStockLevel", "Kritik stok sınırı 0'dan küçük olamaz.");
            }

            if (ModelState.IsValid)
            {
                var existing = await _context.Products.FindAsync(id);
                if (existing == null)
                {
                    return NotFound();
                }

                existing.SKU = skuToCheck;
                existing.Name = product.Name.Trim();
                existing.Unit = product.Unit;
                existing.CriticalStockLevel = product.CriticalStockLevel;

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Ürün kartı başarıyla güncellendi.";
                return RedirectToAction(nameof(Index));
            }

            return View(product);
        }

        // 7. Ürün Silme (POST: /Products/Delete/5)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product != null)
            {
                _context.Products.Remove(product);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        // Ortak filtreleme sorgusu (hem Index hem ExportCsv aynı mantığı kullanır)
        private async Task<List<Product>> GetFilteredProductsAsync(string? search, string? status)
        {
            var query = _context.Products
                .Include(p => p.StockMovements)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var pattern = $"%{search.Trim()}%";
                query = query.Where(p =>
                    EF.Functions.ILike(p.SKU, pattern) ||
                    EF.Functions.ILike(p.Name, pattern));
            }

            var products = await query
                .OrderByDescending(p => p.Id)
                .ToListAsync();

            if (status == "critical")
            {
                products = products.Where(p =>
                    p.StockMovements.Where(m => m.MovementType == "Giris").Sum(m => m.Quantity) -
                    p.StockMovements.Where(m => m.MovementType == "Cikis").Sum(m => m.Quantity) <= p.CriticalStockLevel
                ).ToList();
            }
            else if (status == "sufficient")
            {
                products = products.Where(p =>
                    p.StockMovements.Where(m => m.MovementType == "Giris").Sum(m => m.Quantity) -
                    p.StockMovements.Where(m => m.MovementType == "Cikis").Sum(m => m.Quantity) > p.CriticalStockLevel
                ).ToList();
            }

            return products;
        }

        private static string EscapeCsv(string? value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            var cleaned = value.Replace("\r", " ").Replace("\n", " ");
            if (cleaned.Contains(';') || cleaned.Contains('"'))
            {
                return $"\"{cleaned.Replace("\"", "\"\"")}\"";
            }
            return cleaned;
        }
    }
}