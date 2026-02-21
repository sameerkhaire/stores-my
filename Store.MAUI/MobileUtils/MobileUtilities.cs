using MetadataExtractor;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Store.MAUI.Utility
{
    public class MobileUtilities
    {
        /// <summary>
        /// Rotates an image according to its EXIF orientation metadata and re-encodes it
        /// in the correct format (JPEG or PNG), preserving the intended orientation.
        /// </summary>
        /// <param name="imageBytes">
        /// The raw byte array of the image to process. Must be a valid JPEG or PNG image.
        /// </param>
        /// <param name="contentType">
        /// The MIME type of the image (e.g., "image/jpeg", "image/png") to determine output format.
        /// </param>
        /// <returns>
        /// A byte array of the image with corrected orientation and encoded in the requested format.
        /// If the image is already correctly oriented or cannot be decoded, returns the original <paramref name="imageBytes"/>.
        /// </returns>
        public static byte[] FixOrientation(byte[] imageBytes, string contentType)
        {
            // Read EXIF orientation
            using var ms = new MemoryStream(imageBytes);
            var directories = ImageMetadataReader.ReadMetadata(ms);
            var orientation = directories
                .OfType<MetadataExtractor.Formats.Exif.ExifIfd0Directory>()
                .FirstOrDefault()?
                .GetDescription(MetadataExtractor.Formats.Exif.ExifDirectoryBase.TagOrientation);

            ms.Position = 0; // Reset stream for SkiaSharp

            using var skiaStream = new SKManagedStream(ms);
            using var original = SKBitmap.Decode(skiaStream);

            if (original == null)
                return imageBytes; // fallback
            SKBitmap rotated = null;
            switch (orientation)
            {
                case string s when s != null && s.Contains("90"):
                    rotated = new SKBitmap(original.Height, original.Width);
                    using (var canvas = new SKCanvas(rotated))
                    {
                        canvas.Translate(rotated.Width, 0);
                        canvas.RotateDegrees(90);
                        canvas.DrawBitmap(original, 0, 0);
                    }
                    break;
                case string s when s != null && s.Contains("180"):
                    rotated = new SKBitmap(original.Width, original.Height);
                    using (var canvas = new SKCanvas(rotated))
                    {
                        canvas.Translate(rotated.Width, rotated.Height);
                        canvas.RotateDegrees(180);
                        canvas.DrawBitmap(original, 0, 0);
                    }
                    break;
                case string s when s != null && s.Contains("270"):
                    rotated = new SKBitmap(original.Height, original.Width);
                    using (var canvas = new SKCanvas(rotated))
                    {
                        canvas.Translate(0, rotated.Height);
                        canvas.RotateDegrees(270);
                        canvas.DrawBitmap(original, 0, 0);
                    }
                    break;
                default:
                    return imageBytes; // Already correct
            }

            using var outStream = new MemoryStream();
            if (contentType == "image/png")
                rotated.Encode(outStream, SKEncodedImageFormat.Png, 100);
            else
                rotated.Encode(outStream, SKEncodedImageFormat.Jpeg, 90);
            return outStream.ToArray();
        }
    }
}
