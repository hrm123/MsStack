using System.Net;
using System.Net.Http.Json;
using demoapis.repositories;

namespace demoapis.tests;

public class IntegrationTest
{
    private static readonly Uri BaseAddress = new("http://localhost:8888");

    [Fact]
    public async Task UserControllerEndpoints_CreateReadUpdateAndDeleteUser()
    {
        using var client = new HttpClient { BaseAddress = BaseAddress };
        int? createdUserId = null;
        var userDeleted = false;

        try
        {
            var user = new User
            {
                Id = -1,
                FirstName = "Integration",
                LastName = "Test",
                UserName = $"integration-{Guid.NewGuid():N}"
            };

            using var createResponse = await client.PostAsJsonAsync("/User/AddUser?password=InitialPassword123!", user);
            createResponse.EnsureSuccessStatusCode();
            createdUserId = await createResponse.Content.ReadFromJsonAsync<int>();
            Assert.True(createdUserId.HasValue);
            var userId = createdUserId.Value;
            

            using (var getResponse = await client.GetAsync($"/User/GetUserById?id={userId}"))
            {
                getResponse.EnsureSuccessStatusCode();
                var createdUser = await getResponse.Content.ReadFromJsonAsync<User>();
                Assert.NotNull(createdUser);
                Assert.Equal(userId, createdUser.Id);
                Assert.Equal(user.UserName, createdUser.UserName);
            }

            using (var getUsersResponse = await client.GetAsync("/User"))
            {
                getUsersResponse.EnsureSuccessStatusCode();
                var users = await getUsersResponse.Content.ReadFromJsonAsync<List<User>>();
                Assert.NotNull(users);
                Assert.Contains(users, existingUser => existingUser.Id == userId);
            }

            using (var unauthorizedResponse = await client.PatchAsync(
                       $"/User/UpdatePassword?password=incorrect&id={userId}&newPassword=UnusedPassword123!",
                       content: null))
            {
                Assert.Equal(HttpStatusCode.Unauthorized, unauthorizedResponse.StatusCode);
            }

            using (var updateResponse = await client.PatchAsync(
                       $"/User/UpdatePassword?password={Uri.EscapeDataString("InitialPassword123!")}&id={userId}&newPassword=UpdatedPassword123!",
                       content: null))
            {
                updateResponse.EnsureSuccessStatusCode();
                Assert.True(await updateResponse.Content.ReadFromJsonAsync<bool>());
            }

            using (var deleteResponse = await client.DeleteAsync($"/User/DeleteUser?id={userId}"))
            {
                deleteResponse.EnsureSuccessStatusCode();
                Assert.True(await deleteResponse.Content.ReadFromJsonAsync<bool>());
                userDeleted = true;
            }

            using var missingUserResponse = await client.GetAsync($"/User/GetUserById?id={userId}");
            Assert.Equal(HttpStatusCode.NotFound, missingUserResponse.StatusCode);
        }
        finally
        {
            if (createdUserId.HasValue && !userDeleted)
            {
                using var cleanupResponse = await client.DeleteAsync(
                    $"/User/DeleteUser?id={createdUserId.Value}");
            }
        }
    }
}
