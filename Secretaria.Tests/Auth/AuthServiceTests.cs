using Moq;
using Moq.Protected;
using FluentAssertions;
using Xunit;
using Secretaria.Api.Services;
using Secretaria.Api.Configuration;
using Microsoft.Extensions.Logging;
using Secretaria.Api.Models.Requests;
using System.Net;

namespace Secretaria.Tests.Auth;

public class AuthServiceTests
{
    private readonly Mock<HttpMessageHandler> _handlerMock;
    private readonly TotvsService _totvs;
    private readonly AppSettings _settings;
    private readonly Mock<ILogger<AuthService>> _loggerMock;
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        _handlerMock = new Mock<HttpMessageHandler>();
        var httpClient = new HttpClient(_handlerMock.Object);
        var totvsSettings = new AppSettings { Totvs = new TotvsSettings { Endpoint = "http://totvs.test/ws" } };
        _totvs = new TotvsService(httpClient, totvsSettings);
        
        _settings = new AppSettings { JwtSecret = "super_secret_key_12345678901234567890" };
        _loggerMock = new Mock<ILogger<AuthService>>();
        _sut = new AuthService(_totvs, _settings, _loggerMock.Object);
    }

    [Fact]
    public async Task LoginAsync_Success_ReturnsToken()
    {
        // Arrange
        _handlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent("<ReadRecordResult>OK</ReadRecordResult>")
            });

        // Act
        var result = await _sut.LoginAsync(new LoginRequest("user", "pass"));

        // Assert
        result.Success.Should().BeTrue();
        result.Token.Should().NotBeNullOrEmpty();
        result.Username.Should().Be("user");
    }

    [Fact]
    public async Task LoginAsync_InvalidCredentials_ThrowsUnauthorized()
    {
        // Arrange
        _handlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent("<Error>Invalid</Error>")
            });

        // Act
        Func<Task> act = () => _sut.LoginAsync(new LoginRequest("user", "pass"));

        // Assert
        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }
}
