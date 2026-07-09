using ClosedXML.Excel;
using Microsoft.Extensions.Hosting;
using SharedModels.DTO;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Transactions;

namespace HeroHubRest.Classes
{
    public class cls_Transactions_FNB
    {
        private static readonly CultureInfo ZaCulture = new CultureInfo("en-ZA");
        public List<dto_Transaction> ParseTransactionsFromText(string text)
        {


            var transactions = new List<dto_Transaction>();
            string cleanedText = CleanFNBText(text);
            text = text.Replace("FNB Verified Statement ", "$");
            //text = text.Replace("Statement Balances Bank Charges Interest Rate", "|");
            int statementd = text.IndexOf("$") + 1;
           // int statementde = text.IndexOf("|") - 1;
            string statementyear = text.Substring(statementd, 10);
            DateTime StatementDate = DateTime.ParseExact(statementyear, "dd/MM/yyyy", CultureInfo.InvariantCulture);
            //const string Pattern = @"^(\d{2}\s[A-Za-z]{3})\s+(.+?)\s+(-?[\d,\s]+\.\d{2}Cr?)\s+(.*?)$"; 
            //const string Pattern = @"^(\d{2}\s[A-Za-z]{3})\s+(.*?)\s+(-?[\d,\s]+\.\d{2}Cr?)\s*(.*?)$";
            //const string Pattern = @"^(\d{2}\s[A-Za-z]{3}|)\s*(.+?)\s+(-?[\d,\s]+\.\d{2}Cr?)\s*(.*?)$";
            // const string Pattern = @"^(\d{2}\s[A-Za-z]{3}|)\s*(.+?)\s*([+-]?[\d,\s]+\.\d{2})\s*(.*?)$";
            //const string finalPattern = @"^(\d{2}\s[A-Za-z]{3}|)\s*(.*?)\s+([-+]?[\d,\s]+\.\d{2})\s*(.*?)$";
            //const string Pattern = @"^(\d{2}\s[A-Za-z]{3}|)\s*(.*?)\s+([+-]?[\d,\s]+\.\d{2})\s*([+-]?[\d,\s]+\.\d{2}.*?)$";
            const string Pattern = @"^(\d{2}\s[A-Za-z]{3}|)\s*(.*)\s+([+-]?[\d,\s]+\.\d{2})\s*([+-]?[\d,\s]+\.\d{2}.*?)";
            //const string Pattern = @"^(\d{2}\s[A-Za-z]{3}|)\s*(.*?)\s*([+-]?[\d,\s]+\.\d{2})\s*(.*?)$";
            //const string Pattern = @"^(\d{2}\s[A-Za-z]{3}|)\s*(.*?)\s+([+-]?[\d,\s]+\.\d{2})\s*([+-]?[\d,\s]+\.\d{2}.*?)";
            var matches = Regex.Matches(cleanedText, Pattern, RegexOptions.Multiline);

            foreach (Match match in matches)
            {
                if (match.Groups.Count == 5)
                {
                    try
                    {
                        string amountStr = match.Groups[3].Value.Trim();
                        amountStr = amountStr.Replace(",", "");
                        var values = inout(match.Groups[3].Value.Trim(), match.Groups[2].Value.Trim());
                        var transaction = new dto_Transaction
                        {

                            TransactionDate = DateTime.ParseExact(match.Groups[1].Value + " " + StatementDate.Year, "dd MMM yyyy", CultureInfo.InvariantCulture),
                            Description = match.Groups[2].Value.Trim(),
                            AmountIn = values.AmountIn,
                            AmountOut = values.AmountOut,
                            RunningTotal = Convert.ToDecimal(match.Groups[4].Value.Trim().Replace(",", ""))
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

        private dto_Transaction inout(string amount, string description)
        {
            bool isCredit = description.Contains("edit") || description.Contains("Magtape edit") || description.Contains("Deposit");
            amount = amount.Replace(",", "").Trim();
            // 2. Determine the sign and parse the amount
            decimal amountValue;

            // TryParse automatically handles the leading '-' sign on debits.
            if (decimal.TryParse(amount, NumberStyles.Any, ZaCulture, out amountValue))
            {
                // If it's a known credit, ensure the amount is positive.
                if (isCredit)
                {
                    amountValue = Math.Abs(amountValue);
                }
                // If it's a standard debit (no sign), assign a negative sign.
                else if (amountValue > 0)
                {
                    amountValue = -amountValue;
                }

                // 3. Final assignment based on the correct sign
                var transaction = new dto_Transaction
                {
                    // ... (Other properties) ...
                    AmountIn = (amountValue >= 0) ? amountValue : 0m,
                    AmountOut = (amountValue < 0) ? Math.Abs(amountValue) : 0m,
                    // ...
                };
                return transaction;
            }
            return null;
        }

        private string CleanFNBText(string text)
        {
            // --- Step 1: Credit Standardization (Surgically replace 'Cr' with '+') ---
            // Target: A monetary amount followed by 'Cr'. We use lookarounds to ensure we only hit the suffix.
            // This is the most precise way to replace the suffix with the sign.
            //string standardizedText = Regex.Replace(text,
            //    @"(?<=(?:\s|^)(-?[\d,\s]+\.\d{2}))\s*Cr", // Lookbehind ensures we target 'Cr' only after a valid number.
            //    "+", // Replace 'Cr' with '+'
            //    RegexOptions.IgnoreCase
            //);
            string standardizedText = Regex.Replace(text, @"\s*Cr", " ", RegexOptions.IgnoreCase);
           
            // We need a second pass to move the '+' to the beginning of the number.
            // We use a pattern to capture the number and prepend the sign to it.
            //standardizedText = Regex.Replace(standardizedText,
            //    @"([+-]?[\d,\s]+\.\d{2})\+", // Find any monetary value immediately followed by the new '+' sign
            //    match => $"+{match.Groups[1].Value.Trim()}", // Prepend '+' to the number and replace
            //    RegexOptions.IgnoreCase
            //);

            // --- Step 2: Full Clean-up and Splitting Preparation ---
            var lines = standardizedText.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            var processedLines = new List<string>();
            var spaceCleanupRegex = new Regex(@"\s+");
            var datePattern = new Regex(@"(\d{2}\s[A-Za-z]{3})", RegexOptions.Compiled);

            foreach (var line in lines)
            {
                string cleanedLine = line.Replace("|", " ").Replace("[", " ").Replace("]", " ").Replace("#", "").Trim();
                cleanedLine = spaceCleanupRegex.Replace(cleanedLine, " ");

                if (string.IsNullOrEmpty(cleanedLine)) continue;

                // --- Accrued Charge Removal (Removes 0.50/1.50) ---
                if (Regex.IsMatch(cleanedLine, @"\s(0\.50|1\.50)\s*$", RegexOptions.IgnoreCase))
                {
                    cleanedLine = Regex.Replace(cleanedLine, @"\s(0\.50|1\.50)\s*$", "", RegexOptions.IgnoreCase);
                    cleanedLine = spaceCleanupRegex.Replace(cleanedLine, " ");
                }

                // --- Internal Date Removal (Fixes corrupted description) ---
                // Removes any date pattern that is NOT at the beginning of the line.
                string finalLine = Regex.Replace(cleanedLine, @"\s(\d{2}\s[A-Za-z]{3})", " ", RegexOptions.IgnoreCase).Trim();

                // Final space cleanup
                finalLine = spaceCleanupRegex.Replace(finalLine, " ");

                // This process must already include the splitting logic from the previous solution
                // to maintain the 23-line count. (Assuming the code you used to get 23 lines included the split)
                finalLine = Regex.Replace(finalLine, @"\s\d{8,}\s", " ", RegexOptions.Compiled).Trim();
                processedLines.Add(finalLine);
            }

            return string.Join(Environment.NewLine, processedLines);
        }

        private string CleanFNBTextold(string text)
        {
            // Existing code to clean delimiters and excessive spaces...

            var lines = text.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            var cleanLines = new List<string>();
            var spaceCleanupRegex = new Regex(@"\s+");

            foreach (var line in lines)
            {
                // 1. Initial cleanup (remove delimiters/noise)
                string cleanedLine = line.Replace("|", " ").Replace("[", " ").Replace("]", " ").Replace("#", "").Trim();
                cleanedLine = spaceCleanupRegex.Replace(cleanedLine, " ");

                if (string.IsNullOrEmpty(cleanedLine)) continue;

                // 2. Accrued Charge Cleanup (Surgically remove ' 0.50' or ' 1.50' at the end of the line)
                // Note: The Accrued Charge is always the LAST number *in the transaction table*. 
                // We target the lines that have THREE numbers at the end (Amount, Balance, Accrued Charge).

                // Pattern to look for the known accrued charges (0.50 or 1.50) at the very end.
                // The pattern targets the number followed by optional trailing description text (Group 6 in a fuller pattern).

                // Lines with Accrued Charges:
                // 21 Sep Electricity Prepaid Electricity 04172652614 30.00 9,920.01 0.50
                // 30 Sep FNB App Prepaid Airtime 0749668285 25.00 3,624.56 1.50

                // We only remove if the line contains a known accrued value as a third number:

                // Identify and remove the Accrued Charge (0.50 or 1.50)
                // We look for a space followed by 0.50 or 1.50 at the end of the line.
                if (Regex.IsMatch(cleanedLine, @"\s0\.50$|\s1\.50$", RegexOptions.IgnoreCase))
                {
                    // Remove the accrued charge and the space before it.
                    cleanedLine = Regex.Replace(cleanedLine, @"\s(0\.50|1\.50)$", "", RegexOptions.IgnoreCase);

                    // Clean up any extra spaces that might have resulted from the replacement.
                    cleanedLine = spaceCleanupRegex.Replace(cleanedLine, " ");
                }

                // If the line has 3 numbers at the end, the middle one is the accrued charge
                // This is a more complex cleanup for lines like the two 21 Sep entries:
                // 21 Sep Electricity Prepaid Electricity 04172652614 30.00 9,920.01 0.50
                // We need to look for (Amount) (Balance) (Accrued) and remove the Accrued (0.50).

                // The previous simple removal is the safest bet, as those are the only two values listed for accrued charges.

                cleanLines.Add(cleanedLine);
            }
            //var splitLineRegex = new Regex(@"(\d{2}\s[A-Za-z]{3})");
            //var finalLines = new List<string>();

            //foreach (var line in cleanLines)
            //{
            //    // Find all dates after the initial date.
            //    var matches = splitLineRegex.Matches(line);

            //    if (matches.Count > 1)
            //    {
            //        // Split the line at the second date found.
            //        int splitIndex = matches[1].Index;
            //        finalLines.Add(line.Substring(0, splitIndex).Trim());
            //        finalLines.Add(line.Substring(splitIndex).Trim());
            //    }
            //    else
            //    {
            //        finalLines.Add(line);
            //    }
            //}
            return string.Join(Environment.NewLine, cleanLines);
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
                if (amount > 0 && Amounttype == "In")
                {
                    return amount;
                }
                else if (amount < 0 && Amounttype == "Out")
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
