using devDept.Eyeshot;
using devDept.Eyeshot.Translators;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace PaintBooth.Business.WebGLDrawing
{
    /// <summary>One part of a component as the viewer shows it: a name in the Parts list and the colour(s) that identify its meshes.</summary>
    public sealed class ViewerPart
    {
        public string Key { get; }
        public string Name { get; }
        public IReadOnlyList<System.Drawing.Color> Colors { get; }
        /// <summary>Heading under "Components" in the viewer. Optional.</summary>
        public string Group { get; init; }

        /// <param name="key">Short id, also used by ViewerConfig.AxisPart / SidePart.</param>
        /// <param name="name">Text shown in the Parts list.</param>
        /// <param name="colors">The entity colour(s) the part is added to the model with (more than one: the part shows in different colours depending on the design).</param>
        public ViewerPart(string key, string name, params System.Drawing.Color[] colors)
        {
            if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("key");
            if (colors == null || colors.Length == 0) throw new ArgumentException("part '" + key + "' needs at least one colour");
            Key = key; Name = name; Colors = colors;
        }
    }

    /// <summary>
    /// Everything that differs between components in the common viewer template (Templates/WebGlViewerTemplate.html).
    /// One static instance per component, see CasingViewer / ImpellerViewer.
    /// </summary>
    public sealed class ViewerConfig
    {
        /// <summary>File-name prefix of the preview files ("casing" gives casing_{key}.html) and name of the prepared template. Lowercase letters only.</summary>
        public string Id { get; }
        /// <summary>Shown in the browser tab: "Casing" gives "Casing 3D model".</summary>
        public string Title { get; }
        /// <summary>Key of a FLAT part (back plate, shaft end plate): its thinnest direction is the shaft axis. Optional.</summary>
        public string AxisPart { get; }
        /// <summary>Key of the part that marks the inlet side, seen from AxisPart (shroud, front plate). Optional.</summary>
        public string SidePart { get; }
        public IReadOnlyList<ViewerPart> Parts { get; }
        /// <summary>The view the model opens in, and the Fit button returns to: "iso" (default), "front", "top" or "side".</summary>
        public string DefaultView { get; set; }
        /// <summary>Controller action (same controller as the 3D page) that downloads the model as DXF. null = no button.</summary>
        public string DxfAction { get; init; }

        public ViewerConfig(string id, string title, string axisPart, string sidePart, params ViewerPart[] parts)
        {
            if (string.IsNullOrWhiteSpace(id) || id.Any(c => c < 'a' || c > 'z')) throw new ArgumentException("id must be lowercase letters only");
            Id = id; Title = title ?? ""; AxisPart = axisPart; SidePart = sidePart; Parts = parts;

            // two parts with the same colour would silently become ONE entry in the Parts list: refuse it here
            var seen = new Dictionary<string, string>();
            foreach (ViewerPart p in parts)
                foreach (System.Drawing.Color c in p.Colors)
                {
                    string tag = Tag(c);
                    if (seen.TryGetValue(tag, out string other))
                        throw new ArgumentException("parts '" + other + "' and '" + p.Key + "' share the colour " + tag + " - the viewer could not tell them apart");
                    seen[tag] = p.Key;
                }
            if (axisPart != null && parts.All(p => p.Key != axisPart)) throw new ArgumentException("unknown AxisPart " + axisPart);
            if (sidePart != null && parts.All(p => p.Key != sidePart)) throw new ArgumentException("unknown SidePart " + sidePart);
        }

        /// <summary>"r,g,b" (0-255): the same text the viewer builds from a mesh colour.</summary>
        public static string Tag(System.Drawing.Color c) => c.R + "," + c.G + "," + c.B;

        public string ToJson() => JsonSerializer.Serialize(new
        {
            title = Title,
            axisPart = AxisPart,
            sidePart = SidePart,
            defaultView = DefaultView,
            dxfAction = DxfAction,
            parts = Parts.Select(p => new { key = p.Key, name = p.Name, group = p.Group, tags = p.Colors.Select(Tag).ToArray() }).ToArray()
        });
    }

    /// <summary>The work every component's 3D preview shares: template preparation, WriteWebGL, one build at a time, cache files.</summary>
    public static class WebGlViewer
    {
        public const string TemplateFile = "WebGlViewerTemplate.html";
        private const string Marker = "/*__VIEWER_CONFIG__*/";
        public const double Tolerance = 0.1;       // tessellation tolerance used for the viewer
        private const int KeepFiles = 5;           // old preview files kept per project and component

        // One build at a time for ALL components (Brep booleans are memory-heavy). A request that was aborted by the browser
        // while it waited here is dropped without building: the browser sends a new request after every edit.
        private static readonly SemaphoreSlim Gate = new SemaphoreSlim(1, 1);
        private static readonly ConcurrentDictionary<string, string> Prepared = new ConcurrentDictionary<string, string>();

        // ── template ─────────────────────────────────────────────────────────

        /// <summary>{app folder}/Templates/WebGlViewerTemplate.html, or null if it is not deployed.</summary>
        public static string CommonTemplatePath()
        {
            string p = Path.Combine(AppContext.BaseDirectory, "Templates", TemplateFile);
            if (File.Exists(p)) return p;
            // running from Visual Studio: the working folder is the web project, so the file is found even if it was not copied
            string inProject = Path.Combine(Directory.GetCurrentDirectory(), "Templates", TemplateFile);
            if (File.Exists(inProject)) return inProject;
            WarnTemplateMissing(p + "' or '" + inProject);
            return null;
        }

        private static int _warned;

        /// <summary>
        /// Without the template the model still opens (Eyeshot's default viewer), but there is NO Parts list, NO Front/Top/Side/Iso and NO Measure.
        /// That looks like a viewer bug, so say it once per process, with the exact path that was searched
        /// (Visual Studio Output window locally; server log).
        /// </summary>
        private static void WarnTemplateMissing(string expectedPath)
        {
            if (Interlocked.Exchange(ref _warned, 1) == 1) return;
            string msg = "WebGlViewer: template NOT FOUND at '" + expectedPath + "'. Eyeshot's default viewer is used " +
                         "(no Parts list, no Front/Top/Side/Iso, no Measure). Copy Templates/" + TemplateFile + " to the output folder.";
            Debug.WriteLine(msg);
            Console.Error.WriteLine(msg);
        }

        /// <summary>
        /// The common template with this component's VIEWER_CONFIG written in. The result is a small cache file in the temp folder, named
        /// by a hash of its content: a changed template OR a changed configuration gives a new file, nothing can go stale.
        /// null = the common template is not deployed: Eyeshot then uses its default viewer (no part list), nothing breaks.
        /// </summary>
        public static string PrepareTemplate(ViewerConfig cfg)
        {
            string common = CommonTemplatePath();
            if (common == null) return null;

            string memoKey = cfg.Id + "|" + File.GetLastWriteTimeUtc(common).Ticks.ToString(CultureInfo.InvariantCulture);
            if (Prepared.TryGetValue(memoKey, out string known) && File.Exists(known)) return known;

            string text = File.ReadAllText(common, Encoding.UTF8);
            if (!text.Contains(Marker))
                throw new InvalidOperationException("Templates/" + TemplateFile + " does not contain the marker " + Marker +
                    " - an old or wrong template file was deployed.");
            string html = text.Replace(Marker, "var VIEWER_CONFIG = " + cfg.ToJson() + ";");

            string dir = Path.Combine(Path.GetTempPath(), "bagfilter_webgl_templates");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, cfg.Id + "_" + Hash(html) + ".html");
            if (!File.Exists(path))
            {
                string tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
                File.WriteAllText(tmp, html, new UTF8Encoding(false));
                try { File.Move(tmp, path); }
                catch (IOException) { /* another request wrote the same file a moment ago: fine */ }
                finally { if (File.Exists(tmp)) File.Delete(tmp); }
            }
            Prepared[memoKey] = path;
            return path;
        }

        /// <summary>For the cache key of a component: changes whenever the template or the component's configuration changes.</summary>
        public static string TemplateStamp(ViewerConfig cfg)
        {
            string p = PrepareTemplate(cfg);
            return p == null ? "no-template" : Path.GetFileName(p);
        }

        /// <summary>Build time of the assemblies that create and colour the model: a code change can never be hidden by an older cached preview.</summary>
        public static string BuildStamp(params Type[] types)
        {
            try
            {
                return string.Join("-", types.Select(t => t.Assembly.Location)
                    .Select(l => string.IsNullOrEmpty(l) ? 0 : File.GetLastWriteTimeUtc(l).Ticks)
                    .Select(n => n.ToString(CultureInfo.InvariantCulture)));
            }
            catch { return ""; }
        }

        // ── write / build ────────────────────────────────────────────────────

        /// <summary>
        /// The ONE place that calls WriteWebGL: the live preview and the file for the download zip both come from here.
        /// (model, file, tolerance, bool, null, template)
        /// </summary>
        public static void WriteViewer(DesignDocument doc, string file, ViewerConfig cfg)
        {
            var wgl = new WriteWebGL(doc, file, Tolerance, false, null, PrepareTemplate(cfg));
            wgl.DoWork();
            WriteRealSize(doc, file);
        }

        /// <summary>Gives the viewer the true size in mm, so that Measure reads correctly.</summary>
        private static void WriteRealSize(DesignDocument doc, string file)
        {
            var boxes = doc.Entities.Where(e => e.BoxMin != null && e.BoxMax != null).ToList();
            if (boxes.Count == 0) return;
            double size = Math.Max(boxes.Max(e => e.BoxMax.X) - boxes.Min(e => e.BoxMin.X),
                          Math.Max(boxes.Max(e => e.BoxMax.Y) - boxes.Min(e => e.BoxMin.Y),
                                   boxes.Max(e => e.BoxMax.Z) - boxes.Min(e => e.BoxMin.Z)));
            string html = File.ReadAllText(file);
            File.WriteAllText(file, html.Replace("var VW_REAL_SIZE = 0;",
                "var VW_REAL_SIZE = " + size.ToString("0.###", CultureInfo.InvariantCulture) + ";"));
        }

        /// <summary>Builds finalFile if it does not exist yet. Returns the build time in ms (0 = already cached).</summary>
        /// <exception cref="OperationCanceledException">The browser aborted the request while it waited for its turn.</exception>
        public static long BuildFile(string finalFile, Func<DesignDocument> createModel, ViewerConfig cfg, CancellationToken ct)
        {
            Gate.Wait(ct);
            try
            {
                if (File.Exists(finalFile)) return 0;       // another request built it while we waited
                ct.ThrowIfCancellationRequested();          // aborted while waiting: do not spend the seconds

                var sw = Stopwatch.StartNew();
                Directory.CreateDirectory(Path.GetDirectoryName(finalFile));

                DesignDocument doc = createModel();

                // write to a temp name first so a half-written file is never served
                string tmp = finalFile + "." + Guid.NewGuid().ToString("N") + ".tmp.html";
                try
                {
                    WriteViewer(doc, tmp, cfg);
                    File.Move(tmp, finalFile);
                }
                finally
                {
                    if (File.Exists(tmp)) File.Delete(tmp);
                }

                Cleanup(Path.GetDirectoryName(finalFile), cfg);
                return sw.ElapsedMilliseconds;
            }
            finally
            {
                Gate.Release();
            }
        }

        /// <summary>Runs work while NO preview is being built (same gate as BuildFile): for generation code that is not a preview.</summary>
        public static T RunExclusive<T>(Func<T> work)
        {
            Gate.Wait();
            try { return work(); }
            finally { Gate.Release(); }
        }

        // ── files ────────────────────────────────────────────────────────────

        /// <summary>{basePath}/{project}/Preview/{id}_{key}.html - outside {project}/{Component}/, so it is not part of the downloaded zip.</summary>
        public static string PreviewFile(string basePath, string projectName, ViewerConfig cfg, string key) =>
            Path.Combine(basePath, Path.GetFileName(projectName), "Preview", cfg.Id + "_" + key + ".html");

        public static bool IsValidKey(string key) =>
            key != null && key.Length == 16 && key.All(Uri.IsHexDigit);

        /// <summary>16 hex characters from any text.</summary>
        public static string Hash(string text)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text)), 0, 8).Replace("-", "").ToLowerInvariant();
        }

        private static void Cleanup(string dir, ViewerConfig cfg)
        {
            try
            {
                foreach (FileInfo f in new DirectoryInfo(dir).GetFiles(cfg.Id + "_*.html")
                                          .OrderByDescending(x => x.LastWriteTimeUtc).Skip(KeepFiles))
                    f.Delete();
            }
            catch { /* cleanup is best effort */ }
        }
    }
}