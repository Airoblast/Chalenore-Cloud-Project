using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SharedModels.DTO
{
    public class LoanOfferDto
    {
        public int Term { get; set; }
        public decimal Amount { get; set; }
        public decimal InterestRate { get; set; }
        public decimal Installment { get; set; }
        public bool IsAffordable { get; set; }
    }
}
