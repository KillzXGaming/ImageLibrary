﻿using AstcEncoder;
using ImageLibrary.Interfaces;
using System;
using System.Threading.Tasks;

namespace ImageLibrary.Formats.Encoders
{
    /// <summary>
    /// ASTC encoding and decoding with astcenc.
    /// </summary>
    public class AstcEnc : IImageCodec
    {
        public bool CanUse(ImageEncoder encoder) => encoder is Astc && AstcEncHelper.IsValid;

        public byte[] Decode(ImageEncoder encoder, byte[] data, uint width, uint height)
        {
            var astc = (Astc)encoder;
            var context = CreateContext(astc, AstcencFlags.DecompressOnly, 1);
            try
            {
                byte[] output = new byte[width * height * 4];
                var image = CreateImage(output, width, height);
                Check(Astcenc.AstcencDecompressImage(context, data, ref image, Swizzle, 0), "decompress");
                return output;
            }
            finally
            {
                Astcenc.AstcencContextFree(context);
            }
        }

        public byte[] Encode(ImageEncoder encoder, byte[] data, uint width, uint height)
        {
            var astc = (Astc)encoder;
            uint blocksX = (width + astc.BlockWidth - 1) / astc.BlockWidth;
            uint blocksY = (height + astc.BlockHeight - 1) / astc.BlockHeight;
            byte[] output = new byte[blocksX * blocksY * 16];

            uint threads = (uint)Math.Clamp(Environment.ProcessorCount, 1, 16);
            var context = CreateContext(astc, 0, threads);
            try
            {
                var image = CreateImage(data, width, height);
                var errors = new AstcencError[threads];
                Parallel.For(0, (int)threads, new ParallelOptions { MaxDegreeOfParallelism = (int)threads }, i =>
                {
                    var threadImage = image;
                    errors[i] = Astcenc.AstcencCompressImage(context, ref threadImage, Swizzle, output, (uint)i);
                });
                foreach (var error in errors)
                    Check(error, "compress");
                return output;
            }
            finally
            {
                Astcenc.AstcencContextFree(context);
            }
        }

        static readonly AstcencSwizzle Swizzle = new AstcencSwizzle()
        {
            r = AstcencSwz.AstcencSwzR,
            g = AstcencSwz.AstcencSwzG,
            b = AstcencSwz.AstcencSwzB,
            a = AstcencSwz.AstcencSwzA,
        };

        static AstcencContext CreateContext(Astc astc, AstcencFlags flags, uint threads)
        {
            var profile = AstcencProfile.AstcencPrfLdr;
            Check(Astcenc.AstcencConfigInit(profile, astc.BlockWidth, astc.BlockHeight, astc.BlockDepth,
                Astcenc.AstcencPreMedium, flags, out AstcencConfig config), "config");
            Check(Astcenc.AstcencContextAlloc(ref config, threads, out AstcencContext context), "context");
            return context;
        }

        static AstcencImage CreateImage(byte[] rgba, uint width, uint height)
        {
            AstcencImage image;
            image.dimX = width;
            image.dimY = height;
            image.dimZ = 1;
            image.dataType = AstcencType.AstcencTypeU8;
            image.data = new byte[][] { rgba };
            return image;
        }

        static void Check(AstcencError error, string step)
        {
            if ((int)error != 0)
                throw new Exception($"[astcenc] {step}: {Astcenc.GetErrorString(error)}");
        }
    }

    /// <summary>
    /// Whether astcenc can be used
    /// </summary>
    static class AstcEncHelper
    {
        public static readonly bool IsValid = Check();

        static bool Check()
        {
            try
            {
                return (int)Astcenc.AstcencConfigInit(AstcencProfile.AstcencPrfLdr, 4, 4, 1, Astcenc.AstcencPreFast, 0, out _) == 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"astcenc is not available: {ex.Message}");
                return false;
            }
        }
    }
}
