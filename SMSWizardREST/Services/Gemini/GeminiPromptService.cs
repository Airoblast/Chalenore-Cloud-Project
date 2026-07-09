using Dapper;
using DataBase;
using Microsoft.Data.SqlClient;
using SMSWizardREST.DTO;
using SMSWizardREST.Interfaces.Gemini;

namespace SMSWizardREST.Services.Gemini
{
    public class GeminiPromptService : IGeminiPromptService
    {
        private readonly string _connectionString;

        public GeminiPromptService(IConfiguration config)
        {
            // Assuming you have clsDatabase or can get the connection string
            clsDatabase _db = new clsDatabase();
            _connectionString = _db.ConnectionString();
        }

        public async Task<GeminiPrompt> GetPromptAsync(string promptKey)
        {
            const string sql = "SELECT * FROM GeminiPrompts WHERE PromptKey = @PromptKey";
            using (var connection = new SqlConnection(_connectionString))
            {
                return await connection.QuerySingleOrDefaultAsync<GeminiPrompt>(sql, new { PromptKey = promptKey });
            }
        }

        public async Task<IEnumerable<GeminiPrompt>> GetAllPromptsAsync()
        {
            const string sql = "SELECT PromptKey, Description FROM GeminiPrompts"; // Don't need the full text
            using (var connection = new SqlConnection(_connectionString))
            {
                return await connection.QueryAsync<GeminiPrompt>(sql);
            }
        }

        public async Task<bool> UpdatePromptAsync(string promptKey, UpdatePromptDto promptDto)
        {
            // This SQL only updates the fields you specified as editable
            const string sql = @"
                UPDATE GeminiPrompts
                SET PromptInstruction = @PromptInstruction,
                    Description = @Description
                WHERE PromptKey = @PromptKey";

            using (var connection = new SqlConnection(_connectionString))
            {
                var affectedRows = await connection.ExecuteAsync(sql, new
                {
                    PromptInstruction = promptDto.PromptInstruction,
                    Description = promptDto.Description,
                    PromptKey = promptKey
                });
                return affectedRows > 0;
            }
        }

        public async Task<GeminiPrompt> CreatePromptAsync(GeminiPrompt prompt)
        {
            // This is the POST method you requested
            const string sql = @"
                INSERT INTO GeminiPrompts (PromptKey, PromptInstruction, JsonSchemaDefinition, Description)
                VALUES (@PromptKey, @PromptInstruction, @JsonSchemaDefinition, @Description);";

            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.ExecuteAsync(sql, prompt);
                return prompt; // Return the created object
            }
        }
    }
}
