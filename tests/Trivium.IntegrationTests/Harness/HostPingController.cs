using Microsoft.AspNetCore.Mvc;

namespace Trivium.IntegrationTests.Harness;

[ApiController]
[Route("api/[controller]")]
public sealed class HostPingController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Content("pong", "text/plain");
    }
}
