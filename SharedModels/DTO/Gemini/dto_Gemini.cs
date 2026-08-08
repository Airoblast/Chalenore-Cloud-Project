using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SharedModels.DTO.Gemini
{
    public class Audit
    {
        public decimal? calculatedBalance { get; set; } // Changed to decimal? for better error handling
        public string auditStatus { get; set; }
        public string message { get; set; }
        public bool is_correct_document_type { get; set; }
        public string document_quality { get; set; }
    }

    public class Metadata
    {
        public int totalPages { get; set; }
        public int totalTransactions { get; set; }
        public string bankName { get; set; }
        public bool isMultiPage { get; set; }
    }

    public class PageRotation
    {
        public int pageNo { get; set; }
        public int rotationNeeded { get; set; }
        public int actualPageNo { get; set; }
        public long? TotalTokensPerPage { get; set; }
    }

    public class BandStatementExtract
    {
        public string accountHolderName { get; set; }
        public string accountNumber { get; set; }
        public string bankName { get; set; }
        public string accountType { get; set; }
        public string branchCode { get; set; }
        public string statementPeriodStart { get; set; }
        public string statementPeriodEnd { get; set; }
        public decimal? openingBalance { get; set; } // Changed to decimal?
        public decimal? closingBalance { get; set; } // Changed to decimal?
        public string human_explanation { get; set; }
        public Metadata metadata { get; set; }
        public Audit audit { get; set; }
        public List<PageRotation> pageRotations { get; set; }
        public List<Transaction> transactions { get; set; }
    }

    public class BandStatementTransactionsExtract
    {
        public List<Transaction> transactions { get; set; }
    }

    public class Transaction
    {
        public string date { get; set; }
        public string description { get; set; }
        public string accountNumber { get; set; }
        public string category { get; set; }
        public decimal? debit { get; set; } // Changed to decimal
        public decimal? credit { get; set; } // Changed to decimal
        public decimal? Balance { get; set; } // Changed to decimal?
    }

    public class GeminiPrompt
    {
        public string PromptKey { get; set; }
        public string PromptInstruction { get; set; }
        public string JsonSchemaDefinition { get; set; }
        public string Description { get; set; }
    }

    public class UpdatePromptDto
    {
        public string PromptInstruction { get; set; }
        public string Description { get; set; }
    }
}
