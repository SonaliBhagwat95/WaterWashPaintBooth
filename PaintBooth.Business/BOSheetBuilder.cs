using ClosedXML.Excel;
using PaintBooth.Database;
using PaintBooth.Model;
using PaintBooth.Models;
using System.Globalization;

namespace PaintBooth.Business
{
    // ── what the BO page posts when the user clicks "Export BO Sheet" ──
    public class BOExportExtra
    {
        public string? Description { get; set; }
        public string? ItemCode { get; set; }
        public decimal Qty { get; set; }
    }

    public class BOExportDto
    {
        public List<string> Light { get; set; } = new();      // item codes, one per light row
        public List<string> Exhaust { get; set; } = new();    // item codes: blower, motor, blower, motor ...
        public List<string> Filter { get; set; } = new();     // item codes, one per filter row
        public List<BOExportExtra> Additional { get; set; } = new();
    }

    /// <summary>
    /// Builds the "Specification sheet of Brought Part" (standard BOM format) as an .xlsx.
    /// Layout follows BOM-Paint_BOOTH sheet "_BOM_Brought Part _R0".
    /// </summary>
    public static class BOSheetBuilder
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private const double RowH = 17.4;
        private const string ArialName = "Arial";

        public static byte[] Build(
            string enquiryCode,
            List<PaintBoothModel> blowers,
            List<SettingItemViewModel> lights,
            List<MaterialModel> frames,
            BOExportDto codes,
            bool motorFlameProof,
            byte[]? logo)
        {
            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add("BOUGHT OUT");

            double[] widths = { 7.7, 22.7, 35.6, 12.3, 61.3, 5.7, 11.7, 7.4, 9.7, 6.0, 7.9, 5.3, 7.7, 20.3 };
            for (int i = 0; i < widths.Length; i++) ws.Column(i + 1).Width = widths[i];

            MemoryStream? logoStream = logo != null ? new MemoryStream(logo) : null;

            WriteHeader(ws, enquiryCode, logoStream);
            WriteTableHeader(ws);

            int row = 12;
            int sNo = 1;

            // ── Blower + Motor (one pair per blower group) ──────────────
            for (int i = 0; i < blowers.Count; i++)
            {
                var b = blowers[i];
                string cap = Fmt(b.CapacityofEachBlower);
                string hp = Fmt(b.RatedOutputHP);
                double qty = ToD(b.NoOfBlowers);

                row = WriteItem(ws, row, sNo++, At(codes.Exhaust, i * 2),
                                "Centrifugal Exhaust Blower", "M.S.", BlowerSpecs(cap, hp), qty, "Nos.");
                row = WriteItem(ws, row, sNo++, At(codes.Exhaust, i * 2 + 1),
                                "Electric Motor For Exhaust Blower", "STD.", MotorSpecs(hp, motorFlameProof), qty, "Nos.");
            }

            // ── Light fixtures ──────────────────────────────────────────
            for (int i = 0; i < lights.Count; i++)
            {
                var l = lights[i];
                string name = string.IsNullOrWhiteSpace(l.LightTypes) ? "Light Fixture" : l.LightTypes + " Light Fixture";
                var specs = new List<string>
                {
                    "1) Type – " + (l.LightTypes ?? "") + (string.IsNullOrWhiteSpace(l.LightSubTypes) ? "" : " (" + l.LightSubTypes + ")"),
                    "2) Lux Level – " + Fmt(l.LuxLevel),
                    "3) Lumens – " + Fmt(l.Lumens),
                    "4) Make – As per approved vendor list"
                };
                row = WriteItem(ws, row, sNo++, At(codes.Light, i), name, "STD", specs, ToD(l.Quantity), "Nos.");
            }

            // ── Paint arrested filters ──────────────────────────────────
            for (int i = 0; i < frames.Count; i++)
            {
                var f = frames[i];
                var specs = new List<string>
                {
                    "1) Type : PS 50",
                    "2) Size – " + Fmt(f.Width) + " mm W x " + Fmt(f.Height) + " mm H",
                    "3) Make – Freudenberg /Spectrum",
                    "4) Material of construction – Fiber glass filter"
                };
                row = WriteItem(ws, row, sNo++, At(codes.Filter, i), "PAINT ARRESTED FILTER", "STD", specs, ToD(f.Quantity), "Nos.");
            }

            // ── Additional bought-out items added on the page ───────────
            foreach (var x in codes.Additional ?? new List<BOExportExtra>())
            {
                if (string.IsNullOrWhiteSpace(x.Description) && string.IsNullOrWhiteSpace(x.ItemCode)) continue;
                row = WriteItem(ws, row, sNo++, x.ItemCode ?? "", x.Description ?? "", "STD",
                                new List<string>(), (double)x.Qty, "Nos.");
            }

            WriteFooter(ws, row + 1);

            ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
            ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
            ws.PageSetup.FitToPages(1, 0);
            ws.PageSetup.SetRowsToRepeatAtTop(10, 11);
            ws.SheetView.FreezeRows(11);

            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            logoStream?.Dispose();
            return ms.ToArray();
        }

        // ───────────────────────── header ─────────────────────────
        private static void WriteHeader(IXLWorksheet ws, string enquiryCode, MemoryStream? logo)
        {
            for (int r = 1; r <= 5; r++) ws.Row(r).Height = RowH;

            if (logo != null)
            {
                var pic = ws.AddPicture(logo);
                pic.MoveTo(ws.Cell(1, 1));
                pic.WithSize(560, 86);
            }

            var today = DateTime.Now;

            Put(ws, 6, 1, 2, "Sheet No :-", true);
            Put(ws, 6, 3, 3, 1, false, true);
            Put(ws, 6, 4, 5, "");
            Put(ws, 6, 6, 9, "Prepared By :-  GDM", true);
            Put(ws, 6, 10, 12, "Approved By :-", true);
            Put(ws, 6, 13, 14, "ABK", true, true);

            Put(ws, 7, 1, 2, "Title Of Sheet :-", true);
            Put(ws, 7, 3, 3, "Specification sheet of Brought Part", true);
            Put(ws, 7, 4, 4, "Offer No.:-", true);
            Put(ws, 7, 5, 5, enquiryCode);
            Put(ws, 7, 6, 7, "Date :-", true);
            Put(ws, 7, 8, 9, today, false, true);
            Put(ws, 7, 10, 12, "Date  :-", true);
            Put(ws, 7, 13, 14, today, false, true);

            Put(ws, 8, 1, 2, "Department :-", true);
            Put(ws, 8, 3, 3, "Engineering Department", true);
            Put(ws, 8, 4, 4, "Po No. :-", true);
            Put(ws, 8, 5, 5, "");
            Put(ws, 8, 6, 7, "Date :-", true);
            Put(ws, 8, 8, 9, "");
            Put(ws, 8, 10, 12, "Revision :-", true);
            Put(ws, 8, 13, 14, "R0", true, true);

            Put(ws, 9, 1, 2, "Project Name :-", true);
            Put(ws, 9, 3, 3, "Booth", true);
            Put(ws, 9, 4, 4, "So No. :-", true);
            Put(ws, 9, 5, 5, "");
            Put(ws, 9, 6, 7, "Date :-", true);
            Put(ws, 9, 8, 9, "");
            Put(ws, 9, 10, 12, "Date :-", true);
            Put(ws, 9, 13, 14, today, false, true);

            for (int r = 6; r <= 9; r++) ws.Row(r).Height = 20;
        }

        private static void WriteTableHeader(IXLWorksheet ws)
        {
            string[] hdrs = { "S. No", "Item Code", "Item Description", "Material", "Technical Specifications",
                              "SOS", "DS", "Qty", "UOM", "WPU", "TW", "APU", "TSA", "Remarks" };
            for (int c = 0; c < hdrs.Length; c++)
            {
                var cell = ws.Cell(10, c + 1);
                cell.Value = hdrs[c];
            }
            ws.Cell(11, 10).Value = "(kg.)";
            ws.Cell(11, 11).Value = "(kg.)";
            ws.Cell(11, 12).Value = "(m²)";
            ws.Cell(11, 13).Value = "(m²)";

            var rg = ws.Range(10, 1, 11, 14);
            rg.Style.Font.FontName = ArialName;
            rg.Style.Font.FontSize = 11;
            rg.Style.Font.Bold = true;
            rg.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            rg.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            rg.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            rg.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            ws.Cell(10, 5).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
            ws.Row(10).Height = 20;
            ws.Row(11).Height = 17;
        }

        // ───────────────────────── one item block ─────────────────────────
        // Title row + one row per spec line; the left columns are merged down the block.
        private static int WriteItem(IXLWorksheet ws, int row, int sNo, string code, string desc,
                                     string material, List<string> specs, double qty, string uom)
        {
            int last = row + specs.Count;       // title row + spec rows

            ws.Cell(row, 1).Value = sNo;
            ws.Cell(row, 2).Value = code ?? "";
            ws.Cell(row, 3).Value = desc ?? "";
            ws.Cell(row, 4).Value = material;
            ws.Cell(row, 5).Value = desc ?? "";
            ws.Cell(row, 6).Value = "BO";
            ws.Cell(row, 7).Value = "NA";
            ws.Cell(row, 8).Value = qty;
            ws.Cell(row, 9).Value = uom;

            for (int i = 0; i < specs.Count; i++)
                ws.Cell(row + 1 + i, 5).Value = specs[i];

            var block = ws.Range(row, 1, last, 14);
            block.Style.Font.FontName = ArialName;
            block.Style.Font.FontSize = 10;
            block.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            block.Style.Border.InsideBorder = XLBorderStyleValues.Thin;

            // spec column (E): title bold on top, spec lines left aligned
            ws.Range(row, 5, last, 5).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
            ws.Range(row, 5, last, 5).Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            ws.Cell(row, 5).Style.Font.Bold = true;

            // columns that are merged down the whole block, centred
            foreach (int c in new[] { 1, 2, 3, 4, 6, 7, 8, 9 })
            {
                var m = ws.Range(row, c, last, c);
                if (last > row) m.Merge();
                m.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                m.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                m.Style.Alignment.WrapText = true;
                m.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            }

            for (int r = row; r <= last; r++) ws.Row(r).Height = RowH;
            return last + 1;
        }

        // ───────────────────────── footer ─────────────────────────
        private static void WriteFooter(IXLWorksheet ws, int f)
        {
            Put(ws, f, 1, 2, "Abbreviations used", true);

            string[] left = { "WPU – Weight Per Unit", "TW – Total Weight", "APU – Area Per Unit", "TSA – Total Surface Area", "" };
            string[] mid = { "SOS – Source of Supply", "FI – Fabricated Item", "BO – Brought out Item",
                             "DS – Drawing Size e.g.A4,A3 etc.", "UOM – Unit of Measurement" };
            string[] notes =
            {
                "1) All Brought Out (BO)  items to be purchased as per given technical specs.",
                "2) All Fabricated Items (FI) to be manufactured as per respective drawings.",
                "3) For any revision please refer 'Revision Status Sheet'",
                "4) In case of drawing revision please destroy old drawings.",
                ""
            };
            string[] signs = { "Design Department - ", "", "Project Department - ", "", "Purchase Department - " };

            for (int i = 0; i < 5; i++)
            {
                int r = f + 1 + i;
                Put(ws, r, 1, 2, left[i]);
                Put(ws, r, 3, 3, mid[i]);
                Put(ws, r, 4, 8, notes[i]);
                Put(ws, r, 9, 11, signs[i]);
            }

            // signature boxes (L:N), as in the standard sheet
            SignBox(ws, f + 1, f + 2);
            SignBox(ws, f + 3, f + 4);
            SignBox(ws, f + 5, f + 5);

            Put(ws, f + 6, 10, 12, "Prepared By :- ", true);
            Put(ws, f + 6, 13, 14, "ABK", true, true);
        }

        private static void SignBox(IXLWorksheet ws, int r1, int r2)
        {
            var rg = ws.Range(r1, 12, r2, 14);
            rg.Merge();
            rg.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }

        // ───────────────────────── helpers ─────────────────────────
        private static void Put(IXLWorksheet ws, int r, int c1, int c2, object? v,
                                bool bold = false, bool center = false)
        {
            var rg = ws.Range(r, c1, r, c2);
            if (c2 > c1) rg.Merge();

            var cell = ws.Cell(r, c1);
            switch (v)
            {
                case null: break;
                case DateTime d: cell.Value = d; cell.Style.DateFormat.Format = "dd/MM/yyyy"; break;
                case int n: cell.Value = n; break;
                case double x: cell.Value = x; break;
                default: cell.Value = v.ToString() ?? ""; break;
            }

            rg.Style.Font.FontName = ArialName;
            rg.Style.Font.FontSize = 11;
            rg.Style.Font.Bold = bold;
            rg.Style.Alignment.Horizontal = center ? XLAlignmentHorizontalValues.Center : XLAlignmentHorizontalValues.Left;
            rg.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            rg.Style.Alignment.WrapText = true;
            rg.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            rg.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        }

        private static string At(List<string>? list, int i) =>
            (list != null && i >= 0 && i < list.Count) ? (list[i] ?? "") : "";

        private static double ToD(object? v)
        {
            if (v == null) return 0;
            try { return Convert.ToDouble(v, Inv); } catch { return 0; }
        }

        private static string Fmt(object? v)
        {
            if (v == null) return "";
            try { return Convert.ToDecimal(v, Inv).ToString("0.##", Inv); }
            catch { return Convert.ToString(v, Inv) ?? ""; }
        }

        // ───────────────────────── standard spec text ─────────────────────────
        private static List<string> BlowerSpecs(string cap, string hp) => new()
        {
            "01) Capacity (Cmh) – " + cap + " M3/hr",
            "02) Total Static Pressure (Mmwg) – Supplier To Confirm",
            "03) Operating Temp Max.(ºc) – Ambient",
            "04) Impeller Type - Backward Curved",
            "05) Fan Rpm – Supplier To Specify",
            "06) Motor Hp – " + hp + " Hp ( Supplier To Be Confirm )",
            "07) Static Load (Kgs) – Supplier To Specify",
            "08) Dynamic Load (Kgs) – Supplier To Specify",
            "09) Mounting Type - Foot Mounted",
            "10) Drive Arrangement – Direct Driven",
            "11) Orientation – Anti Clockwise from motor end horizontal Blast",
            "12) Noise Level – 78 ±2 Db",
            "13) Vibration Level - As Per Vdi 2056",
            "Blower Vibration Level Should Not Exceed 3mm/sec",
            "14) Inspection Door – Required",
            "15) Drain Plug – Required",
            "16) Belt Guard – Not Required",
            "17) Slide Rails – Not Required",
            "18) Delivery Damper (Manual Operated)  –Required",
            "19) Anti Vibration Pads – Required",
            "20) Impeller – Ms",
            "21) Casing – M.s. Fab.Epoxy painted",
            "22) Additional Base Frame – Not Required",
            "23) Operation & Maintenance Manual Required",
            "24) Spares Part List For 2 Years Required",
            "25) Fan Performance Curve Required After Testing",
            "26) 3 View Auto Cad Drawing Required With",
            "Actual Scale For Approval",
            "27) Impeller Balancing Certificate",
            "28) Back Pull-out Type Construction",
            "29) Additional Suction Flange – 1 No. Required",
            "30) Additional Delivery Angle Flange – 1 No. Required",
            "31) Make – TCF / MITTAL / BULLOWS / EQUIVALENT",
            "32) Spark proof feature",
            "33) 18 months warranty required from dispatch"
        };

        private static List<string> MotorSpecs(string hp, bool flameProof) => new()
        {
            "1) Type – TEFC",
            "2) Motor HP – " + hp + " HP on confirmation from blower supplier",
            "3) Motor RPM – 1440 rpm  on confirmation from blower supplier",
            "4) No of Poles – 4",
            "5) Voltage – 415V",
            "6) Phase – Three Phase",
            "7) Mounting type – Flange",
            flameProof ? "8) Flame proof" : "8) Non Flame proof",
            "9) Insulation Class – F",
            "10) Motor Efficiency Class – IE 3",
            "11) Make - ABB/Crompton/Hindustan/Equivalent",
            "12) 18 months warranty required from dispatch"
        };
    }
}
