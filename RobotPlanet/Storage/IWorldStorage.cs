using System.Threading;
using System.Threading.Tasks;

namespace RobotPlanet.Core.Storage
{
    public interface IWorldStorage
    {
        Task SaveAsync(
            WorldDto world,
            string path,
            CancellationToken token = default);

        Task<WorldDto> LoadAsync(
            string path,
            CancellationToken token = default);
    }
}
