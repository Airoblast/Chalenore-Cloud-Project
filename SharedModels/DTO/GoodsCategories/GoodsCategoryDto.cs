using System;

namespace SharedModels.DTO.GoodsCategories
{
    public class GoodsCategoryDto
    {
        public int CategoryID { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int ProfileID { get; set; }
        public string ProfileCode { get; set; } = string.Empty;
        public string ProfileName { get; set; } = string.Empty;
        public string RuleType { get; set; } = string.Empty;
        public decimal BaseMargin { get; set; }
        public decimal? LowIncomeMargin { get; set; }
        public decimal? IncomeThreshold { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime DateCreated { get; set; }
        public DateTime LastModified { get; set; }
    }

    public class CreateGoodsCategoryDto
    {
        public int? CategoryID { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int ProfileID { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class InterestRateProfileDto
    {
        public int ProfileID { get; set; }
        public string ProfileCode { get; set; } = string.Empty;
        public string ProfileName { get; set; } = string.Empty;
        public string RuleType { get; set; } = string.Empty;
        public decimal BaseMargin { get; set; }
        public decimal? LowIncomeMargin { get; set; }
        public decimal? IncomeThreshold { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class ApplicationSourceDto
    {
        public string SourceCode { get; set; } = string.Empty;
        public string SourceName { get; set; } = string.Empty;
        public int? DefaultGoodsCategoryID { get; set; }
        public string? DefaultGoodsCategoryName { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class GoodsCategoryPerformanceReportDto
    {
        public int CategoryID { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public int TotalApplications { get; set; }
        public int ApprovedApplications { get; set; }
        public int DeclinedApplications { get; set; }
        public decimal ApprovalPercentage { get; set; }
        public decimal DeclinePercentage { get; set; }
        public decimal AverageLoanAmount { get; set; }
        public decimal AverageNettIncome { get; set; }
        public decimal AverageCreditScore { get; set; }
        public int RepeatCustomersCount { get; set; }
        public decimal TotalInterestEarned { get; set; }
        public decimal GrossProfit { get; set; }
    }
}
