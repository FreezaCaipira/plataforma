namespace Plataforma.Pix;

/// <summary>CRC-16/CCITT-FALSE (polinômio 0x1021, valor inicial 0xFFFF) usado no campo 63 do BR Code.</summary>
internal static class PixCrc16
{
    internal static ushort Compute(ReadOnlySpan<byte> data)
    {
        ushort crc = 0xFFFF;
        foreach (var b in data)
        {
            crc ^= (ushort)(b << 8);
            for (var i = 0; i < 8; i++)
            {
                crc = (crc & 0x8000) != 0
                    ? (ushort)((crc << 1) ^ 0x1021)
                    : (ushort)(crc << 1);
            }
        }

        return crc;
    }
}
