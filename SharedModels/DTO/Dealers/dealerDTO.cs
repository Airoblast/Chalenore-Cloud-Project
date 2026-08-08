using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SharedModels.DTO.Dealers
{
    public class DealerDto
    {
        public int Line { get; set; } // Assuming this is a DB Identity ID
        public string SalesRep { get; set; }
        public string DealerName { get; set; }
        public string DealerCode { get; set; }
        public string Dlr_Cnslt { get; set; }
        public string No_Deals_Y_N { get; set; }
        public string Lnkd_Cnslt_Cd_1 { get; set; }
        public string Lnkd_Cnslt_Cd_2 { get; set; }
        public string Lnkd_Cnslt_Cd_3 { get; set; }
        public string Address { get; set; }
        public string Address1 { get; set; }
        public string Address2 { get; set; }
        public string Address3 { get; set; }
        public string City { get; set; }
        public string PostalCode { get; set; }
        public string Tel { get; set; }
        public string Fax { get; set; }
        public string Dlr_Type_HFO { get; set; }
        public int? Min_Score { get; set; }
        public string Cell { get; set; }
        public string Owner { get; set; }
        public string Contact { get; set; }
        public string ContactNo { get; set; }
        public string Owner_SA_ID { get; set; }
        public string Spivs { get; set; }
        public string Allocation_C_M_S { get; set; }
        public decimal? Cnslt_Per { get; set; }
        public decimal? Str_Per { get; set; }
        public decimal? Basic_Amt { get; set; }
        public int? GoodsCategoryID { get; set; }
        public string GoodsCategoryName { get; set; }
    }
}
