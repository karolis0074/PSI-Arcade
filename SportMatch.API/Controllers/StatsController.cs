using Microsoft.AspNetCore.Mvc;
using SportMatch.API.Monitoring;

namespace SportMatch.API.Controllers;

[ApiController]
[Route("stats")]
public class StatsController : ControllerBase
{
    private readonly IActiveUserTracker _activeUserTracker;

    public StatsController(IActiveUserTracker activeUserTracker)
    {
        _activeUserTracker = activeUserTracker;
    }

    [HttpGet("active-users")]
    public IActionResult GetActiveUsers()
    {
        return Ok(new { activeUsers = _activeUserTracker.GetActiveUserCount() });
    }
}