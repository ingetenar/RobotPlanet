using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace RobotPlanet.Core.Storage
{
    public class JsonWorldStorage : IWorldStorage
    {
        private static readonly JsonSerializerOptions Options = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        public async Task SaveAsync(
            WorldDto world,
            string path,
            CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(world);

            byte[] json = JsonSerializer.SerializeToUtf8Bytes(world, Options);

            await FileStorageHelper.WriteAtomicallyAsync(path, json, token);
        }

        public async Task<WorldDto> LoadAsync(
            string path,
            CancellationToken token = default)
        {
            byte[] json = await FileStorageHelper.ReadAsync(path, token);

            try
            {
                WorldDto? world =
                    JsonSerializer.Deserialize<WorldDto>(json, Options);

                return world ?? throw new WorldDataException(
                    "JSON-fail ei sisalda maailma andmeid.");
            }
            catch (JsonException exception)
            {
                throw new WorldDataException(
                    "Fail ei ole korrektne Robot Planeti JSON-fail.",
                    exception);
            }
        }
    }
}
