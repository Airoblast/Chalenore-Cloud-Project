using HeroHubRest.Classes;
using HeroHubRest.Interfaces.Rules;
using System.Data.SqlClient;
using HeroHubRest.Classes;
using SharedModels.DTO.Rules;
using System.Data;

namespace HeroHubRest.Services.Rules
{
    public class SqlRulesDataService : IRulesDataService
    {
        private readonly IConfiguration _configuration;
        private readonly IServiceProvider _serviceProvider;
        private readonly clsDatabase _db;

     
        public SqlRulesDataService(IConfiguration configuration, IServiceProvider serviceProvider, clsDatabase db)
        {
            _configuration = configuration;
            _serviceProvider = serviceProvider;
            _db = db;
        }
        public async Task<List<RuleDto>> GetAllRulesAsync()
        {
           //clsDatabase _db = new clsDatabase();
            List<RuleDto> rules = new List<RuleDto>();
            string ssql = @"
                SELECT 
                    r.RuleID, r.CategoryID, c.CategoryName, r.RuleName, r.RuleKey, 
                    r.RuleType, r.ComparisonField, r.ComparisonOperator, r.ComparisonValue, 
                    r.FailureAction, r.FailureReason, r.IsActive, r.SkipRepeatCust
                FROM 
                    Rules r 
                INNER JOIN 
                    RuleCategory c ON r.CategoryID = c.CategoryID
                ORDER BY 
                    c.SequenceOrder, r.RuleID;
            ";

            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                SqlCommand cmd = new SqlCommand(ssql, connection);
                await connection.OpenAsync();

                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        rules.Add(new RuleDto
                        {
                            RuleID = reader.GetInt32(reader.GetOrdinal("RuleID")),
                            CategoryID = reader.GetInt32(reader.GetOrdinal("CategoryID")),
                            CategoryName = reader.GetString(reader.GetOrdinal("CategoryName")),
                            RuleName = reader.GetString(reader.GetOrdinal("RuleName")),
                            RuleKey = reader.GetString(reader.GetOrdinal("RuleKey")),
                            RuleType = reader.GetString(reader.GetOrdinal("RuleType")),
                            ComparisonField = reader.IsDBNull(reader.GetOrdinal("ComparisonField")) ? null : reader.GetString(reader.GetOrdinal("ComparisonField")),
                            ComparisonOperator = reader.IsDBNull(reader.GetOrdinal("ComparisonOperator")) ? null : reader.GetString(reader.GetOrdinal("ComparisonOperator")),
                            ComparisonValue = reader.IsDBNull(reader.GetOrdinal("ComparisonValue")) ? null : reader.GetString(reader.GetOrdinal("ComparisonValue")),
                            FailureAction = reader.GetString(reader.GetOrdinal("FailureAction")),
                            FailureReason = reader.IsDBNull(reader.GetOrdinal("FailureReason")) ? null : reader.GetString(reader.GetOrdinal("FailureReason")),
                            IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                            SkipRepeatCust = reader.IsDBNull(reader.GetOrdinal("SkipRepeatCust")) ? false : reader.GetBoolean(reader.GetOrdinal("SkipRepeatCust"))
                        });
                    }
                }
            }
            return rules;
        }

        public async Task<RuleDto> GetRuleByIdAsync(int ruleId)
        {
           //clsDatabase _db = new clsDatabase();
            RuleDto rule = null;
            string ssql = @"
                SELECT 
                    r.RuleID, r.CategoryID, c.CategoryName, r.RuleName, r.RuleKey, 
                    r.RuleType, r.ComparisonField, r.ComparisonOperator, r.ComparisonValue, 
                    r.FailureAction, r.FailureReason, r.IsActive, r.SkipRepeatCust
                FROM 
                    Rules r 
                INNER JOIN 
                    RuleCategory c ON r.CategoryID = c.CategoryID
                WHERE 
                    r.RuleID = @RuleID;
            ";

            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                SqlCommand cmd = new SqlCommand(ssql, connection);
                cmd.Parameters.Add("@RuleID", SqlDbType.Int).Value = ruleId;
                await connection.OpenAsync();

                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        rule = new RuleDto
                        {
                            RuleID = reader.GetInt32(reader.GetOrdinal("RuleID")),
                            CategoryID = reader.GetInt32(reader.GetOrdinal("CategoryID")),
                            CategoryName = reader.GetString(reader.GetOrdinal("CategoryName")),
                            RuleName = reader.GetString(reader.GetOrdinal("RuleName")),
                            RuleKey = reader.GetString(reader.GetOrdinal("RuleKey")),
                            RuleType = reader.GetString(reader.GetOrdinal("RuleType")),
                            ComparisonField = reader.IsDBNull(reader.GetOrdinal("ComparisonField")) ? null : reader.GetString(reader.GetOrdinal("ComparisonField")),
                            ComparisonOperator = reader.IsDBNull(reader.GetOrdinal("ComparisonOperator")) ? null : reader.GetString(reader.GetOrdinal("ComparisonOperator")),
                            ComparisonValue = reader.IsDBNull(reader.GetOrdinal("ComparisonValue")) ? null : reader.GetString(reader.GetOrdinal("ComparisonValue")),
                            FailureAction = reader.GetString(reader.GetOrdinal("FailureAction")),
                            FailureReason = reader.IsDBNull(reader.GetOrdinal("FailureReason")) ? null : reader.GetString(reader.GetOrdinal("FailureReason")),
                            IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                            SkipRepeatCust = reader.IsDBNull(reader.GetOrdinal("SkipRepeatCust")) ? false : reader.GetBoolean(reader.GetOrdinal("SkipRepeatCust"))
                        };
                    }
                }
            }
            return rule;
        }

        public async Task<int> CreateRuleAsync(RuleDto rule)
        {
           //clsDatabase _db = new clsDatabase();
            string ssql = @"
                INSERT INTO Rules (
                    CategoryID, RuleName, RuleKey, RuleType, ComparisonField, 
                    ComparisonOperator, ComparisonValue, FailureAction, 
                    FailureReason, IsActive, SkipRepeatCust
                )
                VALUES (
                    @CategoryID, @RuleName, @RuleKey, @RuleType, @ComparisonField, 
                    @ComparisonOperator, @ComparisonValue, @FailureAction, 
                    @FailureReason, @IsActive, @SkipRepeatCust
                );
                SELECT SCOPE_IDENTITY();
            ";

            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                SqlCommand cmd = new SqlCommand(ssql, connection);
                // Parameters are added similarly to your UpdateApplicationDetailsAsync method
                cmd.Parameters.Add("@CategoryID", SqlDbType.Int).Value = rule.CategoryID;
                cmd.Parameters.Add("@RuleName", SqlDbType.NVarChar, 200).Value = (object)rule.RuleName ?? DBNull.Value;
                cmd.Parameters.Add("@RuleKey", SqlDbType.NVarChar, 50).Value = (object)rule.RuleKey ?? DBNull.Value;
                cmd.Parameters.Add("@RuleType", SqlDbType.NVarChar, 50).Value = (object)rule.RuleType ?? DBNull.Value;
                cmd.Parameters.Add("@ComparisonField", SqlDbType.NVarChar, 100).Value = (object)rule.ComparisonField ?? DBNull.Value;
                cmd.Parameters.Add("@ComparisonOperator", SqlDbType.NVarChar, 10).Value = (object)rule.ComparisonOperator ?? DBNull.Value;
                cmd.Parameters.Add("@ComparisonValue", SqlDbType.NVarChar, 500).Value = (object)rule.ComparisonValue ?? DBNull.Value;
                cmd.Parameters.Add("@FailureAction", SqlDbType.NVarChar, 50).Value = (object)rule.FailureAction ?? DBNull.Value;
                cmd.Parameters.Add("@FailureReason", SqlDbType.NVarChar, 500).Value = (object)rule.FailureReason ?? DBNull.Value;
                cmd.Parameters.Add("@IsActive", SqlDbType.Bit).Value = rule.IsActive;
                cmd.Parameters.Add("@SkipRepeatCust", SqlDbType.Bit).Value = rule.SkipRepeatCust;

                await connection.OpenAsync();

                // ExecuteScalar is used to retrieve the new IDENTITY value
                var newId = await cmd.ExecuteScalarAsync();

                return newId != null ? Convert.ToInt32(newId) : 0;
            }
        }

        public async Task<bool> UpdateRuleAsync(RuleDto rule)
        {
           //clsDatabase _db = new clsDatabase();
            string ssql = @"
                UPDATE Rules SET
                    CategoryID = @CategoryID,
                    RuleName = @RuleName,
                    RuleKey = @RuleKey,
                    RuleType = @RuleType,
                    ComparisonField = @ComparisonField,
                    ComparisonOperator = @ComparisonOperator,
                    ComparisonValue = @ComparisonValue,
                    FailureAction = @FailureAction,
                    FailureReason = @FailureReason,
                    IsActive = @IsActive,
                    SkipRepeatCust = @SkipRepeatCust
                WHERE RuleID = @RuleID;
            ";

            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                SqlCommand cmd = new SqlCommand(ssql, connection);

                // Parameters are added similarly to your UpdateApplicationDetailsAsync method
                cmd.Parameters.Add("@RuleID", SqlDbType.Int).Value = rule.RuleID;
                cmd.Parameters.Add("@CategoryID", SqlDbType.Int).Value = rule.CategoryID;
                cmd.Parameters.Add("@RuleName", SqlDbType.NVarChar, 200).Value = (object)rule.RuleName ?? DBNull.Value;
                cmd.Parameters.Add("@RuleKey", SqlDbType.NVarChar, 50).Value = (object)rule.RuleKey ?? DBNull.Value;
                cmd.Parameters.Add("@RuleType", SqlDbType.NVarChar, 50).Value = (object)rule.RuleType ?? DBNull.Value;
                cmd.Parameters.Add("@ComparisonField", SqlDbType.NVarChar, 100).Value = (object)rule.ComparisonField ?? DBNull.Value;
                cmd.Parameters.Add("@ComparisonOperator", SqlDbType.NVarChar, 10).Value = (object)rule.ComparisonOperator ?? DBNull.Value;
                cmd.Parameters.Add("@ComparisonValue", SqlDbType.NVarChar, 500).Value = (object)rule.ComparisonValue ?? DBNull.Value;
                cmd.Parameters.Add("@FailureAction", SqlDbType.NVarChar, 50).Value = (object)rule.FailureAction ?? DBNull.Value;
                cmd.Parameters.Add("@FailureReason", SqlDbType.NVarChar, 500).Value = (object)rule.FailureReason ?? DBNull.Value;
                cmd.Parameters.Add("@IsActive", SqlDbType.Bit).Value = rule.IsActive;
                cmd.Parameters.Add("@SkipRepeatCust", SqlDbType.Bit).Value = rule.SkipRepeatCust;

                await connection.OpenAsync();
                int rowsAffected = await cmd.ExecuteNonQueryAsync();

                return rowsAffected > 0;
            }
        }
        public async Task<RuleEngineResult> ProcessApplicationAsync(int applicationID, string CheckName)
        {
            // FIX: Manually resolve the RulesEngineProcessor here, breaking the circular dependency.
            // This is acceptable since this method is the only one needing the processor.
            using (var scope = _serviceProvider.CreateScope())
            {

                var processor = scope.ServiceProvider.GetRequiredService<RulesEngineProcessor>();
                return await processor.ProcessApplicationAsync(applicationID, CheckName);
            }
        }

    }
}
