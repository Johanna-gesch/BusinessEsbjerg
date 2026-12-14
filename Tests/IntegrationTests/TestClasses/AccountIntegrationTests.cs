using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Infra.Entities;
using Infra.Entities.HolidayTracking.Accounts;
using Infra.Repositories.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Service.DTOs.HolidayDTOs;
using Service.DTOs.LoginDTOs;
using Service;
using Service.DTOs.UserDTOs;
using Service.Security;

namespace Tests.IntegrationTests.TestClasses;

[Collection("Integration tests")]
public class AccountIntegrationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly CustomWebApplicationFactory _factory;
    private readonly HelperMethods _helpers;

    public AccountIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        _helpers = new HelperMethods(_factory, _client);
    }

    // --- READ TESTS ---

    #region Read Tests

    [Fact]
    public async Task GetAccountById_WithExistingId_ReturnsAccount()
    {
        string? createdUserId = null;

        try
        {
            // Arrange
            await _helpers.AuthorizeAsAdmin();

            var (userId, username, accounts) =
                await _helpers.CreateUserWithAccounts();

            createdUserId = userId;

            // Log in as the owner of the account
            await _helpers.AuthorizeAsUser(username, "TestPassword123");

            var createdAccount = accounts.Single(
                a => a.Type == HolidayType.Week1_5);

            // Act
            var response = await _client.GetAsync(
                $"/GetAccountById?id={createdAccount.Id}");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var account = await response.Content.ReadFromJsonAsync<HolidayAccount>();

            Assert.NotNull(account);
            Assert.Equal(createdAccount.Id, account.Id);
            Assert.Equal(userId, account.UserId);
        }
        finally
        {
            //Cleanup
            if (createdUserId != null) 
                await _helpers.RemoveUserWithAccounts(createdUserId);
        }
    }

    [Fact]
    public async Task GetAccountById_WithUnknownId_ReturnsNotFound()
    {
        // Arrange
        await _helpers.AuthorizeAsAdmin();

        // Act
        var response = await _client.GetAsync(
            $"/GetAccountById?id={Guid.NewGuid()}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetAccountsForUser_ReturnsAuthenticatedUsersAccounts()
    {
        // Arrange
        await _helpers.AuthorizeAsAdmin();
        var adminUserId = await _helpers.GetAdminUserId();

        // Act
        var response = await _client.GetAsync("/GetAccountsForUser");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var accounts =
            await response.Content.ReadFromJsonAsync<List<HolidayAccount>>();

        Assert.NotNull(accounts);
        Assert.Equal(2, accounts.Count);

        Assert.Contains(accounts, a => a.Type == HolidayType.Week1_5);
        Assert.Contains(accounts, a => a.Type == HolidayType.Week6);

        Assert.All(accounts, account =>
            Assert.Equal(adminUserId, account.UserId));
    }

    [Fact]
    public async Task GetAccountsForUser_ReturnsAccountsForAuthenticatedUser()
    {
        // Arrange
        var (userId, username, accounts) = await _helpers.CreateUserWithAccounts();

        try
        {
            await _helpers.AuthorizeAsUser(username, "TestPassword123");

            // Act
            var response = await _client.GetAsync("/GetAccountsForUser");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var result =
                await response.Content.ReadFromJsonAsync<List<HolidayAccount>>();

            Assert.NotNull(result);
            Assert.Equal(2, result.Count);
            Assert.All(result, account =>
                Assert.Equal(userId, account.UserId));
        }
        finally
        {
            await _helpers.RemoveUserWithAccounts(userId);
        }
    }

    #endregion
}