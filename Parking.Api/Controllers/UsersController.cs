using Microsoft.AspNetCore.Mvc;
using Parking.Api.Dtos;
using Parking.Api.Services;

namespace Parking.Api.Controllers;

[ApiController]
[Route("api/users/me")]
public class UsersController : ControllerBase
{
    private readonly IUserService userService;

    public UsersController(IUserService userService)
    {
        this.userService = userService;
    }

    // Settings of the logged-in user (notification time before the parking expires).
    [HttpGet("settings")]
    public async Task<ActionResult<UserSettingsDto>> GetSettings()
    {
        var settings = await userService.GetSettingsAsync(this.GetUserId());
        return settings == null ? NotFound() : Ok(settings);
    }

    [HttpPut("settings")]
    public async Task<ActionResult<UserSettingsDto>> UpdateSettings(UserSettingsDto settings)
    {
        var updated = await userService.UpdateSettingsAsync(this.GetUserId(), settings);
        return updated == null ? NotFound() : Ok(updated);
    }
}
