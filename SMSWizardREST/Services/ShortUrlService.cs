using Dapper;
using DataBase;
using Microsoft.Data.SqlClient;
using SharedModels.DTO;
using SMSWizardREST.DTO;
using SMSWizardREST.Interfaces;

namespace SMSWizardREST.Services
{
    public class ShortUrlService : IShortUrlInterface
    {
        private readonly IConfiguration _configuration;

        public ShortUrlService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task<ServiceResponse<IEnumerable<ShortLinkDto>>> GetAllShortLinksAsync()
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<IEnumerable<ShortLinkDto>>();

            const string sql = @"
                SELECT ShortCode, DestinationUrl, CreatedDate, Clicks 
                FROM dbo.ShortLinks 
                ORDER BY CreatedDate DESC";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    var result = await connection.QueryAsync<ShortLinkDto>(sql);

                    response.Data = result;
                    response.Success = true;
                    response.Message = result.Any() ? "Short links retrieved successfully." : "No short links found.";
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error retrieving short links: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<ShortLinkDto>> GetShortLinkByCodeAsync(string shortCode)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<ShortLinkDto>();

            const string sql = @"
                SELECT ShortCode, DestinationUrl, CreatedDate, Clicks 
                FROM dbo.ShortLinks 
                WHERE ShortCode = @ShortCode";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    var result = await connection.QuerySingleOrDefaultAsync<ShortLinkDto>(sql, new { ShortCode = shortCode });

                    if (result != null)
                    {
                        response.Data = result;
                        response.Success = true;
                    }
                    else
                    {
                        response.Success = false;
                        response.Message = "Short link not found.";
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error retrieving short link: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<bool>> CreateShortLinkAsync(ShortLinkDto shortLinkDto)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();

            // Note: DB defaults handle CreatedDate and Clicks if not provided
            const string sql = @"
                INSERT INTO dbo.ShortLinks (ShortCode, DestinationUrl)
                VALUES (@ShortCode, @DestinationUrl)";

            try
            {
                // Basic validation
                if (string.IsNullOrWhiteSpace(shortLinkDto.ShortCode) || string.IsNullOrWhiteSpace(shortLinkDto.DestinationUrl))
                {
                    response.Success = false;
                    response.Message = "Short Code and Destination URL are required.";
                    return response;
                }

                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();

                    // Check for duplicate ShortCode first
                    var checkSql = "SELECT COUNT(1) FROM dbo.ShortLinks WHERE ShortCode = @ShortCode";
                    var exists = await connection.ExecuteScalarAsync<int>(checkSql, new { shortLinkDto.ShortCode });

                    if (exists > 0)
                    {
                        response.Success = false;
                        response.Message = $"The Short Code '{shortLinkDto.ShortCode}' already exists.";
                        return response;
                    }

                    int rowsAffected = await connection.ExecuteAsync(sql, new
                    {
                        shortLinkDto.ShortCode,
                        shortLinkDto.DestinationUrl
                    });

                    if (rowsAffected > 0)
                    {
                        response.Success = true;
                        response.Data = true;
                        response.Message = "Short link created successfully.";
                    }
                    else
                    {
                        response.Success = false;
                        response.Message = "Failed to create short link.";
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error creating short link: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<bool>> UpdateShortLinkAsync(string shortCode, ShortLinkDto shortLinkDto)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();

            const string sql = @"
                UPDATE dbo.ShortLinks 
                SET DestinationUrl = @DestinationUrl
                WHERE ShortCode = @ShortCode";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    int rowsAffected = await connection.ExecuteAsync(sql, new
                    {
                        DestinationUrl = shortLinkDto.DestinationUrl,
                        ShortCode = shortCode
                    });

                    if (rowsAffected > 0)
                    {
                        response.Success = true;
                        response.Data = true;
                        response.Message = "Short link updated successfully.";
                    }
                    else
                    {
                        response.Success = false;
                        response.Message = "Short link not found or no changes made.";
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error updating short link: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<bool>> DeleteShortLinkAsync(string shortCode)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();

            const string sql = "DELETE FROM dbo.ShortLinks WHERE ShortCode = @ShortCode";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    int rowsAffected = await connection.ExecuteAsync(sql, new { ShortCode = shortCode });

                    if (rowsAffected > 0)
                    {
                        response.Success = true;
                        response.Data = true;
                        response.Message = "Short link deleted successfully.";
                    }
                    else
                    {
                        response.Success = false;
                        response.Message = "Short link not found.";
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error deleting short link: {ex.Message}";
            }
            return response;
        }
    }
}
