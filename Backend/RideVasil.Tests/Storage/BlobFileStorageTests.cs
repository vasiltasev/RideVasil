using RideVasil.Services.Storage;

namespace RideVasil.Tests.Storage
{
    // Which picture addresses BlobFileStorage accepts. Only names it creates itself (32 hex
    // characters + an image extension) may reach the storage container, so a crafted URL can't
    // read or delete anything else.
    public class BlobFileStorageTests
    {
        [Theory]
        [InlineData("/uploads/3f2a9c0e1b7d4e5f8a6b2c1d0e9f8a7b.jpg", "3f2a9c0e1b7d4e5f8a6b2c1d0e9f8a7b.jpg")]
        [InlineData("/uploads/3f2a9c0e1b7d4e5f8a6b2c1d0e9f8a7b.png", "3f2a9c0e1b7d4e5f8a6b2c1d0e9f8a7b.png")]
        [InlineData("/uploads/3f2a9c0e1b7d4e5f8a6b2c1d0e9f8a7b.webp", "3f2a9c0e1b7d4e5f8a6b2c1d0e9f8a7b.webp")]
        public void Names_the_app_creates_are_accepted(string url, string expected)
        {
            Assert.Equal(expected, BlobFileStorage.FileNameFrom(url));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("https://example.com/uploads/3f2a9c0e1b7d4e5f8a6b2c1d0e9f8a7b.jpg")]   // another site
        [InlineData("/uploads/../appsettings.json")]                                       // escaping the folder
        [InlineData("/uploads/3F2A9C0E1B7D4E5F8A6B2C1D0E9F8A7B.jpg")]                      // not how the app writes names
        [InlineData("/uploads/3f2a9c0e1b7d4e5f8a6b2c1d0e9f8a7b.svg")]                      // not an allowed image type
        [InlineData("/uploads/video.mp4")]
        [InlineData("/other/3f2a9c0e1b7d4e5f8a6b2c1d0e9f8a7b.jpg")]
        public void Anything_else_is_ignored(string? url)
        {
            Assert.Null(BlobFileStorage.FileNameFrom(url));
        }
    }
}
