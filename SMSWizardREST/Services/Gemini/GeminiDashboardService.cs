using Dapper;
using DataBase;
using Microsoft.Data.SqlClient;
using SMSWizardREST.DTO;
using SMSWizardREST.Interfaces.Gemini;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SMSWizardREST.Services.Gemini
{
    public class GeminiDashboardService : IGeminiDashboardService
    {
        private readonly string _connectionString;

        public GeminiDashboardService()
        {
            clsDatabase _db = new clsDatabase();
            _connectionString = _db.ConnectionString();
        }

        public async Task<GeminiDashboardData> GetDashboardDataAsync()
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                const string activeExtractionsSql = @"
                    SELECT ID, ApplicationID, DocumentType, isOCR, IsProcessing, ProcessingStarted, ProcessingFinished, Pro_Flash
                    FROM dbo.ApplicationFiles
                    WHERE (isOCR = 0 OR isOCR IS NULL) AND (IsDeleted = 0 OR IsDeleted IS NULL) AND DocumentType = 'Bank Statements'";

                const string statsSql = @"
                    SELECT 
                        (SELECT COUNT(*) FROM ApplicationFiles WHERE ProcessingFinished >= CAST(GETDATE() AS DATE) AND DocumentType = 'Bank Statements' AND IsProcessing = 0 AND IsDeleted = 0) as ProcessedToday,
                        (SELECT COUNT(*) FROM ApplicationFiles WHERE ProcessingFinished >= DATEADD(HOUR, -1, GETDATE()) AND DocumentType = 'Bank Statements' AND IsProcessing = 0 AND IsDeleted = 0) as ProcessedLastHour,
                        (SELECT COUNT(*) FROM ApplicationFiles WHERE ProcessingFinished >= CAST(GETDATE() AS DATE) AND DocumentType = 'Bank Statements' AND IsProcessing = 0 AND IsDeleted = 0 AND ISNULL(Pro_Flash, 'Pro') = 'Pro') as ProProcessedToday,
                        (SELECT COUNT(*) FROM ApplicationFiles WHERE ProcessingFinished >= DATEADD(HOUR, -1, GETDATE()) AND DocumentType = 'Bank Statements' AND IsProcessing = 0 AND IsDeleted = 0 AND ISNULL(Pro_Flash, 'Pro') = 'Pro') as ProProcessedLastHour,
                        (SELECT COUNT(*) FROM ApplicationFiles WHERE ProcessingFinished >= CAST(GETDATE() AS DATE) AND DocumentType = 'Bank Statements' AND IsProcessing = 0 AND IsDeleted = 0 AND Pro_Flash = 'Flash') as FlashProcessedToday,
                        (SELECT COUNT(*) FROM ApplicationFiles WHERE ProcessingFinished >= DATEADD(HOUR, -1, GETDATE()) AND DocumentType = 'Bank Statements' AND IsProcessing = 0 AND IsDeleted = 0 AND Pro_Flash = 'Flash') as FlashProcessedLastHour,
                        (SELECT COUNT(*) FROM ApplicationFiles WHERE (isOCR = 0 OR isOCR IS NULL) AND IsProcessing = 1 AND DocumentType = 'Bank Statements' AND IsDeleted = 0 AND ISNULL(Pro_Flash, 'Pro') = 'Pro') as ProActiveCount,
                        (SELECT COUNT(*) FROM ApplicationFiles WHERE (isOCR = 0 OR isOCR IS NULL) AND (IsProcessing = 0 OR IsProcessing IS NULL) AND DocumentType = 'Bank Statements' AND IsDeleted = 0 AND ISNULL(Pro_Flash, 'Pro') = 'Pro') as ProPendingCount,
                        (SELECT COUNT(*) FROM ApplicationFiles WHERE (isOCR = 0 OR isOCR IS NULL) AND IsProcessing = 1 AND DocumentType = 'Bank Statements' AND IsDeleted = 0 AND Pro_Flash = 'Flash') as FlashActiveCount,
                        (SELECT COUNT(*) FROM ApplicationFiles WHERE (isOCR = 0 OR isOCR IS NULL) AND (IsProcessing = 0 OR IsProcessing IS NULL) AND DocumentType = 'Bank Statements' AND IsDeleted = 0 AND Pro_Flash = 'Flash') as FlashPendingCount";

                var activeExtractions = await connection.QueryAsync<ActiveExtractionDto>(activeExtractionsSql);
                var stats = await connection.QuerySingleAsync<DashboardStatsDto>(statsSql);

                var proQueue = activeExtractions.Where(e => string.IsNullOrEmpty(e.Pro_Flash) || e.Pro_Flash.Equals("Pro", StringComparison.OrdinalIgnoreCase)).ToList();
                var flashQueue = activeExtractions.Where(e => e.Pro_Flash != null && e.Pro_Flash.Equals("Flash", StringComparison.OrdinalIgnoreCase)).ToList();

                return new GeminiDashboardData
                {
                    ActiveExtractions = activeExtractions,
                    ProQueue = proQueue,
                    FlashQueue = flashQueue,
                    Stats = stats
                };
            }
        }

        public async Task<IEnumerable<PageProgressDto>> GetPageProgressAsync(int fileId)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                const string sql = @"
                    SELECT ID, FileID, pageNo, rotationNeeded, createdAt, isOCR, OCRError, IsProcessingPage, PageProcessingStarted, PageProcessingFinished
                    FROM pageRotations
                    WHERE (FileID = @FileID)";

                return await connection.QueryAsync<PageProgressDto>(sql, new { FileID = fileId });
            }
        }

        public async Task<IEnumerable<ApplicationProcessingDto>> GetApplicationProcessingStatusAsync(string applicationId)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                const string sql = @"
                    SELECT ID, ApplicationID, DocumentType, URL, FileName, ErrorMessage, isOCR, OCRAttempts, IsProcessing, totalPages, totalTransactions, ProcessingStarted, ProcessingFinished
                    FROM ApplicationFiles
                    WHERE (ApplicationID = @ApplicationID) AND (DocumentType = 'Bank Statements') AND (IsDeleted = 0)";

                return await connection.QueryAsync<ApplicationProcessingDto>(sql, new { ApplicationID = applicationId });
            }
        }
    }
}
