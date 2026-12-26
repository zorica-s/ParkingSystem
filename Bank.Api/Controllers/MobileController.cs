using System.Security.Claims;
using Bank.Api.Dtos;
using Bank.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Bank.Api.Controllers;

// Called by the bank mobile app of the buyer (QR payment). Everything except login needs a JWT token.
[ApiController]
[Route("api/mobile")]
[Authorize]
public class MobileController : ControllerBase
{
    private readonly IMobileService mobileService;

    public MobileController(IMobileService mobileService)
    {
        this.mobileService = mobileService;
    }

    [AllowAnonymous]
    [EnableRateLimiting("login")]
    [HttpPost("login")]
    public async Task<ActionResult<MobileLoginResponse>> Login(MobileLoginRequest request)
    {
        var response = await mobileService.LoginAsync(request);
        if (response == null)
        {
            return Unauthorized("Wrong username or password. After 5 wrong attempts the login is locked for 30 minutes.");
        }
        return Ok(response);
    }

    [HttpGet("account")]
    public async Task<ActionResult<MobileAccountResponse>> GetAccount()
    {
        var account = await mobileService.GetAccountAsync(GetAccountId());
        if (account == null)
        {
            return NotFound();
        }
        return Ok(account);
    }

    // The app scanned a QR code: show the payment data before the user confirms.
    [HttpPost("qr/check")]
    public async Task<ActionResult<QrCheckResponse>> CheckQr(QrRequest request)
    {
        var (payment, error) = await mobileService.CheckQrAsync(request.QrText);
        if (error != null)
        {
            return BadRequest(error);
        }
        return Ok(payment);
    }

    // The user confirmed: pay from the logged-in user's account.
    [HttpPost("qr/pay")]
    public async Task<ActionResult<QrPayResponse>> PayQr(QrRequest request)
    {
        return Ok(await mobileService.PayQrAsync(GetAccountId(), request.QrText));
    }

    // Id of the logged-in account, taken from the JWT token.
    private Guid GetAccountId()
    {
        return Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }
}
