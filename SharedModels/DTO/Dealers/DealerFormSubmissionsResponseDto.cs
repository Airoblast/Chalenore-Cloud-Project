using System.Collections.Generic;

namespace SharedModels.DTO.Dealers
{
    public class DealerFormSubmissionsResponseDto
    {
        public List<DealerFormSubmissionDto> Submissions { get; set; } = new();
        public int TotalCount { get; set; } = 0;
    }
}
