using RideVasil.Services.Interfaces;

namespace RideVasil.Services.Storage
{
    // Keeps uploads in one folder on disk; Program.cs serves that folder at /uploads.
    // Locally it's wwwroot/uploads. On a server it must be a folder that survives deploys
    // (a Railway volume, or /home on Azure App Service), set with Storage__UploadsPath.
    public class LocalFileStorage : IFileStorage
    {
        public const string UrlPrefix = "/uploads/";

        private readonly string _folder;

        public LocalFileStorage(string folder)
        {
            _folder = Path.GetFullPath(folder);
            Directory.CreateDirectory(_folder);
        }

        public async Task<string> SaveAsync(Stream content, string extension)
        {
            // a random name: never the user's file name (it could contain paths or odd characters)
            var fileName = $"{Guid.NewGuid():N}{extension}";

            await using (var file = new FileStream(Path.Combine(_folder, fileName), FileMode.CreateNew))
            {
                await content.CopyToAsync(file);
            }

            return UrlPrefix + fileName;
        }

        public void Delete(string? url)
        {
            if (string.IsNullOrEmpty(url) || !url.StartsWith(UrlPrefix))
                return;

            // only the file name is used, and the result must still be inside the uploads folder,
            // so a URL like "/uploads/../appsettings.json" can never delete anything else
            var file = Path.GetFullPath(Path.Combine(_folder, Path.GetFileName(url)));

            if (file.StartsWith(_folder + Path.DirectorySeparatorChar) && File.Exists(file))
                File.Delete(file);
        }
    }
}
