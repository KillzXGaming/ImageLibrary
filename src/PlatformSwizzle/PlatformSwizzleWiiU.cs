using ImageLibrary.Formats.Encoders;
using ImageLibrary.Interfaces;
using ImageLibrary.WiiU;
using Microsoft.VisualBasic;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static ImageLibrary.Formats.Encoders.ImageDds;

namespace ImageLibrary.PlatformSwizzle
{
    /// <summary>
    /// A swizzle platform base for the Wii U GX2 format.
    /// </summary>
    public class PlatformSwizzleWiiU : PlatformSwizzleBase
    {
        public GX2.GX2AAMode AAMode { get; set; }
        public GX2.GX2TileMode TileMode { get; set; }
        public GX2.GX2RResourceFlags ResourceFlags { get; set; }
        public GX2.GX2SurfaceDimension SurfaceDimension { get; set; } = GX2.GX2SurfaceDimension.DIM_2D;
        public GX2.GX2SurfaceUse SurfaceUse { get; set; }
        public GX2.GX2SurfaceFormat GX2Format { get; set; }
        public uint Pitch { get; set; }
        public uint Alignment { get; set; }
        public uint SwizzleValue { get; set; }
        public uint[] Regs { get; set; } = new uint[4];
        public uint[]? MipOffsets { get; set; }
        public byte[]? MipData { get; set; }

        public PlatformSwizzleWiiU(ImageEncoder imageFormat)
        {
            UpdateFormat(imageFormat);
        }
        public PlatformSwizzleWiiU(GX2.GX2SurfaceFormat imageFormat)
        {
            GX2Format = imageFormat;
        }
        public PlatformSwizzleWiiU(IImageFormat imageFormat)
        {
            UpdateFormat(imageFormat);

            AAMode = GX2.GX2AAMode.GX2_AA_MODE_1X;
            TileMode = GX2.GX2TileMode.MODE_2D_TILED_THIN1;
            ResourceFlags = GX2.GX2RResourceFlags.GX2R_BIND_TEXTURE;
            SurfaceDimension = GX2.GX2SurfaceDimension.DIM_2D;
            SurfaceUse = GX2.GX2SurfaceUse.USE_TEXTURE;
            Alignment = 0;
            Pitch = 0;
        }

        public void UpdateFormat(ImageEncoder imageFormat)
        {
            GX2Format = GX2FormatUtil.FromEncoder(imageFormat);
        }

        public void UpdateFormat(IImageFormat imageFormat)
        {
            var format = ((ImageFormat)imageFormat).GetTextureFormat();

            GX2Format = GX2FormatList.FirstOrDefault(x => x.Value == format).Key;
            // Swap some bgra
            if (format == TextureFormat.BGRA4_UNORM) GX2Format = GX2.GX2SurfaceFormat.TC_R4_G4_B4_A4_UNORM;
            if (format == TextureFormat.BGRA8_UNORM) GX2Format = GX2.GX2SurfaceFormat.TCS_R8_G8_B8_A8_UNORM;

            if (GX2Format == 0)
                throw new Exception($"Failed to find GX2Format for encoder {imageFormat}");
        }

        public override byte[] Deswizzle(GenericTextureBase texture, int arrayLevel, int mipLevel)
        {
            if (GetSliceCount(texture) > 1)
                return DeswizzleSlice(texture, arrayLevel, mipLevel);

            uint bpp = texture.ImageFormat.GetBytesPerPixel();

            GX2.GX2Surface surf = new GX2.GX2Surface();
            surf.bpp = bpp;
            surf.height = texture.Height;
            surf.width = texture.Width;
            surf.depth = texture.Depth;
            surf.alignment = Alignment;
            surf.aa = (uint)AAMode;
            surf.dim = (uint)SurfaceDimension;
            surf.format = (uint)GX2Format;
            surf.use = (uint)SurfaceUse;
            surf.pitch = Pitch;
            surf.data = texture.Data.ToArray();
            surf.mipData = MipData != null ? MipData : texture.Data.ToArray();
            surf.mipOffset = MipOffsets != null ? MipOffsets : new uint[0];
            surf.numMips = texture.MipCount;
            surf.numArray = texture.ArrayCount;
            surf.tileMode = (uint)TileMode;
            surf.swizzle = SwizzleValue;

            return GX2.Decode(surf, arrayLevel, mipLevel);
        }

        public GX2.GX2Surface ToGx2(GenericTextureBase texture)
        {
            uint bpp = texture.ImageFormat.GetBytesPerPixel();

            GX2.GX2Surface surf = new GX2.GX2Surface();
            surf.bpp = bpp;
            surf.height = texture.Height;
            surf.width = texture.Width;
            surf.depth = texture.Depth;
            surf.numArray = texture.ArrayCount;
            surf.alignment = Alignment;
            surf.aa = (uint)AAMode;
            surf.dim = (uint)SurfaceDimension;
            surf.format = (uint)GX2Format;
            surf.use = (uint)SurfaceUse;
            surf.pitch = Pitch;
            surf.data = texture.Data.ToArray();
            surf.mipData = MipData != null ? MipData : texture.Data.ToArray();
            surf.mipOffset = MipOffsets != null ? MipOffsets : new uint[0];
            surf.numMips = texture.MipCount;
            surf.numArray = texture.ArrayCount;
            surf.tileMode = (uint)TileMode;
            surf.swizzle = SwizzleValue;
            surf.compSel = new byte[] { 0, 1, 2, 3 };
            return surf;
        }

        // each surface as Deswizzle reads it (decoding all levels at once got images that are not a multiple of the tile size wrong)
        public override byte[] DeswizzleAllSurfaces(GenericTextureBase texture)
        {
            var surfaces = new List<byte[]>();
            for (int a = 0; a < texture.ArrayCount; a++)
                for (int m = 0; m < texture.MipCount; m++)
                    surfaces.Add(Deswizzle(texture, a, m));
            return surfaces.SelectMany(x => x).ToArray();
        }

        public override byte[] SwizzleSlices(GenericTextureBase texture, List<GenericTextureBase.ImportSlice> surfaces)
        {
            var levels = new List<byte[]>();
            for (int a = 0; a < texture.ArrayCount; a++)
                for (int m = 0; m < texture.MipCount; m++)
                    levels.Add(surfaces.FirstOrDefault(x => x.Array == a && x.Mip == m)?.Encoded ?? Deswizzle(texture, a, m));

            return SwizzleAllSurfaces(texture, levels.SelectMany(x => x).ToArray());
        }

        // Cubemaps and arrays
        static uint GetSliceCount(GenericTextureBase texture) => Math.Max(1, texture.ArrayCount) * Math.Max(1, texture.Depth);

        GX2.surfaceOut GetGx2LevelInfo(GenericTextureBase texture, int mipLevel)
            => GX2.getSurfaceInfo(GX2Format, texture.Width, texture.Height, GetSliceCount(texture),
                (uint)SurfaceDimension, (uint)TileMode, (uint)AAMode, mipLevel);

        uint CalcLinearSize(GenericTextureBase texture, int mipLevel)
            => texture.ImageFormat.GetSize(Math.Max(1, texture.Width >> mipLevel), Math.Max(1, texture.Height >> mipLevel));

        byte[] DeswizzleSlice(GenericTextureBase texture, int arrayLevel, int mipLevel)
        {
            var info = GetGx2LevelInfo(texture, mipLevel);
            byte[] level;
            if (mipLevel == 0)
                level = texture.Data.ToArray();
            else
            {
                var mipData = MipData ?? Array.Empty<byte>();
                int offset = mipLevel == 1 ? 0 : (int)(MipOffsets?[mipLevel - 1] ?? 0);
                level = new byte[info.surfSize];
                Array.Copy(mipData, offset, level, 0, Math.Max(0, Math.Min(level.Length, mipData.Length - offset)));
            }
            uint w = Math.Max(1, texture.Width >> mipLevel);
            uint h = Math.Max(1, texture.Height >> mipLevel);
            var linear = GX2.deswizzle(w, h, info.depth, info.height, (uint)GX2Format, (uint)AAMode, (uint)SurfaceUse,
                info.tileMode, SwizzleValue, info.pitch, info.bpp, (uint)arrayLevel, 0, level);
            return linear.AsSpan(0, (int)CalcLinearSize(texture, mipLevel)).ToArray();
        }

        byte[] SwizzleSlices(GenericTextureBase texture, byte[] imageData)
        {
            SwizzleValue = 0;
            if (TileMode == 0)
                TileMode = (GX2.GX2TileMode)GX2.getDefaultGX2TileMode((uint)SurfaceDimension, texture.Width, texture.Height,
                    GetSliceCount(texture), (uint)GX2Format, (uint)AAMode, 1);

            uint slices = GetSliceCount(texture);
            var levels = new List<byte[]>();
            for (int m = 0; m < texture.MipCount; m++)
            {
                // Mip surface level
                var info = GetGx2LevelInfo(texture, m);
                var level = new byte[info.surfSize];
                uint w = Math.Max(1, texture.Width >> m);
                uint h = Math.Max(1, texture.Height >> m);
                for (uint s = 0; s < slices; s++)
                {
                    // Slice per mip
                    long offset = 0;
                    for (int a = 0; a < s; a++)
                        for (int i = 0; i < texture.MipCount; i++)
                            offset += CalcLinearSize(texture, i);

                    for (int i = 0; i < m; i++)
                        offset += CalcLinearSize(texture, i);

                    var linear = new byte[level.Length];
                    Array.Copy(imageData, offset, linear, 0, Math.Min(CalcLinearSize(texture, m), imageData.Length - offset));
                    var swizzled = GX2.swizzle(w, h, info.depth, info.height, (uint)GX2Format, (uint)AAMode, 1,
                        info.tileMode, SwizzleValue, info.pitch, info.bpp, s, 0, linear);
                    for (int i = 0; i < level.Length; i++)
                        level[i] |= swizzled[i];
                }
                levels.Add(level);
                if (m == 0)
                {
                    Pitch = info.pitch;
                    Alignment = info.baseAlign;
                }
            }

            var mipData = new List<byte>();
            var mipOffsets = new List<uint>();
            for (int m = 1; m < levels.Count; m++)
            {
                uint align = Math.Max(1, GetGx2LevelInfo(texture, m).baseAlign);
                while (mipData.Count % align != 0)
                    mipData.Add(0);
                mipOffsets.Add(m == 1 ? (uint)levels[0].Length : (uint)mipData.Count);
                mipData.AddRange(levels[m]);
            }
            MipData = mipData.ToArray();
            MipOffsets = mipOffsets.ToArray();
            return levels[0];
        }

        public override byte[] SwizzleAllSurfaces(GenericTextureBase texture, byte[] imageData)
        {
            if (GetSliceCount(texture) > 1)
                return SwizzleSlices(texture, imageData);

            SwizzleValue = 0;
            //Swizzle and create surface
            var NewSurface = GX2.CreateGx2Texture(imageData, texture.Name,
                (uint)TileMode,
                (uint)AAMode,
                texture.Width,
                texture.Height,
                texture.ArrayCount * texture.Depth,
                (uint)GX2Format,
                SwizzleValue,
                (uint)SurfaceDimension,
                texture.MipCount);

            Pitch = NewSurface.pitch;
            Alignment = NewSurface.alignment;
            TileMode = (GX2.GX2TileMode)NewSurface.tileMode;
            MipData = NewSurface.mipData;
            return NewSurface.data;
        }

        public static Dictionary<GX2.GX2SurfaceFormat, TextureFormat> GX2FormatList = new Dictionary<GX2.GX2SurfaceFormat, TextureFormat>()
        {
            { GX2.GX2SurfaceFormat.TC_R8_UNORM,              TextureFormat.R8_UNORM },
            { GX2.GX2SurfaceFormat.TC_R8_UINT,               TextureFormat.R8_UINT },
            { GX2.GX2SurfaceFormat.TC_R8_SNORM,              TextureFormat.R8_SNORM },
            { GX2.GX2SurfaceFormat.TC_R8_SINT,               TextureFormat.R8_SINT },
            { GX2.GX2SurfaceFormat.TC_R8_G8_UNORM,           TextureFormat.RG8_UNORM },
            { GX2.GX2SurfaceFormat.TC_R8_G8_UINT,            TextureFormat.RG8_UINT },
            { GX2.GX2SurfaceFormat.TC_R8_G8_SNORM,           TextureFormat.RG8_SNORM },
            { GX2.GX2SurfaceFormat.TC_R8_G8_SINT,            TextureFormat.RG8_SINT },
            { GX2.GX2SurfaceFormat.TCS_R8_G8_B8_A8_UNORM,    TextureFormat.RGBA8_UNORM },
            { GX2.GX2SurfaceFormat.TC_R8_G8_B8_A8_UINT,      TextureFormat.RGBA8_UINT },
            { GX2.GX2SurfaceFormat.TC_R8_G8_B8_A8_SNORM,     TextureFormat.RGBA8_SNORM },
            { GX2.GX2SurfaceFormat.TC_R8_G8_B8_A8_SINT,      TextureFormat.RGBA8_SINT },
            { GX2.GX2SurfaceFormat.TCS_R8_G8_B8_A8_SRGB,     TextureFormat.RGBA8_SRGB },

            { GX2.GX2SurfaceFormat.T_R4_G4_UNORM,            TextureFormat.RG4_UNORM },
            { GX2.GX2SurfaceFormat.TC_R4_G4_B4_A4_UNORM,     TextureFormat.RGBA4_UNORM },
            { GX2.GX2SurfaceFormat.TCS_R5_G6_B5_UNORM,       TextureFormat.BGR565_UNORM },
            { GX2.GX2SurfaceFormat.TC_R5_G5_B5_A1_UNORM,     TextureFormat.RGB5A1_UNORM },
            { GX2.GX2SurfaceFormat.TC_A1_B5_G5_R5_UNORM,     TextureFormat.BGR5A1_UNORM },

            { GX2.GX2SurfaceFormat.TCS_R10_G10_B10_A2_UNORM, TextureFormat.RGBB10A2_UNORM },
            { GX2.GX2SurfaceFormat.TC_R10_G10_B10_A2_UINT,   TextureFormat.RGB10A2_UINT },
            { GX2.GX2SurfaceFormat.TC_R10_G10_B10_A2_SNORM,  TextureFormat.RGB10A2_SNORM },
            { GX2.GX2SurfaceFormat.TC_R10_G10_B10_A2_SINT,   TextureFormat.RGB10A2_SINT },
            { GX2.GX2SurfaceFormat.TCS_A2_B10_G10_R10_UNORM, TextureFormat.RGBB10A2_UNORM },
            { GX2.GX2SurfaceFormat.TC_A2_B10_G10_R10_UINT,   TextureFormat.RGB10A2_UINT },
            { GX2.GX2SurfaceFormat.TC_R11_G11_B10_FLOAT,     TextureFormat.RG11B10_FLOAT },

            { GX2.GX2SurfaceFormat.TCD_R16_UNORM,            TextureFormat.R16_UNORM },
            { GX2.GX2SurfaceFormat.TC_R16_UINT,              TextureFormat.R16_UINT },
            { GX2.GX2SurfaceFormat.TC_R16_SNORM,             TextureFormat.R16_SNORM },
            { GX2.GX2SurfaceFormat.TC_R16_SINT,              TextureFormat.R16_SINT },
            { GX2.GX2SurfaceFormat.TC_R16_FLOAT,             TextureFormat.R16_FLOAT },
            { GX2.GX2SurfaceFormat.TC_R16_G16_UNORM,         TextureFormat.RG16_UNORM },
            { GX2.GX2SurfaceFormat.TC_R16_G16_UINT,          TextureFormat.RG16_UINT },
            { GX2.GX2SurfaceFormat.TC_R16_G16_SNORM,         TextureFormat.RG16_SNORM },
            { GX2.GX2SurfaceFormat.TC_R16_G16_SINT,          TextureFormat.RG16_SINT },
            { GX2.GX2SurfaceFormat.TC_R16_G16_FLOAT,         TextureFormat.RG16_FLOAT },
            { GX2.GX2SurfaceFormat.TC_R16_G16_B16_A16_UNORM, TextureFormat.RGBA16_UNORM },
            { GX2.GX2SurfaceFormat.TC_R16_G16_B16_A16_UINT,  TextureFormat.RGBA16_UINT },
            { GX2.GX2SurfaceFormat.TC_R16_G16_B16_A16_SNORM, TextureFormat.RGBA16_SNORM },
            { GX2.GX2SurfaceFormat.TC_R16_G16_B16_A16_SINT,  TextureFormat.RGBA16_SINT },
            { GX2.GX2SurfaceFormat.TC_R16_G16_B16_A16_FLOAT, TextureFormat.RGBA16_FLOAT },

            { GX2.GX2SurfaceFormat.TC_R32_UINT,              TextureFormat.R32_UINT },
            { GX2.GX2SurfaceFormat.TC_R32_SINT,              TextureFormat.R32_SINT },
            { GX2.GX2SurfaceFormat.TCD_R32_FLOAT,            TextureFormat.R32_FLOAT },
            { GX2.GX2SurfaceFormat.TC_R32_G32_UINT,          TextureFormat.RG32_UINT },
            { GX2.GX2SurfaceFormat.TC_R32_G32_SINT,          TextureFormat.RG32_SINT },
            { GX2.GX2SurfaceFormat.TC_R32_G32_FLOAT,         TextureFormat.RG32_FLOAT },
            { GX2.GX2SurfaceFormat.TC_R32_G32_B32_A32_UINT,  TextureFormat.RGBA32_UINT },
            { GX2.GX2SurfaceFormat.TC_R32_G32_B32_A32_SINT,  TextureFormat.RGBA32_SINT },
            { GX2.GX2SurfaceFormat.TC_R32_G32_B32_A32_FLOAT, TextureFormat.RGBA32_FLOAT },

            { GX2.GX2SurfaceFormat.D_D24_S8_UNORM,           TextureFormat.D24_UNORM_S8_UINT },
            { GX2.GX2SurfaceFormat.T_X24_G8_UINT,            TextureFormat.D24_UNORM_S8_UINT },
            { GX2.GX2SurfaceFormat.D_D32_FLOAT_S8_UINT_X24,  TextureFormat.D32_FLOAT_S8X24_UINT },
            { GX2.GX2SurfaceFormat.T_X32_G8_UINT_X24,        TextureFormat.D32_FLOAT_S8X24_UINT },

            { GX2.GX2SurfaceFormat.T_BC1_UNORM,              TextureFormat.BC1_UNORM },
            { GX2.GX2SurfaceFormat.T_BC1_SRGB,               TextureFormat.BC1_SRGB },
            { GX2.GX2SurfaceFormat.T_BC2_UNORM,              TextureFormat.BC2_UNORM },
            { GX2.GX2SurfaceFormat.T_BC2_SRGB,               TextureFormat.BC2_SRGB },
            { GX2.GX2SurfaceFormat.T_BC3_UNORM,              TextureFormat.BC3_UNORM },
            { GX2.GX2SurfaceFormat.T_BC3_SRGB,               TextureFormat.BC3_SRGB },
            { GX2.GX2SurfaceFormat.T_BC4_UNORM,              TextureFormat.BC4_UNORM },
            { GX2.GX2SurfaceFormat.T_BC4_SNORM,              TextureFormat.BC4_SNORM },
            { GX2.GX2SurfaceFormat.T_BC5_UNORM,              TextureFormat.BC5_UNORM },
            { GX2.GX2SurfaceFormat.T_BC5_SNORM,              TextureFormat.BC5_SNORM },
        };

        public static List<IImageFormat> GetSupportedFormats()
        {
            List<IImageFormat> formats = new();
            foreach (var v in GX2FormatList.Values.Distinct())
                formats.Add(new ImageFormat(v));
            return formats;
        }
    }
}
