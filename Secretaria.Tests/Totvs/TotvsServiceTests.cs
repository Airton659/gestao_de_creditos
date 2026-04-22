using System.Net;
using Moq;
using Moq.Protected;
using FluentAssertions;
using Xunit;
using Secretaria.Api.Services;
using Secretaria.Api.Configuration;

namespace Secretaria.Tests.Totvs;

public class TotvsServiceTests
{
    private readonly Mock<HttpMessageHandler> _handlerMock;
    private readonly HttpClient _httpClient;
    private readonly AppSettings _settings;
    private readonly TotvsService _sut;

    public TotvsServiceTests()
    {
        _handlerMock = new Mock<HttpMessageHandler>();
        _httpClient = new HttpClient(_handlerMock.Object);
        _settings = new AppSettings { Totvs = new TotvsSettings { Endpoint = "http://totvs.test/ws" } };
        _sut = new TotvsService(_httpClient, _settings);
    }

    [Fact]
    public async Task PostSoapAsync_Success_ReturnsStatusCodeAndBody()
    {
        var expectedBody = "<response>OK</response>";
        _handlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent(expectedBody)
            });

        var (status, body) = await _sut.PostSoapAsync("MyAction", "<xml/>");

        status.Should().Be(200);
        body.Should().Be(expectedBody);
    }

    [Fact]
    public async Task PostSoapAsync_Unauthorized_Returns401()
    {
        _handlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.Unauthorized,
                Content = new StringContent("Unauthorized")
            });

        var (status, body) = await _sut.PostSoapAsync("MyAction", "<xml/>", "Basic invalid");

        status.Should().Be(401);
    }
}
