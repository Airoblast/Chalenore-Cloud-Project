using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SharedModels.DTO.Rules
{

    public class RuleCategoryDto
    {
        public int CategoryID { get; set; }
        public string CategoryName { get; set; }
        public int SequenceOrder { get; set; }
    }
    public class RuleDto
    {
        public int RuleID { get; set; }
        // [Required] // Add validation attributes as needed
        public int CategoryID { get; set; }
        public string CategoryName { get; set; }
         [Required]
        public string RuleName { get; set; }
        
        public string RuleKey { get; set; }
         [Required]
        public string RuleType { get; set; }
        public string ComparisonField { get; set; }
        public string ComparisonOperator { get; set; }
        public string ComparisonValue { get; set; }
         [Required]
        public string FailureAction { get; set; }
        public string FailureReason { get; set; }
        public bool IsActive { get; set; } = true;
        public bool SkipRepeatCust { get; set; }
    }

    public class RuleEngineResult
    {
        public bool Passed { get; set; } = true;
        public string Outcome { get; set; } = "Inprogress"; // e.g., Decline, Refer, Continue
        public string Reason { get; set; } = "Complete";
        public RuleDto TriggeredRule { get; set; } // The specific rule that caused the final outcome
    }
}
