using Microsoft.AspNetCore.Mvc;

namespace JewelFront.Api.Controllers;

[ApiController]
[Route("api/v1/health")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new
    {
        service = "JewelFront.Api",
        status = "ok",
        utc = DateTime.UtcNow
    });
}
