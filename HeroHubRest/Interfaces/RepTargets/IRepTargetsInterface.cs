using SharedModels.DTO;

namespace HeroHubRest.Interfaces.RepTargets
{
    public interface IRepTargetsInterface
    {
        Task<List<RepTargetDto>> GetRepTargetsAsync(string repCode);
        Task<RepTargetDto?> GetRepTargetByIdAsync(int targetId);
        Task<bool> AddRepTargetAsync(RepTargetDto target);
        Task<bool> UpdateRepTargetAsync(RepTargetDto target);
        Task<bool> DeleteRepTargetAsync(int targetId);
    }
}
