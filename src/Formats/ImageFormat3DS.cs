using BCnEncoder.Encoder;
using FontLibrary.Textures;
using ImageLibrary.Formats;
using ImageLibrary.Formats.Encoders;
using ImageLibrary.Formats.Encoders.Ctr;
using ImageLibrary.Helpers;
using ImageLibrary.Interfaces;
using ImageLibrary.PlatformSwizzle.Algorithms.Ctr;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.ColorSpaces;
using SixLabors.ImageSharp.PixelFormats;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace ImageLibrary
{
    /// <summary>
    /// Represents an image format that can encode and decode 3DS image data.
    /// </summary>
    public class ImageFormat3DS : IImageFormat
    {
        /// <summary>
        /// The 3DS pica texture format to decode/encode data.
        /// </summary>
        public PICATextureFormat Format { get; set; }

        /// <summary>
        /// How the image is stored. Without a transformation the image is the stored rows in order, the first one at the top; with
        /// <see cref="PICASwizzleTransformation.FlipY"/> it is upside down. <see cref="PICASwizzleTransformation.Rotate90"/> and
        /// <see cref="PICASwizzleTransformation.Transposed"/> are combined with FlipY: the stored image has the width and height
        /// swapped and is the image turned a quarter or mirrored on its diagonal.
        /// </summary>
        public PICASwizzleTransformation SwizzleTransformation { get; set; }

        /// <summary>
        /// The raw texture encoder/decoder
        /// </summary>
        private ImageEncoder _encoder;

        public ImageFormat3DS(PICATextureFormat format)
        {
            Format = format;
            _encoder = Encoders[format];
        }

        public override string ToString() => Format.ToString();

        /// <summary>
        /// Decodes the raw data to rgba8 byte[]
        /// </summary>
        /// <param name="data"></param>
        /// <param name="width"></param>
        /// <param name="height"></param>
        /// <returns></returns>
        public DecoderOutput Decode(byte[] data, uint width, uint height)
        {
            // Target width/height from transform swizzle
            var (storedWidth, storedHeight) = GetTransformedSize((int)width, (int)height);
            var (textureWidth, textureHeight) = (GetPaddedSize(storedWidth), GetPaddedSize(storedHeight));

            if (data.Length < TextureConverter3DS.CalculateLength(textureWidth, textureHeight, this.Format))
                (textureWidth, textureHeight) = (storedWidth, storedHeight);

            var texture = TextureConverter3DS.DecodeBuffer(data, textureWidth, textureHeight, this.Format);
            var stored = Crop(texture, textureWidth, textureHeight, storedWidth, storedHeight);
            return new DecoderOutput()
            {
                Data = TransformToImage(stored, storedWidth, storedHeight),
                Width = width,
                Height = height
            };
        }

        public static int GetPaddedSize(int size)
        {
            int padded = 8;
            while (padded < size)
                padded <<= 1;
            return padded;
        }

        static byte[] Crop(byte[] texture, int textureWidth, int textureHeight, int width, int height)
        {
            if (width == textureWidth && height == textureHeight)
                return texture;
            var output = new byte[width * height * 4];
            for (int y = 0; y < height; y++)
                Buffer.BlockCopy(texture, ((textureHeight - height + y) * textureWidth) * 4, output, y * width * 4, width * 4);
            return output;
        }

        static byte[] Pad(byte[] image, int width, int height, int textureWidth, int textureHeight)
        {
            if (width == textureWidth && height == textureHeight)
                return image;
            var output = new byte[textureWidth * textureHeight * 4];
            for (int y = 0; y < height; y++)
                Buffer.BlockCopy(image, y * width * 4, output, ((textureHeight - height + y) * textureWidth) * 4, width * 4);
            return output;
        }

        byte[] TransformToImage(byte[] stored, int storedWidth, int storedHeight)
        {
            int width = storedWidth, height = storedHeight;
            if (IsSwapped)
            {
                stored = RotateClockwise(stored, storedWidth, storedHeight);
                (width, height) = (storedHeight, storedWidth);
            }
            return IsUpsideDown ? FlipImage(stored, width, height) : stored;
        }

        byte[] ImageToTransformed(byte[] image, int width, int height)
        {
            if (IsUpsideDown)
                image = FlipImage(image, width, height);
            return IsSwapped ? RotateCounterClockwise(image, width, height) : image;
        }

        bool IsSwapped => HasTransform(PICASwizzleTransformation.Rotate90) || 
            HasTransform(PICASwizzleTransformation.Transposed);
        bool IsUpsideDown => HasTransform(PICASwizzleTransformation.FlipY)
            == HasTransform(PICASwizzleTransformation.Rotate90);

        bool HasTransform(PICASwizzleTransformation transform) => (SwizzleTransformation & transform) != 0;

        (int Width, int Height) GetTransformedSize(int width, int height) 
            => IsSwapped ? (height, width) : (width, height);

        static byte[] RotateCounterClockwise(byte[] data, int width, int height)
        {
            var output = new byte[data.Length];
            for (int y = 0; y < width; y++)
                for (int x = 0; x < height; x++)
                    Buffer.BlockCopy(data, ((width - 1 - y) + x * width) * 4, output, (x + y * height) * 4, 4);
            return output;
        }

        static byte[] RotateClockwise(byte[] data, int width, int height)
        {
            var output = new byte[data.Length];
            for (int y = 0; y < width; y++)
                for (int x = 0; x < height; x++)
                    Buffer.BlockCopy(data, (y + (height - 1 - x) * width) * 4, output, (x + y * height) * 4, 4);
            return output;
        }

        static byte[] FlipImage(byte[] data, int width, int height)
        {
            byte[] Output = new byte[data.Length];

            var Stride = width * 4;
            for (int Y = 0; Y < height; Y++)
            {
                int IOffs = Stride * Y;
                int OOffs = Stride * (height - 1 - Y);

                for (int X = 0; X < width; X++)
                {
                    Output[OOffs + 0] = data[IOffs + 0];
                    Output[OOffs + 1] = data[IOffs + 1];
                    Output[OOffs + 2] = data[IOffs + 2];
                    Output[OOffs + 3] = data[IOffs + 3];

                    IOffs += 4;
                    OOffs += 4;
                }
            }
            return Output;
        }

        /// <summary>
        /// Encodes the raw data to rgba8 byte[]
        /// </summary>
        /// <param name="data"></param>
        /// <param name="width"></param>
        /// <param name="height"></param>
        /// <returns></returns>
        public byte[] Encode(byte[] data, uint width, uint height)
        {
            var (storedWidth, storedHeight) = GetTransformedSize((int)width, (int)height);
            // the 3DS needs textures a power of two in size
            var (textureWidth, textureHeight) = (GetPaddedSize(storedWidth), GetPaddedSize(storedHeight));
            var stored = ImageToTransformed(data, (int)width, (int)height);
            var texture = Pad(stored, storedWidth, storedHeight, textureWidth, textureHeight);

            texture = FlipImage(texture, textureWidth, textureHeight);
            return TextureConverter3DS.Encode(Image.LoadPixelData<Rgba32>(texture, textureWidth, textureHeight), this.Format);
        }

        /// <summary>
        /// Gets total bits per pixel.
        /// </summary>
        /// <returns></returns>
        public uint GetBitsPerPixel() => _encoder.BitsPerPixel;

        /// <summary>
        /// Gets total bytes per pixel.
        /// </summary>
        /// <returns></returns>
        public uint GetBytesPerPixel() => _encoder.BytesPerPixel;

        /// <summary>
        /// Gets the DXGI format used for DDS exporting.
        /// If RGBA8, the format will be decoded to match.
        /// </summary>
        /// <returns></returns>
        public DdsFile.DXGI_FORMAT GetDDSFormat()
        {
            return DdsFile.DXGI_FORMAT.DXGI_FORMAT_R8G8B8A8_UNORM;
        }

        /// <summary>
        /// Calculates the total possible mip count of the current width, height and format.
        /// ETC1 type is limited to 16 pixels on width/height due to tiling and will use less mips.
        /// </summary>
        /// <param name="width"></param>
        /// <param name="height"></param>
        /// <returns></returns>
        public uint CalculateMipCount(uint width, uint height)
        {
            int MipmapNum = 0;
            int num = Math.Max((int)width, (int)height);

            uint Pow2RoundDown(uint Value)
            {
                return IsPow2(Value) ? Value : Pow2RoundUp(Value) >> 1;
            }

            bool IsPow2(uint Value)
            {
                return Value != 0 && (Value & (Value - 1)) == 0;
            }

            uint Pow2RoundUp(uint Value)
            {
                Value--;

                Value |= (Value >> 1);
                Value |= (Value >> 2);
                Value |= (Value >> 4);
                Value |= (Value >> 8);
                Value |= (Value >> 16);

                return ++Value;
            }

            while (true)
            {
                num >>= 1;

                width = width / 2;
                height = height / 2;

                width = Pow2RoundDown(width);
                height = Pow2RoundDown(height);

                if (Format == PICATextureFormat.ETC1)
                {
                    if (width < 16 || height < 16)
                        break;
                }
                else if (width < 8 || height < 8)
                    break;

                if (num > 0)
                    ++MipmapNum;
                else
                    break;
            }
            return (uint)MipmapNum;
        }

        public static uint Pow2RoundUp(uint Value)
        {
            Value--;

            Value |= (Value >> 1);
            Value |= (Value >> 2);
            Value |= (Value >> 4);
            Value |= (Value >> 8);
            Value |= (Value >> 16);

            return ++Value;
        }

        public static uint Pow2RoundDown(uint Value)
        {
            return IsPow2(Value) ? Value : Pow2RoundUp(Value) >> 1;
        }

        public static bool IsPow2(uint Value)
        {
            return Value != 0 && (Value & (Value - 1)) == 0;
        }

        public int CalculateSize(uint Width, uint Height)
        {
            return TextureConverter3DS.CalculateLength(GetPaddedSize((int)Width), GetPaddedSize((int)Height), this.Format);
        }

        public static IEnumerable<PICATextureFormat> GetFormatList()
            => Encoders.Keys;

        /// <summary>
        /// The raw image encoder
        /// </summary>
        /// <returns></returns>
        public ImageEncoder GetEncoder() => _encoder;

        static Dictionary<PICATextureFormat, ImageEncoder> Encoders = new Dictionary<PICATextureFormat, ImageEncoder>()
        {
            { PICATextureFormat.RGBA8, new Rgba(EncoderType.Unorm, 8, 8, 8, 8) },
            { PICATextureFormat.RGB8, new Rgba(EncoderType.Unorm, 8, 8, 8) },
            { PICATextureFormat.RGB565, new Rgba(EncoderType.Unorm, 5, 6, 5) },
            { PICATextureFormat.RGBA5551, new Rgba(EncoderType.Unorm, 5, 5, 5, 1) },
            { PICATextureFormat.RGBA4, new Rgba(EncoderType.Unorm, 4, 4, 4, 4) },
            { PICATextureFormat.A8, new ImageLibrary.Formats.Encoders.A8() },
            { PICATextureFormat.A4, new A4() },
            { PICATextureFormat.L8, new  ImageLibrary.Formats.Encoders.L8() },
            { PICATextureFormat.L4, new L4() },
            { PICATextureFormat.LA8, new LA8() },
            { PICATextureFormat.LA4, new LA4() },
            { PICATextureFormat.HiLo8, new Rgba(EncoderType.Unorm, 8, 8) },
            { PICATextureFormat.ETC1, new Etc1(false) },
            { PICATextureFormat.ETC1A4, new Etc1(true) },
        };
    }

    public enum PICATextureFormat : ushort
    {
        RGBA8,
        RGB8,
        RGBA5551,
        RGB565,
        RGBA4,
        LA8,
        HiLo8,
        L8,
        A8,
        LA4,
        L4,
        A4,
        ETC1,
        ETC1A4,
    }
}

