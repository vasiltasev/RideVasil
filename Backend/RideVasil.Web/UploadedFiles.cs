namespace RideVasil.Web
{
    // Helpers for files users uploaded to wwwroot/uploads
    public static class UploadedFiles
    {
        // deletes an old profile picture (only files inside wwwroot/uploads)
        public static void DeleteProfilePicture(IWebHostEnvironment environment, string? url)
        {
            if (string.IsNullOrEmpty(url) || !url.StartsWith("/uploads/"))
                return;

            var webRoot = environment.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var uploads = Path.GetFullPath(Path.Combine(webRoot, "uploads"));
            var file = Path.GetFullPath(Path.Combine(uploads, Path.GetFileName(url)));

            if (file.StartsWith(uploads + Path.DirectorySeparatorChar) && File.Exists(file))
                File.Delete(file);
        }
    }
}
