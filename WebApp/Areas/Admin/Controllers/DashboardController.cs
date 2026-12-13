using Microsoft.AspNetCore.Mvc;
using WebApp.Middleware;
using WebApp.Models;
using WebApp.Services;

namespace WebApp.Areas.Admin.Controllers;

[Area("Admin")]
public class DashboardController : Controller
{
    private readonly RequestStats _stats;
    private readonly IBookService _books;
    private readonly PublisherReportRepository _publisherRepo;

    public DashboardController(RequestStats stats, IBookService books, PublisherReportRepository publisherRepo)
    {
        _stats = stats;
        _books = books;
        _publisherRepo = publisherRepo;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.TotalRequests = _stats.Total;
        ViewBag.TopPaths = _stats.TopPaths(5);
        ViewBag.BooksCount = await _books.CountAsync();
        ViewBag.AuthorsCount = AuthorStoreMemory.Authors.Count;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MergePublishers(int fromId, int toId)
    {
        try
        {
            var moved = await _publisherRepo.MergePublishersAsync(fromId, toId);
            TempData["Success"] = $"Scalono wydawcę #{fromId} → #{toId} (przeniesiono książek: {moved}).";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }
}
