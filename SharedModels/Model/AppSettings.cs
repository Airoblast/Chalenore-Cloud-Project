using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SharedModels.Model
{
    public class AppSettings
    {
        public string? SMSWizard_Connection {  get; set; }
        public string? DBConnectionString { get; set; }
        public string? DBConnectionString2 { get; set; }
        public string? Name { get; set; }
        public string AmplifinUser { get; set; }
        public string AmplifinPassword { get; set; }
    }
}
