// MIT License
//
// Copyright (c) 2021 SMG
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

// https://github.com/ScanMountGoat/tegra_swizzle

using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace ImageLibrary.PlatformSwizzle.Algorithms.Switch
{
    public static class TegraSwizzle
    {
        // GOB Group of Bytes
        private const uint GobWidthInBytes = 64;
        private const uint GobHeightInBytes = 8;
        private const uint GobSizeInBytes = 512; // 64 * 8

        // Precomputed GOB offset tables 
        private static readonly ushort[] GobTable = BuildGobTable(isOrin: false);
        private static readonly ushort[] GobTableOrin = BuildGobTable(isOrin: true);

        private static ushort[] BuildGobTable(bool isOrin)
        {
            var table = new ushort[32]; // 8 rows * 4 columns of 16-byte chunks

            for (uint y = 0; y < GobHeightInBytes; y++)
            {
                for (uint x = 0; x < GobWidthInBytes; x += 16)
                {
                    uint index = y * 4 + (x / 16);
                    table[index] = (ushort)(isOrin
                        ? GobOffsetOrin(x, y)
                        : GobOffset(x, y));
                }
            }

            return table;
        }

        #region Size / Block Helpers

        private static uint DivRoundUp(uint value, uint divisor)
            => (value + divisor - 1) / divisor;

        private static ulong DivRoundUp(ulong value, ulong divisor)
            => (value + divisor - 1) / divisor;

        /// <summary>
        /// Calculates the block height used for mip 0 based on the texture height.
        /// </summary>
        public static uint BlockHeightMip0(uint height)
        {
            uint heightAndHalf = height + (height / 2);

            if (heightAndHalf >= 128) return 16;
            if (heightAndHalf >= 64) return 8;
            if (heightAndHalf >= 32) return 4;
            if (heightAndHalf >= 16) return 2;
            return 1;
        }

        /// <summary>
        /// Adjusts block height for a specific mip level.
        /// </summary>
        public static uint MipBlockHeight(uint mipHeight, uint blockHeightMip0)
        {
            uint blockHeight = blockHeightMip0;

            while (mipHeight <= (blockHeight / 2) * GobHeightInBytes && blockHeight > 1)
                blockHeight /= 2;

            return blockHeight;
        }

        private static uint BlockDepth(uint depth)
        {
            uint depthAndHalf = depth + (depth / 2);

            if (depthAndHalf >= 16) return 16;
            if (depthAndHalf >= 8) return 8;
            if (depthAndHalf >= 4) return 4;
            if (depthAndHalf >= 2) return 2;
            return 1;
        }

        private static uint MipBlockDepth(uint mipDepth, uint gobDepth)
        {
            while (mipDepth <= gobDepth / 2 && gobDepth > 1)
                gobDepth /= 2;

            return gobDepth;
        }

        private static uint WidthInGobs(uint width, uint bytesPerPixel)
            => DivRoundUp(width * bytesPerPixel, GobWidthInBytes);

        public static ulong SwizzledMipSize(
            uint width, uint height, uint depth,
            uint blockHeight, uint bytesPerPixel)
        {
            ulong widthInGobs = WidthInGobs(width, bytesPerPixel);
            ulong heightInGobs = (ulong)DivRoundUp(height, blockHeight * GobHeightInBytes) * blockHeight;

            uint blockDepth = BlockDepth(depth);
            ulong depthInGobs = DivRoundUp(depth, blockDepth) * blockDepth;

            return widthInGobs * heightInGobs * depthInGobs * GobSizeInBytes;
        }

        public static ulong DeswizzledMipSize(uint width, uint height, uint depth, uint bytesPerPixel)
            => (ulong)width * height * depth * bytesPerPixel;

        private static uint SurfaceBlockHeight(uint depth, uint blockHeightMip0)
            => depth == 1 ? blockHeightMip0 : 1;

        private static (uint width, uint height, uint depth) GetMipSize(
            uint width, uint height, uint depth,
            BlockDimX64 dim, int mipLevel)
        {
            return (
                Math.Max(DivRoundUp(width >> mipLevel, dim.width), 1),
                Math.Max(DivRoundUp(height >> mipLevel, dim.height), 1),
                Math.Max(DivRoundUp(depth >> mipLevel, dim.depth), 1)
            );
        }

        public static ulong SwizzledSurfaceSize(
            uint width, uint height, uint depth,
            BlockDimX64 dim, uint blockHeightMip0,
            uint bytesPerPixel, uint mipmapCount, uint layerCount)
        {
            blockHeightMip0 = SurfaceBlockHeight(depth, blockHeightMip0);
            ulong totalSize = 0;

            for (int mip = 0; mip < mipmapCount; mip++)
            {
                var (w, h, d) = GetMipSize(width, height, depth, dim, mip);
                uint blockHeight = MipBlockHeight(h, blockHeightMip0);
                totalSize += SwizzledMipSize(w, h, d, blockHeight, bytesPerPixel);
            }

            if (layerCount > 1)
                totalSize = AlignLayerSize(totalSize, height, depth, blockHeightMip0, 1) * layerCount;

            return totalSize;
        }

        public static ulong DeswizzledSurfaceSize(
            uint width, uint height, uint depth,
            BlockDimX64 dim, uint bytesPerPixel,
            uint mipmapCount, uint layerCount)
        {
            ulong totalSize = 0;

            for (int mip = 0; mip < mipmapCount; mip++)
            {
                var (w, h, d) = GetMipSize(width, height, depth, dim, mip);
                totalSize += DeswizzledMipSize(w, h, d, bytesPerPixel);
            }

            return totalSize * layerCount;
        }

        public static ulong AlignLayerSize(
            ulong size, uint height, uint depth,
            uint blockHeightMip0, uint gobDepth)
        {
            uint gobHeight = blockHeightMip0;

            // Shrink gob height if the texture is small enough
            while (height <= (gobHeight / 2) * 8 && gobHeight > 1)
                gobHeight /= 2;

            while (depth <= gobDepth / 2 && gobDepth > 1)
                gobDepth /= 2;

            ulong blockOfGobsSize = (ulong)gobHeight * gobDepth * GobSizeInBytes;
            return DivRoundUp(size, blockOfGobsSize) * blockOfGobsSize;
        }

        #endregion

        #region Public Swizzle Methods

        public static void SwizzleSurface(
            uint width, uint height, uint depth,
            ReadOnlySpan<byte> source, Span<byte> destination,
            BlockDimX64 dim, uint blockHeightMip0, uint bytesPerPixel,
            uint mipmapCount, uint layerCount, bool isOrin)
        {
            ProcessSurface(
                deswizzle: false,
                width, height, depth,
                source, destination,
                dim, blockHeightMip0, bytesPerPixel,
                mipmapCount, layerCount, isOrin);
        }

        public static void DeswizzleSurface(
            uint width, uint height, uint depth,
            ReadOnlySpan<byte> source, Span<byte> destination,
            BlockDimX64 dim, uint blockHeightMip0, uint bytesPerPixel,
            uint mipmapCount, uint layerCount, bool isOrin)
        {
            ProcessSurface(
                deswizzle: true,
                width, height, depth,
                source, destination,
                dim, blockHeightMip0, bytesPerPixel,
                mipmapCount, layerCount, isOrin);
        }

        public static byte[] DeswizzleMip(
            uint width, uint height, uint depth,
            ReadOnlySpan<byte> source,
            BlockDimX64 dim, uint blockHeightMip0, uint bytesPerPixel,
            uint mipmapCount, uint layer, uint mipLevel, bool isOrin)
        {
            blockHeightMip0 = SurfaceBlockHeight(depth, blockHeightMip0);
            uint blockDepthMip0 = BlockDepth(depth);

            ulong layerSize = 0;
            ulong mipOffset = 0;
            for (int mip = 0; mip < mipmapCount; mip++)
            {
                var (w, h, d) = GetMipSize(width, height, depth, dim, mip);
                ulong size = SwizzledMipSize(w, h, d, MipBlockHeight(h, blockHeightMip0), bytesPerPixel);
                if (mip < mipLevel)
                    mipOffset += size;
                layerSize += size;
            }

            ulong offset = mipOffset;
            if (layer > 0)
                offset += AlignLayerSize(layerSize, height, depth, blockHeightMip0, 1) * layer;

            var (mipWidth, mipHeight, mipDepth) = GetMipSize(width, height, depth, dim, (int)mipLevel);
            uint blockHeight = MipBlockHeight(mipHeight, blockHeightMip0);
            uint blockDepth = MipBlockDepth(mipDepth, blockDepthMip0);
            ulong swizzledSize = SwizzledMipSize(mipWidth, mipHeight, mipDepth, blockHeight, bytesPerPixel);

            if ((ulong)source.Length < offset + swizzledSize)
                throw new ArgumentException(
                    $"[tegra_swizzle] not enough data: expected {offset + swizzledSize} bytes, got {source.Length}.");

            var output = new byte[DeswizzledMipSize(mipWidth, mipHeight, mipDepth, bytesPerPixel)];
            SwizzleMip(true, mipWidth, mipHeight, mipDepth, source.Slice((int)offset), output,
                blockHeight, blockDepth, bytesPerPixel, isOrin);
            return output;
        }

        #endregion

        private static void ProcessSurface(
            bool deswizzle,
            uint width, uint height, uint depth,
            ReadOnlySpan<byte> source, Span<byte> destination,
            BlockDimX64 dim, uint blockHeightMip0, uint bytesPerPixel,
            uint mipmapCount, uint layerCount, bool isOrin)
        {
            if (width == 0 || height == 0 || depth == 0 ||
                bytesPerPixel == 0 || mipmapCount == 0 || layerCount == 0)
                return;

            blockHeightMip0 = SurfaceBlockHeight(depth, blockHeightMip0);
            uint blockDepthMip0 = BlockDepth(depth);

            ulong srcOffset = 0;
            ulong dstOffset = 0;

            for (int layer = 0; layer < layerCount; layer++)
            {
                for (int mip = 0; mip < mipmapCount; mip++)
                {
                    var (w, h, d) = GetMipSize(width, height, depth, dim, mip);

                    uint blockHeight = MipBlockHeight(h, blockHeightMip0);
                    uint blockDepth = MipBlockDepth(d, blockDepthMip0);

                    ulong swizzledSize = SwizzledMipSize(w, h, d, blockHeight, bytesPerPixel);
                    ulong deswizzledSize = DeswizzledMipSize(w, h, d, bytesPerPixel);

                    ulong srcSize = deswizzle ? swizzledSize : deswizzledSize;
                    ulong dstSize = deswizzle ? deswizzledSize : swizzledSize;

                    // Bounds checks
                    if ((ulong)source.Length < srcOffset + srcSize)
                        throw new ArgumentException(
                            $"[tegra_swizzle] not enough data: expected {srcOffset + srcSize} bytes, got {source.Length}.");

                    if ((ulong)destination.Length < dstOffset + dstSize)
                        throw new ArgumentException(
                            $"[tegra_swizzle] destination too small: expected {dstOffset + dstSize} bytes, got {destination.Length}.");

                    SwizzleMip(
                        deswizzle,
                        w, h, d,
                        source.Slice((int)srcOffset),
                        destination.Slice((int)dstOffset),
                        blockHeight, blockDepth,
                        bytesPerPixel, isOrin);

                    srcOffset += srcSize;
                    dstOffset += dstSize;
                }

                // Align layer size for array textures
                if (layerCount > 1)
                {
                    if (deswizzle)
                        srcOffset = AlignLayerSize(srcOffset, height, depth, blockHeightMip0, 1);
                    else
                        dstOffset = AlignLayerSize(dstOffset, height, depth, blockHeightMip0, 1);
                }
            }
        }

        private static void SwizzleMip(
            bool deswizzle,
            uint width, uint height, uint depth,
            ReadOnlySpan<byte> source, Span<byte> destination,
            uint blockHeight, uint blockDepth,
            uint bytesPerPixel, bool isOrin)
        {
            uint widthInGobs = WidthInGobs(width, bytesPerPixel);
            uint robSize = GobSizeInBytes * blockHeight * blockDepth * widthInGobs;
            uint sliceSize = DivRoundUp(height, blockHeight * GobHeightInBytes) * robSize;
            uint blockSizeInBytes = GobSizeInBytes * blockHeight * blockDepth;
            uint blockHeightInBytes = GobHeightInBytes * blockHeight;
            uint rowSize = width * bytesPerPixel;

            ushort[] gobTable = isOrin ? GobTableOrin : GobTable;

            for (uint z = 0; z < depth; z++)
            {
                uint offsetZ = (z / blockDepth) * sliceSize
                             + (z & (blockDepth - 1)) * GobSizeInBytes * blockHeight;

                for (uint y = 0; y < height; y += GobHeightInBytes)
                {
                    uint offsetY = (y / blockHeightInBytes) * blockSizeInBytes * widthInGobs
                                 + (y % blockHeightInBytes / GobHeightInBytes) * GobSizeInBytes;

                    for (uint x = 0; x < rowSize; x += GobWidthInBytes)
                    {
                        int gobAddress = (int)(offsetZ + offsetY + (x / GobWidthInBytes) * blockSizeInBytes);
                        int linearBase = (int)(z * rowSize * height + y * rowSize + x);

                        // Fast path: full GOB fits
                        bool fullGob =
                            x + GobWidthInBytes <= rowSize &&
                            y + GobHeightInBytes <= height;

                        if (fullGob)
                        {
                            CopyFullGob(deswizzle, source, destination,
                                gobAddress, linearBase, (int)rowSize, gobTable);
                            continue;
                        }

                        // Slow path
                        for (uint gy = 0; gy < GobHeightInBytes && y + gy < height; gy++)
                        {
                            for (uint gx = 0; gx < GobWidthInBytes && x + gx < rowSize; gx += 16)
                            {
                                int count = (int)Math.Min(16, rowSize - (x + gx));

                                int swizzledOffset = gobAddress + (int)(isOrin
                                    ? GobOffsetOrin(gx, gy)
                                    : GobOffset(gx, gy));

                                int linearOffset = linearBase + (int)(gy * rowSize + gx);

                                if (deswizzle)
                                    source.Slice(swizzledOffset, count)
                                          .CopyTo(destination.Slice(linearOffset, count));
                                else
                                    source.Slice(linearOffset, count)
                                          .CopyTo(destination.Slice(swizzledOffset, count));
                            }
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Fast path that copies an entire 512-byte GOB using SIMD (Vector128).
        /// </summary>
        private static void CopyFullGob(
            bool deswizzle,
            ReadOnlySpan<byte> source, Span<byte> destination,
            int gobAddress, int linearBase, int rowSize,
            ushort[] gobTable)
        {
            int linearLength = (int)(GobHeightInBytes - 1) * rowSize + (int)GobWidthInBytes;

            if (deswizzle)
            {
                ref byte gob = ref MemoryMarshal.GetReference(source.Slice(gobAddress, (int)GobSizeInBytes));
                ref byte linear = ref MemoryMarshal.GetReference(destination.Slice(linearBase, linearLength));

                for (int y = 0; y < GobHeightInBytes; y++)
                {
                    for (int x = 0; x < 4; x++) // 4 × 16-byte chunks
                    {
                        Unsafe.WriteUnaligned(
                            ref Unsafe.Add(ref linear, y * rowSize + x * 16),
                            Unsafe.ReadUnaligned<Vector128<byte>>(
                                ref Unsafe.Add(ref gob, gobTable[y * 4 + x])));
                    }
                }
            }
            else
            {
                ref byte linear = ref MemoryMarshal.GetReference(source.Slice(linearBase, linearLength));
                ref byte gob = ref MemoryMarshal.GetReference(destination.Slice(gobAddress, (int)GobSizeInBytes));

                for (int y = 0; y < GobHeightInBytes; y++)
                {
                    for (int x = 0; x < 4; x++)
                    {
                        Unsafe.WriteUnaligned(
                            ref Unsafe.Add(ref gob, gobTable[y * 4 + x]),
                            Unsafe.ReadUnaligned<Vector128<byte>>(
                                ref Unsafe.Add(ref linear, y * rowSize + x * 16)));
                    }
                }
            }
        }

        // Tegra GOB addressing
        private static uint GobOffset(uint x, uint y)
        {
            return (x % 64 / 32) * 256
                 + (y % 8 / 2) * 64
                 + (x % 32 / 16) * 32
                 + (y % 2) * 16
                 + (x % 16);
        }

        // Orin variant
        private static uint GobOffsetOrin(uint x, uint y)
        {
            return (x % 64 / 32) * 256
                 + (y % 8 / 4) * 128
                 + (x % 32 / 16) * 64
                 + (y % 4) * 16
                 + (x % 16);
        }
    }
}
