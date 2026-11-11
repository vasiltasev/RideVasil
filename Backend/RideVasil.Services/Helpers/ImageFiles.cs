namespace RideVasil.Services.Helpers
{
    // Recognises real images by their first bytes ("magic numbers"), not by the file name:
    // renaming notes.txt to photo.jpg doesn't make it a picture.
    public static class ImageFiles
    {
        public const long MaxBytes = 5 * 1024 * 1024;

        // ".jpg", ".png" or ".webp" for a real image of that type, otherwise null.
        // Reads the first 12 bytes and moves the stream back to the start.
        public static string? DetectExtension(Stream stream)
        {
            var header = new byte[12];
            var read = 0;
            while (read < header.Length)
            {
                var n = stream.Read(header, read, header.Length - read);
                if (n == 0) break;
                read += n;
            }
            stream.Position = 0;

            // JPEG: FF D8 FF
            if (read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
                return ".jpg";

            // PNG: 89 50 4E 47 0D 0A 1A 0A
            byte[] png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
            if (read >= 8 && header.Take(8).SequenceEqual(png))
                return ".png";

            // WEBP: "RIFF" + 4 bytes size + "WEBP"
            if (read >= 12 && header[0] == 'R' && header[1] == 'I' && header[2] == 'F' && header[3] == 'F'
                && header[8] == 'W' && header[9] == 'E' && header[10] == 'B' && header[11] == 'P')
                return ".webp";

            return null;
        }
    }
}
