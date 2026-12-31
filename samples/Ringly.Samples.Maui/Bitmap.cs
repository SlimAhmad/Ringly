namespace Ringly.Samples;

internal static class Bitmap
{
    // Puts a bitmap header in front of the raw pixels, so that no imaging library is needed. Rows
    // go bottom first, the only order that Android reads reliably.
    public static byte[] Build(int width, int height, byte[] bgrSample)
    {
        const int HeaderSize = 54;
        int rowSize = ((width * 3) + 3) / 4 * 4;
        var bitmap = new byte[HeaderSize + (rowSize * height)];
        bitmap[0] = (byte)'B';
        bitmap[1] = (byte)'M';
        BitConverter.TryWriteBytes(bitmap.AsSpan(2), bitmap.Length);
        BitConverter.TryWriteBytes(bitmap.AsSpan(10), HeaderSize);
        BitConverter.TryWriteBytes(bitmap.AsSpan(14), 40);
        BitConverter.TryWriteBytes(bitmap.AsSpan(18), width);
        BitConverter.TryWriteBytes(bitmap.AsSpan(22), height);
        BitConverter.TryWriteBytes(bitmap.AsSpan(26), (short)1);
        BitConverter.TryWriteBytes(bitmap.AsSpan(28), (short)24);
        BitConverter.TryWriteBytes(bitmap.AsSpan(34), rowSize * height);

        for (int row = 0; row < height; row++)
        {
            Array.Copy(
                sourceArray: bgrSample,
                sourceIndex: row * width * 3,
                destinationArray: bitmap,
                destinationIndex: HeaderSize + ((height - 1 - row) * rowSize),
                length: width * 3);
        }

        return bitmap;
    }
}
