using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Serialization;

namespace RobotPlanet.Core.Storage
{
    public class XmlWorldStorage : IWorldStorage
    {
        private static readonly XmlSerializer Serializer =
            new(typeof(WorldDto));

        public async Task SaveAsync(
            WorldDto world,
            string path,
            CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(world);

            using MemoryStream stream = new();

            XmlWriterSettings settings = new()
            {
                Indent = true
            };

            using (XmlWriter writer = XmlWriter.Create(stream, settings))
            {
                Serializer.Serialize(writer, world);
            }

            await FileStorageHelper.WriteAtomicallyAsync(
                path,
                stream.ToArray(),
                token);
        }

        public async Task<WorldDto> LoadAsync(
            string path,
            CancellationToken token = default)
        {
            byte[] xml = await FileStorageHelper.ReadAsync(path, token);

            using MemoryStream stream = new(xml);

            XmlReaderSettings settings = new()
            {
                DtdProcessing = DtdProcessing.Prohibit
            };

            try
            {
                using XmlReader reader = XmlReader.Create(stream, settings);

                if (!Serializer.CanDeserialize(reader))
                {
                    throw new WorldDataException(
                        "XML-fail ei ole Robot Planeti maailma fail.");
                }

                return Serializer.Deserialize(reader) as WorldDto
                    ?? throw new WorldDataException(
                        "XML-fail ei sisalda maailma andmeid.");
            }
            catch (XmlException exception)
            {
                throw new WorldDataException(
                    "Fail ei ole korrektne XML-fail.",
                    exception);
            }
            catch (InvalidOperationException exception)
            {
                // XmlSerializer pakib vormingu vead InvalidOperationException-isse.
                throw new WorldDataException(
                    "XML-faili sisu ei vasta Robot Planeti vormingule.",
                    exception);
            }
        }
    }
}
