using ClosedXML.Excel;
using SharedModels.DTO;
using System.Globalization;
using System.Text.RegularExpressions;

namespace HeroHubRest.Classes
{
    public class cls_Transactions_Netbank
    {
        private static readonly CultureInfo ZaCulture = new CultureInfo("en-ZA");
        public List<dto_Transaction> ParseTransactionsFromText(string text, decimal lastBalance)
        {


            var transactions = new List<dto_Transaction>();
            string cleanedText = CleanNedbankText(text);

            const string Pattern = @"^(\d{2}\/\d{2}\/\d{4})\s+(.+?)\s+([+-]?[\d,\s]+\.\d{2}|)\s*([+-]?[\d,\s]+\.\d{2}|)\s*([+-]?[\d,\s]+\.\d{2}|)\s*([+-]?[\d,\s]+\.\d{2})";
            
            // Note: Nedbank uses dd/MM/yyyy date format and a comma for thousands separator (ZA culture).
            var saCulture = new CultureInfo("en-ZA");
            var matches = Regex.Matches(cleanedText, Pattern, RegexOptions.Multiline);
            
            var parseCulture = CultureInfo.InvariantCulture;
            foreach (Match match in matches)
            {
                if (match.Groups[2].Value.Contains("Opening balance"))
                {
                    lastBalance = ParseAmount(match.Groups[6].Value.Replace(" ", ""), parseCulture);
                }
                else
                {
                    if (match.Groups.Count == 7)
                    {
                        try
                        {
                            // G1: Date, G2: Description, G3: Fees, G4: Debits, G5: Credits, G6: Balance
                            decimal change = ParseAmount(match.Groups[6].Value.Replace(" ", ""), parseCulture) - lastBalance;
                            bool isIncome = false;
                            if (change > 0)
                            {
                                isIncome =  true;
                            }
                            dto_Transaction Values;
                            if (match.Groups[4].Value != "")
                            {
                                 Values = inout(match.Groups[4].Value, isIncome);
                            }
                            else
                            {
                                 Values = inout(match.Groups[3].Value, isIncome);
                            }

                            var transaction = new dto_Transaction
                            {
                                // Note: If you encounter issues with date parsing, you may need to add error handling.
                                TransactionDate = DateTime.ParseExact(match.Groups[1].Value, "dd/MM/yyyy", parseCulture),
                                Description = match.Groups[2].Value.Trim(),

                                // G3: Fees (Parse directly, assign to Fee field)
                                Fee = 0,

                                // G4: Debits (AmountOut)
                                AmountOut = Values.AmountOut,

                                // G5: Credits (AmountIn)

                                AmountIn = Values.AmountIn,

                                // G6: Balance
                                RunningTotal = ParseAmount(match.Groups[6].Value.Replace(" ", ""), parseCulture)
                                
                            };
                            lastBalance = ParseAmount(match.Groups[6].Value.Replace(" ", ""), parseCulture);
                            transactions.Add(transaction);
                        }
                        catch (FormatException ex)
                        {
                            // Log the failing line to debug the structure.
                            Console.WriteLine($"Could not parse line: {match.Value}. Error: {ex.Message}");
                        }
                        //try
                        //{
                        //    string amountStr = match.Groups[3].Value.Trim();
                        //    amountStr = amountStr.Replace(",", "");
                        //    var transaction = new dto_Transaction
                        //    {

                        //        TransactionDate = DateTime.ParseExact(match.Groups[1].Value, "dd/MM/yyyy", parseCulture),
                        //        Description = match.Groups[2].Value.Trim(),
                        //        AmountIn = ParseAmount(amountStr, "In"),
                        //        AmountOut = ParseAmount(amountStr, "Out"),
                        //        RunningTotal = Convert.ToDecimal(match.Groups[6].Value.Trim().Replace(",", ""))
                        //    };
                        //    transactions.Add(transaction);
                        //}
                        //catch (FormatException ex)
                        //{
                        //    Console.WriteLine($"Could not parse line: {match.Value}. Error: {ex.Message}");
                        //}
                    }
                }
            }
            return transactions;
        }


        private dto_Transaction inout(string amount, bool isIncome)
        {
            if(amount.Substring(0,1) == "-")
            {
                amount = amount.Replace("-", "").Trim();
                if (amount.Contains(" "))
                {
                    int indexofspace = amount.IndexOf(" ");
                    amount = amount.Substring(indexofspace, amount.Length - indexofspace);
                }
            }
          
            amount = amount.Replace(",", "").Trim();
            // 2. Determine the sign and parse the amount
            decimal amountValue;

            // TryParse automatically handles the leading '-' sign on debits.
            if (decimal.TryParse(amount, NumberStyles.Any, ZaCulture, out amountValue))
            {
                // If it's a known credit, ensure the amount is positive.
                if (isIncome)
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

        private string CleanNedbankText(string text)
        {
            // Remove the header junk and unnecessary delimiters
            string cleanedText = text.Replace("ee enti a VAT (R) Total (R)", "")
                                     .Replace("Tran listno Date Description Fees (R) Debits (R) Credits (R) Balance (R)", "")
                                     .Replace(" | ", " ") // Remove known delimiters
                                     .Replace("|", " ")
                                     .Replace("+ ", " ")
                                     .Replace(" * ", " ")
                                     .Replace(" — ", " ")
                                     .Replace("—", " ")
                                     .Replace(":", " ") // Standardize colons in descriptions/metadata
                                     .Replace("(", " ")
                                     .Replace(")", " ")
                                     .Replace(",", " "); // Temporarily remove commas to simplify amount pattern

            // Replace multiple spaces with a single space
            //  cleanedText = Regex.Replace(cleanedText, @"\s+", " ").Trim();
            string pattern = @"^\d{6}\s*";

            cleanedText = Regex.Replace(
                cleanedText,
                pattern,
                string.Empty, // Replace the match with an empty string
                RegexOptions.Compiled | RegexOptions.Multiline
            ).Trim();

            cleanedText = Regex.Replace(cleanedText, @"\s\d{6,}\s", " ", RegexOptions.Compiled);
            // Note: We are deliberately NOT removing the date inside the description yet
            // because that often causes misalignments. We will handle the date inference in the loop.

            return cleanedText;
        }
        private decimal ParseAmount(string amountStr, CultureInfo culture)
        {
            if (string.IsNullOrWhiteSpace(amountStr)) return 0m;

            // Uses NumberStyles.Any to handle the optional leading sign.
            if (decimal.TryParse(amountStr, NumberStyles.Any, culture, out decimal amount))
            {
                return amount; // Use Math.Abs for G3, G4, G5 as columns imply direction
            }
            return 0m;
        }

        private decimal ParseAmountold(string amountStr, string Amounttype)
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
