using System;

namespace SharedModels.DTO.Dealers
{
    /// <summary>
    /// One dealer row parsed from the crsmswiz.csv extract.
    /// Mirrors dbo.Dealers including the columns added by
    /// AlterDealersTable_AddDealerImportColumns.sql.
    /// </summary>
    public class dto_DealerImport
    {
        public string? Line { get; set; }
        public string? SalesRep { get; set; }
        public string? DealerName { get; set; }
        public string? DealerCode { get; set; }
        public string? Dlr_Cnslt { get; set; }
        public string? No_Deals_Y_N { get; set; }
        public decimal? Lnkd_Cnslt_Cd_1 { get; set; }
        public decimal? Lnkd_Cnslt_Cd_2 { get; set; }
        public decimal? Lnkd_Cnslt_Cd_3 { get; set; }
        public string? Address { get; set; }
        public string? Address1 { get; set; }
        public string? Address2 { get; set; }
        public string? Address3 { get; set; }
        public string? City { get; set; }
        public string? PostalCode { get; set; }
        public string? VATNo { get; set; }
        public string? Tel { get; set; }
        public string? Fax { get; set; }
        public string? Dlr_Type_HFO { get; set; }
        public decimal? Min_Score { get; set; }
        public string? Cell { get; set; }
        public string? Owner { get; set; }
        public string? OwnerFirstname { get; set; }
        public string? OwnerSurname { get; set; }
        public string? Contact { get; set; }
        public string? ContactNo { get; set; }
        public string? Contact2 { get; set; }
        public string? ContactNo2 { get; set; }
        public string? Contact3 { get; set; }
        public string? ContactNo3 { get; set; }
        public string? Owner_SA_ID { get; set; }
        public DateTime? DateEngaged { get; set; }
        public DateTime? LastDateAmended { get; set; }
        public string? Paid { get; set; }
        public string? Bankers { get; set; }
        public string? BankersBranch { get; set; }
        public string? BankersAccount { get; set; }
        public string? No_Type { get; set; }
        public string? Spivs { get; set; }
        public string? Allocation_C_M_S { get; set; }
        public decimal? Cnslt_Per { get; set; }
        public decimal? Str_Per { get; set; }
        public decimal? Basic_Amt { get; set; }
        public string? Orig_Spiv { get; set; }
        public decimal? Orig_Spiv_Value { get; set; }
        public decimal? Bonus_Val { get; set; }
        public decimal? Bonus_Cnt { get; set; }
        public decimal? Min_TO_PerMonth { get; set; }
        public decimal? Capped_PerDeal { get; set; }
        public DateTime? DateUpdated { get; set; }
        public string? Bank1 { get; set; }
        public string? AccType1 { get; set; }
        public string? Branch1 { get; set; }
        public string? BankAccNo1 { get; set; }
        public string? Bank2 { get; set; }
        public string? AccType2 { get; set; }
        public string? Branch2 { get; set; }
        public string? BankAccNo2 { get; set; }
        public string? Bank3 { get; set; }
        public string? AccType3 { get; set; }
        public string? Branch3 { get; set; }
        public string? BankAccNo3 { get; set; }
        public string? Email1 { get; set; }
        public string? Email2 { get; set; }
    }
}
