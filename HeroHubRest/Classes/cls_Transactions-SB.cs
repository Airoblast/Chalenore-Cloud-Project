using ClosedXML.Excel;
using SharedModels.DTO;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection.Metadata.Ecma335;
using System.Text.RegularExpressions;

namespace HeroHubRest.Classes
{
    public class cls_Transactions_SB
    {
        private static readonly CultureInfo ZaCulture = new CultureInfo("en-ZA");
        public List<dto_Transaction> ParseTransactionsFromText(string text)
        {


            var transactions = new List<dto_Transaction>();

            string cleanedText = CombineWrappedLines(text);
            //const string pattern = @"^(\d{2}\s[A-Za-z]{3}\s\d{2})\s+(.+?)\s+(-?[\d,\s]+\.\d{2}|)\s+(-?[\d,\s]+\.\d{2}|)\s+(-?[\d,\s]+\.\d{2})$";
            //const string pattern = @"^(\d{2}\s[A-Za-z]{3}\s\d{2})\s+(.*?)\s*(-?[\d,\s]+\.\d{2}|)\s*(-?[\d,\s]+\.\d{2}|)\s*(-?[\d,\s]+\.\d{2})$";
            const string pattern = @"^(\d{2}\s[A-Za-z]{3}\s\d{2})\s+(.*?)\s+(-?[\d,\s]+\.\d{2}|)\s*(-?[\d,\s]+\.\d{2}|)\s*(-?[\d,\s]+\.\d{2})$";
            //const string singleLinePattern = @"^(\d{2}\s[A-Za-z]{3}\s\d{2})\s+(.*?)\s*(-?[\d,\s]+\.\d{2}|)\s*(-?[\d,\s]+\.\d{2}|)\s*(-?[\d,\s]+\.\d{2})$";
            //const string singleLinePattern = @"^(\d{2}\s[A-Za-z]{3}\s\d{2})\s+(.*?)\s*(-?[\d,\s]+\.\d{2}|)\s*(-?[\d,\s]+\.\d{2}|)\s*(-?[\d,\s]+\.\d{2})$";
            const string singleLinePattern = @"^(\d{2}\s[A-Za-z]{3}\s\d{2})\s+(.*?)\s*(-?[\d,\s]+\.\d{2}|)\s*(-?[\d,\s]+\.\d{2}|)\s*(-?[\d,\s]+\.\d{2})(?:.*)$";
            //const string finalPattern = @"^(\d{2}\s[A-Za-z]{3}\s\d{2})\s+(.*?)\s*(-?[\d,\s]+\.\d{2}|)\s*(-?[\d,\s]+\.\d{2}|)\s*(-?[\d,\s]+\.\d{2})\s*(.*?)$";
            const string finalPattern = @"^(\d{2}\s[A-Za-z]{3}\s\d{2})\s+(.*?)\s+(-?[\d,\s]+\.\d{2}|)\s*(-?[\d,\s]+\.\d{2}|)\s*(-?[\d,\s]+\.\d{2})\s*(.*?)$";
            var matches = Regex.Matches(cleanedText, finalPattern, RegexOptions.Multiline);

            foreach (Match match in matches)
            {
                if (match.Groups.Count == 7)
                {
                    try
                    {
                        string amountStr = match.Groups[3].Value.Trim();
                        amountStr = amountStr.Replace(",", "");
                        var transaction = new dto_Transaction
                        {

                            TransactionDate = DateTime.ParseExact(match.Groups[1].Value, "dd MMM yy", CultureInfo.InvariantCulture),
                            Description = match.Groups[2].Value.Trim() + " " + match.Groups[6].Value.Trim(),
                            AmountIn = ParseAmount(amountStr, "In"),
                            AmountOut = ParseAmount(amountStr, "Out"),
                            RunningTotal = Convert.ToDecimal(match.Groups[5].Value.Trim().Replace(",", ""))
                        };
                        transactions.Add(transaction);
                    }
                    catch (FormatException ex)
                    {
                        Console.WriteLine($"Could not parse line: {match.Value}. Error: {ex.Message}");
                    }
                }
            }
            return transactions;
        }


        private string CombineWrappedLines(string text)
        {
            var lines = text.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            var combinedLines = new List<string>();

            // Regex to detect the start of a new transaction (a valid date at the start of a line)
            // and also check if the line CONTAINS an amount pattern near the end.
            var isTransactionStartRegex = new Regex(@"^\d{2}\s[A-Za-z]{3}\s\d{2}.*?\s(?:-?[\d,\s]+\.\d{2}|-?[\d,\s]+\.\d{2})", RegexOptions.Singleline);

            // Regex to detect lines that are LIKELY *only* description continuation
            // This looks for a line that does *not* start with a date.
            var isDescriptionContinuationRegex = new Regex(@"^[^0-9A-Za-z]");

            // Find the starting point of the transactions
            int startIndex = -1;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Contains("BALANCE")) // Look for the header "Description Payments Deposits Balance"
                {
                    startIndex = i + 1; // Start processing from the line *after* the header
                    break;
                }
            }
            if (startIndex == -1) startIndex = 0; // If header not found, start from the beginning

            for (int i = startIndex; i < lines.Length; i++)
            {
                string currentLine = lines[i].Trim();
                if (string.IsNullOrEmpty(currentLine) || currentLine.Contains("Available Balance") || currentLine.Contains("Standard Bank")) continue;

                // If the line starts with a date, it's a new transaction start
                if (currentLine.Length >= 6 && Char.IsDigit(currentLine[0]) && currentLine.Contains(" "))
                {
                    combinedLines.Add(currentLine);
                }
                else if (combinedLines.Any())
                {
                    // If the line does NOT start with a date, it's a continuation of the previous description
                    int lastIndex = combinedLines.Count - 1;
                    combinedLines[lastIndex] += " " + currentLine;
                }
            }

            return string.Join(Environment.NewLine, combinedLines);
        }

        private decimal ParseAmount(string amountStr, string Amounttype)
        {
            // 1. Trim whitespace and check if the string is effectively empty
            if (string.IsNullOrWhiteSpace(amountStr))
            {
                return 0m; // Return 0 if the string is empty or just whitespace
            }

            // 2. Try to parse the string using the South African culture
            // NumberStyles.Any handles commas (thousands) and negative signs.
            if (decimal.TryParse(amountStr, NumberStyles.Any, ZaCulture, out decimal amount))
            {
                if(amount > 0 && Amounttype == "In")
                {
                    return amount;
                }
                else if(amount < 0 && Amounttype == "Out")
                {
                    return amount;
                }
                else if (Amounttype == "Running")
                {
                    return amount;
                }

                    return 0;
            }

            // 3. Log an error if parsing failed and return 0
            Console.WriteLine($"Warning: Failed to parse amount string: '{amountStr}'");
            return 0m;
        }
        public class ExtractedAmounts
        {
            public decimal Fee { get; set; }
            public decimal RunningBalance { get; set; }
            public decimal OriginalCreditAmount { get; set; } // May be 0
            public decimal OriginalDebitAmount { get; set; }  // May be 0
        }
        public ExtractedAmounts ExtractTransactionAmounts(string inputString)
        {
            var values = new List<decimal>();
            var result = new ExtractedAmounts(); // Use a class that includes Fee

            // Threshold for classifying a debit as a fee vs. a main withdrawal
            const decimal FeeThreshold = -5.00m;

            // This regex pattern finds all relevant numeric data
            var regex = new Regex(@"(-?[\d\s,]+\.\d{2,}\*?)");
            MatchCollection matches = regex.Matches(inputString);

            foreach (Match match in matches)
            {
                string numberStr = match.Value;
                string cleanedNumber = numberStr.Replace(" ", "").Replace(",", ".").TrimEnd('*', '-');

                if (decimal.TryParse(cleanedNumber, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal parsedValue))
                {
                    values.Add(parsedValue);
                }
            }

            // --- Handling Logic ---
            int count = values.Count;

            if (count == 0)
            {
                return result;
            }

            // 1. The Running Balance is ALWAYS the last number found.
            result.RunningBalance = values[count - 1];

            // Get all amounts *before* the running balance.
            var transactionFields = values.Take(count - 1).ToList();

            // Separate lists for clarity
            var debits = transactionFields.Where(v => v < 0).ToList();
            var credits = transactionFields.Where(v => v > 0).ToList();

            // 2. Process Debits: Separate into Fee and Withdrawal based on threshold
            decimal totalFee = 0m;
            decimal mainWithdrawal = 0m;

            foreach (var debit in debits)
            {
                // Your heuristic logic: If amount is larger than -5 (e.g., -3.50), it's a fee.
                if (debit > FeeThreshold)
                {
                    totalFee += Math.Abs(debit);
                }
                else // Amount is -5.00 or less (e.g., -100.00), it's the main withdrawal.
                {
                    // We assume the largest negative number is the main withdrawal amount, 
                    // but for simplicity here, we take the last one found exceeding the threshold.
                    // If multiple large debits exist, you may need further refinement.
                    mainWithdrawal = debit;
                }
            }

            // 3. Process Credits: Assume the largest positive number is the main deposit.
            decimal mainCredit = credits.Any() ? credits.Max() : 0m;

            // --- Final Assignment ---

            // Assign Fee
            result.Fee = totalFee;

            // Assign main transaction amount based on what was found
            if (mainCredit > 0)
            {
                result.Fee = mainCredit;
                result.OriginalCreditAmount = mainCredit;
            }
            else if (mainWithdrawal < 0)
            {
                result.Fee = mainWithdrawal;
                result.OriginalDebitAmount = Math.Abs(mainWithdrawal);
            }

            // Note: The 'result.TransactionAmount' now holds the Net primary transaction amount.
            // The OriginalCreditAmount/OriginalDebitAmount holds the raw amounts.

            return result;
        }
       

        public byte[] ExportTransactionsToExcel(List<dto_Transaction> transactions)
        {
            // 1. Create a new workbook
            using (var workbook = new XLWorkbook())
            {
                // 2. Add a worksheet
                var worksheet = workbook.Worksheets.Add("Transactions");

                // 3. Add headers
                worksheet.Cell("A1").Value = "Id";
                worksheet.Cell("B1").Value = "Transaction Date";
                worksheet.Cell("C1").Value = "Description";
                worksheet.Cell("D1").Value = "Amount";
                worksheet.Cell("E1").Value = "RunningTotal";

                // Style the header row
                var headerRow = worksheet.Row(1);
                headerRow.Style.Font.Bold = true;
                headerRow.Style.Fill.BackgroundColor = XLColor.LightGray;

                // 4. Loop through transactions and add them to the worksheet
                int currentRow = 2; // Start from the second row
                foreach (var transaction in transactions)
                {
                    worksheet.Cell(currentRow, 1).Value = transaction.Id;
                    worksheet.Cell(currentRow, 2).Value = transaction.TransactionDate;
                    worksheet.Cell(currentRow, 3).Value = transaction.Description;
                    worksheet.Cell(currentRow, 4).Value = transaction.AmountIn;
                    worksheet.Cell(currentRow, 5).Value = transaction.RunningTotal;
                    currentRow++;
                }

                // 5. Adjust column widths to content
                worksheet.Columns().AdjustToContents();

                // 6. Save to a memory stream
                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return stream.ToArray();
                }
            }
        }
    }
}
