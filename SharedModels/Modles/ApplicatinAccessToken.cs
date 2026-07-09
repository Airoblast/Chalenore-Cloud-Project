using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SharedModels.Modles
{
    public class ApplicationAccessToken
    {
        public int Id { get; set; }
        public Guid Token { get; set; }
        public long ApplicationId { get; set; }
        public DateTime ExpiryDate { get; set; }
        public bool IsCompleted { get; set; }
        public DateTime CreatedDate { get; set; }
    }
}
