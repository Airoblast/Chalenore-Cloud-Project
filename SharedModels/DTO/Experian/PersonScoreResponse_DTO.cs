using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace SharedModels.DTO.Experian
{
    public class PersonScoreResponse
    {
        [JsonPropertyName("idNumber")]
        public string IdNumber { get; set; }

        [JsonPropertyName("results")]
        public List<ScoreResult> Results { get; set; }
    }

    // Represents one of the objects in the "results" array
    public class ScoreResult
    {
        [JsonPropertyName("resultType")]
        public string ResultType { get; set; }

        [JsonPropertyName("score")]
        public string Score { get; set; } // Will be parsed to an int when saving

        [JsonPropertyName("reasons")]
        public List<ScoreReason> Reasons { get; set; }
    }

    // Represents one of the objects in the "reasons" array
    public class ScoreReason
    {
        [JsonPropertyName("reasonCode")]
        public string ReasonCode { get; set; }

        [JsonPropertyName("reasonDescription")]
        public string ReasonDescription { get; set; }
    }
}
