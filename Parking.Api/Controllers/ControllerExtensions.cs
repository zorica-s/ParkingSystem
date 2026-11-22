using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace Parking.Api.Controllers;

public static class ControllerExtensions
{
    // Id of the logged-in user, taken from the JWT token (see AuthService.CreateToken).
    public static Guid GetUserId(this ControllerBase controller)
    {
        return Guid.Parse(controller.User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }
}
