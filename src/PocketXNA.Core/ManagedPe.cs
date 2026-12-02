namespace PocketXNA.Core;

/// <summary>Détecte si un fichier PE contient du code .NET IL (en-tête CLR présent).</summary>
public static class ManagedPe
{
    public static bool IsManaged(string path)
    {
        try
        {
            using var br = new BinaryReader(File.OpenRead(path));
            if (br.ReadUInt16() != 0x5A4D) return false;          // "MZ"
            br.BaseStream.Position = 0x3C;
            int pe = br.ReadInt32();
            br.BaseStream.Position = pe;
            if (br.ReadUInt32() != 0x00004550) return false;      // "PE\0\0"
            br.BaseStream.Position = pe + 24;
            ushort magic = br.ReadUInt16();
            int dataDirs = pe + 24 + (magic == 0x10B ? 96 : 112);
            br.BaseStream.Position = dataDirs + 14 * 8 + 4;       // CLR header size
            return br.ReadUInt32() > 0;
        }
        catch (Exception e) when (e is IOException or EndOfStreamException) { return false; }
    }
}
