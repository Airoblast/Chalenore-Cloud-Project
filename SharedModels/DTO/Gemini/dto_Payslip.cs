using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SharedModels.DTO.Gemini
{
   
        // Root myDeserializedClass = JsonConvert.DeserializeObject<Root>(myJsonResponse);
        public class Audit_Payslip
        {
            public bool result { get; set; }
            public string auditStatus { get; set; }
            public string message { get; set; }
            public string human_explanation { get; set; }
            public bool is_correct_document_type { get; set; }
            public string document_quality { get; set; }
        }

        public class Checks_Payslip
    {
            public GrossMinusDeductionsEqualsNetPay gross_minus_deductions_equals_net_pay { get; set; }
            public UifCalculation uif_calculation { get; set; }
            public PayeCalculation paye_calculation { get; set; }
            public YtdTotalsVerification ytd_totals_verification { get; set; }
            public SpellingCheck spelling_check { get; set; }
            public FormattingCheck formatting_check { get; set; }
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

        public class ExtractedData_Payslip
        {
            public Employee employee { get; set; }
            public Employer employer { get; set; }
            public string pay_period { get; set; }
            public string pay_date { get; set; }
            public string pay_day { get; set; }
            public List<Earning> earnings { get; set; }
            public List<Deduction> deductions { get; set; }
            public Summary summary { get; set; }
            public Audit_Payslip audit { get; set; }
        }

        public class FormattingCheck
        {
            public bool passed { get; set; }
            public string details { get; set; }
        }

        public class GrossMinusDeductionsEqualsNetPay
        {
            public bool passed { get; set; }
            public double expected { get; set; }
            public double actual { get; set; }
            public string details { get; set; }
        }

        public class PayeCalculation
        {
            public bool passed { get; set; }
            public string expected { get; set; }
            public double actual { get; set; }
            public string details { get; set; }
        }

        public class dtoPayslip
        {
            public ExtractedData_Payslip extracted_data { get; set; }
           // public Checks_Payslip checks { get; set; }
            public string fraud_risk_level { get; set; }
            public List<string> fraud_risk_flags { get; set; }
            public string human_explanation { get; set; }
            public List<PageRotation> pageRotations { get; set; }
        }

        public class SpellingCheck
        {
            public bool passed { get; set; }
            public string details { get; set; }
        }

        public class Summary
        {
            public double gross_earnings { get; set; }
            public double total_deductions { get; set; }
            public double net_pay { get; set; }
        }

        public class UifCalculation
        {
            public bool passed { get; set; }
            public double expected { get; set; }
            public double actual { get; set; }
            public string details { get; set; }
        }

        public class YtdTotalsVerification
        {
            public bool passed { get; set; }
            public string details { get; set; }
        }


    
}
