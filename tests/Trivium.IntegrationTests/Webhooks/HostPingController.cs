using Microsoft.AspNetCore.Mvc;

namespace Trivium.IntegrationTests.Webhooks;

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
