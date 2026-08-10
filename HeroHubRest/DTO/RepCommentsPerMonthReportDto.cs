namespace HeroHubRest.DTO
{
    public class RepCommentsPerMonthReportDto
    {
        public string UserID { get; set; } = string.Empty;
        public string PName { get; set; } = string.Empty;
        public string ContactName { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string CellNo { get; set; } = string.Empty;
        public string DealerCode { get; set; } = string.Empty;
        public string ParentName { get; set; } = string.Empty;
        public string RepName { get; set; } = string.Empty;
        public string DealerName { get; set; } = string.Empty;
        public string? MonthEndComment { get; set; }
    }
}
