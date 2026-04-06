using System.Buffers.Binary;
using System.Text;

namespace Homework.IO.Core;

public sealed record Product(int Id, double Price, string Name, string Category = "(none)");

public static class ProductBinaryStore
{
    private const string Magic = "MAGC";

    public static void Write(string path, IReadOnlyList<Product> products, int version, bool bigEndianIds = false)
    {
        using var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read);
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: false);

        writer.Write(Encoding.ASCII.GetBytes(Magic));
        writer.Write(version);

        foreach (var product in products)
        {
            WriteId(writer, product.Id, bigEndianIds);
            writer.Write(product.Price);
            writer.Write(product.Name);
            if (version >= 2)
            {
                writer.Write(product.Category);
            }
        }
    }

    public static IReadOnlyList<Product> Read(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: false);

        var magic = Encoding.ASCII.GetString(reader.ReadBytes(4));
        if (magic != Magic)
        {
            throw new InvalidDataException("Invalid file signature. Expected MAGC.");
        }

        var version = reader.ReadInt32();
        if (version is not 1 and not 2)
        {
            throw new InvalidDataException($"Unsupported version: {version}.");
        }

        var list = new List<Product>();
        while (stream.Position < stream.Length)
        {
            var id = reader.ReadInt32();
            var price = reader.ReadDouble();
            var name = reader.ReadString();
            var category = version >= 2 ? reader.ReadString() : "(none)";
            list.Add(new Product(id, price, name, category));
        }

        return list;
    }

    private static void WriteId(BinaryWriter writer, int id, bool bigEndian)
    {
        if (!bigEndian)
        {
            writer.Write(id);
            return;
        }

        Span<byte> bytes = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(bytes, id);
        writer.Write(bytes);
    }
}
