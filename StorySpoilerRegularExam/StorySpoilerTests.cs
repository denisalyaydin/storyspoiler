using RestSharp;
using RestSharp.Authenticators;
using StorySpoilerRegularExam.DTO;
using System.Net;
using System.Text.Json;

namespace StorySpoilerRegularExam
{
    public class StorySpoilerTests
    {
        private const string BaseUrl = "http://144.91.123.158:100";
        private const string Username = "denis123";
        private const string Password = "denis123";

        private static RestClient client = null!;
        private static string? createdStoryId;

        [OneTimeSetUp]
        public async Task Authenticate()
        {
            using var loginClient = new RestClient(BaseUrl);
            var loginRequest = new RestRequest("/api/User/Authentication", Method.Post);
            loginRequest.AddJsonBody(new
            {
                userName = Username,
                password = Password
            });

            RestResponse loginResponse = await loginClient.ExecuteAsync(loginRequest);

            Assert.That(loginResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK), "Authentication failed");
            Assert.That(loginResponse.Content, Is.Not.Null.And.Not.Empty, "Authentication response data is null or empty");

            using JsonDocument document = JsonDocument.Parse(loginResponse.Content!);
            string? token = document.RootElement.GetProperty("accessToken").GetString();

            Assert.That(token, Is.Not.Null.And.Not.Empty, "Access token is null or empty");

            client = new RestClient(new RestClientOptions(BaseUrl)
            {
                Authenticator = new JwtAuthenticator(token!)
            });
        }

        [OneTimeTearDown]
        public void DisposeClient()
        {
            client?.Dispose();
        }

        [Test, Order(1)]
        public async Task CreateStory_WithRequiredFields_ShouldReturnCreated()
        {
            var request = new RestRequest("/api/Story/Create", Method.Post);
            request.AddJsonBody(new StoryDTO
            {
                Title = "Test story",
                Description = "Story created by an automated test.",
                Url = ""
            });

            RestResponse<ApiResponseDTO> response = await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created), response.Content);
            Assert.That(response.Data!.StoryId, Is.Not.Null.And.Not.Empty);
            Assert.That(response.Data.Msg, Is.EqualTo("Successfully created!"));

            createdStoryId = response.Data.StoryId;
        }

        [Test, Order(2)]
        public async Task EditCreatedStory_ShouldSucceed()
        {
            var request = new RestRequest("/api/Story/Edit/{storyId}", Method.Put);
            request.AddUrlSegment("storyId", createdStoryId!);
            request.AddJsonBody(new StoryDTO
            {
                Title = "Edited test story",
                Description = "Story edited by an automated test.",
                Url = ""
            });

            RestResponse<ApiResponseDTO> response = await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), response.Content);
            Assert.That(response.Data!.Msg, Is.EqualTo("Successfully edited"));
        }

        [Test, Order(3)]
        public async Task GetAllStories_ShouldReturnNonEmptyArray()
        {
            var request = new RestRequest("/api/Story/All", Method.Get);

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), response.Content);
            Assert.That(response.Content, Is.Not.Null.And.Not.Empty);

            using JsonDocument document = JsonDocument.Parse(response.Content!);
            JsonElement stories = document.RootElement;

            Assert.That(stories.ValueKind, Is.EqualTo(JsonValueKind.Array));
            Assert.That(stories.GetArrayLength(), Is.GreaterThan(0));
        }

        [Test, Order(4)]
        public async Task DeleteCreatedStory_ShouldSucceed()
        {
            var request = new RestRequest("/api/Story/Delete/{storyId}", Method.Delete);
            request.AddUrlSegment("storyId", createdStoryId!);

            RestResponse<ApiResponseDTO> response = await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), response.Content);
            Assert.That(response.Data!.Msg, Is.EqualTo("Deleted successfully!"));
        }

        [Test, Order(5)]
        public async Task CreateStory_WithoutRequiredFields_ShouldReturnBadRequest()
        {
            var request = new RestRequest("/api/Story/Create", Method.Post);
            request.AddJsonBody(new StoryDTO
            {
                Title = "",
                Description = "",
                Url = ""
            });

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), response.Content);
        }

        [Test, Order(6)]
        public async Task EditNonExistingStory_ShouldReturnNotFound()
        {
            var request = new RestRequest("/api/Story/Edit/{storyId}", Method.Put);
            request.AddUrlSegment("storyId", "112233");
            request.AddJsonBody(new StoryDTO
            {
                Title = "Edited non-existing story",
                Description = "This story does not exist.",
                Url = ""
            });

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound), response.Content);
            Assert.That(response.Content, Does.Contain("No spoilers"));
        }

        [Test, Order(7)]
        public async Task DeleteNonExistingStory_ShouldReturnBadRequest()
        {
            var request = new RestRequest("/api/Story/Delete/{storyId}", Method.Delete);
            request.AddUrlSegment("storyId", "112233");

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), response.Content);
            Assert.That(response.Content, Does.Contain("Unable to delete this story spoiler!"));
        }
    }
}
