using System;

namespace SharedModels.DTO
{
    public class HeroHubVettingStatsDto
    {
        public double AvgVettingSecondsCurrentMonth { get; set; }
        public double AvgVettingSecondsAllTime { get; set; }
        public string MonthRange { get; set; } = string.Empty;
    }
}
