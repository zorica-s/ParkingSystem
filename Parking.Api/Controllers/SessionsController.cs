using Microsoft.AspNetCore.Mvc;
using Parking.Api.Dtos;
using Parking.Api.Services;

namespace Parking.Api.Controllers;

[ApiController]
[Route("api/sessions")]
public class SessionsController : ControllerBase
{
    private readonly ISessionService sessionService;

    public SessionsController(ISessionService sessionService)
    {
        this.sessionService = sessionService;
    }

    // Active parking sessions and history of the logged-in user.
    [HttpGet]
    public async Task<ActionResult<MySessionsResponse>> GetMySessions()
    {
        return Ok(await sessionService.GetMySessionsAsync(this.GetUserId()));
    }
}
