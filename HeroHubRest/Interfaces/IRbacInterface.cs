using SharedModels.Model;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HeroHubRest.Interfaces
{
    public interface IRbacInterface
    {
        Task<List<string>> GetRolesAsync();
        Task<List<MenuItemDto>> GetAllMenuItemsAsync();
        Task<List<MenuItemDto>> GetAuthorizedMenuAsync(List<string> roles, string userId);
        Task<long> CreateMenuItemAsync(MenuItemDto item);
        Task<bool> UpdateMenuItemAsync(MenuItemDto item);
        Task<bool> DeleteMenuItemAsync(long id);
        Task<List<ReportAdminListDto>> GetAllReportsAsync();
        Task<RbacPermissionsDto> GetPermissionsAsync(string role);
        Task<bool> SavePermissionsAsync(RbacSavePermissionsDto dto);
    }
}
