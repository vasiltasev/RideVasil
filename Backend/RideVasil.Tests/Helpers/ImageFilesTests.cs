using RideVasil.Services.Helpers;

namespace RideVasil.Tests.Helpers
{
    // Unit tests for ImageFiles (RideVasil.Services/Helpers/ImageFiles.cs): it recognises real
    // images by their first bytes ("magic numbers"), whatever the file is called.
    // A MemoryStream acts as a fake uploaded file, so no real files are needed.
    public class ImageFilesTests
    {
        private static MemoryStream FileWith(params byte[] bytes) => new(bytes);

        private static readonly byte[] Jpeg = { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01 };
        private static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D };
        private static readonly byte[] Webp = "RIFF\x24\x00\x00\x00WEBP"u8.ToArray();

        [Fact]
        public void Jpeg_is_recognised()
        {
            Assert.Equal(".jpg", ImageFiles.DetectExtension(FileWith(Jpeg)));
        }

        [Fact]
        public void Png_is_recognised()
        {
            Assert.Equal(".png", ImageFiles.DetectExtension(FileWith(Png)));
        }

        [Fact]
        public void Webp_is_recognised()
        {
            Assert.Equal(".webp", ImageFiles.DetectExtension(FileWith(Webp)));
        }

        [Fact]
        public void Text_file_is_not_an_image()
        {
            var text = "hello, I am not a picture"u8.ToArray();

            Assert.Null(ImageFiles.DetectExtension(FileWith(text)));
        }

        [Fact]
        public void Gif_is_not_accepted()
        {
            Assert.Null(ImageFiles.DetectExtension(FileWith("GIF89a......"u8.ToArray())));
        }

        [Fact]
        public void Empty_or_tiny_file_is_not_an_image()
        {
            Assert.Null(ImageFiles.DetectExtension(FileWith()));
            Assert.Null(ImageFiles.DetectExtension(FileWith(0xFF, 0xD8)));   // only 2 bytes
        }

        [Fact]
        public void Detecting_rewinds_the_file_so_it_can_still_be_saved()
        {
            var file = FileWith(Png);

            ImageFiles.DetectExtension(file);

            // the upload code saves the file right after checking it, so it must start at byte 0 again
            Assert.Equal(0, file.Position);
        }
    }
}
