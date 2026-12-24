using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StokErp.Data;
using StokErp.Models;

namespace StokErp.Controllers
{
    public class StockMovementsController : Controller
    {
        private readonly AppDbContext _context;

        public StockMovementsController(AppDbContext context)
        {
            _context = context;
        }

        // 1. Stok Hareketleri Listesi + Çoklu Filtre (GET: /StockMovements)
        public async Task<IActionResult> Index(
            string? search,
            int? warehouseId,
            string? movementType,
            DateTime? startDate,
            DateTime? endDate)
        {
            var movements = await GetFilteredMovementsAsync(search, warehouseId, movementType, startDate, endDate);

            var warehouses = await _context.Warehouses.OrderBy(w => w.Name).ToListAsync();
            ViewBag.WarehouseList = new SelectList(warehouses, "Id", "Name", warehouseId);
            ViewBag.MovementTypeList = new SelectList(new[]
            {
                new { Value = "Giris", Text = "Giriş" },
                new { Value = "Cikis", Text = "Çıkış" }
            }, "Value", "Text", movementType);

            ViewBag.Search = search;
            ViewBag.WarehouseId = warehouseId;
            ViewBag.MovementType = movementType;
            ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
            ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");

            return View(movements);
        }

        // 2. Filtrelenmiş Hareketleri CSV/Excel Olarak İndirme (GET: /StockMovements/ExportCsv)
        public async Task<IActionResult> ExportCsv(
            string? search,
            int? warehouseId,
            string? movementType,
            DateTime? startDate,
            DateTime? endDate)
        {
            var movements = await GetFilteredMovementsAsync(search, warehouseId, movementType, startDate, endDate);
            var trCulture = CultureInfo.GetCultureInfo("tr-TR");
            var sb = new StringBuilder();

            sb.AppendLine("Tarih;İşlem Türü;Depo;Stok Kodu (SKU);Ürün Adı;Miktar;Birim;Birim Fiyat (TL);Belge No;Açıklama");

            foreach (var m in movements)
            {
                var tur = m.MovementType == "Giris" ? "Giriş" : "Çıkış";
                var miktar = m.MovementType == "Giris" ? m.Quantity : -m.Quantity;

                sb.AppendLine(string.Join(";",
                    m.MovementDate.ToLocalTime().ToString("dd.MM.yyyy HH:mm"),
                    tur,
                    EscapeCsv(m.Warehouse?.Name),
                    EscapeCsv(m.Product?.SKU),
                    EscapeCsv(m.Product?.Name),
                    miktar.ToString("0.##", trCulture),
                    EscapeCsv(m.Product?.Unit),
                    m.UnitPrice.ToString("0.00", trCulture),
                    EscapeCsv(m.DocumentNo),
                    EscapeCsv(m.Note)
                ));
            }

            var bytes = Encoding.UTF8.GetPreamble()
                .Concat(Encoding.UTF8.GetBytes(sb.ToString()))
                .ToArray();

            var fileName = $"stok_hareketleri_{DateTime.Now:yyyyMMdd_HHmm}.csv";
            return File(bytes, "text/csv; charset=utf-8", fileName);
        }

        // 3. Yeni Stok Giriş/Çıkış Formu (GET: /StockMovements/Create)
        public async Task<IActionResult> Create()
        {
            await PopulateDropdownsAsync();
            return View();
        }

        // 4. Stok Hareketini Kaydetme ve Bakiye Kontrolü (POST: /StockMovements/Create)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(StockMovement movement)
        {
            if (movement.Quantity <= 0)
            {
                ModelState.AddModelError("Quantity", "Miktar 0'dan büyük olmalıdır.");
            }

            if (movement.MovementType == "Cikis" && movement.Quantity > 0)
            {
                var giris = await _context.StockMovements
                    .Where(m => m.ProductId == movement.ProductId
                             && m.WarehouseId == movement.WarehouseId
                             && m.MovementType == "Giris")
                    .SumAsync(m => (decimal?)m.Quantity) ?? 0;

                var cikis = await _context.StockMovements
                    .Where(m => m.ProductId == movement.ProductId
                             && m.WarehouseId == movement.WarehouseId
                             && m.MovementType == "Cikis")
                    .SumAsync(m => (decimal?)m.Quantity) ?? 0;

                var mevcutDepoStogu = giris - cikis;

                if (movement.Quantity > mevcutDepoStogu)
                {
                    ModelState.AddModelError("Quantity",
                        $"Yetersiz stok! Seçilen depoda bu üründen yalnızca {mevcutDepoStogu} adet mevcut.");
                }
            }

            if (ModelState.IsValid)
            {
                movement.MovementDate = DateTime.UtcNow;
                _context.StockMovements.Add(movement);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            await PopulateDropdownsAsync(movement.ProductId, movement.WarehouseId);
            return View(movement);
        }

        // 5. Hatalı Hareket Kaydını Silme (POST: /StockMovements/Delete/5)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var movement = await _context.StockMovements.FindAsync(id);
            if (movement != null)
            {
                _context.StockMovements.Remove(movement);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        // 6. Depolar Arası Transfer Formu (GET: /StockMovements/Transfer)
        public async Task<IActionResult> Transfer()
        {
            await PopulateTransferDropdownsAsync();
            return View(new TransferViewModel());
        }

        // 7. Depolar Arası Transfer İşlemi (POST: /StockMovements/Transfer)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Transfer(TransferViewModel model)
        {
            if (model.SourceWarehouseId == model.TargetWarehouseId)
            {
                ModelState.AddModelError("", "Kaynak depo ile hedef depo aynı olamaz.");
            }

            if (model.Quantity <= 0)
            {
                ModelState.AddModelError("Quantity", "Transfer miktarı 0'dan büyük olmalıdır.");
            }

            var sourceWarehouse = await _context.Warehouses.FindAsync(model.SourceWarehouseId);
            var targetWarehouse = await _context.Warehouses.FindAsync(model.TargetWarehouseId);

            if (sourceWarehouse == null || targetWarehouse == null)
            {
                ModelState.AddModelError("", "Seçilen kaynak veya hedef depo bulunamadı.");
            }

            if (!ModelState.IsValid)
            {
                await PopulateTransferDropdownsAsync(model.ProductId, model.SourceWarehouseId, model.TargetWarehouseId);
                return View(model);
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var giris = await _context.StockMovements
                    .Where(m => m.ProductId == model.ProductId
                             && m.WarehouseId == model.SourceWarehouseId
                             && m.MovementType == "Giris")
                    .SumAsync(m => (decimal?)m.Quantity) ?? 0;

                var cikis = await _context.StockMovements
                    .Where(m => m.ProductId == model.ProductId
                             && m.WarehouseId == model.SourceWarehouseId
                             && m.MovementType == "Cikis")
                    .SumAsync(m => (decimal?)m.Quantity) ?? 0;

                var availableStock = giris - cikis;

                if (model.Quantity > availableStock)
                {
                    await transaction.RollbackAsync();
                    ModelState.AddModelError("Quantity",
                        $"Yetersiz stok! {sourceWarehouse!.Name} deposunda bu üründen yalnızca {availableStock} adet mevcut.");
                    await PopulateTransferDropdownsAsync(model.ProductId, model.SourceWarehouseId, model.TargetWarehouseId);
                    return View(model);
                }

                var lastUnitPrice = await _context.StockMovements
                    .Where(m => m.ProductId == model.ProductId && m.MovementType == "Giris" && m.UnitPrice > 0)
                    .OrderByDescending(m => m.MovementDate)
                    .Select(m => m.UnitPrice)
                    .FirstOrDefaultAsync();

                var now = DateTime.UtcNow;
                var docNo = string.IsNullOrWhiteSpace(model.DocumentNo)
                    ? $"TRF-{DateTime.Now:yyyyMMdd-HHmmss}"
                    : model.DocumentNo.Trim();

                var extraNote = string.IsNullOrWhiteSpace(model.Note) ? "" : $" | {model.Note.Trim()}";
                var outNote = $"Transfer Çıkış → {targetWarehouse!.Name}{extraNote}";
                var inNote = $"Transfer Giriş ← {sourceWarehouse!.Name}{extraNote}";

                if (outNote.Length > 250) outNote = outNote[..250];
                if (inNote.Length > 250) inNote = inNote[..250];

                var outMovement = new StockMovement
                {
                    ProductId = model.ProductId,
                    WarehouseId = model.SourceWarehouseId,
                    MovementType = "Cikis",
                    Quantity = model.Quantity,
                    UnitPrice = lastUnitPrice,
                    DocumentNo = docNo,
                    Note = outNote,
                    MovementDate = now
                };

                var inMovement = new StockMovement
                {
                    ProductId = model.ProductId,
                    WarehouseId = model.TargetWarehouseId,
                    MovementType = "Giris",
                    Quantity = model.Quantity,
                    UnitPrice = lastUnitPrice,
                    DocumentNo = docNo,
                    Note = inNote,
                    MovementDate = now
                };

                _context.StockMovements.AddRange(outMovement, inMovement);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["SuccessMessage"] =
                    $"{model.Quantity} birim ürün, {sourceWarehouse.Name} deposundan {targetWarehouse.Name} deposuna transfer edildi (Belge: {docNo}).";

                return RedirectToAction(nameof(Index));
            }
            catch
            {
                await transaction.RollbackAsync();
                ModelState.AddModelError("", "Transfer sırasında bir hata oluştu; tüm işlem geri alındı (Rollback).");
                await PopulateTransferDropdownsAsync(model.ProductId, model.SourceWarehouseId, model.TargetWarehouseId);
                return View(model);
            }
        }

        // Ortak filtreleme sorgusu (hem Index hem ExportCsv aynı mantığı kullanır)
        private async Task<List<StockMovement>> GetFilteredMovementsAsync(
            string? search,
            int? warehouseId,
            string? movementType,
            DateTime? startDate,
            DateTime? endDate)
        {
            var query = _context.StockMovements
                .Include(m => m.Product)
                .Include(m => m.Warehouse)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var pattern = $"%{search.Trim()}%";
                query = query.Where(m =>
                    (m.Product != null && (EF.Functions.ILike(m.Product.SKU, pattern) || EF.Functions.ILike(m.Product.Name, pattern))) ||
                    (m.DocumentNo != null && EF.Functions.ILike(m.DocumentNo, pattern)) ||
                    (m.Note != null && EF.Functions.ILike(m.Note, pattern)));
            }

            if (warehouseId.HasValue)
            {
                query = query.Where(m => m.WarehouseId == warehouseId.Value);
            }

            if (!string.IsNullOrWhiteSpace(movementType))
            {
                query = query.Where(m => m.MovementType == movementType);
            }

            // PostgreSQL (Npgsql) timestamptz sorgusu için DateTimeKind.Utc zorunludur
            if (startDate.HasValue)
            {
                var startUtc = DateTime.SpecifyKind(startDate.Value.Date, DateTimeKind.Utc);
                query = query.Where(m => m.MovementDate >= startUtc);
            }

            if (endDate.HasValue)
            {
                // Bitiş gününün tamamını (23:59:59 dahil) kapsamak için +1 gün < karşılaştırması
                var endUtc = DateTime.SpecifyKind(endDate.Value.Date.AddDays(1), DateTimeKind.Utc);
                query = query.Where(m => m.MovementDate < endUtc);
            }

            return await query
                .OrderByDescending(m => m.MovementDate)
                .ToListAsync();
        }

        private async Task PopulateDropdownsAsync(int? selectedProductId = null, int? selectedWarehouseId = null)
        {
            var products = await _context.Products
                .OrderBy(p => p.Name)
                .Select(p => new
                {
                    p.Id,
                    DisplayText = $"{p.SKU} - {p.Name} ({p.Unit})"
                })
                .ToListAsync();

            var warehouses = await _context.Warehouses
                .OrderBy(w => w.Name)
                .ToListAsync();

            ViewBag.Products = new SelectList(products, "Id", "DisplayText", selectedProductId);
            ViewBag.Warehouses = new SelectList(warehouses, "Id", "Name", selectedWarehouseId);
        }

        private async Task PopulateTransferDropdownsAsync(int? selectedProductId = null, int? selectedSourceId = null, int? selectedTargetId = null)
        {
            var products = await _context.Products
                .OrderBy(p => p.Name)
                .Select(p => new
                {
                    p.Id,
                    DisplayText = $"{p.SKU} - {p.Name} ({p.Unit})"
                })
                .ToListAsync();

            var warehouses = await _context.Warehouses
                .OrderBy(w => w.Name)
                .ToListAsync();

            ViewBag.Products = new SelectList(products, "Id", "DisplayText", selectedProductId);
            ViewBag.SourceWarehouses = new SelectList(warehouses, "Id", "Name", selectedSourceId);
            ViewBag.TargetWarehouses = new SelectList(warehouses, "Id", "Name", selectedTargetId);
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