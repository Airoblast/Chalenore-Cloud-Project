using System;

namespace SharedModels.Classes
{
    public static class LoanCalculator
    {
        public static decimal GetDealTotalValue(decimal loan, decimal interestRate, int term, decimal installment)
        {
            if (loan <= 0m || term <= 0 || installment <= 0m)
            {
                return 0m;
            }

            // Initiation fee is capped based on interest rate
            decimal initiationFee = 0m;
            if (interestRate > 30m)
            {
                initiationFee = Convert.ToDecimal(550.0 + ((double)loan - 1000.0) * 0.1);
                if (initiationFee > 2600m)
                {
                    initiationFee = 2600m;
                }
            }
            else
            {
                initiationFee = Convert.ToDecimal(165.0 + ((double)loan - 1000.0) * 0.1);
                if (initiationFee > 1050m)
                {
                    initiationFee = 1050m;
                }
            }
            if (initiationFee < 0m)
            {
                initiationFee = 0m;
            }
            decimal initiationFeeVat = initiationFee * 0.15m;
            decimal principal = loan + initiationFee + initiationFeeVat;

            double monthlyRate = Convert.ToDouble(interestRate / 100m / 12m);
            double pmtVal = 0.0;
            if (monthlyRate == 0.0)
            {
                pmtVal = (double)principal / term;
            }
            else
            {
                pmtVal = (monthlyRate * (double)principal) / (1.0 - Math.Pow(1.0 + monthlyRate, -term));
            }

            decimal baseInstallment = Convert.ToDecimal(Math.Ceiling(pmtVal)) + 69m;
            decimal insurance = installment - baseInstallment;
            if (insurance < 0m)
            {
                insurance = 0m;
            }

            decimal pmtPortion = installment - 69m - insurance;
            if (pmtPortion < 0m)
            {
                pmtPortion = 0m;
            }

            decimal balance = principal;
            decimal totalPaid = 0m;

            for (int m = 1; m <= term; m++)
            {
                decimal interest = Math.Round(balance * (decimal)monthlyRate, 2, MidpointRounding.AwayFromZero);
                decimal duePMT = balance + interest;

                if (m == term || duePMT <= pmtPortion)
                {
                    decimal lastInstallment = duePMT + 69m + insurance;
                    totalPaid += lastInstallment;
                    balance = 0m;
                    break;
                }
                else
                {
                    totalPaid += installment;
                    balance = duePMT - pmtPortion;
                }
            }

            return Math.Round(totalPaid, 2, MidpointRounding.AwayFromZero);
        }
    }
}
