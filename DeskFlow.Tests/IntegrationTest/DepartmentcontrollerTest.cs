using DeskFlow.Core.Domain.Entity;
using DeskFlow.Core.DTOs.UsersDTOs;
using DeskFlow.Infrastructure.DbContext;
using DeskFlow.Tests.IntegrationTest.Helpers;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using Xunit.Abstractions;

namespace DeskFlow.Tests.IntegrationTest
{
    public class DepartmentcontrollerTest : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly HttpClient _client;
        private readonly CustomWebApplicationFactory _factory;
        private readonly ITestOutputHelper _output;

        public DepartmentcontrollerTest(CustomWebApplicationFactory factory, ITestOutputHelper output)
        {
            _factory = factory;
            _client = factory.CreateClient();
            _output = output;
        }
  

        private void SeedDepartment(string name)
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Departments.Add(new Department { Name = name });
            db.SaveChanges();
        }

        #region GetAllDepartments
        [Fact]
        public async Task GetAllDepartments_AsAdmin_ReturnsOkWithDepartments()
        {
            SeedDepartment("IT Support");
            _client.SetAdminToken();

            var response = await _client.GetAsync("/api/department");

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var departments = await response.Content.ReadFromJsonAsync<List<Department>>();
            departments.Should().NotBeNull();
            departments!.Count.Should().BeGreaterThan(0);
        }

        [Fact]
        public async Task GetAllDepartments_AsNonAdmin_ReturnsForbidden()
        {
            _client.SetUserToken();
            var response = await _client.GetAsync("/api/department");
            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }

        #endregion

        #region AddDepartment
        [Fact]
        public async Task AddDepartment_AsAdmin_ReturnsCreated()
        {
            _client.SetAdminToken();


            var response = await _client.PostAsJsonAsync("/api/Department", new { Name = "Finance"});

            var created = await response.Content.ReadFromJsonAsync<Department>();

            var content = await response.Content.ReadAsStringAsync();
            _output.WriteLine($"Response Content: {content}");
            response.StatusCode.Should().Be(HttpStatusCode.Created);
            

            created!.Name.Should().Be("Finance");
        }
        #endregion

    }
}
