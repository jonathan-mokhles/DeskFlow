using DeskFlow.Tests.IntegrationTest.Helpers;
using FluentAssertions;
using System.Net;
using System.Net.Http.Json;

namespace DeskFlow.Tests.IntegrationTest
{
    public class UsersControllerTest : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly HttpClient _client;

        public UsersControllerTest(CustomWebApplicationFactory factory)
        {
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task Register_Unauthenticated_ReturnsUnauthorized()
        {
            var response = await _client.PostAsJsonAsync("/api/users", new
            {
                fullName = "Test User",
                departmentId = 1,
                phone = "1234567890",
                email = "test.user@example.com",
                password = "Password123!",
                confirmPassword = "Password123!",
                role = "User"
            });

            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task Register_AsNonAdmin_ReturnsForbidden()
        {
            _client.SetUserToken();

            var response = await _client.PostAsJsonAsync("/api/users", new
            {
                fullName = "Test User",
                departmentId = 1,
                phone = "1234567890",
                email = "test.user@example.com",
                password = "Password123!",
                confirmPassword = "Password123!",
                role = "User"
            });

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task GetAllUsers_LegacyManagerClaim_ReturnsForbidden()
        {
            _client.DefaultRequestHeaders.Remove("X-Test-Role");
            _client.DefaultRequestHeaders.Add("X-Test-Role", "Manager");

            var response = await _client.GetAsync("/api/users");

            _client.DefaultRequestHeaders.Remove("X-Test-Role");
            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }
    }
}
