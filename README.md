# ImageLibrary
WIP image processing library. Codebase likely to make changes during development.

## Installation

```
dotnet add package Toolbox.ImageLibrary
```

ASTC encoding and decoding with Arm's astcenc is an optional package:

```
dotnet add package Toolbox.ImageLibrary.AstcEnc
```

It installs into a `codecs` folder next to your program, which ImageLibrary loads automatically. Without it, ASTC textures can still be decoded with the built-in decoder.

## Native libraries

image_dds (BCn), tegra_swizzle (Switch) and rg_etc1 (ETC1) are embedded in ImageLibrary.dll for Windows x64/x86 and Linux x64. On other platforms the managed fallbacks are used.

## Libraries/Code used
- [tegra_swizzle](https://github.com/KillzXGaming/tegra_swizzle) [MIT license](https://github.com/ScanMountGoat/tegra_swizzle/blob/main/LICENSE)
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
