using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SharedModels.DTO
{
    public class dto_OCRStats
    {
       public decimal LastBalance { get; set; } = 0m;
        public int totalTransactions { get; set; } = 0;
    }
}
