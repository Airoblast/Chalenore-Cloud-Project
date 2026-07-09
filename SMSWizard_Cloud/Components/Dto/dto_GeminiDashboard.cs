using System;
using System.Collections.Generic;

namespace SMSWizard_Cloud.Components.Dto
{
    public class ActiveExtractionDto
    {
        public int ID { get; set; }
        public string ApplicationID { get; set; }
        public string DocumentType { get; set; }
        public bool isOCR { get; set; }
        public bool IsProcessing { get; set; }
        public DateTime? ProcessingStarted { get; set; }
        public DateTime? ProcessingFinished { get; set; }
        public string? Pro_Flash { get; set; }
    }

    public class PageProgressDto
    {
        public int ID { get; set; }
        public int FileID { get; set; }
        public int pageNo { get; set; }
        public int rotationNeeded { get; set; }
        public DateTime? createdAt { get; set; }
        public bool isOCR { get; set; }
        public string OCRError { get; set; }
        public bool IsProcessingPage { get; set; }
        public DateTime? PageProcessingStarted { get; set; }
        public DateTime? PageProcessingFinished { get; set; }
    }

    public class ApplicationProcessingDto
    {
        public int ID { get; set; }
        public string ApplicationID { get; set; }
        public string DocumentType { get; set; }
        public string URL { get; set; }
        public string FileName { get; set; }
        public string ErrorMessage { get; set; }
        public bool isOCR { get; set; }
        public int OCRAttempts { get; set; }
        public bool IsProcessing { get; set; }
        public int? totalPages { get; set; }
        public int? totalTransactions { get; set; }
        public DateTime? ProcessingStarted { get; set; }
        public DateTime? ProcessingFinished { get; set; }
        public string? Pro_Flash { get; set; }
    }

    public class DashboardStatsDto
    {
        public int ProcessedToday { get; set; }
        public int ProcessedLastHour { get; set; }
        public int ProProcessedToday { get; set; }
        public int ProProcessedLastHour { get; set; }
        public int FlashProcessedToday { get; set; }
        public int FlashProcessedLastHour { get; set; }
        public int ProActiveCount { get; set; }
        public int ProPendingCount { get; set; }
        public int FlashActiveCount { get; set; }
        public int FlashPendingCount { get; set; }
    }

    public class GeminiDashboardData
    {
        public List<ActiveExtractionDto> ActiveExtractions { get; set; } = new List<ActiveExtractionDto>();
        public List<ActiveExtractionDto> ProQueue { get; set; } = new List<ActiveExtractionDto>();
        public List<ActiveExtractionDto> FlashQueue { get; set; } = new List<ActiveExtractionDto>();
        public DashboardStatsDto Stats { get; set; } = new DashboardStatsDto();
    }
}
