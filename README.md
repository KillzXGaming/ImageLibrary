# ImageLibrary
Image processing library to decode/encode image formats across multiple platforms.

## Installation

```
dotnet add package Toolbox.ImageLibrary
```

ASTC encoding and decoding with Arm's astcenc is an optional package:

```
dotnet add package Toolbox.ImageLibrary.AstcEnc
```

It installs into a `codecs` folder.

## Native libraries
- image_dds (BCn), 
- rg_etc1 (ETC1) 

Embedded in ImageLibrary.dll for Windows x64 and Linux x64. 
These improve the encoding speed but are optional. The library has fallbacks if not supported.
Plan to include Mac dylib.

## Supported formats

### Formats

Used by `ImageFormat` (`TextureFormat` / DXGI) for PC, DDS, Switch and Wii U textures.

| Format | Decode | Encode | Notes |
|---|:---:|:---:|---|
| RGBA8, BGRA8 (UNORM, SRGB, SNORM, UINT, SINT) | ✅ | ✅ | |
| R8, RG8 (UNORM, SNORM, UINT, SINT), A8 | ✅ | ✅ | |
| R16, RG16, RGBA16 (UNORM, SNORM, UINT, SINT, FLOAT) | ✅ | ✅ | |
| R32, RG32, RGB32, RGBA32 (UINT, SINT, FLOAT) | ✅ | ✅ | |
| R4, RG4, RGBA4, BGRA4 | ✅ | ✅ | |
| RGB565, BGR565, RGB5A1, BGR5A1, A1BGR5 | ✅ | ✅ | |
| RGB10A2 (UNORM, SNORM, UINT, SINT) | ✅ | ✅ | |
| RG11B10_FLOAT, RGB9E5_SHAREDEXP | ✅ | ✅ | |
| D16, D32_FLOAT, D24_UNORM_S8_UINT, D32_FLOAT_S8X24_UINT | ✅ | ✅ | |
| BC1, BC2, BC3, BC7 (UNORM, SRGB) | ✅ | ✅ | |
| BC4, BC5 (UNORM, SNORM) | ✅ | ✅ | |
| BC6H (UF16, SF16) | ✅ | ⚠️ | Encoding needs image_dds (Windows/Linux x64) |
| ASTC 4x4 to 12x12 (UNORM, SRGB) | ✅ | ⚠️ | Encoding needs Toolbox.ImageLibrary.AstcEnc package. |

### Switch

`PlatformSwizzleSwitch`

Supports linear and linear (pitch) tiling, with mipmaps, arrays, cubemaps and 3D textures.

| Format | Decode | Encode |
|---|:---:|:---:|
| All compressed/uncompressed and depth formats above. All BNTX/XTX formats supported. | ✅ | ✅ |

### Wii U

`PlatformSwizzleWiiU`

Supports GX2 tiling, with mipmaps, arrays and cubemaps. 3D types not tested yet.

| GX2 format | Decode | Encode |
|---|:---:|:---:|
| R8, R8_G8, R8_G8_B8_A8 (UNORM, SNORM, UINT, SINT, SRGB) | ✅ | ✅ |
| R16, R16_G16, R16_G16_B16_A16 (UNORM, SNORM, UINT, SINT, FLOAT) | ✅ | ✅ |
| R32, R32_G32, R32_G32_B32_A32 (UINT, SINT, FLOAT) | ✅ | ✅ |
| R4_G4, R4_G4_B4_A4, R5_G6_B5, R5_G5_B5_A1, A1_B5_G5_R5 | ✅ | ✅ |
| R10_G10_B10_A2, A2_B10_G10_R10, R11_G11_B10_FLOAT | ✅ | ✅ |
| D24_S8, X24_G8, D32_FLOAT_S8_UINT_X24, X32_G8_UINT_X24 | ✅ | ✅ |
| BC1, BC2, BC3 (UNORM, SRGB), BC4, BC5 (UNORM, SNORM) | ✅ | ✅ |
| D24_S8_FLOAT, NV12 | ❌ | ❌ |

### 3DS

`ImageFormat3DS` (`PICATextureFormat`), including the 3DS tiling.

| Format | Decode | Encode | Notes |
|---|:---:|:---:|---|
| RGBA8, RGB8, RGBA5551, RGB565, RGBA4 | ✅ | ✅ | |
| LA8, HiLo8, L8, A8, LA4, L4, A4 | ✅ | ✅ | |
| ETC1, ETC1A4 | ✅ | ✅ | using rg_etc1 |

### DS

`ImageFormatDS` (`NitroTexFormat`).

| Format | Decode | Encode | Notes |
|---|:---:|:---:|---|
| Direct | ✅ | ✅ | |
| Palette4, Palette16, Palette256 | ✅ | ✅ | |
| A3I5, A5I3 | ✅ | ✅ | |
| CMPR_4x4 (Tex4x4) | ✅ | ❌ | |

### GameCube / Wii

`ImageFormatGcn` (`GcnTextureFormats`).

| Format | Decode | Encode | Notes |
|---|:---:|:---:|---|
| I4, I8, IA4, IA8 | ✅ | ✅ | |
| RGB565, RGB5A3, RGBA32 | ✅ | ✅ | |
| CMPR | ✅ | ✅ | |
| C4, C8, C14X2 | ✅ | ✅ | IA8, RGB565 or RGB5A3 palettes |

## Libraries/Code used
- [tegra_swizzle](https://github.com/ScanMountGoat/tegra_swizzle) [MIT license](https://github.com/ScanMountGoat/tegra_swizzle/blob/main/LICENSE) ported to C# for the Switch swizzle.
- [ImageSharp](https://github.com/SixLabors/ImageSharp)
- [image_dds](https://github.com/ScanMountGoat/image_dds) [MIT license](https://github.com/ScanMountGoat/image_dds/blob/main/LICENSE)
- [BCnEncoder.Net](https://github.com/Nominom/BCnEncoder.NET)
- [Astc-Encoder-csharp](https://github.com/Ash39/Astc-Encoder-csharp/tree/2638331143a786f9e3a9e1e7916639d39877cfde) [license](https://github.com/Ash39/Astc-Encoder-csharp/blob/2638331143a786f9e3a9e1e7916639d39877cfde/LICENSE)
- [BrawlCrate](https://github.com/soopercool101/BrawlCrate) [License](https://github.com/soopercool101/BrawlCrate?tab=LGPL-3.0-1-ov-file) for code reference of the palette encoding median cut method.
- [NitroPaint](https://github.com/Garhoogin/NitroPaint) [BSD-2-Clause license](https://github.com/Garhoogin/NitroPaint/blob/main/LICENSE) for the DS 4x4 texture encoder.
- [SPICA](https://github.com/gdkchan/SPICA) (public domain) for the ETC1 managed encoder and decoder.
- [rg_etc1](https://github.com/richgel999/rg-etc1) (zlib license)
- [astc-encoder](https://github.com/ARM-software/astc-encoder) [Apache-2.0 license](https://github.com/ARM-software/astc-encoder/blob/main/LICENSE.txt) (Toolbox.ImageLibrary.AstcEnc)

See THIRD-PARTY-NOTICES.txt for the license texts. ImageSharp is licensed under the [Six Labors Split License](https://github.com/SixLabors/ImageSharp/blob/main/LICENSE), which requires a commercial license for some commercial use.

## Usage

Make GenericTextureBase instance and set texture parameters. The "Data" must be compressed/encoded data.
```cs

GenericTextureBase texture = new();
texture.Width = width;
texture.Height = height;
texture.MipCount = mipCount;
texture.Data = data;

```

Set the format. Make sure the enum is set to the format you need to decode/encode.

PC
```cs
texture.ImageFormat = new ImageFormat(TextureFormat.BC1_UNORM);
```

Switch
```cs
texture.ImageFormat = new ImageFormat(TextureFormat.BC1_UNORM);
texture.PlatformSwizzle = new PlatformSwizzleSwitch();
```

Wii U
```cs
texture.ImageFormat = new ImageFormat(TextureFormat.BC1_UNORM);
texture.PlatformSwizzle = new PlatformSwizzleWiiU(texture.ImageFormat);
```

GCN
```cs
texture.ImageFormat = new ImageFormatGcn(GcnTextureFormats.RGBA32);
```

GCN with palette
```cs
GcnPalette paletteFormat = new GcnPalette(GcnPaletteFormats.RGB565, paletteBytes);
texture.ImageFormat = new ImageFormatGcn(GcnTextureFormats.C8, paletteFormat);
```

3DS
```cs
texture.ImageFormat = new ImageFormat3DS(PICATextureFormat.ETC1A4);
```

Finally export or turn into rgba.

Export. Supports .dds, .png, .astc
```cs
texture.ExportDDS("test.dds");
```

Image sharp rgba image.
```cs
var image = texture.ToImage();
```

Raw with rgba, width, height. 
```cs
var output = texture.GetRgba();
```

Import .png/.dds/.astc
```cs
  texture.Import($"exported.png", new ImportSettings()
  {
      AutomateMipmaps = true, // or MipCount to use custom count. Not used for .dds/.astc
      // CrossCubemap to use cross cube map 
  });
```

Inject a slice mip/array into the image
```cs
texture.ImportSlices($"mip.png", array:0, depth:0, mip:0);
```

Encode directly from image format.
```cs
byte[] encoded_slice = texture.ImageFormat.Encode(output.Rgba, output.Width, output.Height);
```
