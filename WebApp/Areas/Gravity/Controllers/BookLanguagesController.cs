using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApp.Gravity.Data;
using WebApp.Gravity.Models;

namespace WebApp.Areas.Gravity.Controllers;

[Area("Gravity")]
public class BookLanguagesController : Controller
{
    private readonly GravityContext _context;

    public BookLanguagesController(GravityContext context) => _context = context;

    public async Task<IActionResult> Index() =>
        View(await _context.BookLanguages.AsNoTracking().OrderBy(l => l.LanguageName).ToListAsync());

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var lang = await _context.BookLanguages.FirstOrDefaultAsync(m => m.LanguageId == id);
        return lang == null ? NotFound() : View(lang);
    }

    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("LanguageCode,LanguageName")] BookLanguage bookLanguage)
    {
        if (ModelState.IsValid)
        {
            _context.Add(bookLanguage);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(bookLanguage);
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var lang = await _context.BookLanguages.FindAsync(id);
        return lang == null ? NotFound() : View(lang);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("LanguageId,LanguageCode,LanguageName")] BookLanguage bookLanguage)
    {
        if (id != bookLanguage.LanguageId) return NotFound();
        if (ModelState.IsValid)
        {
            _context.Update(bookLanguage);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(bookLanguage);
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var lang = await _context.BookLanguages.FirstOrDefaultAsync(m => m.LanguageId == id);
        return lang == null ? NotFound() : View(lang);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var lang = await _context.BookLanguages.FindAsync(id);
        if (lang == null) return NotFound();

        _context.BookLanguages.Remove(lang);
        try
        {
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Usunięto język „{lang.LanguageName}”.";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = $"Nie można usunąć języka „{lang.LanguageName}” – jest używany przez książki.";
            return RedirectToAction(nameof(Details), new { id });
        }
        return RedirectToAction(nameof(Index));
    }
}
