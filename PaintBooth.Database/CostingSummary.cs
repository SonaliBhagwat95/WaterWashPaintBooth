using System.ComponentModel.DataAnnotations;

namespace PaintBooth.Database
{
    public class CostingSummary
    {
        [Key]
        public int CostingSummaryId { get; set; }

        public int EnquiryID { get; set; }

        [Required, MaxLength(50)]
        public string EnquiryCode { get; set; } = "";

        // ── weights (kg) ──
        public decimal PanelNetWeight { get; set; }
        public decimal PanelGrossWeight { get; set; }

        public decimal ECPanelNetWeight { get; set; }
        public decimal ECPanelGrossWeight { get; set; }

        public decimal MetalBaffleNetWeight { get; set; }
        public decimal MetalBaffleGrossWeight { get; set; }

        public decimal TransitionNetWeight { get; set; }
        public decimal TransitionGrossWeight { get; set; }

        public decimal ExhaustNetWeight { get; set; }
        public decimal ExhaustGrossWeight { get; set; }

        public decimal FrameNetWeight { get; set; }
        public decimal FrameGrossWeight { get; set; }

        public decimal AdditionalRMWeight { get; set; }
        public decimal TotalRMWeight { get; set; }

        // ── costs (₹) ──
        public decimal PanelCost { get; set; }
        public decimal ExhaustCost { get; set; }
        public decimal FrameCost { get; set; }
        public decimal AdditionalRMCost { get; set; }
        public decimal TotalCostOfRM { get; set; }

        // ── audit ──
        public int? CreatedBy { get; set; }
        public DateTime? CreatedDate { get; set; }
        public int? ModifiedBy { get; set; }
        public DateTime? ModifiedDate { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
