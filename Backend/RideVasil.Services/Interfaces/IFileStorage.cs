namespace RideVasil.Services.Interfaces
{
    // Where uploaded files (profile pictures) are kept. LocalFileStorage writes them to a folder on
    // disk (Storage:UploadsPath); a cloud storage (e.g. Cloudinary) could implement this later.
    public interface IFileStorage
    {
        // saves the file and returns the public URL to store, e.g. "/uploads/3f2a....jpg"
        Task<string> SaveAsync(Stream content, string extension);

        // removes a file saved earlier; ignores empty or foreign URLs
        void Delete(string? url);
    }
}
