using ImageLibrary.Interfaces;
using ImageLibrary.Utils;
using System.Runtime.InteropServices;

namespace ImageLibrary.Formats.Encoders
{
    /// <summary>
    /// An rgba encoder/decoder.
    /// </summary>
    public class Rgba16F : ImageEncoder, IImageEncoderFloat
    {
        public uint BitsPerPixel => BytesPerPixel * 8;
        public uint BlockWidth => 1;
        public uint BlockHeight => 1;
        public uint BlockDepth => 1;
        public uint BytesPerPixel => GetChannelCount(Channels) * 2;
        public ChannelLayout Channels { get; }

        public Rgba16F(ChannelLayout channels)
        {
            this.Channels = channels;
        }

        public uint CalculateSize(uint width, uint height)
            => width * height * BytesPerPixel;

        public byte[] Decode(byte[] data, uint width, uint height)
        {
            return ByteUtil.ConvertFloatToBytes(DecodeFloats(data, width, height));
        }

        public byte[] Encode(byte[] data, uint width, uint height)
        {
            return EncodeFloats(ByteUtil.ConvertBytesToFloat(data), width, height);
        }

        public float[] DecodeFloats(byte[] data, uint width, uint height)
        {
            if (data == null || data.Length == 0)
                return new float[width * height * 4];

            var channelCount = (int)GetChannelCount(this.Channels);
            float[] output = new float[width * height * 4];

            var srcU16 = MemoryMarshal.Cast<byte, ushort>(data);
            int srcIndex = 0;
            int dstIndex = 0;

            for (int i = 0; i < width * height; i++)
            {
                output[dstIndex + 0] = channelCount >= 1 ? (float)BitConverter.UInt16BitsToHalf(srcU16[srcIndex]) : 0f;
                output[dstIndex + 1] = channelCount >= 2 ? (float)BitConverter.UInt16BitsToHalf(srcU16[srcIndex + 1]) : 0f;
                output[dstIndex + 2] = channelCount >= 3 ? (float)BitConverter.UInt16BitsToHalf(srcU16[srcIndex + 2]) : 0f;
                output[dstIndex + 3] = channelCount >= 4 ? (float)BitConverter.UInt16BitsToHalf(srcU16[srcIndex + 3]) : 1f;

                srcIndex += (int)channelCount;
                dstIndex += 4;
            }

            return output;
        }

        public byte[] EncodeFloats(float[] data, uint width, uint height)
        {
            byte[] output = new byte[CalculateSize(width, height)];
            var dstU16 = MemoryMarshal.Cast<byte, ushort>(output.AsSpan());
            var channelCount = (int)GetChannelCount(this.Channels);

            int srcIndex = 0;
            int dstIndex = 0;

            for (int i = 0; i < width * height; i++)
            {
                float r = data[srcIndex + 0];
                float g = data[srcIndex + 1];
                float b = data[srcIndex + 2];
                float a = data[srcIndex + 3];

                if (channelCount >= 1) dstU16[dstIndex + 0] = BitConverter.HalfToUInt16Bits((Half)r);
                if (channelCount >= 2) dstU16[dstIndex + 1] = BitConverter.HalfToUInt16Bits((Half)g);
                if (channelCount >= 3) dstU16[dstIndex + 2] = BitConverter.HalfToUInt16Bits((Half)b);
                if (channelCount >= 4) dstU16[dstIndex + 3] = BitConverter.HalfToUInt16Bits((Half)a);

                srcIndex += 4;
                dstIndex += (int)channelCount;
            }

            return output;
        }

        private static uint GetChannelCount(ChannelLayout layout) => layout switch
        {
            ChannelLayout.R => 1u,
            ChannelLayout.RG => 2u,
            ChannelLayout.RGBA => 4u,
            _ => throw new NotSupportedException($"Unsupported channel layout {layout}")
        };
    }
}
