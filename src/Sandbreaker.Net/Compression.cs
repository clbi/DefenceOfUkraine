using System.IO.Compression;

namespace Sandbreaker.Net;

internal static class Compression
{
    /// <summary>Far more than any match needs, so that a broken file cannot fill the memory.</summary>
    private const int MaxSize = 64 * 1024 * 1024;

    public static byte[] Pack(byte[] data)
    {
        using var packed = new MemoryStream();
        using (var deflate = new DeflateStream(packed, CompressionLevel.Fastest))
        {
            deflate.Write(data);
        }
        return packed.ToArray();
    }

    /// <summary>Throws <see cref="InvalidDataException"/> when the data is damaged.</summary>
    public static byte[] Unpack(byte[] packed)
    {
        using var deflate = new DeflateStream(new MemoryStream(packed), CompressionMode.Decompress);
        using var data = new MemoryStream();
        byte[] buffer = new byte[64 * 1024];
        int count;
        while ((count = deflate.Read(buffer)) > 0)
        {
            data.Write(buffer, 0, count);
            if (data.Length > MaxSize)
            {
                throw new InvalidDataException("The packed data is too large.");
            }
        }
        return data.ToArray();
    }
}
