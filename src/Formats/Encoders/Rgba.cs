using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using ImageLibrary.Interfaces;

namespace ImageLibrary.Formats.Encoders
{
    /// <summary>
    /// An rgba encoder/decoder.
    /// </summary>
    public class Rgba : ImageEncoder
    {
        public EncoderType EncoderType = EncoderType.Unorm;

        public bool IsLuminance = false;

        public bool BitOrderReversed = false;

        public string ChannelOrder = "RGBA";

        public uint BitsPerPixel => (uint)(R + G + B + A);
        public uint BlockWidth { get; } = 1;
        public uint BlockHeight { get; } = 1;
        public uint BlockDepth { get; } = 1;

        public byte R;
        public byte G;
        public byte B;
        public byte A;

        public Rgba(EncoderType type, byte r, byte g = 0, byte b = 0, byte a = 0)
        {
            this.EncoderType = type;
            R = r;
            G = g;
            B = b;
            A = a;
        }

        public uint CalculateSize(uint width, uint height)
        {
            var bitsPerPixel = (uint)(R + G + B + A);
            uint bytesPerPixel = (bitsPerPixel + 7) / 8;

            return width * height * bytesPerPixel;
        }

        public byte[] Decode(byte[] data, uint width, uint height)
        {
            if (data.Length == 0) return new byte[width * height * 4];

            byte[] output = new byte[width * height * 4];

            var bitsPerPixel = (int)(R + G + B + A);
            int bytesPerPixel = (bitsPerPixel + 7) / 8;

            int pixelIndex = 0;
            int dataIndex = 0;

            for (uint y = 0; y < height; y++)
            {
                for (uint x = 0; x < width; x++)
                {
                    byte r = ExtractChannel(ReadBits(data, dataIndex, 0, R), R);
                    byte g = ExtractChannel(ReadBits(data, dataIndex, R, G), G);
                    byte b = ExtractChannel(ReadBits(data, dataIndex, R + G, B), B);
                    byte a = ExtractChannel(ReadBits(data, dataIndex, R + G + B, A), A);
                    dataIndex += bytesPerPixel;

                    output[pixelIndex + 0] = 0;
                    output[pixelIndex + 1] = 0;
                    output[pixelIndex + 2] = 0;
                    output[pixelIndex + 3] = 255;

                    for (int i = 0; i < ChannelOrder.Length; i++)
                    {
                        switch (ChannelOrder[i])
                        {
                            case 'R': output[pixelIndex + i] = r; break;
                            case 'G': output[pixelIndex + i] = g; break;
                            case 'B': output[pixelIndex + i] = b; break;
                            case 'A': output[pixelIndex + i] = (byte)(A == 0 ? 255 : a); break;
                            default: output[pixelIndex + i] = 255; break;
                        }
                    }
                    pixelIndex += 4;
                }
            }

            return output;
        }

        private static ulong ReadBits(byte[] data, int pixelOffset, int bitOffset, int bitCount)
        {
            if (bitCount == 0) return 0;

            int first = bitOffset / 8;
            int last = (bitOffset + bitCount - 1) / 8;
            ulong value = 0;
            for (int i = last; i >= first; i--)
                value = value << 8 | data[pixelOffset + i];
            return value >> (bitOffset % 8) & Mask(bitCount);
        }

        private static void WriteBits(byte[] data, int pixelOffset, int bitOffset, int bitCount, ulong value)
        {
            if (bitCount == 0) return;

            value = (value & Mask(bitCount)) << (bitOffset % 8);
            int first = bitOffset / 8;
            int last = (bitOffset + bitCount - 1) / 8;
            for (int i = first; i <= last; i++)
            {
                data[pixelOffset + i] |= (byte)value;
                value >>= 8;
            }
        }

        private static ulong Mask(int bitCount) => bitCount >= 64 ? ulong.MaxValue : (1UL << bitCount) - 1;

        private byte ExtractChannel(ulong channelData, int bitCount)
        {
            if (bitCount == 0) return 0;

            switch (EncoderType)
            {
                case EncoderType.Uint when bitCount >= 8:
                    return (byte)Math.Min(channelData, 255UL);
                case EncoderType.Int:
                    return (byte)Math.Clamp(SignExtend(channelData, bitCount), 0L, 255L);
                case EncoderType.Snorm:
                    {
                        long maxPositiveValue = (1L << bitCount - 1) - 1;
                        long signedValue = Math.Max(SignExtend(channelData, bitCount), -maxPositiveValue);
                        return (byte)((signedValue + maxPositiveValue) * 255 / (2 * maxPositiveValue));
                    }
            }

            if (bitCount == 32)
            {
                float value = BitConverter.Int32BitsToSingle((int)(uint)channelData);
                return (byte)(Math.Clamp(float.IsNaN(value) ? 0f : value, 0f, 1f) * 255);
            }
            if (bitCount > 8)
            {
                ulong max = Mask(bitCount);
                return (byte)((channelData * 255UL + max / 2) / max);
            }
            return (byte)(channelData * 255 / Mask(bitCount));
        }

        private static long SignExtend(ulong value, int bitCount)
        {
            long signedValue = (long)value;
            if ((value >> (bitCount - 1) & 1) != 0)
                signedValue -= 1L << bitCount;
            return signedValue;
        }

        public byte[] Encode(byte[] data, uint width, uint height)
        {
            int bitsPerPixel = R + G + B + A;
            int bytesPerPixel = (bitsPerPixel + 7) / 8;

            byte[] output = new byte[width * height * bytesPerPixel];

            int pixelIndex = 0;
            int dataIndex = 0;
            for (uint y = 0; y < height; y++)
            {
                for (uint x = 0; x < width; x++)
                {
                    byte r = GetChannel(data, pixelIndex, 0);
                    byte g = GetChannel(data, pixelIndex, 1);
                    byte b = GetChannel(data, pixelIndex, 2);
                    byte a = GetChannel(data, pixelIndex, 3);

                    if (IsLuminance)
                    {
                        byte luminance = L4.CalculateLuminance(data, pixelIndex, 255);
                        r = luminance;
                        g = luminance;
                        b = luminance;
                        a = 255;
                    }

                    WriteBits(output, dataIndex, 0, R, PackChannel(r, R));
                    WriteBits(output, dataIndex, R, G, PackChannel(g, G));
                    WriteBits(output, dataIndex, R + G, B, PackChannel(b, B));
                    WriteBits(output, dataIndex, R + G + B, A, PackChannel(a, A));

                    dataIndex += bytesPerPixel;
                    pixelIndex += 4;
                }
            }
            return output;
        }

        private ulong PackChannel(byte value, int bitCount)
        {
            if (bitCount == 0) return 0;

            switch (EncoderType)
            {
                case EncoderType.Uint when bitCount >= 8:
                    return Math.Min(value, Mask(bitCount));
                case EncoderType.Int:
                    return (ulong)Math.Min(value, (1L << bitCount - 1) - 1);
                case EncoderType.Snorm:
                    {
                        long maxPositiveValue = (1L << bitCount - 1) - 1;
                        long signedValue = value * (2 * maxPositiveValue) / 255 - maxPositiveValue;
                        signedValue = Math.Max(-maxPositiveValue - 1, Math.Min(maxPositiveValue, signedValue));
                        return (ulong)signedValue & Mask(bitCount);
                    }
            }

            if (bitCount == 32)
                return (uint)BitConverter.SingleToInt32Bits(value / 255f);
            return (value * Mask(bitCount) + 127) / 255;
        }

        public override string ToString()
        {
            string text = "";
            if (R != 0) text += "R";
            if (G != 0) text += "G";
            if (B != 0) text += "B";
            if (A != 0) text += "A";

            if (R != 0) text += R;
            if (G != 0) text += G;
            if (B != 0) text += B;
            if (A != 0) text += A;

            return $"{text}_{this.EncoderType}";
        }

        private byte GetChannel(byte[] input, int pixelIndex, int channelIndex)
        {
            if (ChannelOrder.Length <= channelIndex) return 0;

            switch (ChannelOrder[channelIndex])
            {
                case 'R': return input[pixelIndex + 0];
                case 'G': return input[pixelIndex + 1];
                case 'B': return input[pixelIndex + 2];
                case 'A': return input[pixelIndex + 3];
                default: return 255;
            }
        }
    }
}
