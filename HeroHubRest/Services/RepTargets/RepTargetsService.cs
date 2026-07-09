using HeroHubRest.Classes;
using HeroHubRest.Interfaces.RepTargets;
using System.Data.SqlClient;
using SharedModels.DTO;
using System.Data;

namespace HeroHubRest.Services.RepTargets
{
    public class RepTargetsService : IRepTargetsInterface
    {
        private readonly clsDatabase _db;

        public RepTargetsService(clsDatabase db)
        {
            _db = db;
        }

        public async Task<List<RepTargetDto>> GetRepTargetsAsync(string repCode)
        {
            var targets = new List<RepTargetDto>();
            string sql = "SELECT * FROM RepTargets WHERE RepCode = @RepCode ORDER BY Year DESC, Month DESC";

            await using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                using (var cmd = new SqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@RepCode", repCode);
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            targets.Add(new RepTargetDto
                            {
                                TargetID = (int)reader["TargetID"],
                                RepCode = reader["RepCode"].ToString(),
                                Year = (int)reader["Year"],
                                Month = (int)reader["Month"],
                                Value = (decimal)reader["Value"],
                                CreatedAt = (DateTime)reader["CreatedAt"]
                            });
                        }
                    }
                }
            }
            return targets;
        }

        public async Task<RepTargetDto?> GetRepTargetByIdAsync(int targetId)
        {
            string sql = "SELECT * FROM RepTargets WHERE TargetID = @TargetID";

            await using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                using (var cmd = new SqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@TargetID", targetId);
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            return new RepTargetDto
                            {
                                TargetID = (int)reader["TargetID"],
                                RepCode = reader["RepCode"].ToString(),
                                Year = (int)reader["Year"],
                                Month = (int)reader["Month"],
                                Value = (decimal)reader["Value"],
                                CreatedAt = (DateTime)reader["CreatedAt"]
                            };
                        }
                    }
                }
            }
            return null;
        }

        public async Task<bool> AddRepTargetAsync(RepTargetDto target)
        {
            string sql = @"INSERT INTO RepTargets (RepCode, Year, Month, Value) 
                          VALUES (@RepCode, @Year, @Month, @Value)";

            await using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                using (var cmd = new SqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@RepCode", target.RepCode);
                    cmd.Parameters.AddWithValue("@Year", target.Year);
                    cmd.Parameters.AddWithValue("@Month", target.Month);
                    cmd.Parameters.AddWithValue("@Value", target.Value);

                    try
                    {
                        int rows = await cmd.ExecuteNonQueryAsync();
                        return rows > 0;
                    }
                    catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
                    {
                        // Unique constraint violation (one target per year)
                        return false;
                    }
                }
            }
        }

        public async Task<bool> UpdateRepTargetAsync(RepTargetDto target)
        {
            string sql = @"UPDATE RepTargets SET Year = @Year, Month = @Month, Value = @Value 
                          WHERE TargetID = @TargetID";

            await using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                using (var cmd = new SqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@TargetID", target.TargetID);
                    cmd.Parameters.AddWithValue("@Year", target.Year);
                    cmd.Parameters.AddWithValue("@Month", target.Month);
                    cmd.Parameters.AddWithValue("@Value", target.Value);

                    int rows = await cmd.ExecuteNonQueryAsync();
                    return rows > 0;
                }
            }
        }

        public async Task<bool> DeleteRepTargetAsync(int targetId)
        {
            string sql = "DELETE FROM RepTargets WHERE TargetID = @TargetID";

            await using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                using (var cmd = new SqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@TargetID", targetId);
                    int rows = await cmd.ExecuteNonQueryAsync();
                    return rows > 0;
                }
            }
        }
    }
}
