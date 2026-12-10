using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Processing;

namespace LibrarieOnline.Services
{
    public class BookCoverService
    {
        private readonly IWebHostEnvironment _environment;

        private const long MaxFileSize = 10 * 1024 * 1024;

        private const int CoverWidth = 600;
        private const int CoverHeight = 900;

        private const int MaxImageDimension = 8000;
        private const long MaxImagePixels = 25000000;

        public BookCoverService(
            IWebHostEnvironment environment)
        {
            _environment = environment;
        }

        // Verificam si salvam coperta cartii.
        public async Task<string> SaveCoverAsync(
            IFormFile coverFile)
        {
            if (coverFile == null || coverFile.Length == 0)
            {
                throw new InvalidOperationException(
                    "Selectează o imagine pentru copertă.");
            }

            if (coverFile.Length > MaxFileSize)
            {
                throw new InvalidOperationException(
                    "Imaginea nu poate depăși 10 MB.");
            }

            using var stream = new MemoryStream();

            await coverFile.CopyToAsync(stream);

            stream.Position = 0;

            try
            {
                // Verificam formatul real al imaginii.
                IImageFormat format =
                    await Image.DetectFormatAsync(stream);

                string formatName =
                    format.Name.ToUpperInvariant();

                if (formatName != "PNG" &&
                    formatName != "JPEG" &&
                    formatName != "WEBP")
                {
                    throw new InvalidOperationException(
                        "Sunt acceptate doar imagini PNG, JPG, JPEG și WEBP.");
                }

                stream.Position = 0;

                // Verificam dimensiunile inainte de decodare.
                var imageInfo =
                    await Image.IdentifyAsync(stream);

                if (imageInfo.Width > MaxImageDimension ||
                    imageInfo.Height > MaxImageDimension ||
                    (long)imageInfo.Width * imageInfo.Height >
                    MaxImagePixels)
                {
                    throw new InvalidOperationException(
                        "Rezoluția imaginii este prea mare.");
                }

                stream.Position = 0;

                var decoderOptions = new DecoderOptions
                {
                    MaxFrames = 1,
                    SkipMetadata = true
                };

                using var image =
                    await Image.LoadAsync(
                        decoderOptions,
                        stream);

                // Redimensionam coperta la 600 x 900 pixeli.
                image.Mutate(x => x.Resize(
                    new ResizeOptions
                    {
                        Size = new Size(
                            CoverWidth,
                            CoverHeight),

                        Mode = ResizeMode.Crop,

                        Position = AnchorPositionMode.Center
                    }));

                // Cream folderul pentru copertele incarcate.
                string uploadsFolder = Path.Combine(
                    _environment.WebRootPath,
                    "images",
                    "books",
                    "uploads");

                Directory.CreateDirectory(uploadsFolder);

                // Generam un nume unic pentru imagine.
                string fileName =
                    Guid.NewGuid().ToString("N") + ".png";

                string filePath = Path.Combine(
                    uploadsFolder,
                    fileName);

                // Salvam imaginea in format PNG.
                await image.SaveAsPngAsync(filePath);

                // Returnam calea care va fi salvata in baza de date.
                return "/images/books/uploads/" + fileName;
            }
            catch (UnknownImageFormatException)
            {
                throw new InvalidOperationException(
                    "Fișierul selectat nu este o imagine validă.");
            }
            catch (InvalidImageContentException)
            {
                throw new InvalidOperationException(
                    "Imaginea selectată este deteriorată sau invalidă.");
            }
        }
    }
}