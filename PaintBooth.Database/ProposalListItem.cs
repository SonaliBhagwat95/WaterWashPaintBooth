using System.ComponentModel.DataAnnotations;

namespace PaintBooth.Database
{
    
    public class ProposalListItem
    {
        [Key] 
        public int ItemID { get; set; }
        public int EnquiryID { get; set; }
        public string ListType { get; set; } = "";
        public int SortOrder { get; set; }
        public string? Col1 { get; set; }
        public string? Col2 { get; set; }
        public bool IsHeading { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime? CreatedDate { get; set; }
        public DateTime? ModifiedDate { get; set; }
        public int? DefaultIndex { get; set; }
        public bool IsIncluded { get; set; } = true;
    }
    /// List types + the rows a new proposal starts with (same as the old hard-coded tables)
    public static class ProposalLists
    {
        public const string Make = "Make";
        public const string Exclusion = "Exclusion";

        public static readonly (string Col1, string Col2, bool IsHeading)[] MakeDefaults =
        {
            ("Blower",            "Bullows/Mittal/Equivalent",        false),
            ("Electric Motors",   "Siemens/Bharat Bijlee/Equivalent", false),
            ("Electrical Cables", "Polycab/Equivalent",               false),
            ("Tube-Light",        "TRI-FLP / Equivalent.",            false),
            ("Material of Construction for Sheet Metal", "",         true),
            ("GI/MS/SS 304",      "Jindal /Essar",                    false),
        };

        public static readonly string[] ExclusionDefaults =
        {
            "All civil engineering work for Pit, Trench, RCC design.",
            "All service utilities points piping up to off take points.",
            "Material unloading and shifting to weatherproof shed at site.",
            "Earthing and earthing pits for electrical and instrumentation systems and control panels will be provided by the Customer.",
            "Power correction equipment, if necessary, to be provided by Customer.",
            "Compressor, Air dryer, Air receiver, generator set if required.",
            "Shop and maintenance lighting for building, Plant lighting other than equipment lighting specified.",
            "Puncturing of roof for duct routing and sealing during erection.",
            "If Required platform and ladder for inspection and sampling port.",
            "All Blowers & Rotating Equipment's and accessories placed outside in open to weather should be protected by suitable leak proof shed by Customer with due maintenance clear space all around the equipment.",
            "Customer will provide support of forklift, stacker in installation period whenever required.",
            "Site Office, Drinking water and toilet facility for our site engineers.",
            "Fire extinguishing system, its water circulation pumps and for the Shop including our equipment's.",
            "Chemical, Powder, paint, and all utilities required for trial and commissioning.",
            "Pollution Control Certificate.",
            "Unused & Excess Material Will Be Taken to Bullows.",
            "Working Platform in Booths."
        };
    }

}
