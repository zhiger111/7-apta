using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Diagnostics;
using System.Diagnostics;
using CampusIdentity.Models;
namespace CampusIdentity.Controllers;
public class HomeController(ILogger<HomeController> logger) : Controller
{
    public IActionResult Index() => View();
    public IActionResult Forbidden() { Response.StatusCode = 403; return View(); }
    public IActionResult NotFoundPage() { Response.StatusCode = 404; return View(); }
    public IActionResult Error()
    {
        var exception = HttpContext.Features.Get<IExceptionHandlerPathFeature>()?.Error;
        var requestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
        if (exception is not null) logger.LogError(exception, "Unhandled request failure. RequestId: {RequestId}", requestId);
        Response.StatusCode = StatusCodes.Status500InternalServerError;
        return View("Error", new ErrorViewModel { RequestId = requestId });
    }
}
