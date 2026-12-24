using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StokErp.Data;
using StokErp.Models;

namespace StokErp.Controllers
{
    public class WarehousesController : Controller
    {
        private readonly AppDbContext _context;

        // Dependency Injection: Program.cs'teki PostgreSQL bağlantısını otomatik alır
        public WarehousesController(AppDbContext context)
        {
            _context = context;
        }

        // 1. Depo Listesi Ekranı (GET: /Warehouses)
        public async Task<IActionResult> Index()
        {
            var warehouses = await _context.Warehouses.ToListAsync();
            return View(warehouses);
        }

        // 2. Yeni Depo Ekleme Formu (GET: /Warehouses/Create)
        public IActionResult Create()
        {
            return View();
        }

        // 3. Formdan Gelen Depoyu PostgreSQL'e Kaydetme (POST: /Warehouses/Create)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Warehouse warehouse)
        {
            if (ModelState.IsValid)
            {
                _context.Warehouses.Add(warehouse);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(warehouse);
        }

        // 4. Depo Silme İşlemi (POST: /Warehouses/Delete/5)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var warehouse = await _context.Warehouses.FindAsync(id);
            if (warehouse != null)
            {
                _context.Warehouses.Remove(warehouse);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
        // 5. Depo Düzenleme Formu (GET: /Warehouses/Edit/5)
        public async Task<IActionResult> Edit(int id)
        {
            var warehouse = await _context.Warehouses.FindAsync(id);
            if (warehouse == null)
            {
                return NotFound();
            }
            return View(warehouse);
        }

        // 6. Depo Güncelleme İşlemi (POST: /Warehouses/Edit/5)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Warehouse warehouse)
        {
            if (id != warehouse.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                var existing = await _context.Warehouses.FindAsync(id);
                if (existing == null)
                {
                    return NotFound();
                }

                existing.Name = warehouse.Name.Trim();
                existing.Location = string.IsNullOrWhiteSpace(warehouse.Location)
                    ? null
                    : warehouse.Location.Trim();

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Depo bilgileri başarıyla güncellendi.";
                return RedirectToAction(nameof(Index));
            }

            return View(warehouse);
        }
    }

}