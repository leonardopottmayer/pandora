namespace Pottmayer.Pandora.Shared.Domain.Images;

/// <summary>The size of an image, as the image itself says it, once its orientation is applied.</summary>
public sealed record ImageSize(int Width, int Height);

/// <summary>A scaled-down copy of an image, encoded and ready to store.</summary>
public sealed record EncodedImage(byte[] Content, string ContentType, int Width, int Height);

/// <summary>
/// Reads and resizes uploaded images, for every module that takes them (Notes, Whiteboards). Both calls
/// answer <c>null</c> for bytes that are not an image the processor can decode, so the caller decides:
/// Notes keeps such a file as a plain file, Whiteboards refuses it.
/// </summary>
public interface IImageProcessor
{
    ImageSize? Inspect(byte[] content);

    /// <summary>The image fit within <paramref name="maxSide"/> on its longer side, rotated upright.</summary>
    EncodedImage? Thumbnail(byte[] content, int maxSide);

    /// <summary>
    /// The part of the image inside the rectangle (pixels, clamped to the image), as PNG; null when nothing of it is
    /// inside.
    /// </summary>
    EncodedImage? Crop(byte[] content, int x, int y, int width, int height);
}
