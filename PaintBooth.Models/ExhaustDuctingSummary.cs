using PaintBooth.Database;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PaintBooth.Models
{
    public class ExhaustDuctingSummary
    {
        public int VerticalDuctCount { get; set; }
        public int HorizontalDuctCount { get; set; }
        public int TotalDuctCount { get; set; }
        public int TotalBendCount { get; set; }
        public decimal Thickness { get; set; }
        public decimal TotalLengthM { get; set; }
        public double DuctHeightFromFFLMm { get; set; }
        public double VerticalLengthMm { get; set; }
        public bool HasData => TotalDuctCount > 0 || TotalBendCount > 0;

        public static ExhaustDuctingSummary Build(List<ExhaustDuctings> rows)
        {
            var s = new ExhaustDuctingSummary();
            if (rows == null) return s;

            bool horizontal = false;      // fallback for old rows with no orientation saved
            bool goingDown = false;       // NEW
            decimal totalLenMm = 0;
            decimal verticalLenMm = 0;    // NEW

            foreach (var r in rows.OrderBy(x => x.DuctId))
            {
                var dir = (r.BendDirection ?? "").Trim().ToLower();

                // NEW: take the first saved FFL height
                if (s.DuctHeightFromFFLMm == 0)
                    s.DuctHeightFromFFLMm = Convert.ToDouble(r.DuctHeightFromFFL);

                if (string.Equals(r.BendType, "Bend", StringComparison.OrdinalIgnoreCase))
                {
                    s.TotalBendCount++;
                    switch (dir)
                    {
                        case "left":
                        case "right": horizontal = true; break;
                        case "up": horizontal = false; goingDown = false; break;   // NEW
                        case "down": horizontal = false; goingDown = true; break;  // NEW
                    }
                }
                else
                {
                    s.TotalDuctCount++;

                    // Duct rows store Vertical / Horizontal in BendDirection
                    bool isHorizontal = dir == "horizontal" ? true
                                      : dir == "vertical" ? false
                                      : horizontal;          // old records → infer from previous bend
                    horizontal = isHorizontal;               // keep the run direction in sync

                    decimal len = r.DuctLength ?? 0;         // NEW

                    if (isHorizontal)
                    {
                        s.HorizontalDuctCount++;
                    }
                    else
                    {
                        s.VerticalDuctCount++;
                        verticalLenMm += goingDown ? -len : len;   // NEW: a downward run reduces height
                    }

                    if (s.Thickness == 0) s.Thickness = r.DuctThickness;
                    totalLenMm += len;
                }
            }

            s.TotalLengthM = Math.Round(totalLenMm / 1000m, 2);
            s.VerticalLengthMm = (double)verticalLenMm;       // NEW
            return s;
        }
    }
}
