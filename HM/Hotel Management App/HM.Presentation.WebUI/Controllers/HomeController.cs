using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace HM.Presentation.WebUI.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    public IActionResult TermsAndConditions()
    {
        return View();
    }

    public IActionResult AboutUs()
    {
        return View();
    }

    /// <summary>
    ///     The page the exception handler shows (see Program.cs) when a request fails with an unhandled exception.
    ///     No [HttpGet]: the failed request is re-executed here with its own method, which can be POST.
    ///     The status code stays the one the handler set (500).
    /// </summary>
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        // The request id is in the logged exception too, so a guest who reports it can be matched to the log.
        return View(model: Activity.Current?.Id ?? HttpContext.TraceIdentifier);
    }
}
