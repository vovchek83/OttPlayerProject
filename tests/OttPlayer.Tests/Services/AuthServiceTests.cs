using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using OttPlayer.Application.DTOs.Auth;
using OttPlayer.Application.Exceptions;
using OttPlayer.Application.Interfaces;
using OttPlayer.Application.Services;
using OttPlayer.Domain.Entities;
using OttPlayer.Domain.Enums;
using OttPlayer.Domain.Interfaces;
using Xunit;

namespace OttPlayer.Tests.Services;

public class AuthServiceTests
{
    private readonly Mock<IUserRepository> _userRepoMock = new();
    private readonly Mock<IJwtService> _jwtServiceMock = new();
    private readonly Mock<IPasswordService> _passwordServiceMock = new();
    private readonly Mock<ILogService> _logServiceMock = new();
    private readonly Mock<ILogger<AuthService>> _loggerMock = new();

    private AuthService CreateSut() => new(
        _userRepoMock.Object,
        _jwtServiceMock.Object,
        _passwordServiceMock.Object,
        _logServiceMock.Object,
        _loggerMock.Object);

    // ─── Register ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task Register_WithNewEmail_ReturnsAuthResponse()
    {
        // Arrange
        var request = new RegisterRequest
        {
            Email = "newuser@example.com",
            Password = "SecurePass123!",
            DisplayName = "New User"
        };

        _userRepoMock.Setup(r => r.ExistsAsync(It.IsAny<string>(), default)).ReturnsAsync(false);
        _userRepoMock.Setup(r => r.CreateAsync(It.IsAny<User>(), default))
            .ReturnsAsync((User u, CancellationToken _) => { u.Id = "user123"; return u; });
        _userRepoMock.Setup(r => r.UpdateAsync(It.IsAny<User>(), default)).Returns(Task.CompletedTask);

        _passwordServiceMock.Setup(p => p.HashPassword(It.IsAny<string>())).Returns("hashed_password");
        _jwtServiceMock.Setup(j => j.GenerateAccessToken(It.IsAny<User>())).Returns("access_token_123");
        _logServiceMock.Setup(l => l.LogAsync(It.IsAny<string?>(), It.IsAny<string?>(),
            It.IsAny<LogAction>(), It.IsAny<string?>(), It.IsAny<string?>(),
            It.IsAny<string?>(), It.IsAny<bool>(), It.IsAny<string?>(), default))
            .Returns(Task.CompletedTask);

        var sut = CreateSut();

        // Act
        var result = await sut.RegisterAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.AccessToken.Should().Be("access_token_123");
        result.RefreshToken.Should().NotBeNullOrEmpty();
        result.User.Email.Should().Be("newuser@example.com");
        result.User.DisplayName.Should().Be("New User");

        _userRepoMock.Verify(r => r.CreateAsync(It.IsAny<User>(), default), Times.Once);
    }

    [Fact]
    public async Task Register_WithExistingEmail_ThrowsConflictException()
    {
        // Arrange
        var request = new RegisterRequest { Email = "existing@example.com", Password = "Pass123!" };
        _userRepoMock.Setup(r => r.ExistsAsync("existing@example.com", default)).ReturnsAsync(true);

        var sut = CreateSut();

        // Act & Assert
        await sut.Invoking(s => s.RegisterAsync(request))
            .Should().ThrowAsync<ConflictException>()
            .WithMessage("*already registered*");
    }

    [Fact]
    public async Task Register_NormalizesEmailToLowercase()
    {
        // Arrange
        var request = new RegisterRequest { Email = "User@EXAMPLE.COM", Password = "Pass123!" };
        User? capturedUser = null;

        _userRepoMock.Setup(r => r.ExistsAsync(It.IsAny<string>(), default)).ReturnsAsync(false);
        _userRepoMock.Setup(r => r.CreateAsync(It.IsAny<User>(), default))
            .Callback<User, CancellationToken>((u, _) => capturedUser = u)
            .ReturnsAsync((User u, CancellationToken _) => { u.Id = "user123"; return u; });
        _userRepoMock.Setup(r => r.UpdateAsync(It.IsAny<User>(), default)).Returns(Task.CompletedTask);
        _passwordServiceMock.Setup(p => p.HashPassword(It.IsAny<string>())).Returns("hash");
        _jwtServiceMock.Setup(j => j.GenerateAccessToken(It.IsAny<User>())).Returns("token");
        _logServiceMock.Setup(l => l.LogAsync(It.IsAny<string?>(), It.IsAny<string?>(),
            It.IsAny<LogAction>(), It.IsAny<string?>(), It.IsAny<string?>(),
            It.IsAny<string?>(), It.IsAny<bool>(), It.IsAny<string?>(), default))
            .Returns(Task.CompletedTask);

        var sut = CreateSut();

        // Act
        await sut.RegisterAsync(request);

        // Assert
        capturedUser!.Email.Should().Be("user@example.com");
    }

    // ─── Login ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsAuthResponse()
    {
        // Arrange
        var user = new User
        {
            Id = "user123",
            Email = "user@example.com",
            PasswordHash = "correct_hash",
            Role = UserRole.User,
            IsActive = true,
            DisplayName = "Test User"
        };

        var request = new LoginRequest { Email = "user@example.com", Password = "correctpassword" };

        _userRepoMock.Setup(r => r.GetByEmailAsync("user@example.com", default)).ReturnsAsync(user);
        _userRepoMock.Setup(r => r.UpdateAsync(It.IsAny<User>(), default)).Returns(Task.CompletedTask);
        _passwordServiceMock.Setup(p => p.VerifyPassword("correctpassword", "correct_hash")).Returns(true);
        _jwtServiceMock.Setup(j => j.GenerateAccessToken(It.IsAny<User>())).Returns("jwt_access_token");
        _logServiceMock.Setup(l => l.LogAsync(It.IsAny<string?>(), It.IsAny<string?>(),
            It.IsAny<LogAction>(), It.IsAny<string?>(), It.IsAny<string?>(),
            It.IsAny<string?>(), It.IsAny<bool>(), It.IsAny<string?>(), default))
            .Returns(Task.CompletedTask);

        var sut = CreateSut();

        // Act
        var result = await sut.LoginAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.AccessToken.Should().Be("jwt_access_token");
        result.User.Id.Should().Be("user123");
    }

    [Fact]
    public async Task Login_WithInvalidPassword_ThrowsUnauthorizedException()
    {
        // Arrange
        var user = new User
        {
            Id = "user123",
            Email = "user@example.com",
            PasswordHash = "correct_hash",
            IsActive = true
        };

        var request = new LoginRequest { Email = "user@example.com", Password = "wrongpassword" };

        _userRepoMock.Setup(r => r.GetByEmailAsync("user@example.com", default)).ReturnsAsync(user);
        _passwordServiceMock.Setup(p => p.VerifyPassword("wrongpassword", "correct_hash")).Returns(false);
        _logServiceMock.Setup(l => l.LogAsync(It.IsAny<string?>(), It.IsAny<string?>(),
            It.IsAny<LogAction>(), It.IsAny<string?>(), It.IsAny<string?>(),
            It.IsAny<string?>(), It.IsAny<bool>(), It.IsAny<string?>(), default))
            .Returns(Task.CompletedTask);

        var sut = CreateSut();

        // Act & Assert
        await sut.Invoking(s => s.LoginAsync(request))
            .Should().ThrowAsync<UnauthorizedException>()
            .WithMessage("Invalid email or password.");
    }

    [Fact]
    public async Task Login_WithUnknownEmail_ThrowsUnauthorizedException()
    {
        // Arrange
        var request = new LoginRequest { Email = "nobody@example.com", Password = "anypassword" };
        _userRepoMock.Setup(r => r.GetByEmailAsync(It.IsAny<string>(), default)).ReturnsAsync((User?)null);

        var sut = CreateSut();

        // Act & Assert
        await sut.Invoking(s => s.LoginAsync(request))
            .Should().ThrowAsync<UnauthorizedException>();
    }

    [Fact]
    public async Task Login_WithDeactivatedAccount_ThrowsUnauthorizedException()
    {
        // Arrange
        var user = new User
        {
            Id = "user123",
            Email = "user@example.com",
            PasswordHash = "hash",
            IsActive = false
        };

        var request = new LoginRequest { Email = "user@example.com", Password = "password" };
        _userRepoMock.Setup(r => r.GetByEmailAsync(It.IsAny<string>(), default)).ReturnsAsync(user);

        var sut = CreateSut();

        // Act & Assert
        await sut.Invoking(s => s.LoginAsync(request))
            .Should().ThrowAsync<UnauthorizedException>()
            .WithMessage("*deactivated*");
    }
}
