using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using SportMatch.API.Controllers;
using SportMatch.API.Exceptions;
using SportMatch.API.DataTransferObjects.Requests;
using SportMatch.API.Monitoring;
using SportMatch.API.Results;
using SportMatch.API.Services.Accounts;

namespace SportMatch.API.Tests.Unit.Controllers;

// unit tests: AccountsController gets fake services made by NSubstitute, so only the controller is tested
public class AccountsControllerTests
{
    private readonly IAccountService _accountService = Substitute.For<IAccountService>();
    private readonly IAuthService _authService = Substitute.For<IAuthService>();
    private readonly IActiveUserTracker _activeUserTracker = Substitute.For<IActiveUserTracker>();

    private AccountsController CreateController(string username)
    {
        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, username) }, "TestAuth");

        return new AccountsController(_accountService, _authService, _activeUserTracker)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
            }
        };
    }

    private static RegisterRequest ValidRegisterRequest() => new("petras", "password123");

    private static LoginRequest ValidLoginRequest() => new("petras", "password123");

    // register

    [Fact]
    public async Task Register_ServiceReturnsSuccess_ReturnsOk()
    {
        _accountService.RegisterAsync("petras", "password123").Returns(RegisterResult.Success);
        var controller = CreateController("jonas");

        var result = await controller.Register(ValidRegisterRequest());

        Assert.IsType<OkResult>(result);
    }

    [Fact]
    public async Task Register_ServiceReturnsUsernameTaken_ReturnsConflict()
    {
        _accountService.RegisterAsync("petras", "password123").Returns(RegisterResult.UsernameTaken);
        var controller = CreateController("jonas");

        var result = await controller.Register(ValidRegisterRequest());

        Assert.IsType<ConflictResult>(result);
    }

    [Fact]
    public async Task Register_ServiceReturnsInvalidInput_ReturnsBadRequest()
    {
        _accountService.RegisterAsync("petras", "password123").Returns(RegisterResult.InvalidInput);
        var controller = CreateController("jonas");

        var result = await controller.Register(ValidRegisterRequest());

        Assert.IsType<BadRequestResult>(result);
    }

    [Fact]
    public async Task Register_ServiceThrowsInvalidAccount_ReturnsBadRequestWithMessage()
    {
        _accountService.RegisterAsync("petras", "password123")
            .ThrowsAsync(new InvalidAccountException("Username must be 3-20 characters long."));
        var controller = CreateController("jonas");

        var result = await controller.Register(ValidRegisterRequest());

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("Username must be 3-20 characters long.", badRequest.Value);
    }

    // login

    [Fact]
    public async Task Login_ServiceReturnsToken_ReturnsOkWithToken()
    {
        _authService.LoginAsync("petras", "password123").Returns("jwt-token");
        var controller = CreateController("jonas");

        var result = await controller.Login(ValidLoginRequest());

        var ok = Assert.IsType<OkObjectResult>(result);
        // anonymous object, so read by name
        var token = ok.Value!.GetType().GetProperty("token")!.GetValue(ok.Value);
        Assert.Equal("jwt-token", token);
        _activeUserTracker.Received(1).UserConnected("petras");
    }

    [Fact]
    public async Task Login_ServiceReturnsNoToken_ReturnsUnauthorized()
    {
        _authService.LoginAsync("petras", "password123").Returns((string?)null);
        var controller = CreateController("jonas");

        var result = await controller.Login(ValidLoginRequest());

        Assert.IsType<UnauthorizedResult>(result);
        _activeUserTracker.DidNotReceive().UserConnected(Arg.Any<string>());
    }

    // logout

    [Fact]
    public void Logout_LoggedInUser_MarksUserAsDisconnected()
    {
        var controller = CreateController("petras");

        var result = controller.Logout();

        Assert.IsType<OkObjectResult>(result);
        _activeUserTracker.Received(1).UserDisconnected("petras");
    }

    // change password

    [Fact]
    public async Task ChangePassword_OldPasswordCorrect_ReturnsOkForLoggedInUser()
    {
        _authService.CheckLoginAsync("petras", "password123").Returns(true);
        _accountService.ChangePasswordAsync("petras", "newpassword123").Returns(AccountResult.Success);
        var controller = CreateController("petras");

        var result = await controller.ChangePassword(new ChangePasswordRequest("password123", "newpassword123"));

        Assert.IsType<OkResult>(result);
        await _accountService.Received(1).ChangePasswordAsync("petras", "newpassword123");
    }

    [Fact]
    public async Task ChangePassword_OldPasswordWrong_ReturnsUnauthorizedAndChangesNothing()
    {
        _authService.CheckLoginAsync("petras", "wrong").Returns(false);
        var controller = CreateController("petras");

        var result = await controller.ChangePassword(new ChangePasswordRequest("wrong", "newpassword123"));

        Assert.IsType<UnauthorizedResult>(result);
        await _accountService.DidNotReceive().ChangePasswordAsync(Arg.Any<string>(), Arg.Any<string>());
    }

    // delete

    [Fact]
    public async Task DeleteAccount_ServiceReturnsSuccess_ReturnsOkForLoggedInUser()
    {
        _accountService.DeleteAccountAsync("petras").Returns(AccountResult.Success);
        var controller = CreateController("petras");

        var result = await controller.DeleteAccount();

        Assert.IsType<OkResult>(result);
        await _accountService.Received(1).DeleteAccountAsync("petras");
    }
}
