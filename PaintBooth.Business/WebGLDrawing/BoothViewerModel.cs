using devDept.Eyeshot;
using devDept.Eyeshot.Entities;
using System.Drawing;

namespace PaintBooth.Business.WebGLDrawing

{
    /// <summary>
    /// Gives every booth component its own colour so the web viewer can name it.
    /// Works only on COPIES made for the viewer: DWG, STEP, PDF and GA are not changed.
    /// </summary>
    public static class BoothViewerModel
    {
        private sealed record Part(string Key, string Name, Color Color, string Group, string[] Drawings);

        // Drawings = keys of service.designdictionary. Every colour must be different.
        private static readonly Part[] Parts =
        {
            //new("walls", "Wall panels", Color.FromArgb(200, 204, 210), "Enclosure", new[]
            new("walls", "Wall panels", Color.DarkGray, "Enclosure", new[]
            {
                "rightSideDrawings", "leftSideDrawings", "backDrawingList", "BackPanelsDownDraft",
                "backDrawingListBeforeExtractionC", "frontDrawingList", "panelsAboveEntryDoors",
                "panelsAboveFrontEntryDoors", "FrontECBackDrawings", "FrontECInnerDrawings"
            }),
            new("chamber", "Extraction chamber", Color.LightSteelBlue, "Enclosure", new[]
            {
                "D3PanelRightDrawings", "D3PanelLeftDrawings",
                "D3PanelRightDrawingsBeforeD", "D3PanelLeftDrawingsBeforeD"
            }),
            new("roof", "Roof panels", Color.SandyBrown, "Enclosure", new[]
            {
                "TopAssembly", "TopAssemblyForFAS", "backDrawingListInTopSide", "FrontDrawingListInTopSide",
                "RightPanelsListInTopSideForFAS", "LeftPanelsListInTopSideForFAS"
            }),
            new("doors", "Doors", Color.FromArgb(63, 81, 181), "Enclosure", new[]
            {
                "frontDoorsDrawingList", "rightSideDoorDrawings", "leftSideDoorDrawings",
                "rightSideDoorDrawings2", "leftSideDoorDrawings2", "rightSideDoorNearExtractionCDrawings",
                "leftSideDoorNearExtractionCDrawings", "ComponantEntrySideDoor", "ComponantEntryFrontDoor"
            }),
            new("structure", "Structure frame", Color.LightYellow, "Structure", new[] { "TopFrameDrawing", "BaseDrawings" }),
            new("filters", "Filter frames and baffles", Color.FromArgb(218, 165, 32), "Air system", new[]
            {
                "FilterAssembly", "FilterDrawings", "FilterDrawingsWithZeroX", "FrontFilterDrawings"
            }),
            new("blower", "Transition and blower", Color.Cyan, "Air system", new[] { "loftDrawing" }),
            new("duct", "Exhaust ducting", Color.FromArgb(144, 178, 222), "Air system", new[] { "ExhaustDucting" }),
            new("access", "Supports, platform and ladder", Color.Gold, "Accessories", new[] { "DuctAccessories" }),
            new("panel", "Electrical control panel", Color.WhiteSmoke, "Accessories", new[] { "ControlPanel" }),
            new("wall", "Site wall", Color.FromArgb(178, 92, 80), "Site", new[] { "SiteWall" }),
            new("civil", "Civil tank", Color.FromArgb(188, 170, 164), "Site", new[] { "CivilTankDrawing" }),
        };

        // any drawing key that is not listed above
        private static readonly Part Rest = new("rest", "Other parts", Color.FromArgb(236, 64, 122), "Other", Array.Empty<string>());

        public static ViewerConfig Viewer { get; } = new("paintbooth", "Paint booth", null, null,
            Parts.Append(Rest)
                 .Select(p => new ViewerPart(p.Key, p.Name, p.Color) { Group = p.Group })
                 .ToArray());

        /// <summary>Step 1, BEFORE combining: a coloured copy of the drawing dictionary.</summary>
        public static Dictionary<string, List<DesignDocument>> Colour(
            Dictionary<string, List<DesignDocument>> source, Func<DesignDocument, DesignDocument> clone)
        {
            var result = new Dictionary<string, List<DesignDocument>>();
            foreach (var kv in source)           // same order as the original
            {
                Color colour = (Parts.FirstOrDefault(p => p.Drawings.Contains(kv.Key)) ?? Rest).Color;
                result[kv.Key] = kv.Value.Select(d =>
                {
                    DesignDocument copy = clone(d);
                    foreach (Entity e in copy.Entities) Paint(e, colour);
                    return copy;
                }).ToList();
            }
            return result;
        }

        /// <summary>Step 2, AFTER combining: colours the blocks inside blocks (hinges, wheels, STEP parts).</summary>
        public static void ColourNestedBlocks(DesignDocument doc)
        {
            var done = new HashSet<string>();
            foreach (BlockReference wrapper in doc.Entities.OfType<BlockReference>().ToList())
                foreach (BlockReference inner in doc.Blocks[wrapper.BlockName].Entities.OfType<BlockReference>().ToList())
                    inner.BlockName = ColouredBlock(doc, inner.BlockName, inner.Color, done);
        }

        private static string ColouredBlock(DesignDocument doc, string name, Color colour, HashSet<string> done)
        {
            if (!doc.Blocks.Contains(name)) return name;
            string newName = name + "_view_" + colour.ToArgb().ToString("X8");
            if (!done.Add(newName)) return newName;

            var copy = new Block(newName);
            foreach (Entity e in doc.Blocks[name].Entities)
            {
                var c = (Entity)e.Clone();
                Paint(c, colour);
                if (c is BlockReference br) br.BlockName = ColouredBlock(doc, br.BlockName, colour, done);
                copy.Entities.Add(c);
            }
            doc.Blocks.Add(copy);
            return newName;
        }

        private static void Paint(Entity e, Color colour)
        {
            e.ColorMethod = colorMethodType.byEntity;
            e.Color = colour;
        }
    }
}
