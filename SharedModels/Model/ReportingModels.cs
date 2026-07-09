using System.Collections.Generic;

namespace SharedModels.Model
{
    public class SharedReport_Name
    {
        public string ReportName { get; set; }
        public string Text1 { get; set; }
        public string Text2 { get; set; }
        public string Date1 { get; set; }
        public string Date2 { get; set; }
        public string? ReportFile { get; set; }
        public string? Parameters { get; set; }
        public bool IsExcel { get; set; }
    }

    public class SharedReportData
    {
        public string? f1 { get; set; }
        public string? f2 { get; set; }
        public string? f3 { get; set; }
        public string? f4 { get; set; }
        public string? f5 { get; set; }
        public string? f6 { get; set; }
        public string? f7 { get; set; }
        public string? f8 { get; set; }
        public string? f9 { get; set; }
        public string? f10 { get; set; }
        public string? f11 { get; set; }
        public string? f12 { get; set; }
        public string? f13 { get; set; }
        public string? f14 { get; set; }
        public string? f15 { get; set; }
        public string? f16 { get; set; }
        public string? f17 { get; set; }
        public string? f18 { get; set; }
        public string? f19 { get; set; }
        public string? f20 { get; set; }
        public string? f21 { get; set; }
        public string? f22 { get; set; }
        public string? f23 { get; set; }
        public string? f24 { get; set; }
        public string? f25 { get; set; }
        public string? f26 { get; set; }
        public string? f27 { get; set; }
        public string? f28 { get; set; }
        public string? f29 { get; set; }
        public string? f30 { get; set; }
        public string? f31 { get; set; }
        public string? f32 { get; set; }
        public string? f33 { get; set; }
        public string? f34 { get; set; }
        public string? f35 { get; set; }
        public string? f36 { get; set; }
        public string? f37 { get; set; }
        public string? f38 { get; set; }
        public string? f39 { get; set; }
        public string? f40 { get; set; }
        public string? f41 { get; set; }
        public string? f42 { get; set; }
        public string? f43 { get; set; }
        public string? f44 { get; set; }
        public string? f45 { get; set; }
        public string? f46 { get; set; }
        public string? f47 { get; set; }
        public string? f48 { get; set; }
        public string? f49 { get; set; }
        public string? f50 { get; set; }
        public string? f51 { get; set; }
        public string? f52 { get; set; }
        public string? f53 { get; set; }
        public string? f54 { get; set; }
        public string? f55 { get; set; }
        public string? f56 { get; set; }
    }

    public class SharedReportNames
    {
        public List<SharedReport_Name> ReportName { get; set; } = new();
        public int TotalCount { get; set; } = 0;
        public float page { get; set; }
        public float perPage { get; set; }
        public float totalPages { get; set; }
    }

    public class ReportConfig
    {
        public long ReportID { get; set; }
        public string ReportName { get; set; }
        public string ReportQuery { get; set; }
        public string? V1 { get; set; }
        public string? V2 { get; set; }
        public string? D1 { get; set; }
        public string? D2 { get; set; }
        public string? Reportfile { get; set; }
        public string? Parameters { get; set; }
        public bool IsExcel { get; set; }
    }

    public class ReportQueryParameters
    {
        public string ReportName { get; set; } = string.Empty;
        public string? Par1 { get; set; }
        public string? Par2 { get; set; }
        public string? Par3 { get; set; }
        public string? Par4 { get; set; }
        public string? Par5 { get; set; }
        public string? Par6 { get; set; }
        public string? Par7 { get; set; }
        public string? Par8 { get; set; }
        public string? Par9 { get; set; }
        public string? Par10 { get; set; }
    }
}
