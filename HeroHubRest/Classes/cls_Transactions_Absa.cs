using ClosedXML.Excel;
using DocumentFormat.OpenXml.Drawing.Diagrams;
using SharedModels.DTO;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Transactions;

namespace HeroHubRest.Classes
{
    public class cls_Transactions_Absa
    {
        // Define CultureInfo for South African Rand (comma thousands/period decimal)
        private static readonly CultureInfo ZaCulture = new CultureInfo("en-ZA");

        public List<dto_Transaction> ParseTransactionsFromText(string text)
        {
            var transactions = new List<dto_Transaction>();

            // Run the critical cleanup function first
            string cleanedText = CleanAbsaText(text);

            // Pattern: Date (G1), Description (G2), Amount (G3), Balance (G4)
            // Amount and Balance are highly flexible to capture spaces (thousands separator) and signs.
            //const string Pattern = @"^(\d{4}-\d{2}-\d{2})\s+(.*?)\s+([-+]?[\d,\s]+\.\d{2})\s*([+-]?[\d,\s]+\.\d{2})$";
            const string Pattern = @"^(\d{4}-\d{2}-\d{2})\s+(.*)\s+([+-]?R?\s*[\d,\s]+\.\d{2})\s*([+-]?R?[\d,\s]+\.\d{2})$";
            //const string FinalAbsaPattern = @"^(\d{4}-\d{2}-\d{2})\s+(.*?)\s+([+-]?[\d,\s]+\.\d{2})\s*([+-]?[\d,\s]+\.\d{2})(?:(?:\s+)(.*?))?$";
            //const string FinalAbsaPattern = @"^(\d{4}-\d{2}-\d{2})\s+(.*?)\s+([+-]?[\d,\s]+\.\d{2})\s*([+-]?[\d,\s]+\.\d{2})\s*(.*?)$";
            //const string FinalAbsaPattern = @"^(\d{4}-\d{2}-\d{2})\s+(.*)\s+([+-]?[\d,\s]+\.\d{2})\s*([+-]?[\d,\s]+\.\d{2})$";
            //const string FinalAbsaPattern = @"^(\d{4}-\d{2}-\d{2})\s+(.*)\s+([+-]?[\d\.]+\s*)\s+([+-]?[\d\.]+)\s*$";
            const string FinalAbsaPattern = @"^(\d{4}-\d{2}-\d{2})\s+(.*?)\s+([+-]?[\d]+\.\d{2})\s*([+-]?[\d]+\.\d{2}.*?)$";
            var matches = Regex.Matches(cleanedText, FinalAbsaPattern, RegexOptions.Multiline);

            foreach (Match match in matches)
            {
                if (match.Groups.Count == 5) // Expect 5 groups (0 + 4 captures)
                {
                    try
                    {
                        string amountStr = match.Groups[3].Value.Trim();
                        string Balance;
                        string Description2;
                        if(match.Groups[4].Value.Contains(" "))
                        {
                            int space = match.Groups[4].Value.IndexOf(" ");
                            Balance = match.Groups[4].Value.Substring(0, space);
                            Description2 = match.Groups[4].Value.Substring(space, match.Groups[4].Value.Length - space);
                        }
                        else
                        {
                            Balance = match.Groups[4].Value;
                            Description2 = "";
                        }
                            // Parse amounts using the custom helper to handle the spaced thousands separator
                            decimal amountValue = ParseAbsaAmount(amountStr, ZaCulture);

                        var transaction = new dto_Transaction
                        {
                            TransactionDate = DateTime.ParseExact(match.Groups[1].Value, "yyyy-MM-dd", ZaCulture),
                            Description = match.Groups[2].Value.Trim() + " " + Description2,

                            // AmountIn/AmountOut determined by sign (Absa uses -R for debits)
                            AmountIn = (amountValue >= 0) ? amountValue : 0m,
                            AmountOut = (amountValue < 0) ? Math.Abs(amountValue) : 0m,

                            RunningTotal = ParseAbsaAmount(Balance, ZaCulture)
                        };

                        // --- FEE Heuristic ---
                        if (transaction.Description.Contains("CHARGE") || transaction.Description.Contains("FEE"))
                        {
                            transaction.Fee = transaction.AmountOut;
                            transaction.AmountOut = 0m;
                        }

                        transactions.Add(transaction);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Could not parse Absa line: {match.Value}. Error: {ex.Message}");
                    }
                }
            }
            return transactions;
        }

        // Custom parser to handle the spaced numbers (e.g., R1 480.48)
        private decimal ParseAbsaAmount(string amountStr, CultureInfo culture)
        {
            if (string.IsNullOrWhiteSpace(amountStr)) return 0m;

            // 1. Check for negative sign presence (e.g., "- 324.08" or "-324.08")
            bool isNegative = amountStr.Contains("-");

            // 2. Remove spaces and non-essential characters (R, signs)
            string cleanedAmount = amountStr.Replace(" ", "")
                                            .Replace("-", "")
                                            .Replace("+", "");

            // 3. Parse the absolute value
            if (decimal.TryParse(cleanedAmount, NumberStyles.Any, culture, out decimal amount))
            {
                // 4. Re-apply the negative sign if one was present
                return isNegative ? -amount : amount;
            }
            return 0m;
        }

        // ----------------------------------------------------------------------
        // CRITICAL HELPER: Text Cleaner to handle multi-line descriptions
        // ----------------------------------------------------------------------
        private string CleanAbsaText(string text)
        {
            // 1. Initial Cleanup: Remove headers and standardize currency notation

            string cleanedText = text.Replace("Rt ", " ").Replace("Rt", " ");
            cleanedText = Regex.Replace(cleanedText, @"\(absa\)|eStamp|Ref:.*|To confirm this statement call.*option 5", " ");
            cleanedText = Regex.Replace(cleanedText, @"R\s*", "", RegexOptions.IgnoreCase); // Remove R and any following space
            cleanedText = Regex.Replace(cleanedText, @"-\s*([\d,\s]+\.\d{2})", "-$1");
           // cleanedText = Regex.Replace(cleanedText, @"\s+", " ").Trim();
            cleanedText = cleanedText.Replace("O.", "0.");
            cleanedText = Regex.Replace(cleanedText, @"([\d]+)\s([\d]{3}\.\d{2})", "$1$2");

            // 2. Combine Multi-line Descriptions
            var lines = cleanedText.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            var finalLines = new List<string>();

            // Regex to detect the start of a new transaction (a valid date at the start of a line)
            var dateStartRegex = new Regex(@"^\d{4}-\d{2}-\d{2}");

            string currentTransaction = "";

            foreach (var line in lines)
            {
                string trimmedLine = Regex.Replace(line, @"\s+", " ").Trim();

                if (dateStartRegex.IsMatch(trimmedLine))
                {
                    // If we found a new transaction start, push the previous one (if exists)
                    if (!string.IsNullOrEmpty(currentTransaction))
                    {
                        finalLines.Add(currentTransaction);
                    }
                    // Start a new transaction line
                    currentTransaction = trimmedLine;
                }
                else if (!string.IsNullOrEmpty(currentTransaction) && trimmedLine.Length > 0)
                {
                    // Continuation of the description from the previous line
                    currentTransaction += " " + trimmedLine;
                }
            }
            // Add the final transaction line
            if (!string.IsNullOrEmpty(currentTransaction))
            {
                finalLines.Add(currentTransaction);
            }

            return string.Join(Environment.NewLine, finalLines);
        }
    }
}
