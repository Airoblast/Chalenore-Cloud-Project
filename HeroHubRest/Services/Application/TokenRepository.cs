using Dapper;
using HeroHubRest.Classes;
using HeroHubRest.Interfaces.Application;
using System.Data.SqlClient;
using SharedModels.Modles;
using System.Data;

namespace HeroHubRest.Services.Application
{
    public class TokenRepository : ITokenRepository
    {
        private readonly string _connectionString;
        private readonly clsDatabase _db;

        public TokenRepository(IConfiguration configuration, clsDatabase db)
        {
            _db = db;
            _connectionString = _db.ConnectionString();
        }

        private IDbConnection CreateConnection() => new SqlConnection(_connectionString);

        public async Task<IEnumerable<ApplicationAccessToken>> GetAllAsync()
        {
            using var connection = CreateConnection();
            var sql = "SELECT * FROM ApplicationAccessTokens";
            return await connection.QueryAsync<ApplicationAccessToken>(sql);
        }

        public async Task<ApplicationAccessToken?> GetByIdAsync(int id)
        {
            using var connection = CreateConnection();
            var sql = "SELECT * FROM ApplicationAccessTokens WHERE Id = @Id";
            return await connection.QuerySingleOrDefaultAsync<ApplicationAccessToken>(sql, new { Id = id });
        }



        public async Task<ApplicationAccessToken> CreateAsync(ApplicationAccessToken token)
        {
            using var connection = CreateConnection();

            // We use OUTPUT INSERTED.* to get the Default values (Token, CreatedDate) back from SQL immediately
            var sql = @"
                INSERT INTO ApplicationAccessTokens (ApplicationId, ExpiryDate) 
                OUTPUT INSERTED.* VALUES (@ApplicationId, @ExpiryDate)";

            return await connection.QuerySingleAsync<ApplicationAccessToken>(sql, new
            {
                token.ApplicationId,
                token.ExpiryDate
            });
        }

        public async Task<int> UpdateAsync(ApplicationAccessToken token)
        {
            using var connection = CreateConnection();
            var sql = @"
                UPDATE ApplicationAccessTokens 
                SET IsCompleted = @IsCompleted, 
                    ExpiryDate = @ExpiryDate 
                WHERE Id = @Id";

            return await connection.ExecuteAsync(sql, new
            {
                token.IsCompleted,
                token.ExpiryDate,
                token.Id
            });
        }

        public async Task<int> DeleteAsync(int id)
        {
            using var connection = CreateConnection();
            var sql = "DELETE FROM ApplicationAccessTokens WHERE Id = @Id";
            return await connection.ExecuteAsync(sql, new { Id = id });
        }

        public async Task<ApplicationAccessToken?> GetByTokenAsync(Guid token)
        {
            using var connection = CreateConnection();
            // Simple lookup by the Token column
            var sql = "SELECT * FROM ApplicationAccessTokens WHERE Token = @Token";

            return await connection.QuerySingleOrDefaultAsync<ApplicationAccessToken>(sql, new { Token = token });
        }
    }
}
