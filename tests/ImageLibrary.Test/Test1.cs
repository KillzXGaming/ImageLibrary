using ImageLibrary.Formats.Encoders.Gcn;
using ImageLibrary.PlatformSwizzle.Algorithms.Switch;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using System.Net;
using System.Security.Cryptography;

namespace ImageLibrary.Test
{
    [TestClass]
    public sealed class Test1
    {
        const string OUTPUT_FOLDER = "OUTPUT";

        static string IMG_FILE => Path.Combine("Resources", "grid.png");
        static string CUBEMAP_FILE => Path.Combine("Resources", "cubemap.png");

        [TestMethod]
        public void TestMethod1()
        {
        }

        [TestMethod]
        public void EncodeCubemap()
        {
            Directory.CreateDirectory(OUTPUT_FOLDER);

            GenericTextureBase textureBase = new();
            textureBase.ImageFormat = new ImageFormat(TextureFormat.RGBA8_SRGB);
            textureBase.PlatformSwizzle = new PlatformSwizzle.PlatformSwizzleWiiU(WiiU.GX2.GX2SurfaceFormat.T_BC1_UNORM)
            {
                SurfaceDimension = WiiU.GX2.GX2SurfaceDimension.DIM_CUBE,   
            };
            textureBase.Import(CUBEMAP_FILE, new ImportSettings()
            {
                CrossCubemap = true, MipCount = 2,
            });
            // Slice inject test
            textureBase.ImportSlices(IMG_FILE, array:0, depth:0, mip:1);
            textureBase.ExportDDS(Path.Combine(OUTPUT_FOLDER, $"CUBEMAP_wiiu.dds"));
        }
        
        [TestMethod]
        [DataRow(DdsFile.DXGI_FORMAT.DXGI_FORMAT_BC1_UNORM)]
        [DataRow(DdsFile.DXGI_FORMAT.DXGI_FORMAT_BC2_UNORM)]
        [DataRow(DdsFile.DXGI_FORMAT.DXGI_FORMAT_BC3_UNORM)]
        [DataRow(DdsFile.DXGI_FORMAT.DXGI_FORMAT_BC4_UNORM)]
        [DataRow(DdsFile.DXGI_FORMAT.DXGI_FORMAT_BC4_SNORM)]
        [DataRow(DdsFile.DXGI_FORMAT.DXGI_FORMAT_BC5_UNORM)]
        [DataRow(DdsFile.DXGI_FORMAT.DXGI_FORMAT_BC5_SNORM)]
        [DataRow(DdsFile.DXGI_FORMAT.DXGI_FORMAT_BC7_UNORM)]
        [DataRow(DdsFile.DXGI_FORMAT.DXGI_FORMAT_R10G10B10A2_UNORM)]
        public void TestEncodeBCN(DdsFile.DXGI_FORMAT format)
        {
            using var image = Image.Load<Rgba32>(IMG_FILE);

            Directory.CreateDirectory(OUTPUT_FOLDER);

            GenericTextureBase textureBase = new();
            textureBase.ImageFormat = new ImageFormat(format);
            textureBase.Import(image);
            textureBase.ExportDDS(Path.Combine(OUTPUT_FOLDER, $"TEST_{format}.dds"));
        }

        [TestMethod]
        [DataRow(DdsFile.DXGI_FORMAT.DXGI_FORMAT_BC6H_UF16)]
        [DataRow(DdsFile.DXGI_FORMAT.DXGI_FORMAT_BC6H_SF16)]
        public void TestEncodeBC6(DdsFile.DXGI_FORMAT format)
        {
            using var image = Image.Load<Rgba32>(IMG_FILE);

            Directory.CreateDirectory(OUTPUT_FOLDER);

            GenericTextureBase textureBase = new();
            textureBase.ImageFormat = new ImageFormat(format);
            textureBase.Import(image);
            textureBase.ExportDDS(Path.Combine(OUTPUT_FOLDER, $"TEST_{format}.dds"));
        }


        [TestMethod]
        [DataRow(TextureFormat.R8_UNORM, "R", 0)]
        [DataRow(TextureFormat.R8_SNORM, "R", 1)]
        [DataRow(TextureFormat.R8_UINT, "R", 0)]
        [DataRow(TextureFormat.R8_SINT, "R", 0)]
        [DataRow(TextureFormat.RG8_UNORM, "RG", 0)]
        [DataRow(TextureFormat.RG8_SNORM, "RG", 1)]
        [DataRow(TextureFormat.RG8_UINT, "RG", 0)]
        [DataRow(TextureFormat.RG8_SINT, "RG", 0)]
        [DataRow(TextureFormat.RGBA8_UNORM, "RGBA", 0)]
        [DataRow(TextureFormat.RGBA8_SRGB, "RGBA", 0)]
        [DataRow(TextureFormat.RGBA8_SNORM, "RGBA", 1)]
        [DataRow(TextureFormat.RGBA8_UINT, "RGBA", 0)]
        [DataRow(TextureFormat.RGBA8_SINT, "RGBA", 0)]
        [DataRow(TextureFormat.BGRA8_UNORM, "RGBA", 0)]
        [DataRow(TextureFormat.BGRA8_SRGB, "RGBA", 0)]
        [DataRow(TextureFormat.RGBA4_UNORM, "RGBA", 17)]
        [DataRow(TextureFormat.RGB5A1_UNORM, "RGBA", 8)]
        [DataRow(TextureFormat.BGR5A1_UNORM, "RGBA", 8)]
        [DataRow(TextureFormat.A1BGR5_UNORM, "RGBA", 8)]
        [DataRow(TextureFormat.RGB565_UNORM, "RGB", 8)]
        [DataRow(TextureFormat.BGR565_UNORM, "RGB", 8)]
        [DataRow(TextureFormat.RGBB10A2_UNORM, "RGB", 1)]
        [DataRow(TextureFormat.RGB10A2_UINT, "RGB", 0)]
        [DataRow(TextureFormat.RG11B10_FLOAT, "RGB", 8)]
        [DataRow(TextureFormat.RGB9E5_SHAREDEXP, "RGB", 2)]
        [DataRow(TextureFormat.R16_UNORM, "R", 0)]
        [DataRow(TextureFormat.R16_SNORM, "R", 1)]
        [DataRow(TextureFormat.R16_UINT, "R", 0)]
        [DataRow(TextureFormat.R16_SINT, "R", 0)]
        [DataRow(TextureFormat.R16_FLOAT, "R", 1)]
        [DataRow(TextureFormat.RG16_UNORM, "RG", 0)]
        [DataRow(TextureFormat.RG16_SNORM, "RG", 1)]
        [DataRow(TextureFormat.RG16_UINT, "RG", 0)]
        [DataRow(TextureFormat.RG16_SINT, "RG", 0)]
        [DataRow(TextureFormat.RG16_FLOAT, "RG", 1)]
        [DataRow(TextureFormat.RGBA16_UNORM, "RGBA", 0)]
        [DataRow(TextureFormat.RGBA16_SNORM, "RGBA", 1)]
        [DataRow(TextureFormat.RGBA16_UINT, "RGBA", 0)]
        [DataRow(TextureFormat.RGBA16_SINT, "RGBA", 0)]
        [DataRow(TextureFormat.RGBA16_FLOAT, "RGBA", 1)]
        [DataRow(TextureFormat.R32_UINT, "R", 0)]
        [DataRow(TextureFormat.R32_SINT, "R", 0)]
        [DataRow(TextureFormat.R32_FLOAT, "R", 0)]
        [DataRow(TextureFormat.RG32_UINT, "RG", 0)]
        [DataRow(TextureFormat.RG32_SINT, "RG", 0)]
        [DataRow(TextureFormat.RG32_FLOAT, "RG", 0)]
        [DataRow(TextureFormat.RGB32_UINT, "RGB", 0)]
        [DataRow(TextureFormat.RGB32_SINT, "RGB", 0)]
        [DataRow(TextureFormat.RGB32_FLOAT, "RGB", 0)]
        [DataRow(TextureFormat.RGBA32_UINT, "RGBA", 0)]
        [DataRow(TextureFormat.RGBA32_SINT, "RGBA", 0)]
        [DataRow(TextureFormat.RGBA32_FLOAT, "RGBA", 0)]
        [DataRow(TextureFormat.D16_UNORM, "R", 0)]
        [DataRow(TextureFormat.D24_UNORM_S8_UINT, "RG", 0)]
        [DataRow(TextureFormat.D32_FLOAT, "R", 0)]
        [DataRow(TextureFormat.D32_FLOAT_S8X24_UINT, "RG", 0)]
        public void TestEncodeRGBA(TextureFormat format, string channels, int tolerance)
        {
            using var image = Image.Load<Rgba32>(IMG_FILE);
            Directory.CreateDirectory(OUTPUT_FOLDER);

            var imageFormat = new ImageFormat(format);
            uint width = (uint)image.Width;
            uint height = (uint)image.Height;
            byte[] source = image.GetSourceInBytes();
            byte[] decoded = imageFormat.Decode(imageFormat.Encode(source, width, height), width, height).Data;

            // Todo tolerance test

            GenericTextureBase textureBase = new();
            textureBase.ImageFormat = imageFormat;
            textureBase.Import(image);
            textureBase.Export(Path.Combine(OUTPUT_FOLDER, $"RGBA_{format}.png"));
        }

        [TestMethod]
        [DataRow(TextureFormat.ASTC_4x4_UNORM)]
        [DataRow(TextureFormat.ASTC_5x4_UNORM)]
        [DataRow(TextureFormat.ASTC_5x5_UNORM)]
        [DataRow(TextureFormat.ASTC_6x5_UNORM)]
        [DataRow(TextureFormat.ASTC_6x6_UNORM)]
        [DataRow(TextureFormat.ASTC_8x5_UNORM)]
        [DataRow(TextureFormat.ASTC_8x6_UNORM)]
        [DataRow(TextureFormat.ASTC_8x8_UNORM)]
        [DataRow(TextureFormat.ASTC_10x5_UNORM)]
        [DataRow(TextureFormat.ASTC_10x6_UNORM)]
        [DataRow(TextureFormat.ASTC_10x8_UNORM)]
        [DataRow(TextureFormat.ASTC_10x10_UNORM)]
        [DataRow(TextureFormat.ASTC_12x10_UNORM)]
        [DataRow(TextureFormat.ASTC_12x12_UNORM)]
        public void TestEncodeASTC(TextureFormat format)
        {
            using var image = Image.Load<Rgba32>(IMG_FILE);

            Directory.CreateDirectory(OUTPUT_FOLDER);

            GenericTextureBase textureBase = new();
            textureBase.ImageFormat = new ImageFormat(format);
            textureBase.Import(image);
            textureBase.Export(Path.Combine(OUTPUT_FOLDER, $"TEST_{format}.png"));
        }

        [TestMethod]
        [DataRow(ImageFormatGcn.GcnTextureFormats.CMPR)]
        [DataRow(ImageFormatGcn.GcnTextureFormats.IA4)]
        [DataRow(ImageFormatGcn.GcnTextureFormats.IA8)]
        [DataRow(ImageFormatGcn.GcnTextureFormats.I8)]
        [DataRow(ImageFormatGcn.GcnTextureFormats.I4)]
        [DataRow(ImageFormatGcn.GcnTextureFormats.RGB565)]
        [DataRow(ImageFormatGcn.GcnTextureFormats.RGBA32)]
        [DataRow(ImageFormatGcn.GcnTextureFormats.RGB5A3)]
        public void TestEncodeGCN(ImageFormatGcn.GcnTextureFormats format)
        {
            using var image = Image.Load<Rgba32>(IMG_FILE);
            Directory.CreateDirectory(OUTPUT_FOLDER);

            GenericTextureBase textureBase = new();
            textureBase.ImageFormat = new ImageFormatGcn(format);
            textureBase.Import(image);
            textureBase.Export(Path.Combine(OUTPUT_FOLDER, $"GCN_{format}.png"));
        }

        [TestMethod]
        [DataRow(ImageFormatGcn.GcnTextureFormats.C8, ImageFormatGcn.GcnPaletteFormats.RGB565)]
        [DataRow(ImageFormatGcn.GcnTextureFormats.C8, ImageFormatGcn.GcnPaletteFormats.RGB5A3)]
        [DataRow(ImageFormatGcn.GcnTextureFormats.C8, ImageFormatGcn.GcnPaletteFormats.IA8)]
        [DataRow(ImageFormatGcn.GcnTextureFormats.C4, ImageFormatGcn.GcnPaletteFormats.RGB565)]
        [DataRow(ImageFormatGcn.GcnTextureFormats.C4, ImageFormatGcn.GcnPaletteFormats.RGB5A3)]
        [DataRow(ImageFormatGcn.GcnTextureFormats.C4, ImageFormatGcn.GcnPaletteFormats.IA8)]
        public void TestEncodeGCNPalette(
            ImageFormatGcn.GcnTextureFormats format, 
            ImageFormatGcn.GcnPaletteFormats paletteFormat)
        {
            using var image = Image.Load<Rgba32>(IMG_FILE);
            Directory.CreateDirectory(OUTPUT_FOLDER);

            GenericTextureBase textureBase = new();
            textureBase.ImageFormat = new ImageFormatGcn(format, new GcnPalette(paletteFormat));
            textureBase.Import(image);
            textureBase.Export(Path.Combine(OUTPUT_FOLDER, $"GCN_{format}_{paletteFormat}.png"));
        }

        [TestMethod]
        [DataRow(PICATextureFormat.ETC1)]
        [DataRow(PICATextureFormat.ETC1A4)]
        [DataRow(PICATextureFormat.LA8)]
        [DataRow(PICATextureFormat.LA4)]
        [DataRow(PICATextureFormat.L8)]
        [DataRow(PICATextureFormat.L4)]
        [DataRow(PICATextureFormat.RGB8)]
        [DataRow(PICATextureFormat.RGB565)]
        [DataRow(PICATextureFormat.RGBA4)]
        [DataRow(PICATextureFormat.RGBA5551)]
        [DataRow(PICATextureFormat.RGBA8)]
        [DataRow(PICATextureFormat.HiLo8)]
        [DataRow(PICATextureFormat.A8)]
        [DataRow(PICATextureFormat.A4)]
        public void TestEncode3DS(PICATextureFormat format)
        {
            using var image = Image.Load<Rgba32>(IMG_FILE);
            Directory.CreateDirectory(OUTPUT_FOLDER);

            GenericTextureBase textureBase = new();
            textureBase.ImageFormat = new ImageFormat3DS(format);
            textureBase.Import(image);
            textureBase.Export(Path.Combine(OUTPUT_FOLDER, $"CTR_{format}.png"));
        }

        [TestMethod]
        [DataRow(ImageFormatDS.NitroTexFormat.Palette4)]
        [DataRow(ImageFormatDS.NitroTexFormat.Palette16)]
        [DataRow(ImageFormatDS.NitroTexFormat.Palette256)]
        [DataRow(ImageFormatDS.NitroTexFormat.Direct)]
        [DataRow(ImageFormatDS.NitroTexFormat.A3I5)]
        [DataRow(ImageFormatDS.NitroTexFormat.A5I3)]
        [DataRow(ImageFormatDS.NitroTexFormat.CMPR_4x4)]
        public void TestEncodeDS(ImageFormatDS.NitroTexFormat format)
        {
            using var image = Image.Load<Rgba32>(IMG_FILE);
            Directory.CreateDirectory(OUTPUT_FOLDER);

            GenericTextureBase textureBase = new();
            textureBase.ImageFormat = new ImageFormatDS(format);
            textureBase.Import(image);
            textureBase.Export(Path.Combine(OUTPUT_FOLDER, $"NITRO_{format}.png"));
        }

        [TestMethod]
        [DataRow(256u, 256u, 1u, 1u, 1u, 1u, 4u, 9u, false, "0734EFE0A1FB69F7", "59AFFAB6A1AF66CD")]
        [DataRow(300u, 200u, 1u, 1u, 1u, 1u, 4u, 4u, false, "4049EADEC56F8B80", "40B5B088A7DB9744")]
        [DataRow(513u, 17u, 1u, 1u, 1u, 1u, 1u, 1u, false, "B56A0BFDC047AF2B", "80EE2ACA91E7F905")]
        [DataRow(64u, 64u, 1u, 1u, 1u, 1u, 16u, 7u, false, "165E4E709540D9C8", "444EC6C7A5B82E76")]
        [DataRow(1024u, 512u, 1u, 1u, 4u, 4u, 8u, 11u, false, "DB82CCCC20A5FA32", "D05CA3C866D1DE1C")]
        [DataRow(128u, 128u, 1u, 6u, 4u, 4u, 16u, 8u, false, "BA345EDE15EB0808", "4782234502EBD9A1")]
        [DataRow(333u, 277u, 1u, 1u, 5u, 4u, 16u, 3u, false, "F5F13D154EE9962A", "79F173906B18861E")]
        [DataRow(1000u, 700u, 1u, 1u, 12u, 12u, 16u, 1u, false, "AD1B13BF103255F7", "429E8970CA64EA0E")]
        [DataRow(64u, 64u, 64u, 1u, 1u, 1u, 4u, 7u, false, "4C5BE373D57E7587", "DCA5219957213C6A")]
        [DataRow(40u, 30u, 13u, 1u, 1u, 1u, 4u, 3u, false, "7441FE323F37E1CF", "849280B8CF4BD08E")]
        [DataRow(96u, 80u, 1u, 3u, 1u, 1u, 8u, 5u, false, "22EF2FEFBEF6AE3E", "E5518104609D7296")]
        [DataRow(256u, 256u, 1u, 1u, 1u, 1u, 4u, 9u, true, "32510B4C79F59B16", "8AECABA61AE701C9")]
        [DataRow(128u, 128u, 1u, 6u, 4u, 4u, 8u, 8u, true, "6EDC1FFFB99DA21E", "8D19F443C2998614")]
        [DataRow(200u, 150u, 1u, 4u, 1u, 1u, 2u, 6u, true, "DF6AF8068473BE8B", "D646EC4F7F90E309")]
        [DataRow(333u, 277u, 1u, 1u, 6u, 5u, 16u, 3u, true, "A444157033A5E138", "BCA63DC57BA647EE")]
        public void TestSwitchSwizzle(uint width, uint height, uint depth, uint layers, uint blockWidth, uint blockHeight,
            uint bpp, uint mips, bool isOrin, string swizzledHash, string deswizzledHash)
        {
            var dim = new BlockDimX64 { width = blockWidth, height = blockHeight, depth = 1 };
            uint blockHeightMip0 = TegraSwizzle.BlockHeightMip0((height + blockHeight - 1) / blockHeight);
            ulong swizzledSize = TegraSwizzle.SwizzledSurfaceSize(width, height, depth, dim, blockHeightMip0, bpp, mips, layers);
            ulong deswizzledSize = TegraSwizzle.DeswizzledSurfaceSize(width, height, depth, dim, bpp, mips, layers);

            static byte[] Pattern(ulong length)
            {
                var data = new byte[length];
                for (ulong i = 0; i < length; i++)
                    data[i] = (byte)((uint)(i * 0x9E3779B1u) >> 24);
                return data;
            }
            static string Hash(byte[] data) => Convert.ToHexString(SHA256.HashData(data)).Substring(0, 16);

            var linear = Pattern(deswizzledSize);
            var swizzled = new byte[swizzledSize];
            TegraSwizzle.SwizzleSurface(width, height, depth, linear, swizzled, dim, blockHeightMip0, bpp, mips, layers, isOrin);
            Assert.AreEqual(swizzledHash, Hash(swizzled));

            var roundTrip = new byte[deswizzledSize];
            TegraSwizzle.DeswizzleSurface(width, height, depth, swizzled, roundTrip, dim, blockHeightMip0, bpp, mips, layers, isOrin);
            CollectionAssert.AreEqual(linear, roundTrip);

            var source = Pattern(swizzledSize);
            var deswizzled = new byte[deswizzledSize];
            TegraSwizzle.DeswizzleSurface(width, height, depth, source, deswizzled, dim, blockHeightMip0, bpp, mips, layers, isOrin);
            Assert.AreEqual(deswizzledHash, Hash(deswizzled));

            int offset = 0;
            for (uint layer = 0; layer < layers; layer++)
            {
                for (uint mip = 0; mip < mips; mip++)
                {
                    var slice = TextureConverter.DeswizzleSurfaceSlice(width, height, depth, layers, mips,
                        (blockWidth, blockHeight, 1), bpp, layer, mip, source, isOrin);
                    CollectionAssert.AreEqual(deswizzled.AsSpan(offset, slice.Length).ToArray(), slice);
                    offset += slice.Length;
                }
            }
            Assert.AreEqual((int)deswizzledSize, offset);
        }
    }
}
