using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.Extensions.Configuration;

namespace TrenboloneAPI.Services
{
    public class CloudinaryService : ICloudinaryService
    {
        private const long MaxImageBytes = 5 * 1024 * 1024;
        private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            "image/jpeg",
            "image/png",
            "image/webp"
        };

        private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg",
            ".jpeg",
            ".png",
            ".webp"
        };

        private readonly Cloudinary _cloudinary;

        public CloudinaryService(IConfiguration config)
        {
            var account = new Account(
                config["Cloudinary:CloudName"],
                config["Cloudinary:ApiKey"],
                config["Cloudinary:ApiSecret"]
            );
            _cloudinary = new Cloudinary(account);
        }

        public async Task<string> UploadImageAsync(IFormFile file, string folder)
        {
            ValidateImage(file);
            using var stream = file.OpenReadStream();

            var uploadParams = new ImageUploadParams
            {
                File           = new FileDescription(file.FileName, stream),
                Folder         = folder,
                Transformation = new Transformation().Quality("auto").FetchFormat("auto")
            };

            var result = await _cloudinary.UploadAsync(uploadParams);

            if (result.Error is not null)
                throw new Exception($"Cloudinary upload failed: {result.Error.Message}");

            return result.SecureUrl.ToString();
        }

        private static void ValidateImage(IFormFile file)
        {
            if (file.Length <= 0)
                throw new ArgumentException("Image file is empty.");

            if (file.Length > MaxImageBytes)
                throw new ArgumentException("Image file must be 5MB or smaller.");

            if (!AllowedContentTypes.Contains(file.ContentType))
                throw new ArgumentException("Image content type is not allowed.");

            var extension = Path.GetExtension(file.FileName);
            if (!AllowedExtensions.Contains(extension))
                throw new ArgumentException("Image extension is not allowed.");
        }

        public async Task DeleteImageAsync(string imageUrl)
        {
            if (string.IsNullOrWhiteSpace(imageUrl)) return;

            // URL izgleda ovako: https://res.cloudinary.com/cloud/image/upload/v123/folder/filename.jpg
            var uri        = new Uri(imageUrl);
            var segments   = uri.AbsolutePath.Split('/');
            var uploadIndex = Array.IndexOf(segments, "upload");

            if (uploadIndex < 0) return;

            var publicIdWithExtension = string.Join("/", segments[(uploadIndex + 2)..]);
            var publicId = Path.ChangeExtension(publicIdWithExtension, null);

            var deleteParams = new DeletionParams(publicId);
            await _cloudinary.DestroyAsync(deleteParams);
        }
    }
}
