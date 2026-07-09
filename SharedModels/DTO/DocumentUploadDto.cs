using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SharedModels.DTO
{
    public class DocumentUploadDto
    {
        public IFormFile? ApplicationDocument { get; set; }
        public IFormFile? IdDocument { get; set; }
        public IFormFile? Payslip { get; set; }
        public IFormFile? BankStatement { get; set; }
        public List<IFormFile>? Contracts { get; set; }
        public List<IFormFile>? OtherDocuments { get; set; }
    }
}
