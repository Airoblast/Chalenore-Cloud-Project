using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SMSWizardServiceCloud.dto
{
    // --- ID DOCUMENT DTOs ---
    public class IDAudit
    {
        public bool passed { get; set; }
        public string message { get; set; }
        public bool is_correct_document_type { get; set; }
    }

    public class IDChecks
    {
        public bool id_number_format_valid { get; set; }
        public bool id_number_checksum_valid { get; set; }
        public bool dob_matches_id_number { get; set; }
        public bool age_consistent_with_photo { get; set; }
        public bool layout_matches_sa_id_template { get; set; }
        public bool text_font_alignment_consistent { get; set; }
        public bool photo_area_suspicious { get; set; }
        public bool barcode_matches_id_number { get; set; }
        public object mrz_matches_printed_data { get; set; }
        public bool image_quality_low { get; set; }
    }

    public class IDExtractedData
    {
        public string document_type { get; set; }
        public string id_number { get; set; }
        public string full_name { get; set; }
        public string date_of_birth { get; set; }
        public string gender_from_id { get; set; }
        public string gender_from_face { get; set; }
        public string citizenship { get; set; }
    }

    public class IDDoc_DTO
    {
        public IDExtractedData extracted_data { get; set; }
        public IDChecks checks { get; set; }
        public string fraud_risk_level { get; set; }
        public List<string> fraud_risk_flags { get; set; }
        public string human_explanation { get; set; }
        public IDAudit audit { get; set; }
        public List<PageRotation> pageRotations { get; set; }
    }

    // --- PAYSLIP DTOs ---
    public class Audit_Payslip
    {
        public bool result { get; set; }
        public string auditStatus { get; set; }
        public string message { get; set; }
        public string human_explanation { get; set; }
        public bool is_correct_document_type { get; set; }
    }

    public class Deduction
    {
        public string description { get; set; }
        public double amount { get; set; }
    }

    public class Earning
    {
        public string description { get; set; }
        public double amount { get; set; }
    }

    public class Employee
    {
        public string name { get; set; }
        public string surname { get; set; }
        public string employee_number { get; set; }
        public string department { get; set; }
        public object supervisor { get; set; }
        public string tax_number { get; set; }
        public string id_number { get; set; }
        public int years_employed { get; set; }
        public int months_employed { get; set; }
    }

    public class Employer
    {
        public string companyname { get; set; }
        public string name { get; set; }
        public string address { get; set; }
        public object tel_code { get; set; }
        public object tel { get; set; }
        public object paye_ref { get; set; }
    }

    public class Summary_Payslip
    {
        public double gross_earnings { get; set; }
        public double total_deductions { get; set; }
        public double net_pay { get; set; }
    }

    public class ExtractedData_Payslip
    {
        public Employee employee { get; set; }
        public Employer employer { get; set; }
        public string pay_period { get; set; }
        public string pay_date { get; set; }
        public string pay_day { get; set; }
        public List<Earning> earnings { get; set; }
        public List<Deduction> deductions { get; set; }
        public Summary_Payslip summary { get; set; }
        public Audit_Payslip audit { get; set; }
    }

    public class dtoPayslip
    {
        public ExtractedData_Payslip extracted_data { get; set; }
        public string fraud_risk_level { get; set; }
        public List<string> fraud_risk_flags { get; set; }
        public string human_explanation { get; set; }
        public List<PageRotation> pageRotations { get; set; }
    }
}
