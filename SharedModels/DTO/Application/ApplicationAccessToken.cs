using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SharedModels.DTO.Application
{
    public class CreateTokenRequest
    {
        public long ApplicationId { get; set; }
        public DateTime ExpiryDate { get; set; }
    }

    // Input DTO for Update
    public class UpdateTokenRequest
    {
        public bool IsCompleted { get; set; }
        public DateTime? ExpiryDate { get; set; }
    }
}
