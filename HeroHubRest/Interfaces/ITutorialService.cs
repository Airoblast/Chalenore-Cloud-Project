using HeroHubRest.DTO;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace HeroHubRest.Interfaces
{
    public interface ITutorialService
    {
        // Tutorial (Series/Course) Operations
        Task<IEnumerable<TutorialDto>> GetAllTutorialsAsync();
        Task<TutorialDto?> GetTutorialByIdAsync(int id);
        Task<TutorialDto> CreateTutorialAsync(CreateTutorialDto createDto);
        Task<bool> DeleteTutorialAsync(int id);

        // Section Operations
        Task<IEnumerable<TutorialSectionDto>> GetAllSectionsAsync();
        Task<TutorialSectionDto?> GetSectionByIdAsync(int sectionId);
        Task<TutorialSectionDto> AddSectionAsync(CreateTutorialSectionDto sectionDto, Stream? thumbnailStream, string? thumbnailName, Stream? videoStream, string? videoName);
        Task<bool> DeleteSectionAsync(int sectionId);

        // User / Client Section Progress Tracking
        Task<bool> UpdateProgressAsync(string userId, int sectionId, int positionSeconds, bool isCompleted);
        Task<int> GetProgressAsync(string userId, int sectionId);
    }
}
