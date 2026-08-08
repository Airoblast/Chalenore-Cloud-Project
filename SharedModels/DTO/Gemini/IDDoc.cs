using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SharedModels.DTO.Gemini
{
    public class IDAudit
    {
        public bool passed { get; set; }
        public string message { get; set; }
        public bool is_correct_document_type { get; set; }
        public string document_quality { get; set; }
    }

    public class Checks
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

    public class ExtractedData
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
        public ExtractedData extracted_data { get; set; }
        public Checks checks { get; set; }
        public string fraud_risk_level { get; set; }
        public List<string> fraud_risk_flags { get; set; }
        public string human_explanation { get; set; }
        public IDAudit audit { get; set; }
        public List<PageRotation> pageRotations { get; set; }
    }
}
