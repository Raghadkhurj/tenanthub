using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using TenantHub.Data;
using TenantHub.Dtos;
using TenantHub.Models;

namespace TenantHub.Tests;

public class ProjectsTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string TenantA = "innovation-grid";
    private const string TenantB = "orange-company";

    private readonly WebApplicationFactory<Program> _factory;

    public ProjectsTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    // Helper: creates a new user in the given company, logs in,
    // and returns a client that sends this user's token on every request
    private async Task<HttpClient> GetClientForTenantAsync(string companySlug)
    {
        const string password = "Test@123";
        var email = $"test_{Guid.NewGuid()}@test.com";

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var tenant = db.Tenants.First(t => t.Slug == companySlug);

            db.Users.Add(new User
            {
                Email = email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                TenantId = tenant.Id
            });
            await db.SaveChangesAsync();
        }

        var client = _factory.CreateClient();

        var loginResponse = await client.PostAsJsonAsync("/auth/user/login",
            new { email, password, companySlug });
        loginResponse.EnsureSuccessStatusCode();

        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResult>();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login!.Token);

        return client;
    }

    // Helper: creates a project with the given client and returns it
    private static async Task<ProjectResponse> CreateProjectAsync(HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync("/projects",
            new { name, description = "Test project", status = 0 });
        response.EnsureSuccessStatusCode();

        var project = await response.Content.ReadFromJsonAsync<ProjectResponse>();
        return project!;
    }

    // Helper: a unique name, so running the tests again never gives 409
    private static string UniqueName() => $"Project {Guid.NewGuid()}";

    [Fact]
    public async Task CreateAndGet_SameTenant_ReturnsProject()
    {
        // Arrange
        var client = await GetClientForTenantAsync(TenantA);

        // Act
        var createResponse = await client.PostAsJsonAsync("/projects",
            new { name = UniqueName(), description = "Test project", status = 0 });
        var created = await createResponse.Content.ReadFromJsonAsync<ProjectResponse>();

        var getResponse = await client.GetAsync($"/projects/{created!.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
    }

    [Fact]
    public async Task Get_OtherTenantProject_Returns404()
    {
        // Arrange
        var clientA = await GetClientForTenantAsync(TenantA);
        var clientB = await GetClientForTenantAsync(TenantB);
        var project = await CreateProjectAsync(clientA, UniqueName());

        // Act
        var response = await clientB.GetAsync($"/projects/{project.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_OtherTenantProject_Returns404()
    {
        // Arrange
        var clientA = await GetClientForTenantAsync(TenantA);
        var clientB = await GetClientForTenantAsync(TenantB);
        var project = await CreateProjectAsync(clientA, UniqueName());

        // Act
        var response = await clientB.PutAsJsonAsync($"/projects/{project.Id}",
            new { name = "Hacked", status = 0 });

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_OtherTenantProject_Returns404()
    {
        // Arrange
        var clientA = await GetClientForTenantAsync(TenantA);
        var clientB = await GetClientForTenantAsync(TenantB);
        var project = await CreateProjectAsync(clientA, UniqueName());

        // Act
        var response = await clientB.DeleteAsync($"/projects/{project.Id}");
        var stillThere = await clientA.GetAsync($"/projects/{project.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, stillThere.StatusCode);
    }

    [Fact]
    public async Task List_ReturnsOnlyOwnTenantProjects()
    {
        // Arrange
        var clientA = await GetClientForTenantAsync(TenantA);
        var clientB = await GetClientForTenantAsync(TenantB);
        var nameA = UniqueName();
        var nameB = UniqueName();
        await CreateProjectAsync(clientA, nameA);
        await CreateProjectAsync(clientB, nameB);

        // Act
        var response = await clientA.GetAsync("/projects?pageSize=50");
        var list = await response.Content.ReadFromJsonAsync<ProjectListResponse>();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(list!.Items, p => p.Name == nameA);
        Assert.DoesNotContain(list.Items, p => p.Name == nameB);
    }

    [Fact]
    public async Task Create_DuplicateName_Returns409()
    {
        // Arrange
        var client = await GetClientForTenantAsync(TenantA);
        var name = UniqueName();
        await CreateProjectAsync(client, name);

        // Act
        var response = await client.PostAsJsonAsync("/projects",
            new { name, status = 0 });

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Create_EmptyName_Returns400()
    {
        // Arrange
        var client = await GetClientForTenantAsync(TenantA);

        // Act
        var response = await client.PostAsJsonAsync("/projects",
            new { name = "", status = 0 });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}

public record LoginResult(string Token);