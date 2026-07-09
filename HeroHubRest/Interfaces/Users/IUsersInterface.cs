using SharedModels.DTO;
using SharedModels.DTO.Dealers;

namespace HeroHubRest.Interfaces.Users
{
    public interface IUsersInterface
    {
        Task<List<dto_AllUsers>> GetAllUsersAsync();
        Task<UserProfileDto> GetUserProfileAsync(string userId);
        Task<bool> UpdateUserProfileAsync(UserProfileDto profile);
        Task<(string? Token, string? UserID)> AddUserProfileAsync(NewUserProfileDto profile);
        Task<bool> UpdateUserProfilePasswordAsync(string Password, UserProfileDto profile);
        Task<bool> ChangePasswordAsync(string userId, PasswordChangeDto passwordChange);

        Task<bool> ValidateResetTokenAsync(string token);
        Task<bool> ResetPasswordAsync(PasswordResetSubmitDto submitDto);
        Task<string?> GenerateResetTokenAsync(string userId);
        Task<bool> DisableUserAsync(string userId);

        Task<bool> AddUserToHierarchyAsync(UserHierarchyRequestDto request);
        Task<bool> RemoveUserFromHierarchyAsync(string parentId, string childId);
        Task<List<HierarchyNodeDto>> GetUserHierarchyAsync(string userId, bool getChildren = true);
        Task<HierarchyMapDto?> GetHierarchyMapAsync(string userId);
        Task<string?> GetRepNameFromHierarchyAsync(string userId);
        Task<List<DealerDto>> GetHierarchyDealersAsync(string userId);
        Task<string?> GetUserNameByRepCodeAsync(string repCode);
        Task<List<dto_AllUsers>> CheckCodeExistsAsync(string code, string? excludeUserId);

        Task<List<RepMonitoringAccountDto>> GetAssignedAccountsAsync(string repUserId, bool missingCommentsOnly);
        Task<List<RepCommentDto>> GetCommentHistoryAsync(string accountUserId);
        Task<bool> AddCommentAsync(RepCommentDto commentDto);
        Task<bool> ExecuteCommentsMonthEndAsync(string monthEnd);
    }
}

