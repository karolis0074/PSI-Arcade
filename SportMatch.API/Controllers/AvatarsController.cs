using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportMatch.API.Results;
using SportMatch.API.Services.Accounts;

namespace SportMatch.API.Controllers;

// profile photos. Reading them needs no login, because the browser loads them with <img>,
// which can't send the JWT token. Changing them needs a login and only works on your own photo
[ApiController]
[Route("accounts")]
public class AvatarsController : ControllerBase
{
    private readonly IAvatarService _avatarService;

    public AvatarsController(IAvatarService avatarService)
    {
        _avatarService = avatarService;
    }

    private string GetUsername() => User.Identity!.Name!;

    // GET /accounts/avatars
    // who has a photo and its version, so the frontend only loads photos that exist
    [HttpGet("avatars")]
    public async Task<IActionResult> GetAll()
    {
        return Ok(await _avatarService.GetAllInfosAsync());
    }

    // GET /accounts/jonas/avatar?v=1734100000000
    [HttpGet("{username}/avatar")]
    public async Task<IActionResult> Get(string username, [FromQuery] long? v)
    {
        var avatar = await _avatarService.GetAsync(username);
        if (avatar is null)
            return NotFound();

        // a link with the current version never changes, so the browser can keep it;
        // without it the browser has to ask again every time
        Response.Headers.CacheControl = v == avatar.Version
            ? "public, max-age=31536000, immutable"
            : "no-cache";

        return File(avatar.Data, avatar.ContentType);
    }

    // PUT /accounts/me/avatar (multipart/form-data, field "file")
    [Authorize]
    [HttpPut("me/avatar")]
    [RequestSizeLimit(AvatarService.MaxBytes + 64 * 1024)]   // a bit extra for the multipart headers
    public async Task<IActionResult> Upload(IFormFile? file)
    {
        if (file is null || file.Length == 0)
            return BadRequest("Image is empty");
        if (file.Length > AvatarService.MaxBytes)
            return BadRequest("Image is too large");

        using var stream = new MemoryStream();
        await file.CopyToAsync(stream);

        var result = await _avatarService.SetAsync(GetUsername(), stream.ToArray());

        return result switch
        {
            AvatarResult.Success => NoContent(),
            AvatarResult.NotFound => NotFound(),
            AvatarResult.Empty => BadRequest("Image is empty"),
            AvatarResult.TooLarge => BadRequest("Image is too large"),
            AvatarResult.NotAnImage => BadRequest("File is not a JPEG, PNG or WebP image"),
            _ => StatusCode(500)
        };
    }

    // DELETE /accounts/me/avatar
    [Authorize]
    [HttpDelete("me/avatar")]
    public async Task<IActionResult> Remove()
    {
        var result = await _avatarService.RemoveAsync(GetUsername());

        return result switch
        {
            AvatarResult.Success => NoContent(),
            AvatarResult.NotFound => NotFound(),
            _ => StatusCode(500)
        };
    }
}
