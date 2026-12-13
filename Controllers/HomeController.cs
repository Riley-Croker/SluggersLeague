using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SluggersLeague.Data;
using SluggersLeague.Models;

namespace SluggersLeague.Controllers;

public class HomeController(SluggersDbContext db, ILogger<HomeController> logger) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        string? version = null;
        try
        {
            version = await db.GetServerVersionAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            // Phase 2 placeholder page: show "not connected" instead of an error page.
            logger.LogWarning(ex, "Could not reach the database for the home page");
        }

        return View(new HomeViewModel { DatabaseVersion = version });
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
