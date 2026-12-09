using ImageLibrary.Formats.Encoders;
using ImageLibrary.Interfaces;
using System;

namespace ImageLibrary.WiiU
{
    public enum GX2FormatType
    {
        R8 = 0x01,
        R4G4 = 0x02,
        R16 = 0x05,
        R16Float = 0x06,
        R8G8 = 0x07,
        R5G6B5 = 0x08,
        R5G5B5A1 = 0x0A,
        R4G4B4A4 = 0x0B,
        A1B5G5R5 = 0x0C,
        R32 = 0x0D,
        R32Float = 0x0E,
        R16G16 = 0x0F,
        R16G16Float = 0x10,
        D24S8 = 0x11,
        R11G11B10Float = 0x16,
        R10G10B10A2 = 0x19,
        R8G8B8A8 = 0x1A,
        A2B10G10R10 = 0x1B,
        D32FloatS8X24 = 0x1C,
        R32G32 = 0x1D,
        R32G32Float = 0x1E,
        R16G16B16A16 = 0x1F,
        R16G16B16A16Float = 0x20,
        R32G32B32A32 = 0x22,
        R32G32B32A32Float = 0x23,
        BC1 = 0x31,
        BC2 = 0x32,
        BC3 = 0x33,
        BC4 = 0x34,
        BC5 = 0x35,
        NV12 = 0x81,
    }

    public enum GX2PixelType
    {
        Unorm = 0x000,
        Uint = 0x100,
        Snorm = 0x200,
        Sint = 0x300,
        Srgb = 0x400,
        Float = 0x800,
    }

    public static class GX2FormatUtil
    {
        public static GX2.GX2SurfaceFormat Create(GX2FormatType type, GX2PixelType pixelType = GX2PixelType.Unorm)
            => (GX2.GX2SurfaceFormat)((int)type | (int)pixelType);

        public static GX2FormatType GetFormatType(GX2.GX2SurfaceFormat format) => (GX2FormatType)((int)format & 0xFF);

        public static GX2PixelType GetPixelType(GX2.GX2SurfaceFormat format) => (GX2PixelType)((int)format & 0xF00);

        public static GX2PixelType GetPixelType(EncoderType type) => type switch
        {
            EncoderType.Uint => GX2PixelType.Uint,
            EncoderType.Snorm => GX2PixelType.Snorm,
            EncoderType.Int => GX2PixelType.Sint,
            EncoderType.Srgb => GX2PixelType.Srgb,
            _ => GX2PixelType.Unorm,
        };

        public static GX2.GX2SurfaceFormat FromEncoder(ImageEncoder encoder) => encoder switch
        {
            Bcn bcn => bcn.Format switch
            {
                BcnFormats.BC1 => Create(GX2FormatType.BC1, GetPixelType(bcn.EncoderType)),
                BcnFormats.BC2 => Create(GX2FormatType.BC2, GetPixelType(bcn.EncoderType)),
                BcnFormats.BC3 => Create(GX2FormatType.BC3, GetPixelType(bcn.EncoderType)),
                BcnFormats.BC4 => Create(GX2FormatType.BC4, GX2PixelType.Unorm),
                BcnFormats.BC4S => Create(GX2FormatType.BC4, GX2PixelType.Snorm),
                BcnFormats.BC5 => Create(GX2FormatType.BC5, GX2PixelType.Unorm),
                BcnFormats.BC5S => Create(GX2FormatType.BC5, GX2PixelType.Snorm),
                _ => throw new Exception($"Unsupported format {encoder}"),
            },
            Rgba rgba => FromRgba(rgba),
            Rgba16F f16 => f16.Channels switch
            {
                ChannelLayout.R => Create(GX2FormatType.R16Float, GX2PixelType.Float),
                ChannelLayout.RG => Create(GX2FormatType.R16G16Float, GX2PixelType.Float),
                ChannelLayout.RGBA => Create(GX2FormatType.R16G16B16A16Float, GX2PixelType.Float),
                _ => throw new Exception($"Unsupported format {encoder}"),
            },
            Rgba32F f32 => f32.Channels switch
            {
                ChannelLayout.R => Create(GX2FormatType.R32Float, GX2PixelType.Float),
                ChannelLayout.RG => Create(GX2FormatType.R32G32Float, GX2PixelType.Float),
                ChannelLayout.RGBA => Create(GX2FormatType.R32G32B32A32Float, GX2PixelType.Float),
                _ => throw new Exception($"Unsupported format {encoder}"),
            },
            R11G11B10 => Create(GX2FormatType.R11G11B10Float, GX2PixelType.Float),
            R10B10G10A2 => Create(GX2FormatType.R10G10B10A2, GX2PixelType.Unorm),
            LA8 => Create(GX2FormatType.R8G8, GX2PixelType.Unorm),
            L8 => Create(GX2FormatType.R8, GX2PixelType.Unorm),
            L4 => Create(GX2FormatType.R4G4, GX2PixelType.Unorm),
            _ => throw new Exception($"Unsupported format {encoder}"),
        };

        static GX2.GX2SurfaceFormat FromRgba(Rgba rgba)
        {
            var pixelType = GetPixelType(rgba.EncoderType);
            bool isFloat = rgba.R == 32 && pixelType is GX2PixelType.Unorm or GX2PixelType.Snorm;

            return (rgba.R, rgba.G, rgba.B, rgba.A) switch
            {
                (8, 0, 0, 0) => Create(GX2FormatType.R8, pixelType),
                (4, 0, 0, 0) or (4, 4, 0, 0) => Create(GX2FormatType.R4G4),
                (16, 0, 0, 0) => Create(GX2FormatType.R16, pixelType),
                (8, 8, 0, 0) => Create(GX2FormatType.R8G8, pixelType),
                (5, 6, 5, 0) => Create(GX2FormatType.R5G6B5),
                (5, 5, 5, 1) => Create(rgba.ChannelOrder == "BGRA" ? GX2FormatType.A1B5G5R5 : GX2FormatType.R5G5B5A1),
                (4, 4, 4, 4) => Create(GX2FormatType.R4G4B4A4),
                (1, 5, 5, 5) => Create(GX2FormatType.A1B5G5R5),
                (16, 16, 0, 0) => Create(GX2FormatType.R16G16, pixelType),
                (24, 8, 0, 0) => Create(GX2FormatType.D24S8),
                (11, 11, 10, 0) => Create(GX2FormatType.R11G11B10Float, GX2PixelType.Float),
                (10, 10, 10, 2) => Create(GX2FormatType.R10G10B10A2, pixelType),
                (8, 8, 8, 8) => Create(GX2FormatType.R8G8B8A8, pixelType),
                (32, 8, 24, 0) => Create(GX2FormatType.D32FloatS8X24, GX2PixelType.Float),
                (16, 16, 16, 16) => Create(GX2FormatType.R16G16B16A16, pixelType),
                (32, 0, 0, 0) => isFloat ? Create(GX2FormatType.R32Float, GX2PixelType.Float) : Create(GX2FormatType.R32, pixelType),
                (32, 32, 0, 0) => isFloat ? Create(GX2FormatType.R32G32Float, GX2PixelType.Float) : Create(GX2FormatType.R32G32, pixelType),
                (32, 32, 32, 32) => isFloat ? Create(GX2FormatType.R32G32B32A32Float, GX2PixelType.Float) : Create(GX2FormatType.R32G32B32A32, pixelType),
                _ => throw new Exception($"Unsupported format {rgba}"),
            };
        }
    }
}
