using System.Text.RegularExpressions;
using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using RideVasil.Services.Interfaces;

namespace RideVasil.Services.Storage
{
    // Keeps uploads (profile pictures) in an Azure Blob Storage container, used in production
    // (Storage:Provider = AzureBlob). The container stays private: the app serves each picture at
    // the same address as locally, /uploads/<name>, by reading it from the container (Program.cs).
    // Locally, LocalFileStorage keeps using a folder on disk.
    public partial class BlobFileStorage : IFileStorage
    {
        public const string UrlPrefix = LocalFileStorage.UrlPrefix;

        private readonly BlobContainerClient _container;

        public BlobFileStorage(BlobContainerClient container)
        {
            _container = container;
        }

        // creates the container on first start if it doesn't exist yet (private, no public access)
        public async Task EnsureContainerAsync() =>
            await _container.CreateIfNotExistsAsync(PublicAccessType.None);

        public async Task<string> SaveAsync(Stream content, string extension)
        {
            // a random name: never the user's file name
            var fileName = $"{Guid.NewGuid():N}{extension}";

            await _container.GetBlobClient(fileName).UploadAsync(content, new BlobUploadOptions
            {
                HttpHeaders = new BlobHttpHeaders { ContentType = ContentTypeFor(extension) },
                Conditions = new BlobRequestConditions { IfNoneMatch = ETag.All }   // never overwrite
            });

            return UrlPrefix + fileName;
        }

        public void Delete(string? url)
        {
            var fileName = FileNameFrom(url);
            if (fileName != null)
                _container.GetBlobClient(fileName).DeleteIfExists();
        }

        // the picture and its type, or null if there is no such picture
        public async Task<(Stream Content, string ContentType)?> OpenAsync(string fileName)
        {
            if (!IsValidFileName(fileName))
                return null;

            try
            {
                var download = await _container.GetBlobClient(fileName).DownloadStreamingAsync();
                return (download.Value.Content, download.Value.Details.ContentType ?? ContentTypeFor(Path.GetExtension(fileName)));
            }
            catch (RequestFailedException ex) when (ex.Status == 404)
            {
                return null;
            }
        }

        // "/uploads/<name>" -> "<name>", but only for names this class creates (32 hex characters and
        // an image extension), so a URL like "/uploads/../secret" can never reach another blob
        public static string? FileNameFrom(string? url)
        {
            if (string.IsNullOrEmpty(url) || !url.StartsWith(UrlPrefix))
                return null;

            var fileName = url[UrlPrefix.Length..];
            return IsValidFileName(fileName) ? fileName : null;
        }

        public static bool IsValidFileName(string? fileName) =>
            fileName != null && FileNamePattern().IsMatch(fileName);

        private static string ContentTypeFor(string extension) => extension.ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "application/octet-stream"
        };

        [GeneratedRegex("^[0-9a-f]{32}\\.(jpg|png|webp)$")]
        private static partial Regex FileNamePattern();
    }
}
