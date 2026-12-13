using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebApp.Gravity.Data;
using WebApp.Gravity.Models;

namespace WebApp.Areas.Gravity.Controllers;

[Area("Gravity")]
public class BooksController : Controller
{
    private readonly GravityContext _context;

    public BooksController(GravityContext context) => _context = context;

    // GET: Gravity/Books
    public async Task<IActionResult> Index()
    {
        var books = await _context.Books
            .Include(b => b.Language)
            .Include(b => b.Publisher)
            .ToListAsync();
        return View(books);
    }

    // GET: Gravity/Books/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var book = await _context.Books
            .Include(b => b.Language)
            .Include(b => b.Publisher)
            .FirstOrDefaultAsync(m => m.BookId == id);
        if (book == null) return NotFound();

        return View(book);
    }

    // GET: Gravity/Books/Create
    public IActionResult Create()
    {
        ViewData["LanguageId"] = new SelectList(_context.BookLanguages, "LanguageId", "LanguageId");
        ViewData["PublisherId"] = new SelectList(_context.Publishers, "PublisherId", "PublisherId");
        return View();
    }

    // POST: Gravity/Books/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("BookId,Title,Isbn13,LanguageId,NumPages,PublicationDate,PublisherId")] Book book)
    {
        if (ModelState.IsValid)
        {
            _context.Add(book);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        ViewData["LanguageId"] = new SelectList(_context.BookLanguages, "LanguageId", "LanguageId", book.LanguageId);
        ViewData["PublisherId"] = new SelectList(_context.Publishers, "PublisherId", "PublisherId", book.PublisherId);
        return View(book);
    }

    // GET: Gravity/Books/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var book = await _context.Books.FindAsync(id);
        if (book == null) return NotFound();

        ViewData["LanguageId"] = new SelectList(_context.BookLanguages, "LanguageId", "LanguageId", book.LanguageId);
        ViewData["PublisherId"] = new SelectList(_context.Publishers, "PublisherId", "PublisherId", book.PublisherId);
        return View(book);
    }

    // POST: Gravity/Books/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("BookId,Title,Isbn13,LanguageId,NumPages,PublicationDate,PublisherId")] Book book)
    {
        if (id != book.BookId) return NotFound();

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(book);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _context.Books.AnyAsync(e => e.BookId == book.BookId))
                    return NotFound();
                throw;
            }
            return RedirectToAction(nameof(Index));
        }
        ViewData["LanguageId"] = new SelectList(_context.BookLanguages, "LanguageId", "LanguageId", book.LanguageId);
        ViewData["PublisherId"] = new SelectList(_context.Publishers, "PublisherId", "PublisherId", book.PublisherId);
        return View(book);
    }

    // GET: Gravity/Books/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var book = await _context.Books
            .Include(b => b.Language)
            .Include(b => b.Publisher)
            .FirstOrDefaultAsync(m => m.BookId == id);
        if (book == null) return NotFound();

        return View(book);
    }

    // POST: Gravity/Books/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var book = await _context.Books.FindAsync(id);
        if (book != null)
        {
            _context.Books.Remove(book);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }
}
