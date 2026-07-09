using Dapper;
using HeroHubRest.Classes;
using HeroHubRest.DTO;
using HeroHubRest.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace HeroHubRest.Services
{
    public class TutorialService : ITutorialService
    {
        private readonly clsDatabase _db;

        public TutorialService(clsDatabase db)
        {
            _db = db;
        }

        private IDbConnection GetConnection() => new SqlConnection(_db.ConnectionString());

        public async Task<IEnumerable<TutorialDto>> GetAllTutorialsAsync()
        {
            const string sql = @"
                SELECT * FROM dbo.Tutorials ORDER BY CreatedAt DESC;
                SELECT ts.*, t.Title AS TutorialTitle 
                FROM dbo.TutorialSections ts
                INNER JOIN dbo.Tutorials t ON ts.TutorialId = t.TutorialId
                ORDER BY ts.SequenceOrder ASC;";

            using var db = GetConnection();
            using var multi = await db.QueryMultipleAsync(sql);
            
            var tutorials = (await multi.ReadAsync<TutorialDto>()).ToList();
            var sections = (await multi.ReadAsync<TutorialSectionDto>()).ToList();

            foreach (var t in tutorials)
            {
                t.Sections = sections.Where(s => s.TutorialId == t.TutorialId).ToList();
            }

            return tutorials;
        }

        public async Task<TutorialDto?> GetTutorialByIdAsync(int id)
        {
            const string sql = @"
                SELECT * FROM dbo.Tutorials WHERE TutorialId = @Id;
                SELECT ts.*, t.Title AS TutorialTitle 
                FROM dbo.TutorialSections ts
                INNER JOIN dbo.Tutorials t ON ts.TutorialId = t.TutorialId
                WHERE ts.TutorialId = @Id
                ORDER BY ts.SequenceOrder ASC;";

            using var db = GetConnection();
            using var multi = await db.QueryMultipleAsync(sql, new { Id = id });
            
            var tutorial = await multi.ReadFirstOrDefaultAsync<TutorialDto>();
            if (tutorial != null)
            {
                tutorial.Sections = (await multi.ReadAsync<TutorialSectionDto>()).ToList();
            }

            return tutorial;
        }

        public async Task<TutorialDto> CreateTutorialAsync(CreateTutorialDto createDto)
        {
            const string sql = @"
                INSERT INTO dbo.Tutorials (Title, Description, CreatedAt)
                VALUES (@Title, @Description, SYSUTCDATETIME());
                SELECT CAST(SCOPE_IDENTITY() as int);";

            using var db = GetConnection();
            int newId = await db.ExecuteScalarAsync<int>(sql, createDto);

            var tutorial = await GetTutorialByIdAsync(newId);
            return tutorial ?? throw new InvalidOperationException("Failed to retrieve created tutorial.");
        }

        public async Task<bool> DeleteTutorialAsync(int id)
        {
            using var db = GetConnection();
            var sections = await db.QueryAsync<(string? ThumbnailStorageKey, string? VideoStorageKey)>(
                "SELECT ThumbnailStorageKey, VideoStorageKey FROM dbo.TutorialSections WHERE TutorialId = @Id", new { Id = id });

            foreach (var keys in sections)
            {
                try
                {
                    if (!string.IsNullOrEmpty(keys.ThumbnailStorageKey))
                    {
                        var thumbPath = Path.Combine(@"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\Tutorials\Thumb", keys.ThumbnailStorageKey);
                        if (File.Exists(thumbPath)) File.Delete(thumbPath);
                    }
                    if (!string.IsNullOrEmpty(keys.VideoStorageKey))
                    {
                        var videoPath = Path.Combine(@"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\Tutorials\Videos", keys.VideoStorageKey);
                        if (File.Exists(videoPath)) File.Delete(videoPath);
                    }
                }
                catch { /* ignore cleanup errors */ }
            }

            int affected = await db.ExecuteAsync("DELETE FROM dbo.Tutorials WHERE TutorialId = @Id", new { Id = id });
            return affected > 0;
        }

        public async Task<IEnumerable<TutorialSectionDto>> GetAllSectionsAsync()
        {
            const string sql = @"
                SELECT ts.*, t.Title AS TutorialTitle 
                FROM dbo.TutorialSections ts
                INNER JOIN dbo.Tutorials t ON ts.TutorialId = t.TutorialId
                ORDER BY t.CreatedAt DESC, ts.SequenceOrder ASC";

            using var db = GetConnection();
            return await db.QueryAsync<TutorialSectionDto>(sql);
        }

        public async Task<TutorialSectionDto?> GetSectionByIdAsync(int sectionId)
        {
            const string sql = @"
                SELECT ts.*, t.Title AS TutorialTitle 
                FROM dbo.TutorialSections ts
                INNER JOIN dbo.Tutorials t ON ts.TutorialId = t.TutorialId
                WHERE ts.SectionId = @SectionId";

            using var db = GetConnection();
            return await db.QueryFirstOrDefaultAsync<TutorialSectionDto>(sql, new { SectionId = sectionId });
        }

        public async Task<TutorialSectionDto> AddSectionAsync(CreateTutorialSectionDto sectionDto, Stream? thumbnailStream, string? thumbnailName, Stream? videoStream, string? videoName)
        {
            string? thumbnailUrl = null;
            string? thumbnailKey = null;
            string? videoUrl = null;
            string? videoKey = null;

            if (thumbnailStream != null && !string.IsNullOrEmpty(thumbnailName))
            {
                var thumbDir = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\Tutorials\Thumb";
                Directory.CreateDirectory(thumbDir);
                
                var fileName = Path.GetFileName(thumbnailName);
                var filePath = Path.Combine(thumbDir, fileName);
                
                using (var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write))
                {
                    await thumbnailStream.CopyToAsync(fileStream);
                }
                
                thumbnailKey = fileName;
                thumbnailUrl = $"https://SMSWizard.challenorfinance.co.za/Tutorials/Thumb/{fileName}";
            }

            if (videoStream != null && !string.IsNullOrEmpty(videoName))
            {
                var videoDir = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\Tutorials\Videos";
                Directory.CreateDirectory(videoDir);
                
                var fileName = Path.GetFileName(videoName);
                var filePath = Path.Combine(videoDir, fileName);
                
                using (var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write))
                {
                    await videoStream.CopyToAsync(fileStream);
                }
                
                videoKey = fileName;
                videoUrl = $"https://SMSWizard.challenorfinance.co.za/Tutorials/Videos/{fileName}";
            }

            const string sql = @"
                INSERT INTO dbo.TutorialSections (TutorialId, Title, Content, ThumbnailUrl, ThumbnailStorageKey, VideoUrl, VideoStorageKey, SequenceOrder, CreatedAt)
                VALUES (@TutorialId, @Title, @Content, @ThumbnailUrl, @ThumbnailStorageKey, @VideoUrl, @VideoStorageKey, @SequenceOrder, SYSUTCDATETIME());
                SELECT CAST(SCOPE_IDENTITY() as int);";

            using var db = GetConnection();
            int newId = await db.ExecuteScalarAsync<int>(sql, new
            {
                sectionDto.TutorialId,
                sectionDto.Title,
                sectionDto.Content,
                ThumbnailUrl = thumbnailUrl,
                ThumbnailStorageKey = thumbnailKey,
                VideoUrl = videoUrl,
                VideoStorageKey = videoKey,
                sectionDto.SequenceOrder
            });

            var section = await GetSectionByIdAsync(newId);
            return section ?? throw new InvalidOperationException("Failed to retrieve created section.");
        }

        public async Task<bool> DeleteSectionAsync(int sectionId)
        {
            using var db = GetConnection();
            var keys = await db.QuerySingleOrDefaultAsync<(string? ThumbnailStorageKey, string? VideoStorageKey)>(
                "SELECT ThumbnailStorageKey, VideoStorageKey FROM dbo.TutorialSections WHERE SectionId = @SectionId", new { SectionId = sectionId });

            if (keys != default)
            {
                try
                {
                    if (!string.IsNullOrEmpty(keys.ThumbnailStorageKey))
                    {
                        var thumbPath = Path.Combine(@"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\Tutorials\Thumb", keys.ThumbnailStorageKey);
                        if (File.Exists(thumbPath)) File.Delete(thumbPath);
                    }
                    if (!string.IsNullOrEmpty(keys.VideoStorageKey))
                    {
                        var videoPath = Path.Combine(@"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\Tutorials\Videos", keys.VideoStorageKey);
                        if (File.Exists(videoPath)) File.Delete(videoPath);
                    }
                }
                catch { /* ignore cleanup errors */ }
            }

            int affected = await db.ExecuteAsync("DELETE FROM dbo.TutorialSections WHERE SectionId = @SectionId", new { SectionId = sectionId });
            return affected > 0;
        }

        public async Task<bool> UpdateProgressAsync(string userId, int sectionId, int positionSeconds, bool isCompleted)
        {
            const string sql = @"
                MERGE dbo.TutorialSectionProgress AS Target
                USING (SELECT @UserId AS UserId, @SectionId AS SectionId) AS Source
                ON (Target.UserId = Source.UserId AND Target.SectionId = Source.SectionId)
                WHEN MATCHED THEN
                    UPDATE SET 
                        IsCompleted = CASE WHEN Target.IsCompleted = 1 THEN 1 ELSE @IsCompleted END,
                        LastWatchedPositionSeconds = @PositionSeconds,
                        UpdatedAt = SYSUTCDATETIME()
                WHEN NOT MATCHED THEN
                    INSERT (SectionId, UserId, IsCompleted, LastWatchedPositionSeconds, CreatedAt)
                    VALUES (Source.SectionId, Source.UserId, @IsCompleted, @PositionSeconds, SYSUTCDATETIME());";

            using var db = GetConnection();
            int rows = await db.ExecuteAsync(sql, new
            {
                UserId = userId,
                SectionId = sectionId,
                PositionSeconds = positionSeconds,
                IsCompleted = isCompleted ? 1 : 0
            });

            return rows > 0;
        }

        public async Task<int> GetProgressAsync(string userId, int sectionId)
        {
            const string sql = @"
                SELECT LastWatchedPositionSeconds 
                FROM dbo.TutorialSectionProgress 
                WHERE UserId = @UserId AND SectionId = @SectionId";

            using var db = GetConnection();
            return await db.QueryFirstOrDefaultAsync<int>(sql, new { UserId = userId, SectionId = sectionId });
        }
    }
}
