using System.Collections.Generic;

namespace SharedModels.DTO.Dealers
{
    /// <summary>
    /// Summary of a dealer file import run.
    /// </summary>
    public class dto_DealerImportResult
    {
        public int TotalRows { get; set; }
        public int Inserted { get; set; }
        public int Updated { get; set; }
        public int Failed { get; set; }
        public List<string> Errors { get; set; } = new List<string>();
    }
}
