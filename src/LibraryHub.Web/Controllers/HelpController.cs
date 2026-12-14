using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryHub.Web.Controllers;

[AllowAnonymous]
public sealed class HelpController : Controller
{
    [HttpGet("/help")]
    public IActionResult Index() => Redirect("/blog");
}
