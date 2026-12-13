using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApp.Gravity.Data;
using WebApp.Gravity.Models;
using WebApp.Services;

namespace WebApp.Areas.Gravity.Controllers;

public record PublisherListItem(int PublisherId, string? PublisherName, int BooksCount);

[Area("Gravity")]
public class PublishersController : Controller
{
    private readonly GravityContext _context;

    public PublishersController(GravityContext context) => _context = context;

    public async Task<IActionResult> Index(int page = 1, string? search = null)
    {
        const int pageSize = 20;
        IQueryable<Publisher> q = _context.Publishers.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            q = q.Where(p => EF.Functions.Like(p.PublisherName!, pattern));
        }

        var total = await q.CountAsync();
        page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(total / (double)pageSize)));

        var items = await q
            .OrderBy(p => p.PublisherName).ThenBy(p => p.PublisherId)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(p => new PublisherListItem(p.PublisherId, p.PublisherName, p.Books.Count))
            .ToListAsync();

        ViewBag.Search = search;
        return View(new PagedResult<PublisherListItem>(items, page, pageSize, total));
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var publisher = await _context.Publishers.FirstOrDefaultAsync(m => m.PublisherId == id);
        return publisher == null ? NotFound() : View(publisher);
    }

    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("PublisherName")] Publisher publisher)
    {
        if (ModelState.IsValid)
        {
            _context.Add(publisher);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(publisher);
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var publisher = await _context.Publishers.FindAsync(id);
        return publisher == null ? NotFound() : View(publisher);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("PublisherId,PublisherName")] Publisher publisher)
    {
        if (id != publisher.PublisherId) return NotFound();
        if (ModelState.IsValid)
        {
            _context.Update(publisher);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(publisher);
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var publisher = await _context.Publishers.FirstOrDefaultAsync(m => m.PublisherId == id);
        return publisher == null ? NotFound() : View(publisher);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var publisher = await _context.Publishers.FindAsync(id);
        if (publisher == null) return NotFound();

        _context.Publishers.Remove(publisher);
        try
        {
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Usunięto wydawcę „{publisher.PublisherName}”.";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = $"Nie można usunąć wydawcy „{publisher.PublisherName}” – ma przypisane książki.";
            return RedirectToAction(nameof(Details), new { id });
        }
        return RedirectToAction(nameof(Index));
    }
}
