using NSubstitute;
using SportMatch.API.Common;
using SportMatch.API.DataTransferObjects.Responses;
using SportMatch.API.Models;
using SportMatch.API.Repositories;
using SportMatch.API.Results;
using SportMatch.API.Services.Accounts;

namespace SportMatch.API.Tests.Unit.Services;

// unit tests: AvatarService gets a fake account repository and a fake clock
public class AvatarServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 13, 18, 0, 0, DateTimeKind.Utc);

    private static readonly byte[] Jpeg = { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10 };
    private static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00 };
    private static readonly byte[] WebP = "RIFF\0\0\0\0WEBPVP8 "u8.ToArray();

    private readonly IAccountRepository _accountRepository = Substitute.For<IAccountRepository>();
    private readonly IClock _clock = Substitute.For<IClock>();
    private readonly AvatarService _service;

    public AvatarServiceTests()
    {
        _clock.UtcNow.Returns(Now);
        _service = new AvatarService(_accountRepository, _clock);
    }

    private Account AddAccount(string username = "jonas")
    {
        var account = new Account { Id = 1, Username = username, PasswordHash = "hash" };
        _accountRepository.GetByUsernameAsync(username).Returns(account);
        return account;
    }

    // ---------- Set ----------

    [Fact]
    public async Task Set_EmptyData_ReturnsEmpty()
    {
        AddAccount();

        var result = await _service.SetAsync("jonas", Array.Empty<byte>());

        Assert.Equal(AvatarResult.Empty, result);
        await _accountRepository.DidNotReceive().UpdateAsync(Arg.Any<Account>());
    }

    [Fact]
    public async Task Set_DataOverLimit_ReturnsTooLarge()
    {
        AddAccount();
        var data = new byte[AvatarService.MaxBytes + 1];
        Jpeg.CopyTo(data, 0);

        var result = await _service.SetAsync("jonas", data);

        Assert.Equal(AvatarResult.TooLarge, result);
        await _accountRepository.DidNotReceive().UpdateAsync(Arg.Any<Account>());
    }

    [Fact]
    public async Task Set_DataIsNotAnImage_ReturnsNotAnImage()
    {
        AddAccount();

        var result = await _service.SetAsync("jonas", "hello world"u8.ToArray());

        Assert.Equal(AvatarResult.NotAnImage, result);
        await _accountRepository.DidNotReceive().UpdateAsync(Arg.Any<Account>());
    }

    [Fact]
    public async Task Set_AccountDoesNotExist_ReturnsNotFound()
    {
        var result = await _service.SetAsync("nobody", Jpeg);

        Assert.Equal(AvatarResult.NotFound, result);
    }

    [Fact]
    public async Task Set_ValidJpeg_SavesPhotoTypeAndTime()
    {
        var account = AddAccount();

        var result = await _service.SetAsync("jonas", Jpeg);

        Assert.Equal(AvatarResult.Success, result);
        Assert.Same(Jpeg, account.AvatarData);
        Assert.Equal("image/jpeg", account.AvatarContentType);
        Assert.Equal(Now, account.AvatarUpdatedAt);
        await _accountRepository.Received(1).UpdateAsync(account);
    }

    // ---------- Remove ----------

    [Fact]
    public async Task Remove_AccountDoesNotExist_ReturnsNotFound()
    {
        var result = await _service.RemoveAsync("nobody");

        Assert.Equal(AvatarResult.NotFound, result);
    }

    [Fact]
    public async Task Remove_AccountWithPhoto_ClearsPhoto()
    {
        var account = AddAccount();
        account.AvatarData = Jpeg;
        account.AvatarContentType = "image/jpeg";
        account.AvatarUpdatedAt = Now;

        var result = await _service.RemoveAsync("jonas");

        Assert.Equal(AvatarResult.Success, result);
        Assert.Null(account.AvatarData);
        Assert.Null(account.AvatarContentType);
        Assert.Null(account.AvatarUpdatedAt);
        await _accountRepository.Received(1).UpdateAsync(account);
    }

    // ---------- Get ----------

    [Fact]
    public async Task Get_AccountWithoutPhoto_ReturnsNull()
    {
        AddAccount();

        Assert.Null(await _service.GetAsync("jonas"));
    }

    [Fact]
    public async Task Get_AccountDoesNotExist_ReturnsNull()
    {
        Assert.Null(await _service.GetAsync("nobody"));
    }

    [Fact]
    public async Task Get_AccountWithPhoto_ReturnsPhotoAndVersion()
    {
        var account = AddAccount();
        account.AvatarData = Png;
        account.AvatarContentType = "image/png";
        account.AvatarUpdatedAt = Now;

        var avatar = await _service.GetAsync("jonas");

        Assert.NotNull(avatar);
        Assert.Same(Png, avatar.Data);
        Assert.Equal("image/png", avatar.ContentType);
        Assert.Equal(AvatarInfo.VersionOf(Now), avatar.Version);
    }

    [Fact]
    public async Task GetAllInfos_ReturnsWhatRepositoryGives()
    {
        var infos = new List<AvatarInfo> { new("jonas", 123) };
        _accountRepository.GetAvatarInfosAsync().Returns(infos);

        var result = await _service.GetAllInfosAsync();

        Assert.Same(infos, result);
    }

    // ---------- DetectImageType ----------

    [Fact]
    public void DetectImageType_KnownFormats_ReturnsContentType()
    {
        Assert.Equal("image/jpeg", AvatarService.DetectImageType(Jpeg));
        Assert.Equal("image/png", AvatarService.DetectImageType(Png));
        Assert.Equal("image/webp", AvatarService.DetectImageType(WebP));
    }

    [Fact]
    public void DetectImageType_UnknownOrTooShort_ReturnsNull()
    {
        Assert.Null(AvatarService.DetectImageType("GIF89a"u8.ToArray()));
        Assert.Null(AvatarService.DetectImageType(new byte[] { 0xFF, 0xD8 }));
        Assert.Null(AvatarService.DetectImageType(Array.Empty<byte>()));
    }

    [Fact]
    public void VersionOf_UnspecifiedKind_IsReadAsUtc()
    {
        var unspecified = DateTime.SpecifyKind(Now, DateTimeKind.Unspecified);

        Assert.Equal(AvatarInfo.VersionOf(Now), AvatarInfo.VersionOf(unspecified));
        Assert.Equal(new DateTimeOffset(Now).ToUnixTimeMilliseconds(), AvatarInfo.VersionOf(Now));
    }
}
