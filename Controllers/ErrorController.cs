using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
namespace KundliSoftware.Controllers;
[ApiController]
public sealed class ErrorController : ControllerBase
{
    [HttpGet("/error")]
    public IActionResult Error() => Problem(statusCode: 500, title: "An unexpected error occurred.");
}