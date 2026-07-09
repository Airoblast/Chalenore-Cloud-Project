using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Threading.Tasks;
using Dapper;
using HeroHubRest.Classes;
using HeroHubRest.Interfaces.Dealer;
using SharedModels.DTO;
using SharedModels.DTO.Dealers;

namespace HeroHubRest.Services.Dealer
{
    public class DealerFormSubmissionsService : IDealerFormSubmissionsService
    {
        private readonly clsDatabase _db;

        public DealerFormSubmissionsService(clsDatabase db)
        {
            _db = db;
        }

        public async Task<ServiceResponse<DealerFormSubmissionsResponseDto>> GetSubmissionsAsync(string? search = null, int? page = null, int? perPage = null)
        {
            var response = new ServiceResponse<DealerFormSubmissionsResponseDto>();
            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    // 1. Build where clause
                    string whereClause = "";
                    var parameters = new DynamicParameters();

                    if (!string.IsNullOrWhiteSpace(search))
                    {
                        whereClause = " WHERE FullName LIKE @Search OR CompanyName LIKE @Search OR Email LIKE @Search OR Phone LIKE @Search OR Interest LIKE @Search";
                        parameters.Add("@Search", $"%{search}%");
                    }

                    // 2. Query total count
                    string countSql = $"SELECT COUNT(*) FROM DealerFormSubmissions{whereClause}";
                    int totalCount = await connection.ExecuteScalarAsync<int>(countSql, parameters);

                    // 3. Query paginated results
                    string sql = $"SELECT * FROM DealerFormSubmissions{whereClause} ORDER BY CreatedAt DESC";

                    if (page.HasValue && perPage.HasValue)
                    {
                        sql += " OFFSET @Offset ROWS FETCH NEXT @Limit ROWS ONLY";
                        parameters.Add("@Offset", page.Value * perPage.Value);
                        parameters.Add("@Limit", perPage.Value);
                    }

                    var result = await connection.QueryAsync<DealerFormSubmissionDto>(sql, parameters);

                    response.Data = new DealerFormSubmissionsResponseDto
                    {
                        Submissions = result.AsList(),
                        TotalCount = totalCount
                    };
                    response.Success = true;
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error retrieving submissions: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<DealerFormSubmissionDto>> GetSubmissionByIdAsync(int id)
        {
            var response = new ServiceResponse<DealerFormSubmissionDto>();
            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    string sql = "SELECT * FROM DealerFormSubmissions WHERE Id = @Id";
                    var result = await connection.QueryFirstOrDefaultAsync<DealerFormSubmissionDto>(sql, new { Id = id });

                    if (result != null)
                    {
                        response.Data = result;
                        response.Success = true;
                    }
                    else
                    {
                        response.Success = false;
                        response.Message = "Submission not found.";
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error retrieving submission: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<bool>> AppendCommentAsync(AppendCommentDto request)
        {
            var response = new ServiceResponse<bool>();
            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();

                    // 1. Get current comments
                    string getSql = "SELECT Comments FROM DealerFormSubmissions WHERE Id = @Id";
                    string currentComments = await connection.QueryFirstOrDefaultAsync<string>(getSql, new { Id = request.Id }) ?? string.Empty;

                    // 2. Format new comment
                    string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                    string newCommentLine = $"[{timestamp}] {request.User}: {request.CommentText}";

                    string updatedComments;
                    if (string.IsNullOrWhiteSpace(currentComments))
                    {
                        updatedComments = newCommentLine;
                    }
                    else
                    {
                        updatedComments = currentComments + Environment.NewLine + newCommentLine;
                    }

                    // 3. Update DB
                    string updateSql = "UPDATE DealerFormSubmissions SET Comments = @Comments, UpdatedAt = GETDATE() WHERE Id = @Id";
                    int rows = await connection.ExecuteAsync(updateSql, new { Comments = updatedComments, Id = request.Id });

                    response.Data = rows > 0;
                    response.Success = rows > 0;
                    response.Message = rows > 0 ? "Comment appended successfully." : "Failed to append comment.";
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error appending comment: {ex.Message}";
            }
            return response;
        }
    }
}
