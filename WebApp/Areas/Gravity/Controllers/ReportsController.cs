using Microsoft.AspNetCore.Mvc;
using WebApp.Services;

namespace WebApp.Areas.Gravity.Controllers;

[Area("Gravity")]
public class ReportsController : Controller
{
    private readonly PublisherReportRepository _repo;

    public ReportsController(PublisherReportRepository repo) => _repo = repo;

    // GET: /Gravity/Reports?search=harpercollins&top=20
    public async Task<IActionResult> Index(string? search = null, int top = 20)
    {
        var stats = await _repo.GetStatsAsync(search, top);
        ViewBag.Search = search;
        ViewBag.Top = Math.Clamp(top, 1, 200);
        return View(stats);
    }

    // POST: /Gravity/Reports/Merge
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Merge(int fromId, int toId)
    {
        try
        {
            var moved = await _repo.MergePublishersAsync(fromId, toId);
            TempData["Success"] = $"Scalono wydawcę #{fromId} → #{toId} (przeniesiono książek: {moved}).";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }
}
