using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Azure.Storage.Blobs;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using RideVasil.IntegrationTests.Infrastructure;
using Testcontainers.Azurite;

namespace RideVasil.IntegrationTests.Tests
{
    // Azurite: Microsoft's Blob Storage emulator, started in Docker once for this test class.
    public class AzuriteFixture : IAsyncLifetime
    {
        public AzuriteContainer Azurite { get; } = new AzuriteBuilder("mcr.microsoft.com/azure-storage/azurite:3.37.0")
            .WithCommand("--skipApiVersionCheck")      // accept the newest Azure SDK versions
            .Build();

        public string ConnectionString => Azurite.GetConnectionString();

        public Task InitializeAsync() => Azurite.StartAsync();

        public Task DisposeAsync() => Azurite.DisposeAsync().AsTask();
    }

    // Profile pictures stored in Azure Blob Storage, the way the app runs in production
    // (Storage:Provider = AzureBlob). The app is the same as in the other tests (same PostgreSQL),
    // only its picture storage points at Azurite.
    public class BlobStorageTests : IntegrationTest, IClassFixture<AzuriteFixture>
    {
        private readonly AzuriteFixture _azurite;
        private readonly WebApplicationFactory<Program> _app;

        public BlobStorageTests(ApiFactory factory, AzuriteFixture azurite) : base(factory)
        {
            _azurite = azurite;
            _app = factory.WithWebHostBuilder(builder =>
            {
                builder.UseSetting("Storage:Provider", "AzureBlob");
                builder.UseSetting("Storage:BlobConnectionString", azurite.ConnectionString);
                builder.UseSetting("Storage:BlobContainer", "uploads");
            });
        }

        protected override WebApplicationFactory<Program> App => _app;

        private BlobContainerClient Container => new(_azurite.ConnectionString, "uploads");

        // the first bytes of a real PNG file
        private static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52 };

        private static MultipartFormDataContent Upload(byte[] bytes)
        {
            var file = new ByteArrayContent(bytes);
            file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            return new MultipartFormDataContent { { file, "file", "me.png" } };
        }

        private async Task<string> UploadPicture(TestUser user)
        {
            var response = await user.Client.PostAsync("/api/users/upload-profile-picture", Upload(Png));
            await EnsureSuccess(response);
            return (await Json(response)).GetProperty("profilePictureUrl").GetString()!;
        }

        private Task<bool> BlobExists(string url) =>
            Container.GetBlobClient(url["/uploads/".Length..]).ExistsAsync().ContinueWith(t => t.Result.Value);

        [Fact]
        public async Task A_picture_goes_into_the_private_container_and_is_served_at_the_usual_address()
        {
            var ana = await RegisterAsync();

            var url = await UploadPicture(ana);

            Assert.StartsWith("/uploads/", url);                 // the same address format as locally
            Assert.True(await BlobExists(url));

            var served = await NewClient().GetAsync(url);        // no login needed, like before
            Assert.Equal(HttpStatusCode.OK, served.StatusCode);
            Assert.Equal(Png, await served.Content.ReadAsByteArrayAsync());
            Assert.Equal("image/png", served.Content.Headers.ContentType?.MediaType);
            Assert.Equal("nosniff", served.Headers.GetValues("X-Content-Type-Options").Single());
            Assert.Contains("immutable", served.Headers.CacheControl?.ToString());

            // the container itself is private: the picture can't be read straight from storage
            var properties = await Container.GetPropertiesAsync();
            Assert.Equal(Azure.Storage.Blobs.Models.PublicAccessType.None, properties.Value.PublicAccess);
        }

        [Fact]
        public async Task Replacing_a_picture_deletes_the_old_one()
        {
            var ana = await RegisterAsync();
            var first = await UploadPicture(ana);

            var second = await UploadPicture(ana);

            Assert.NotEqual(first, second);
            Assert.False(await BlobExists(first));
            Assert.True(await BlobExists(second));
            Assert.Equal(HttpStatusCode.NotFound, (await NewClient().GetAsync(first)).StatusCode);
        }

        [Fact]
        public async Task Closing_the_account_deletes_the_picture()
        {
            var ana = await RegisterAsync();
            var url = await UploadPicture(ana);

            await EnsureSuccess(await ana.Client.PostAsJsonAsync("/api/users/delete-account", new { password = Password }));

            Assert.False(await BlobExists(url));
        }

        [Theory]
        [InlineData("/uploads/00000000000000000000000000000000.png")]    // a valid name that doesn't exist
        [InlineData("/uploads/..%2Fappsettings.json")]                   // trying to escape the container
        [InlineData("/uploads/notes.txt")]                               // not a name the app creates
        public async Task Anything_else_under_uploads_is_not_found(string url)
        {
            var response = await NewClient().GetAsync(url);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
    }
}
