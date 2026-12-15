using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using SportMatch.API.Controllers;
using SportMatch.API.DataTransferObjects.Responses;
using SportMatch.API.Results;
using SportMatch.API.Services.Accounts;

namespace SportMatch.API.Tests.Unit.Controllers;

// unit tests: AvatarsController gets a fake avatar service
public class AvatarsControllerTests
{
    private static readonly byte[] Jpeg = { 0xFF, 0xD8, 0xFF, 0xE0 };

    private readonly IAvatarService _avatarService = Substitute.For<IAvatarService>();

    private AvatarsController CreateController(string username = "jonas")
    {
        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, username) }, "TestAuth");

        return new AvatarsController(_avatarService)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
            }
        };
    }

    private static IFormFile MakeFile(byte[] data) =>
        new FormFile(new MemoryStream(data), 0, data.Length, "file", "photo.jpg");

    [Fact]
    public async Task GetAll_ReturnsOkWithInfos()
    {
        var infos = new List<AvatarInfo> { new("jonas", 1) };
        _avatarService.GetAllInfosAsync().Returns(infos);

        var result = await CreateController().GetAll();

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Same(infos, ok.Value);
    }

    [Fact]
    public async Task Get_NoPhoto_ReturnsNotFound()
    {
        _avatarService.GetAsync("jonas").Returns((Avatar?)null);

        var result = await CreateController().Get("jonas", null);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Get_CurrentVersion_ReturnsFileCachedForever()
    {
        _avatarService.GetAsync("jonas").Returns(new Avatar(Jpeg, "image/jpeg", 5));
        var controller = CreateController();

        var result = await controller.Get("jonas", 5);

        var file = Assert.IsType<FileContentResult>(result);
        Assert.Equal("image/jpeg", file.ContentType);
        Assert.Contains("immutable", controller.Response.Headers.CacheControl.ToString());
    }

    [Fact]
    public async Task Get_OldOrNoVersion_ReturnsFileThatIsCheckedAgain()
    {
        _avatarService.GetAsync("jonas").Returns(new Avatar(Jpeg, "image/jpeg", 5));
        var controller = CreateController();

        var result = await controller.Get("jonas", 4);

        Assert.IsType<FileContentResult>(result);
        Assert.Equal("no-cache", controller.Response.Headers.CacheControl.ToString());
    }

    [Fact]
    public async Task Upload_NoFile_ReturnsBadRequest()
    {
        var result = await CreateController().Upload(null);

        Assert.IsType<BadRequestObjectResult>(result);
        await _avatarService.DidNotReceive().SetAsync(Arg.Any<string>(), Arg.Any<byte[]>());
    }

    [Fact]
    public async Task Upload_FileOverLimit_ReturnsBadRequestWithoutReading()
    {
        var result = await CreateController().Upload(MakeFile(new byte[AvatarService.MaxBytes + 1]));

        Assert.IsType<BadRequestObjectResult>(result);
        await _avatarService.DidNotReceive().SetAsync(Arg.Any<string>(), Arg.Any<byte[]>());
    }

    [Fact]
    public async Task Upload_Success_SavesForUserFromTokenAndReturnsNoContent()
    {
        _avatarService.SetAsync("jonas", Arg.Any<byte[]>()).Returns(AvatarResult.Success);

        var result = await CreateController().Upload(MakeFile(Jpeg));

        Assert.IsType<NoContentResult>(result);
        await _avatarService.Received(1).SetAsync("jonas", Arg.Is<byte[]>(d => d.SequenceEqual(Jpeg)));
    }

    [Fact]
    public async Task Upload_NotAnImage_ReturnsBadRequest()
    {
        _avatarService.SetAsync("jonas", Arg.Any<byte[]>()).Returns(AvatarResult.NotAnImage);

        var result = await CreateController().Upload(MakeFile(Jpeg));

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task Remove_Success_ReturnsNoContent()
    {
        _avatarService.RemoveAsync("jonas").Returns(AvatarResult.Success);

        var result = await CreateController().Remove();

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task Remove_AccountMissing_ReturnsNotFound()
    {
        _avatarService.RemoveAsync("jonas").Returns(AvatarResult.NotFound);

        var result = await CreateController().Remove();

        Assert.IsType<NotFoundResult>(result);
    }
}
