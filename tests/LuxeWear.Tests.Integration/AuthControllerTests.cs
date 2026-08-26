using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using LuxeWear.Application.Common;
using LuxeWear.Application.DTOs.Auth;

namespace LuxeWear.Tests.Integration;

public class AuthControllerTests : IClassFixture<LuxeWearApiFactory>
{
    private readonly HttpClient _client;

    public AuthControllerTests(LuxeWearApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Register_returns_success()
    {
        var email = $"user_{Guid.NewGuid():N}@example.com";
        var payload = new RegisterDto
        {
            Email = email,
            Password = "Customer@123!",
            ConfirmPassword = "Customer@123!",
            FirstName = "Test",
            LastName = "User"
        };

        var response = await _client.PostAsJsonAsync("/api/v1/auth/register", payload);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        body.Should().NotBeNull();
        body!.Success.Should().BeTrue();
        body.Data.Should().NotBeNull();
        body.Data!.Token.Should().NotBeNullOrWhiteSpace();
        body.Data.User.Email.Should().Be(email);
    }
}
