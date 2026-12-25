using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace MindAttic.Browser.UiHost;

/// <summary>
/// A PNG as Electron writes one (8 bits a channel, RGB or RGBA, not interlaced), checked and cropped without WPF or
/// System.Drawing. Only the pixels are taken over: anything else in the file, or after it, is left behind.
/// </summary>
internal sealed class PngPicture
{
    public const int MaxSide = 16384;
    public const long MaxPixels = 64L * 1024 * 1024;

    private static readonly byte[] Signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly uint[] CrcTable = [.. Enumerable.Range(0, 256).Select(n => CrcOf((uint)n))];

    private readonly MemoryStream compressed;
    private readonly int bytesPerPixel;

    private PngPicture(int width, int height, int bytesPerPixel, MemoryStream compressed) =>
        (Width, Height, this.bytesPerPixel, this.compressed) = (width, height, bytesPerPixel, compressed);

    public int Width { get; }
    public int Height { get; }

    /// <summary>Reads the file's structure; the pixels are read by <see cref="Crop"/>. Throws an
    /// <see cref="InvalidDataException"/> for anything but such a PNG.</summary>
    public static PngPicture Parse(ReadOnlySpan<byte> file)
    {
        if (!file.StartsWith(Signature)) throw new InvalidDataException("It is not a PNG.");
        var rest = file[Signature.Length..];
        (int Width, int Height, int BytesPerPixel)? header = null;
        var compressed = new MemoryStream();
        while (true)
        {
            if (rest.Length < 12) throw new InvalidDataException("The PNG is cut short.");
            var length = BinaryPrimitives.ReadUInt32BigEndian(rest);
            if (length > (uint)(rest.Length - 12)) throw new InvalidDataException("The PNG is cut short.");
            var typeAndData = rest.Slice(4, 4 + (int)length);
            if (BinaryPrimitives.ReadUInt32BigEndian(rest[(8 + (int)length)..]) != Crc(typeAndData))
                throw new InvalidDataException("The PNG is damaged.");
            var type = typeAndData[..4];
            var data = typeAndData[4..];
            rest = rest[(12 + (int)length)..];

            if (header is null)
            {
                if (!type.SequenceEqual("IHDR"u8)) throw new InvalidDataException("The PNG has no header.");
                header = Header(data);
            }
            else if (type.SequenceEqual("IDAT"u8)) compressed.Write(data);
            else if (type.SequenceEqual("IEND"u8)) break;
        }
        compressed.Position = 0;
        return new PngPicture(header.Value.Width, header.Value.Height, header.Value.BytesPerPixel, compressed);
    }

    private static (int Width, int Height, int BytesPerPixel) Header(ReadOnlySpan<byte> data)
    {
        if (data.Length != 13) throw new InvalidDataException("The PNG has no header.");
        var width = BinaryPrimitives.ReadUInt32BigEndian(data);
        var height = BinaryPrimitives.ReadUInt32BigEndian(data[4..]);
        if (width is 0 or > MaxSide || height is 0 or > MaxSide || (long)width * height > MaxPixels)
            throw new InvalidDataException("The picture is empty or too large.");
        var (depth, color, compression, filter, interlace) = (data[8], data[9], data[10], data[11], data[12]);
        if (depth != 8 || color is not (2 or 6) || compression != 0 || filter != 0 || interlace != 0)
            throw new InvalidDataException("Only an RGB or RGBA PNG with 8 bits a channel, not interlaced, can be saved.");
        return ((int)width, (int)height, color == 6 ? 4 : 3);
    }

    /// <summary>
    /// The part of the picture inside <paramref name="box"/>, which must lie in it, as a new PNG. Can be done once. Throws
    /// an <see cref="InvalidDataException"/> when the pixels are damaged or missing.
    /// </summary>
    public byte[] Crop(PixelBox box)
    {
        var rowBytes = Width * bytesPerPixel;
        var (left, kept) = (box.X * bytesPerPixel, box.Width * bytesPerPixel);
        var (row, above) = (new byte[rowBytes], new byte[rowBytes]);
        var filtered = new byte[kept + 1];
        filtered[0] = 2; // each row is written as its difference from the one above, which packs a page well

        var packed = new MemoryStream();
        using (var output = new ZLibStream(packed, CompressionLevel.Optimal, leaveOpen: true))
        using (var input = new ZLibStream(compressed, CompressionMode.Decompress))
        {
            try
            {
                for (var y = 0; y < box.Bottom; y++)
                {
                    var filter = input.ReadByte();
                    input.ReadExactly(row);
                    Unfilter(filter, row, above);
                    if (y >= box.Y)
                    {
                        for (var i = 0; i < kept; i++)
                            filtered[i + 1] = (byte)(row[left + i] - (y == box.Y ? 0 : above[left + i]));
                        output.Write(filtered);
                    }
                    (row, above) = (above, row);
                }
            }
            catch (EndOfStreamException ex)
            {
                throw new InvalidDataException("The PNG is cut short.", ex);
            }
        }

        var file = new MemoryStream();
        file.Write(Signature);
        var header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, box.Width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), box.Height);
        header[8] = 8;
        header[9] = (byte)(bytesPerPixel == 4 ? 6 : 2);
        WriteChunk(file, "IHDR", header);
        WriteChunk(file, "IDAT", packed.GetBuffer().AsSpan(0, (int)packed.Length));
        WriteChunk(file, "IEND", []);
        return file.ToArray();
    }

    /// <summary>Undoes the PNG row filter in place; <paramref name="above"/> is the row before, all zero for the first.</summary>
    private void Unfilter(int filter, byte[] row, byte[] above)
    {
        for (var i = 0; i < row.Length; i++)
        {
            int before = i >= bytesPerPixel ? row[i - bytesPerPixel] : 0;
            int up = above[i];
            int beforeUp = i >= bytesPerPixel ? above[i - bytesPerPixel] : 0;
            row[i] += (byte)(filter switch
            {
                0 => 0,
                1 => before,
                2 => up,
                3 => (before + up) / 2,
                4 => Paeth(before, up, beforeUp),
                _ => throw new InvalidDataException("The PNG is damaged."),
            });
        }
    }

    private static int Paeth(int before, int up, int beforeUp)
    {
        var estimate = before + up - beforeUp;
        var (toBefore, toUp, toBeforeUp) = (Math.Abs(estimate - before), Math.Abs(estimate - up), Math.Abs(estimate - beforeUp));
        return toBefore <= toUp && toBefore <= toBeforeUp ? before : toUp <= toBeforeUp ? up : beforeUp;
    }

    private static void WriteChunk(MemoryStream file, string type, ReadOnlySpan<byte> data)
    {
        var typeAndData = new byte[4 + data.Length];
        Encoding.ASCII.GetBytes(type, typeAndData);
        data.CopyTo(typeAndData.AsSpan(4));
        Span<byte> number = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
        file.Write(number);
        file.Write(typeAndData);
        BinaryPrimitives.WriteUInt32BigEndian(number, Crc(typeAndData));
        file.Write(number);
    }

    private static uint Crc(ReadOnlySpan<byte> data)
    {
        var crc = uint.MaxValue;
        foreach (var b in data) crc = CrcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);
        return ~crc;
    }

    private static uint CrcOf(uint value)
    {
        for (var bit = 0; bit < 8; bit++) value = (value & 1) != 0 ? 0xEDB88320 ^ (value >> 1) : value >> 1;
        return value;
    }
}
