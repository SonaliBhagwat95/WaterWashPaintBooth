using PaintBooth.Database;

namespace PaintBooth.Models
{
    public class ProposalPriceBIDViewModel
    {
        public ProposalModel ProposalDetails { get; set; }
        public PriceBIDModel PriceBIDDetails { get; set; }
        public ProposalModel MaterialList { get; set; }
        public PriceBIDModel PaymentTerms { get; set; }
        public BlowerDetails BlowerDetails { get; set; }
        public decimal exhaustPrice { get; set; }
        public EnquirySalesEnDetails salesEngineer { get; set; }
        public List<ExhaustDuctings> ExhaustDuctings { get; set; }
        public ExhaustDuctingSummary ExhaustDuctingSummary { get; set; }
        public string samplingPlatformAndLadder { get; set; }
        public List<ProposalBasisOfDesign> BasisOfDesignRows { get; set; } = new();
        public ControlPanelDetails ControlPanel { get; set; }
        public List<ProposalListItem> MakeListItems { get; set; } = new();
        public List<ProposalListItem> ExclusionItems { get; set; } = new();
        public HashSet<int> MakeExcludedDefaults { get; set; } = new();
        public HashSet<int> ExclusionExcludedDefaults { get; set; } = new();
    }
}
