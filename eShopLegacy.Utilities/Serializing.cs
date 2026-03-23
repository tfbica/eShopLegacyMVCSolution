using System.IO;
using System.Runtime.Serialization.Formatters.Binary;

namespace eShopLegacy.Utilities
{
    public class Serializing
    {
        public Stream SerializeBinary(object input)
        {
            var stream = new MemoryStream();
#pragma warning disable SYSLIB0011
            var binaryFormatter = new BinaryFormatter();
#pragma warning restore SYSLIB0011
            binaryFormatter.Serialize(stream, input);
            stream.Seek(0, SeekOrigin.Begin);
            return stream;
        }

        public object DeserializeBinary(Stream stream)
        {
#pragma warning disable SYSLIB0011
            var binaryFormatter = new BinaryFormatter();
#pragma warning restore SYSLIB0011
            stream.Seek(0, SeekOrigin.Begin);
            return binaryFormatter.Deserialize(stream);
        }
    }
}
