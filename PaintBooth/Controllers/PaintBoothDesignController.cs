using devDept.Eyeshot;
using devDept.Eyeshot.Entities;
using devDept.Eyeshot.Translators;
using devDept.Geometry;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PaintBooth.Business;
using PaintBooth.Business.Water_Wash_Parts;
using PaintBooth.Business.WebGLDrawing;
using PaintBooth.Database;
using PaintBooth.Model;
using PaintBooth.Models;
using PaintBooth.Repositories.Interface;
using PaintBooth.Service;
using System.Drawing;
using System.IO.Compression;

namespace PaintBooth.Controllers
{
    public class PaintBoothDesignController(IPaintBoothRepository _repo, AppDbContext _context, IConfiguration _configuration, IExceptionRepository _Ex) : Controller
    {
        private int userId => HttpContext.Session.GetInt32("UserId") ?? 0;

        // ── GET /PaintBoothDesign/Index ───────────────────────────
        public IActionResult Index()
        {
            var list = _repo.GetAll();
            return View(list);
        }

        // ── GET /PaintBoothDesign/Create ──────────────────────────
        public IActionResult Create()
        {
            try
            {
                var model = new PaintBoothModel
                {
                    D1 = 1200,
                    D2 = 700,
                    D3 = 800,
                    W1 = 500,
                    W2 = 500,
                    H1 = 700,
                    H2 = 1000,
                    HingedDoorHeight = 2100,
                    VelocityofBlower = (double)0.5m,
                    VelocityofFilterFrame = (double)0.5m,
                    DoorHeight = 1180,
                    DoorWidth = 580,
                    ServiceDoorLocation = "RightSide",
                    BlowerOrientation = "90"
                };
                return View(model);
            }
            catch (Exception ex)
            {
                _Ex.SaveException("PaintBoothDesignController", "Create", ex.Message, userId);
                return RedirectToAction(nameof(Index));
            }
        }

        // ── GET /PaintBoothDesign/Edit?salesNo=ENQ-001 ────────────────
        public IActionResult Edit(string salesNo)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(salesNo))
                    return RedirectToAction(nameof(Index));

                var existing = _repo.GetBySalesNo(salesNo);
                int componentId = _repo.FetchComponentId(existing.EnquiryId);
                string PaintboothType = _repo.FetchPaintboothType(existing.EnquiryId);
                ComponentTable WatchGlass = _repo.GetWatchGlassDetails(componentId);
                var blowerDetails = _repo.GetBlowerDetails(existing.EnquiryId);
                var wcRows = _repo.GetWaterColumnDetails(existing.EnquiryId);
                var motor = _repo.GetMotorBySalesNo(salesNo);
                var controlPanel = _repo.GetControlPanelDetails(existing.EnquiryId);
                var wcRowsJson = System.Text.Json.JsonSerializer.Serialize(
                    wcRows.Select(x => new WaterColumnRowDto
                    {
                        ItemNumber = x.ItemNumber,
                        Quantity = x.Quantity,
                        IsSelected = x.IsSelected
                    })
                );
                var ductRows = _repo.GetExhaustDuctingByEnquiry(existing.EnquiryId);

                var ductJson = System.Text.Json.JsonSerializer.Serialize(
                    ductRows.Select(x => new ExhaustDuctingModel
                    {
                        BendType = x.BendType,
                        BendDirection = x.BendDirection,
                        DuctLength = x.DuctLength,
                        DuctWidth = x.DuctWidth,
                        DuctHeight = x.DuctHeight,
                        DuctThickness = x.DuctThickness,
                        DuctNetWeight = x.DuctNetWeight ?? 0,
                        DuctGrossWeight = x.DuctGrossWeight ?? 0
                    })
                );


                Console.WriteLine($"WC Rows JSON: {wcRowsJson}");
                if (existing == null)
                    return RedirectToAction(nameof(Index));

                var model = new PaintBoothModel
                {
                    PaintBoothID = existing.PaintBoothID,
                    SalesNO = salesNo,
                    D1 = existing.D1,
                    D2 = existing.D2,
                    D3 = existing.D3,
                    W1 = existing.W1,
                    W2 = existing.W2,
                    W3 = existing.W3,
                    H1 = existing.H1,
                    H2 = existing.H2,
                    D = existing.D,
                    W = existing.W,
                    H = existing.H,
                    CrossSectionalArea = (double)existing.CrossSectionalAreaOfBlower,
                    VelocityofBlower = existing.VelocityofBlower,
                    NoOfBlowers = existing.NoOfBlowers,
                    CapacityofEachBlower = existing.CapacityPerBlower,
                    CapacityofBlower = (double)existing.CapacityofBlowerincubicm,
                    CapacityofBlowerinH = (double)existing.CapacityofBlowerinHr,
                    CapacityofBlowerRoundOf = (double)existing.RoundingCapacity,
                    VelocityofFilterFrame = (double)0.5m,
                    BetweenCenterDistance = existing.BetweenCenterDistance,
                    HingedDoorHeight = 2100,
                    chkServiceDoor = existing.IsServiceDoor,
                    DoorHeight = (double)existing.ServiceDoorHeight ==null?1170: (double)existing.ServiceDoorHeight,
                    DoorWidth = (double)existing.ServiceDoorWidth == null ? 470 : (double)existing.ServiceDoorWidth,
                    ServiceDoorLocation =existing.ServiceDoorLocation == null ? "LeftSide" :existing.ServiceDoorLocation,
                    BlowerOrientation = "90",
                    ExhaustDuctingListJson = ductJson,
                    ExhaustWidth = ductRows.Any() ? (double)ductRows.First().DuctWidth : 0,
                    ExhaustDuctHeight = ductRows.Any() ? (double)ductRows.First().DuctHeight : 0,
                    ExhaustThickness = ductRows.Any() ? (double)ductRows.First().DuctThickness : 0,
                    WallDistance = ductRows.Any() ? (double)ductRows.First().WallDistance : 0,
                    DuctHeightFromFFL = ductRows.Any() ? (double)ductRows.First().DuctHeightFromFFL : 0,
                    Mountingtype = blowerDetails.MountingTypes,
                    Drivetype = blowerDetails.DriveTypes,
                    WaterColumn = (double?)blowerDetails?.WaterColumn ?? 0,
                    BlowerHpCalculation = (double?)blowerDetails?.BlowerHpCalculation ?? 0,
                    BlowerItemCode = blowerDetails?.BlowerItemCode ?? "",
                    WaterColumnRowsJson = wcRowsJson,
                    MotorTypes = motor?.MotorTypes ?? "",
                    MotorCatalogID = motor.MotorCatalogID,
                    chkWatchDoor = WatchGlass?.chkWatchDoor ?? false,
                    WatchGlassBottomDistance = (double)(WatchGlass?.WatchGlassBottomDistance ?? 0),
                    WatchglassWidth = (double)(WatchGlass?.WatchglassWidth ?? 0),
                    WatchglassHeight = (double)(WatchGlass?.WatchglassHeight ?? 0),
                    PaintBoothType = PaintboothType,
                    ControlPanel = MapControlPanel(controlPanel),
                    IsSamplingPlatform=existing.IsSamplingPlatform
                };
                return View("Create", model);
            }
            catch (Exception ex)
            {
                _Ex.SaveException("PaintBoothDesignController", "Edit", ex.Message, userId);
                return RedirectToAction(nameof(Index));
            }
        }

        // ── POST /PaintBoothDesign/Delete ─────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(string salesNo)
        {
            if (string.IsNullOrWhiteSpace(salesNo))
                return RedirectToAction(nameof(Index));

            int enquiryId = _repo.GetEnquiryID(salesNo);
            _repo.DeletePaintBooth(enquiryId);

            TempData["Success"] = $"Design for {salesNo} deleted successfully.";
            return RedirectToAction(nameof(Index));
        }
        #region Search 

        // ── AJAX: Enquiry code autocomplete ───────────────────────
        [HttpPost]
        public JsonResult SearchEnquiryCode(string enquiryCode)
        {
            try
            {
                var results = _repo.SearchEnquiryCodes(enquiryCode ?? "");
                return Json(new { success = true, results });
            }
            catch (Exception ex)
            {
                _Ex.SaveException("PaintBoothDesignController", "SearchEnquiryCode", ex.Message, userId);
                return Json(new { success = false, message = "Something went wrong. Please try again." });
            }
        }
        // ── AJAX: Search — loads component + setting data ─────────
        [HttpPost]
        public JsonResult Search(string enquiryCode)
        {
            try
            {
                var data = _repo.GetEnquiryData(enquiryCode);

                if (data == null)
                    return Json(new { error = "Enquiry not found." });

                return Json(new
                {
                    length = data.Length,
                    width = data.Width,
                    height = data.Height,
                    extractionChamberHeight = data.ExtractionChamberHeight,
                    motorTypes = data.MotorTypes,
                    panelWidth = data.PanelWidth,
                    panelHeight = data.PanelHeight,
                    subTypeOfDraftType = data.SubTypeOfDraftType,
                    category = data.Category
                });
            }
            catch (Exception ex)
            {
                _Ex.SaveException("PaintBoothDesignController", "Search", ex.Message, userId);
                return Json(new { success = false, message = "Something went wrong. Please try again." });
            }
        }
        [HttpGet]
        public IActionResult WaterColumnCalculations(string category = "")
        {
            try
            {
                var pressureDropData = _repo.GetAallWaterColumnDetails();
                // Items to exclude for Water wash paint booth
                var waterWashExclude = new[] { 1, 2, 8 };

                var filtered = pressureDropData
                    .Where(x => category == "Water wash paint booth"
                                ? !waterWashExclude.Contains(x.ItemNumber)
                                : true)
                    .Select(x => new PaintBooth.Models.PressureDrop
                    {
                        ItemNumber = x.ItemNumber,
                        Description = x.Description,
                        PressureDrop_mm = x.PressureDrop_mm,
                    }).ToList();

                return Json(new { pressureDropDetails = filtered });
            }
            catch (Exception ex)
            {
                _Ex.SaveException("PaintBoothDesignController", "WaterColumnCalculations", ex.Message, userId);
                return Json(new { success = false, message = "Something went wrong. Please try again." });
            }
        }
        [HttpGet]
        public JsonResult GetMotorDetails(PaintBoothModel model)
        {
            try
            {
                decimal BlowerHpCalculation = (decimal)model.BlowerHpCalculation;
                var records = _repo.GetMotorDetails(BlowerHpCalculation);
                return Json(records);
            }
            catch (Exception ex)
            {
                _Ex.SaveException("PaintBoothDesignController", "GetMotorDetails", ex.Message, userId);
                return Json(new { success = false, message = "Something went wrong. Please try again." });
            }
        }
        #endregion

        #region Variables declarations
        public static Dictionary<string, List<DesignDocument>> designdictionary = new();
        public static List<string> AllFilesPath = new List<string>();
        public static List<string> developmentpath = new List<string>();

        static PaintBoothModel paintBoothModel = new PaintBoothModel();


        List<string> filePaths = new List<string>();
        List<DesignDocument> standardFrameDrawing = new List<DesignDocument>();

        #endregion
        public IActionResult SavePaintBoothDetails(PaintBoothModel model)
        {
            try
            {
                // ── Fix 1: use model.SalesNO directly, not undefined enquiry variable ──
                string EnquiryNo = model.SalesNO;
                HttpContext.Session.SetString("SalesNo", EnquiryNo);
                HttpContext.Session.SetInt32("PaintboothDepth", (int)(double)model.D);
                HttpContext.Session.SetInt32("PaintboothHeight", (int)(double)model.H);
                HttpContext.Session.SetInt32("PaintboothWidth", (int)(double)model.W);
                HttpContext.Session.SetInt32("D3Panel", (int)(double)model.D3);

                int enquiryId = _repo.GetEnquiryID(EnquiryNo);
                int ComponentID = _repo.FetchComponentId(enquiryId);
                string CatagoryType = _repo.FetchCatagoryType(ComponentID);

                var (eotConveyor, eotLength, eotWidth) = _repo.FetchEOTCutout(ComponentID);
                bool hasEOTCutout = (eotConveyor == "1" || eotConveyor == "2") && eotLength > 0 && eotWidth > 0;

                int PlenumHeight = 0; string filterType = "";
                var PaintBoothTypefromEnquiry = _repo.FetchPaintBoothType(model.SalesNO);
                if (PaintBoothTypefromEnquiry != "1")
                {
                    filterType = _repo.GetFilterType(enquiryId);
                }
                if (PaintBoothTypefromEnquiry == "3" || PaintBoothTypefromEnquiry == "4" || PaintBoothTypefromEnquiry == "5" || PaintBoothTypefromEnquiry == "8")
                {
                    PlenumHeight = int.Parse(_repo.FetchPlenumHeight(EnquiryNo));
                    HttpContext.Session.SetInt32("PlenumHeight", PlenumHeight);
                    model.PlenumHeight = PlenumHeight;
                }
                if (model.MotorCatalogID.HasValue)
                {
                    int selectedMotorId = model.MotorCatalogID.Value;
                }

                _repo.SaveMotorDeatils((int)enquiryId, (int)model.MotorCatalogID, model.MotorItemCode);
                // ── Save water column row details ──────────────────────────
                _repo.SaveWaterColumnDetails((int)enquiryId, model.WaterColumnRowsJson);
                _repo.SaveBlowerDetails((int)enquiryId, model);
                // ── Save exhaust ducting rows ──────────────────────────────
                _repo.SaveExhaustDucting(enquiryId, model.SalesNO, model, userId);

                decimal RatedOutputHP = _repo.FetchRatedOutputHP((int)model.MotorCatalogID);
                string MotorTypes = _repo.GetMotorTypes((int)model.MotorCatalogID);
                model.RatedOutputHP = RatedOutputHP;
                model.MotorTypes = MotorTypes;
                HttpContext.Session.SetString("DraftSubType", PaintBoothTypefromEnquiry);

                var paintBoothModel = _repo.GetSettingDetailsByCode(EnquiryNo);
                if (paintBoothModel.Settings.Count == 0)
                {
                    return NotFound("No settings found for the given SalesNo.");
                }
                // Assuming you want the first setting for the PaintBoothDesign
                var paintBoothSetting = paintBoothModel.Settings.FirstOrDefault(x => x.SettingType == "Paintbooth");
                var extractionSetting = new SettingItemViewModel();

                if (PaintBoothTypefromEnquiry != "4" && PaintBoothTypefromEnquiry != "5")
                {
                    extractionSetting = paintBoothModel.Settings.FirstOrDefault(x => x.SettingType == "Extraction");
                }
                // Create and populate the PaintBoothDesign object
                PaintBoothDesignBusiness panel = new PaintBoothDesignBusiness(_context, _configuration)
                {
                    SheetThickness = (double)paintBoothSetting.SheetThickness, // Use setting values
                    SettingStandardBend1 = (double)paintBoothSetting.StandardBend1,
                    SettingStandardBend2 = (double)paintBoothSetting.StandardBend2,
                    PitchDistance = (double)paintBoothSetting.PitchDistance,
                    PanelWidth = (double)paintBoothSetting.PanelWidth,
                    PanelHeight = (double)paintBoothSetting.PanelHeight,
                    SlotDimention = paintBoothSetting.SlotDimensions,
                    SettingH = (double)paintBoothSetting.H,
                    SettingW = (double)paintBoothSetting.W,
                    SettingT = (double)paintBoothSetting.T,
                    Materials = paintBoothSetting.Materials,
                    Section = paintBoothSetting.Section,
                    D3 = model.D3,
                    EnquiryID = enquiryId,
                    LightTypes = paintBoothSetting.LightTypes,
                    LuxLevel = paintBoothSetting.LuxLevel,
                    Lumens = paintBoothSetting.Lumens,
                    ECSheetThickness = (double)extractionSetting.SheetThickness == null ? 0 : (double)extractionSetting.SheetThickness,
                    ECMaterials = extractionSetting.Materials == null ? "0" : extractionSetting.Materials,
                    ECSlotDimention = extractionSetting.SlotDimensions == null ? "" : extractionSetting.SlotDimensions,
                    ECStandardBend1 = (double)extractionSetting.StandardBend1 == null ? 0 : (double)extractionSetting.StandardBend1,
                    ECStandardBend2 = (double)extractionSetting.StandardBend2 == null ? 0 : (double)extractionSetting.StandardBend2,
                    ECPitchDistance = (double)extractionSetting.PitchDistance == null ? 0 : (double)extractionSetting.PitchDistance,
                    plenumHeight = PlenumHeight,
                    paintboothType = PaintBoothTypefromEnquiry

                };
                model.PitchDistance = (decimal)paintBoothSetting.PitchDistance;
                HttpContext.Session.SetInt32("settingPanelWidth", (int)paintBoothSetting.PanelWidth);
                HttpContext.Session.SetInt32("settingPanelHeight", (int)paintBoothSetting.PanelHeight);
                _repo.UpdateTubelightDetails(model, paintBoothSetting.LuxLevel, paintBoothSetting.Lumens);
                panel.CalculateTubeLights(model);

                // ── Control panel ───────────────────────────────────────────
                const double LightWattsEach = 40;   // ← placeholder: confirm wattage per FLP fitting
                double connectedLoadKW =
                      ((double)model.RatedOutputHP * 0.746 * Math.Max(1, model.NoOfBlowers))
                    + (model.Lights * LightWattsEach / 1000.0);

                _repo.SaveControlPanelDetails(enquiryId, model.ControlPanel, connectedLoadKW, userId);

                string selectedLocation = model.ServiceDoorLocation;

                // Check if the record already exists
                if (!_repo.Exists(enquiryId))
                {
                    int PaintID = _repo.SavePaintBooth(model, enquiryId);
                }
                else
                {
                    _repo.UpdateBetweenCenterDistance(enquiryId, (decimal?)model.BetweenCenterDistance, model);
                }
                int componentID = _repo.FetchComponentId((int)enquiryId);
                double ExtractionC_Height = int.Parse(_repo.FetchExtractionHeight(componentID));

                _repo.UpdateWatchGlassDetails(componentID, model);
                ComponentTable DoorType = null;
                DoorType = _repo.FetchDoorType(componentID);

                #region DoorModel Values Assigning
                DoorDimensionsModel doorModel = new();
                doorModel.doorType = DoorType.DoorSubType;
                doorModel.doorSubType = DoorType.TypeOfHingedDoor;
                doorModel.sideDoorLocation = DoorType.ComponentEntry;
                doorModel.doorWidth = (double)model.HingedDoorWidth;
                doorModel.doorHeight = (double)model.HingedDoorHeight;
                doorModel.TypeOfHinges = DoorType.TypeOfHinges;


                _repo.UpdateDoorDetails(componentID, model);
                #endregion


                // DELETE OLD PANEL DETAILS FIRST
                panel.DeleteOldPanelDetails((int)enquiryId);
                PaintBoothService service = new PaintBoothService(_context, _configuration);
                if (!DoorType.ComponentEntry.Contains("Side") || DoorType.ComponentEntry == "")
                {
                    service.LeftRightPanels(model, panel);
                }
                else
                {
                    model.PanelWidth = paintBoothSetting.PanelWidth;
                    model.PanelHeight = (double)paintBoothSetting.PanelHeight;
                    service.LeftRightPanelsForSideDoor(model, panel, doorModel, PaintBoothTypefromEnquiry);
                }
                if (PaintBoothTypefromEnquiry == "1")
                {
                    service.TopPanels(model, panel, PaintBoothTypefromEnquiry);
                }
                
                if (PaintBoothTypefromEnquiry != "4" && PaintBoothTypefromEnquiry != "5" &&
                    PaintBoothTypefromEnquiry != "6" && PaintBoothTypefromEnquiry != "7")
                {
                    bool waterWash = CatagoryType == "Water wash paint booth";
                    service.D3Panels(model, panel, ExtractionC_Height, PaintBoothTypefromEnquiry, waterWash);

                    if (CatagoryType != "Water wash paint booth")
                    {
                        service.FiltersAndBaffles(model, panel, ExtractionC_Height, PaintBoothTypefromEnquiry);
                        service.CreateLoft(model, panel, ExtractionC_Height, PaintBoothTypefromEnquiry, model.NoOfBlowers);
                    }
                    else
                    {
                        string? washingTankType = _repo.FetchWashingTankType(ComponentID)?.Trim();
                        (double waterTankDepth, double waterTankHeight) = _repo.FetchWatertankDetails(ComponentID);

                        if (string.Equals(washingTankType, "Fabricated", StringComparison.OrdinalIgnoreCase))
                        {
                            // new WaterWashAssembly(_configuration).Build(model, panel, service.designdictionary);
                            new WaterWashAssembly(_configuration).Build(model, panel, service.designdictionary, ExtractionC_Height, extractionSetting.WaterCurtain,waterTankDepth,waterTankHeight);
                        }
                        // else: civil / other tank type - add its parts here if needed
                    }
                    service.backPanels(model, panel, ExtractionC_Height, PaintBoothTypefromEnquiry, waterWash);
                }

                // ── Top filter frames — Types 2, 6, 7, 9 have filters on top instead of solid panels ──
                // Type 2: Filters On Top or Door
                // Type 6: With Filters on Top & With Civil
                // Type 7: With Filters on Top & Without Civil
                // Type 9: Semi Down Draft With Filters on Top
                if (PaintBoothTypefromEnquiry != "1")
                {
                    if (filterType == "Ceiling Filters")
                    {
                        service.TopFilterFrames(model, panel);
                    }
                }
                if (PaintBoothTypefromEnquiry == "4")
                {
                    service.CivilTank(model, panel);
                }
                service.TopStructureFrame(model, panel);
                service.BaseStructureFrame(model, panel, PaintBoothTypefromEnquiry);
                double SameSpaceBetweenDoors = 0;
                if (PaintBoothTypefromEnquiry != "1" && PaintBoothTypefromEnquiry != "9" && PaintBoothTypefromEnquiry != "8")
                {
                    if (DoorType.ComponentEntry == "Side")
                    {
                        service.FrontPanels(model, panel, PaintBoothTypefromEnquiry);
                    }
                    else
                    {
                        SameSpaceBetweenDoors = service.FrontDoorsType(model, panel, doorModel);

                    }
                }

                if (PaintBoothTypefromEnquiry == "3" || PaintBoothTypefromEnquiry == "4" || PaintBoothTypefromEnquiry == "5" || PaintBoothTypefromEnquiry == "8")
                {
                    EnquiryMaster FASDoor = _repo.FetchMaintenanceDoorDetails((int)enquiryId);
                    service.FASPanelsFrontAndBack(model, panel, PlenumHeight, FASDoor);
                    service.FASPanelsRightAndLeft(model, panel, PlenumHeight, FASDoor);
                    service.FASPanelsForTop(model, panel, PlenumHeight);
                }
                // ── Exhaust ducting (blower space left empty) ──────────────────────
                List<ExhaustDuctings> ductRows = new();
                Point3D ductMid = null; double ductLegX = 0;
                double ductTopZ = 0, ductCutZ = 0, ductCutSize = 0, ductMaxX=0;
                double ductLegBottomZ = 0, ductLegTopZ = 0;          

                if (PaintBoothTypefromEnquiry != "4" && PaintBoothTypefromEnquiry != "5" &&
                    PaintBoothTypefromEnquiry != "6" && PaintBoothTypefromEnquiry != "7")
                {
                    ductRows = _repo.GetExhaustDuctingByEnquiry(enquiryId);
                    int pieces = model.NoOfBlowers <= 2 ? Math.Max(1, model.NoOfBlowers) : model.NoOfBlowers / 2;

                    double wallInnerX = model.WallDistance > 0 ? model.D + model.D3 + model.WallDistance : 0;

                    var duct = panel.ExhaustDuctingDrawing(model, ductRows, ExtractionC_Height, pieces,
                                                           blowerGap: 900, offsetX: 600,
                                                           wallInnerX: wallInnerX, wallThk: 250);
                    
                    if (duct.drawing.Entities.Count > 0)
                    {
                        service.designdictionary["ExhaustDucting"] = new List<DesignDocument> { duct.drawing };

                        duct.drawing.Entities.Regen();
                        duct.drawing.Entities.UpdateBoundingBox();
                        var mn = duct.drawing.Entities.BoxMin;
                        var mx = duct.drawing.Entities.BoxMax;
                        ductMid = new Point3D((mn.X + mx.X) / 2, (mn.Y + mx.Y) / 2, (mn.Z + mx.Z) / 2);
                        ductTopZ = mx.Z;
                        ductMaxX = mx.X;                                              // ← add
                        ductCutZ = duct.DuctCutZ;
                        ductCutSize = duct.DuctCutSize;// ← add (top of the duct run)
                        ductLegX = duct.DuctLegX;
                        ductLegBottomZ = duct.DuctLegBottomZ;
                        ductLegTopZ = duct.DuctLegTopZ;
                    }
                }
                // ── Site wall (3D) — only when a wall distance is given ──
                if (model.WallDistance > 0)
                {
                    double wallInnerX = model.D + model.D3 + model.WallDistance;
                    double wallTop = ClientGADrawing.WallTopZ(model.DuctHeightFromFFL, ductTopZ, ductCutZ, ductCutSize);
                    int pieces = model.NoOfBlowers <= 2 ? Math.Max(1, model.NoOfBlowers) : model.NoOfBlowers / 2;

                    var wall = panel.SiteWallDrawing(model, wallInnerX, 250, wallTop, ductCutZ, ductCutSize, pieces, margin: 500);
                    if (wall.drawing.Entities.Count > 0)
                        service.designdictionary["SiteWall"] = new List<DesignDocument> { wall.drawing };
                }
                // ── Duct accessories: supports, sampling port, platform + ladder ─────
                Point3D portAt = null, supportAt = null, platformAt = null;
                double accMaxX = 0;
                Point3D ladderAt = null;
                bool hasCage = false;
                panel.ResetAccessoryWeights();

                if (ductLegX > 0 && ductCutZ > 0)                       // any duct run through the wall
                {
                    int runs = model.NoOfBlowers <= 2 ? Math.Max(1, model.NoOfBlowers) : model.NoOfBlowers / 2;
                    double pieceW = model.W / runs;

                    // same X references the duct drawing uses
                    double ecRearX = model.D + model.D3;
                    double wallInnerX = model.WallDistance > 0 ? ecRearX + model.WallDistance : 0;
                    double wallOuterX = model.WallDistance > 0 ? wallInnerX + 250 : 0;

                    bool hasStack = ductLegTopZ - ductLegBottomZ >= 1500;   // tall enough for port / platform
                    bool withPlatform = model.IsSamplingPlatform && hasStack;

                    var accDoc = new DesignDocument { Units = linearUnitsType.Millimeters };
                    accDoc.Layers.Add(new Layer("DuctAccessories", Color.Goldenrod));

                    var legYs = new List<double>();
                    for (int s = 0; s < runs; s++)
                    {
                        double legY = s * pieceW + pieceW / 2;
                        legYs.Add(legY);

                        // supports for the horizontal run + seat under the stack bend — every duct, every stack
                        panel.DuctRunSupports(accDoc, ecRearX, wallInnerX, wallOuterX,
                                              ductLegX, legY,
                                              model.ExhaustWidth, model.ExhaustDuctHeight,   // width across Y, height in Z
                                              ductCutZ);

                        // sampling port + stack supports — only when there is a real stack
                        if (hasStack)
                        {
                            var acc = panel.DuctAccessoriesDrawing(
                                ductLegX, legY,
                                model.ExhaustDuctHeight, model.ExhaustWidth,
                                ductLegBottomZ, ductLegTopZ, wallOuterX,
                                withPlatform: false);

                            foreach (Entity e in acc.drawing.Entities)
                                accDoc.Entities.Add((Entity)e.Clone());

                            if (s == 0) { portAt = acc.portAt; supportAt = acc.supportAt; }
                        }
                    }

                    // ── one common platform + ladder for all stacks ──
                    if (withPlatform && portAt != null)
                    {
                        double outX = portAt.X - 160;                 // port nozzle sits 160 out from the duct face
                        double y0 = legYs.Min() - 600;
                        double y1 = legYs.Max() + 600;
                        double ladderY = runs > 1 ? (legYs.Min() + legYs.Max()) / 2 : legYs[0];

                        platformAt = panel.PlatformAndLadder(accDoc, outX, y0, y1, portAt.Z, ladderY);

                        double zPl = portAt.Z - 1100;
                        ladderAt = new Point3D(outX + 1030, ladderY, zPl / 2);
                        hasCage = zPl > 3000;
                    }

                    // extent of the accessories, so GA text can go outside them
                    if (accDoc.Entities.Count > 0)
                    {
                        accDoc.Entities.Regen();
                        accDoc.Entities.UpdateBoundingBox();
                        accMaxX = accDoc.Entities.BoxMax.X;
                        service.designdictionary["DuctAccessories"] = new List<DesignDocument> { accDoc };
                    }
                }
                panel.SaveAccessoryWeights(model);
                void ApplyEOT(DesignDocument doc)
                {
                    if (!hasEOTCutout) return;
                    double zBottom = model.H - 100;                                  // catches roof panel bends; tune
                    double zTop = model.H + (PlenumHeight > 0 ? PlenumHeight : 0) + 500; // through FAS plenum if present
                    int cut = EOTCutoutHelper.Apply(doc, -20, Math.Min(eotLength, model.D) + 20,
                                model.W / 2.0, eotWidth, zBottom, zTop);
                }
                // ── Control panel (3D) ─────────────────────────────────────
                ControlPanelDetails cp = _repo.GetControlPanelDetails(enquiryId);
                Point3D cpCenter = null;

                if (cp != null && cp.IsRequired)
                {
                    bool hasEC = PaintBoothTypefromEnquiry != "4" && PaintBoothTypefromEnquiry != "5" &&
                                 PaintBoothTypefromEnquiry != "6" && PaintBoothTypefromEnquiry != "7";
                    double rearX = model.D + (hasEC ? model.D3 : 0);

                    var cpRes = panel.ControlPanelDrawing(model, cp, rearX, 0, model.W);
                    service.designdictionary["ControlPanel"] = new List<DesignDocument> { cpRes.drawing };
                    cpCenter = cpRes.center;
                }

                #region WriteFile
                //string BaseFilePath = "C:/Bullows/Paintbooth_Drawing";
                string BaseFilePath = _configuration["FolderPathConfig:DrawingPath"].ToString();
                if (!Directory.Exists(BaseFilePath))
                {
                    Directory.CreateDirectory(BaseFilePath);
                }
                DesignDocument combinedDrawing = CombineAssemblies2(service.designdictionary, (double)paintBoothSetting.PanelHeight, (double)paintBoothSetting.PanelWidth, PaintBoothTypefromEnquiry, ExtractionC_Height, SameSpaceBetweenDoors, doorModel);
                ApplyEOT(combinedDrawing);

                var viewDir = ViewerFolder(model.SalesNO);
                var viewDict = BoothViewerModel.Colour(service.designdictionary, CloneDoc);
                var doc3d = CombineAssemblies2(viewDict, (double)paintBoothSetting.PanelHeight,
                    (double)paintBoothSetting.PanelWidth, PaintBoothTypefromEnquiry,
                    ExtractionC_Height, SameSpaceBetweenDoors, doorModel);
                ApplyEOT(doc3d);
                BoothViewerModel.ColourNestedBlocks(doc3d);
                doc3d.Entities.Regen();

                WebGlViewer.RunExclusive(() =>
                {
                    WebGlViewer.WriteViewer(doc3d, Path.Combine(viewDir, "booth_3d.html"), BoothViewerModel.Viewer);
                    return true;
                });

                string combinedDwgFilePath = BaseFilePath + "/GA3D.dwg";
                WriteAutodeskParams autoCombined = new WriteAutodeskParams(combinedDrawing);
                WriteAutodesk dwgWriterCombined = new WriteAutodesk(autoCombined, combinedDwgFilePath);
                dwgWriterCombined.DoWork();

                //making pdf file format 
                string pdfFilePath = BaseFilePath + "/GA3D.pdf";
                Write3DPdfParams pdf = new Write3DPdfParams(combinedDrawing);
                Write3DPDF pdf1 = new Write3DPDF(pdf, pdfFilePath);
                pdf1.DoWork();

                //STEP file format
                string StepFilePath = BaseFilePath + "/GA3D_STEP.step";

                WriteSTEP wastep = new WriteSTEP(combinedDrawing, StepFilePath);
                wastep.DoWork();

                #endregion

                #region Views
                //Added Views here
                DesignDocument designDocument = combinedDrawing;

                PaintBoothclass paintBoothClass = panel.detailsdrawing(designDocument, model, PaintBoothTypefromEnquiry);

                PaintBoothclass standardframe = panel.StandardFrameWithoutDrawing(2, EnquiryNo);

                string filepathforstandardframe = standardframe.lstpath;
                DesignDocument standardframedrawing = new DesignDocument();
                standardframedrawing = standardframe.drawing;
                WriteAutodeskParams framedw = new WriteAutodeskParams(standardframedrawing);
                WriteAutodesk dwgWriterframe = new WriteAutodesk(framedw, filepathforstandardframe);
                dwgWriterframe.DoWork();
                standardFrameDrawing.Add(standardframedrawing);
                #endregion

                AllFilesPath = new List<string>(filePaths)
                {
                    combinedDwgFilePath,
                    pdfFilePath,
                   //filepathforLoft,
                   //filepathforstandardframe,
                };
                //AllFilesPath.Add(paintBoothClass.lstpath);


                #region Client style GA
                //var gaSkip = new HashSet<string> { "SiteWall" };   // ← replace the old: new HashSet<string>();
                var gaSkip = new HashSet<string>();      // SiteWall now included → correct hidden lines in all views
                var gaDict = service.designdictionary
                    .Where(kv => !gaSkip.Contains(kv.Key))
                    .ToDictionary(kv => kv.Key, kv => kv.Value.Select(CloneDoc).ToList());


                DesignDocument gaModel = CombineAssemblies2(gaDict, (double)paintBoothSetting.PanelHeight,
                    (double)paintBoothSetting.PanelWidth, PaintBoothTypefromEnquiry, ExtractionC_Height,
                    SameSpaceBetweenDoors, doorModel);

                ApplyEOT(gaModel);
                double D = model.D, D3 = model.D3, W = model.W, H = model.H;
                int lightsAlong = Math.Max(1, Math.Min(model.Lights, (int)Math.Round(D / 1000.0)));
                double firstLightX = ClientGADrawing.LightCentres(D, (double)paintBoothSetting.PanelWidth, model.Lights)
                                     .Select(c => c.x).DefaultIfEmpty(D / 2).First();
                var gaInfo = new ClientGAInfo
                {
                    SalesNo = EnquiryNo,
                    BoothType = PaintBoothTypefromEnquiry,
                    ExtractionHeight = ExtractionC_Height,
                    OverallWidth = W + 2 * (double)paintBoothSetting.StandardBend2,   // client: 2550 → 2626 (CHECK)
                    OverallHeight = H + (double)paintBoothSetting.StandardBend2,       // client: 2379 → 2416 (CHECK)
                    Lights = model.Lights,   // or model.Lights if that's filled
                    PanelWidth = (double)paintBoothSetting.PanelWidth,
                    WallDistance = model.WallDistance,
                    DuctHeightFromFFL = model.DuctHeightFromFFL,
                    BoothWidth = model.W,
                    DuctRuns = model.NoOfBlowers <= 2 ? Math.Max(1, model.NoOfBlowers) : model.NoOfBlowers / 2,
                    WallMargin = 500,
                    DuctTopZ = ductTopZ,
                    DuctMaxX = ductMaxX,          // ← add
                    DuctCutZ = ductCutZ,
                    DuctCutSize = ductCutSize,
                    BoothDepth = model.D,
                    ECDepth = model.D3,
                    DrawnBy = " ",
                    CheckedBy = " ",
                    ApprovedBy = " ",   // from user/login if you have it
                    Product = "Booth",
                    Model = "",                                                   // e.g. "S.D." for side draft
                    Part1 = (CatagoryType ?? "").ToUpper(),                       // e.g. "DRY BACK"
                    Part2 = "SPRAY PAINTING BOOTH",
                    Material = "G.I.",
                    DrawingNo = EnquiryNo,
                    HasBaffles = CatagoryType != "Water wash paint booth" &&
                     PaintBoothTypefromEnquiry != "4" && PaintBoothTypefromEnquiry != "5" &&
                     PaintBoothTypefromEnquiry != "6" && PaintBoothTypefromEnquiry != "7",
                    Scope =
                    {
                        new GAScopeItem { Title = "EXHAUST BLOWER", Lines = {
                            $"CAPACITY : {model.CapacityofBlowerRoundOf:0} M3/HR",
                            $"MOTOR CAPACITY : {model.RatedOutputHP:0.##} H.P.",
                            model.MotorTypes ?? "", $"QTY : {model.NoOfBlowers} NO." } },
                        new GAScopeItem { Title = CatagoryType == "Water wash paint booth" ? "WATER WASH CHAMBER" : "EXTRACTION CHAMBER",
                            Lines = { "METAL BAFFLE + P.A. FILTER", "QTY : 1 SET." } },
                        new GAScopeItem { Title = "TUBE LIGHT FIXTURE FLAME PROOF",
                            Lines = { $"QTY : {PaintBoothDesignBusiness.TubeLightCalculations} NOS." } },
                        new GAScopeItem { Title = "INCLINED TUBE MANOMETER", Lines = { "QTY : 1 NO." } },
                        new GAScopeItem { Title = "STAR DELTA STARTER + MCB", Lines = { "QTY : 1 NO." } },
                    },
                    //Notes =
                    //{
                    //    "Civil work, foundation and floor levelling by customer.",
                    //    "Wall cut-outs and making good after erection by customer.",
                    //    "Electrical cabling up to starter by customer.",
                    //    "Platform, ladder and lifting tackle not in our scope.",
                    //    "Unloading and material handling at site by customer.",
                    //},

                    Notes =
                    {
                        "PAINT SCHEME -\n" +
                        "A) PAINT BOOTH INSIDE SHADE - BRILLIANT WHITE.\n" +
                        "B) PAINT BOOTH OUTSIDE SHADE - JASMINE WISP.\n" +
                        "C) EXTERNAL FACE OF STRUCTURAL MEMBER SHADE - POST OFFICE RED.\n" +
                        "D) IF ANY SPECIAL SHADE IS REQUIRED, PLEASE SPECIFY ON G.A. AT THE TIME OF APPROVAL.",
                        "WALL CUT-OUT & SEALING FOR EXHAUST DUCT ROUTING IS IN CUSTOMER SCOPE AT THE TIME OF EQUIPMENT INSTALLATION.",
                        "DUCT SUPPORTING FROM BUILDING WALL / PURLIN OF PRE-FAB BUILDING AT THE TIME OF INSTALLATION.",
                        "PLATFORM, LADDER FOR MAINTENANCE OF TUBE LIGHT IN CUSTOMER SCOPE.",
                        "MAIN UTILITY IS IN CUSTOMER SCOPE.",
                        "MATERIAL HANDLING (O.H. CONVEYOR) IS IN CUSTOMER SCOPE & COMPONENT ENTRY / EXIT C/O TO BE CONFIRMED BY CUSTOMER.",
                        "ELECTRICAL LOAD: 5 KW APPROX. ALL ELECTRICAL CABLES WILL BE COPPER FLEXIBLE CABLE.",
                    },
                    Balloons =   // targets in ORIGINAL model coords; Dx/Dy = paper-mm offset, tune visually
                    {
                        new GABalloon { No = 1, View = "ELEV", Target = new Point3D(D + D3 / 2, W / 2, ExtractionC_Height + 450), Dx = -20, Dy = 25 },
                        new GABalloon { No = 2, View = "ELEV", Target = new Point3D(D + D3 / 2, 0, 300),  Dx = 5,  Dy = -35 },
                        new GABalloon { No = 3, View = "ELEV", Target = new Point3D(firstLightX, W / 2, H - 70), Dx = 25, Dy = 20 },
                        new GABalloon { No = 4, View = "PLAN", Target = new Point3D(D, W, 0),             Dx = 5,  Dy = -25 },
                        new GABalloon { No = 5, View = "ELEV", Target = new Point3D(D * 0.25, 0, 1400),   Dx = 25, Dy = 15 },
                    }
                };

                // ── Scope item 5: Exhaust duct set up (starter moves to 6) ──
                if (ductMid != null)
                {
                    var ds = ExhaustDuctingSummary.Build(ductRows);

                    var ductItem = new GAScopeItem { Title = "EXHAUST DUCT SET UP" };
                    if (ds.TotalDuctCount > 0) ductItem.Lines.Add($"ST. DUCT : {ds.TotalDuctCount} NOS.");
                    if (ds.TotalBendCount > 0) ductItem.Lines.Add($"BEND 90° : {ds.TotalBendCount} NOS.");
                    ductItem.Lines.Add("EXIT BEND WITH BIRD GRID : 1 NO.");
                    ductItem.Lines.Add($"G.I. {ds.Thickness:0.0} MM THK");
                    ductItem.Lines.Add($"QTY : {Math.Max(1, model.NoOfBlowers)} SET.");
                    gaInfo.Scope.Insert(4, ductItem);

                    var starter = gaInfo.Balloons.FirstOrDefault(b => b.No == 5);
                    if (starter != null) starter.No = 6;

                    // client-style note beside the duct (balloon 5 is drawn with the note)
                    gaInfo.DuctLegX = ductLegX;
                    gaInfo.SamplingPortAt = portAt;
                    gaInfo.DuctSupportAt = supportAt;
                    gaInfo.PlatformAt = platformAt;
                    gaInfo.AccessoryMaxX = accMaxX;
                    gaInfo.LadderAt = ladderAt;
                    gaInfo.HasCage = hasCage;
                    gaInfo.DuctNoteLines = new List<string>
                    {
                        "Exhaust duct set up",
                        "with birdgrid duct.",
                        $"St. duct - {ds.TotalDuctCount} nos.",
                        $"Bend 90° - {ds.TotalBendCount}-no{(ds.TotalBendCount == 1 ? "" : "s")}.",
                        "Bird grid duct - 1-no."
                    };
                }
                // ── Control panel in client GA ─────────────────────────────
                if (cp != null && cp.IsRequired)
                {
                    var cpItem = new GAScopeItem { Title = "ELECTRICAL CONTROL PANEL" };
                    cpItem.Lines.Add($"{(cp.PanelType == "Wall" ? "WALL MOUNTED" : "FLOOR STANDING")}, {cp.Enclosure}, {cp.IPRating}");
                    cpItem.Lines.Add($"STARTER : {cp.StarterType?.ToUpper()} × {Math.Max(1, model.NoOfBlowers)} NOS.");
                    if (cp.IncomerRating > 0) cpItem.Lines.Add($"INCOMER : {cp.IncomerType} {cp.IncomerRating:0} A");
                    cpItem.Lines.Add("QTY : 1 NO.");

                    // replace the fixed "STAR DELTA STARTER + MCB" item
                    int si = gaInfo.Scope.FindIndex(s => s.Title.StartsWith("STAR DELTA"));
                    if (si >= 0) gaInfo.Scope[si] = cpItem; else gaInfo.Scope.Add(cpItem);

                    // real connected load instead of "5 KW APPROX"
                    int ni = gaInfo.Notes.FindIndex(n => n.StartsWith("ELECTRICAL LOAD"));
                    if (ni >= 0 && cp.ConnectedLoadKW > 0)
                        gaInfo.Notes[ni] = $"ELECTRICAL LOAD: {cp.ConnectedLoadKW:0.#} KW APPROX. ALL ELECTRICAL CABLES WILL BE COPPER FLEXIBLE CABLE.";

                    // point the starter balloon at the panel in PLAN view
                    int starterNo = ductMid != null ? 6 : 5;
                    var b = gaInfo.Balloons.FirstOrDefault(x => x.No == starterNo);
                    if (b != null && cpCenter != null)
                    {
                        b.View = "PLAN";
                        b.Target = cpCenter;
                    }
                }


                //string clientGaPath = new ClientGADrawing(_configuration).Build(gaModel, model, gaInfo);
                //AllFilesPath.Add(clientGaPath);
                var ga = new ClientGADrawing(_configuration);
                string clientGaPath = ga.Build(gaModel, model, gaInfo);
                AllFilesPath.Add(clientGaPath);   // ← add this back

                System.IO.File.WriteAllText(Path.Combine(viewDir, "booth_scale.txt"), ga.SheetScale.ToString());
                System.IO.File.Copy(Path.ChangeExtension(clientGaPath, ".dxf"), Path.Combine(viewDir, "booth_ga.dxf"), true);

                // ── Duct accessories guide image (only when accessories are in this design) ──
                if (service.designdictionary.ContainsKey("DuctAccessories"))
                {
                    string guideImg = Path.Combine(_configuration["StpFilePathConfig:DrawingPath"] ?? "",
                                                   "Duct_Accessories_Guide.png");
                    if (System.IO.File.Exists(guideImg))
                        AllFilesPath.Add(guideImg);
                }

                #endregion

                // Store the values needed for FilterFrameCalculations in session
                HttpContext.Session.SetString("FilterArea", model.FilterArea.ToString());
                HttpContext.Session.SetString("FF_W", model.W.ToString());
                HttpContext.Session.SetString("FF_H", model.H.ToString());
                HttpContext.Session.SetString("FF_D", model.D.ToString());
                HttpContext.Session.SetInt32("FF_Lights", model.Lights);
                return RedirectToAction("FilterFrameCalculations");
            }
            catch (Exception ex)
            {
                _Ex.SaveException("PaintBoothDesignController", "SavePaintBoothDetails", ex.Message, userId);
                return Json(new { success = false, message = ex.Message });
            }
        }

        private DesignDocument CombineAssemblies2(Dictionary<string, List<DesignDocument>> designDocument, double panelheight, double panelWidth, string DraftSubType, double extractionCHeight, double SameSpaceBetweenDoors, DoorDimensionsModel doorModel)
        {
            try
            {
                int? settingPanelWidth = HttpContext.Session.GetInt32("settingPanelWidth");
                int? settingPanelHeight = HttpContext.Session.GetInt32("settingPanelHeight");
                double? PaintboothHeight = HttpContext.Session.GetInt32("PaintboothHeight");
                double? PaintboothWidth = HttpContext.Session.GetInt32("PaintboothWidth");
                double? PaintBoothDepth = HttpContext.Session.GetInt32("PaintboothDepth");
                double? D3Panel = HttpContext.Session.GetInt32("D3Panel");

                #region Layers
                var combinedDrawing = new DesignDocument();
                Layer mylayer = new Layer("bendlayer");
                Layer OuterDoorFrame = new Layer("OuterDoorFrame", Color.Gray);
                Layer OuterRectangleLayer = new Layer("OuterRectangleLayer", Color.BlueViolet);
                Layer DoorFrameLayer = new Layer("DoorFrame", Color.BurlyWood);
                Layer MetalSheetLayer = new Layer("MetalSheet", Color.FloralWhite);
                Layer MainDoorFrameLayer = new Layer("MainDoorFrame", Color.DarkMagenta);
                mylayer.Color = Color.FromArgb(165, 82, 165);
                combinedDrawing.Layers.Add(mylayer);
                combinedDrawing.Layers.Add(OuterDoorFrame);
                combinedDrawing.Layers.Add(OuterRectangleLayer);
                combinedDrawing.Layers.Add(DoorFrameLayer);
                combinedDrawing.Layers.Add(MetalSheetLayer);
                combinedDrawing.Layers.Add(MainDoorFrameLayer);
                combinedDrawing.Layers.Add("HingeBackPlate", Color.BurlyWood);
                combinedDrawing.Layers.Add("SlidingTrack", Color.DarkGray);
                combinedDrawing.Layers.Add(new Layer("CivilTank", Color.WhiteSmoke));
                combinedDrawing.Layers.Add(new Layer("ZigZag", Color.GreenYellow));
                combinedDrawing.Layers.Add(new Layer("Rectangle", Color.White));
                combinedDrawing.Layers.Add(new Layer("SmallRectangle", Color.Gray));
                combinedDrawing.Layers.Add(new Layer("ControlPanel", Color.LightSteelBlue));
                combinedDrawing.Layers.Add(new Layer("DuctAccessories", Color.Goldenrod));
                combinedDrawing.Units = linearUnitsType.Millimeters;
                #endregion

                foreach (var kvp in designDocument)
                {
                    if (kvp.Key == "rightSideDrawings" || kvp.Key == "leftSideDrawings")
                    {
                        int panelcount = PaintBoothService.noOfPanelsforD;
                        double zOffeset = 0;
                        if (Math.Ceiling(PaintBoothService.totalPanelsforD) == PaintBoothService.noOfPanelsforD + 1)
                        {
                            if (DraftSubType == "7" || DraftSubType == "5" || DraftSubType == "4" || DraftSubType == "6")
                                panelcount += 3;
                            else
                                panelcount++;
                        }
                        else if (Math.Floor(PaintBoothService.totalPanelsforD) == PaintBoothService.noOfPanelsforD)
                        {
                            if (DraftSubType == "7" || DraftSubType == "5" || DraftSubType == "4" || DraftSubType == "6")
                                panelcount += 2;
                            else
                                panelcount++;
                        }
                        if (Math.Ceiling(PaintBoothService.totalPanelsforH) == PaintBoothService.noOfPanelsforH + 1)
                            zOffeset = panelheight;
                        else
                            zOffeset = panelheight;

                        AssemblyValueModel assembly = new()
                        {
                            combinedDrawing = combinedDrawing,
                            drawings = kvp.Value,
                            panelcount = panelcount,
                            xoffset = 0,
                            yOffset = 0,
                            Zoffset = zOffeset,
                            paintboothSide = "BottomRightLeftPanels"
                        };
                        AddDrawingsToAssembly(assembly, 0);
                    }
                    else if (kvp.Key == "TopAssembly")
                    {
                        int panelcount = PaintBoothService.noOfPanelsforD;
                        double Yoffset = 0;
                        if (Math.Floor(PaintBoothService.totalPanelsforD) == PaintBoothService.noOfPanelsforD + 1)
                            panelcount++;
                        if (Math.Ceiling(PaintBoothService.totalPanelsforW) == PaintBoothService.noOfPanelsforW + 1)
                        {
                            Yoffset = panelheight;
                            panelcount++;
                        }
                        else if (Math.Ceiling(PaintBoothService.totalPanelsforW) == PaintBoothService.noOfPanelsforW)
                            Yoffset = panelheight;

                        AssemblyValueModel assembly = new()
                        {
                            combinedDrawing = combinedDrawing,
                            drawings = kvp.Value,
                            panelcount = panelcount,
                            xoffset = DraftSubType == "5" || DraftSubType == "4" ? (double)D3Panel : 0,
                            yOffset = Yoffset,
                            Zoffset = 0,
                            paintboothSide = kvp.Key
                        };
                        AddDrawingsToAssembly(assembly, 0);
                    }
                    else if (kvp.Key == "FilterAssembly")
                    {
                        AssemblyValueModel assembly = new()
                        {
                            combinedDrawing = combinedDrawing,
                            drawings = kvp.Value,
                            panelcount = 1,
                            //xoffset = DraftSubType == "5" /*|| DraftSubType == "4"*/ ? (double)D3Panel : 0,
                            xoffset = 0,
                            yOffset = 0,
                            Zoffset = 0,
                            paintboothSide = "FilterAssembly"
                        };
                        AddDrawingsToAssembly(assembly, 0);
                    }
                    else if (kvp.Key == "rightSideDoorDrawings" || kvp.Key == "leftSideDoorDrawings")
                    {
                        #region Old code
                        //double zOffeset = 0;
                        //if (Math.Ceiling(PaintBoothService.totalPanelsforH) == PaintBoothService.noOfPanelsforH + 1)
                        //    zOffeset = panelheight;
                        //else
                        //    zOffeset = panelheight;

                        //AssemblyValueModel assembly = new()
                        //{
                        //    combinedDrawing = combinedDrawing,
                        //    drawings = kvp.Value,
                        //    panelcount = 0,
                        //    xoffset = 0,
                        //    yOffset = 0,
                        //    Zoffset = zOffeset,
                        //    paintboothSide = "rightSideDoorDrawings"
                        //};
                        //AddDrawingsToAssembly(assembly, doorModel.RemainingSpanceinDepth); 
                        #endregion


                        double zOffeset = panelheight;
                        int panelsPerRow = (int)PaintBoothService.noOfPanelsInSideDoor
                                         + (PaintBoothService.smallPanelsWidthDoors > 0 ? 1 : 0);
                        //double xAfterDoor = (double)PaintBoothDepth - PaintBoothService.RemainingSpanceinD;

                        AssemblyValueModel assembly = new()
                        {
                            combinedDrawing = combinedDrawing,
                            drawings = kvp.Value,
                            panelcount = panelsPerRow,
                            xoffset = 0,
                            yOffset = 0,   // not used — Y is baked into drawing via PanelLengthForSideDoors
                            Zoffset = zOffeset,
                            paintboothSide = "rightSideDoorDrawings"
                        };
                        AddDrawingsToAssembly(assembly, doorModel.RemainingSpanceinDepth);
                    }
                    else if (kvp.Key == "rightSideDoorDrawings2" || kvp.Key == "leftSideDoorDrawings2")
                    {
                        //double zOffeset = panelheight;
                        //int panelsPerRow = (int)PaintBoothService.noOfPanelsInSideDoor
                        //                 + (PaintBoothService.smallPanelsWidthDoors > 0 ? 1 : 0);

                        //// X start = past the component entry span
                        //double xAfterDoor = PaintBoothService.RemainingSpanceinD + doorModel.doorWidth;

                        //AssemblyValueModel assembly = new()
                        //{
                        //    combinedDrawing = combinedDrawing,
                        //    drawings = kvp.Value,
                        //    panelcount = panelsPerRow,
                        //    xoffset = xAfterDoor,   // ✅ offset past the door
                        //    yOffset = 0,
                        //    Zoffset = zOffeset,
                        //    paintboothSide = "rightSideDoorDrawings"  // reuse same tiling logic
                        //};
                        //AddDrawingsToAssembly(assembly, doorModel.RemainingSpanceinDepth);

                        double zOffeset = panelheight;
                        int panelsPerRow = (int)PaintBoothService.noOfPanelsInSideDoor
                                         + (PaintBoothService.smallPanelsWidthDoors > 0 ? 1 : 0);

                        // ✅ Must match exactly: RemainingSpanceinD + (model.Width + 500)
                        // which is the same as: model.D - RemainingSpanceinD
                        // double xAfterDoor = (double)PaintBoothDepth - PaintBoothService.RemainingSpanceinD;
                        double xAfterDoor = PaintBoothService.RemainingSpanceinD + doorModel.doorWidth;
                        AssemblyValueModel assembly = new()
                        {
                            combinedDrawing = combinedDrawing,
                            drawings = kvp.Value,
                            panelcount = panelsPerRow,
                            xoffset = xAfterDoor,   // ✅ exact mirror start point
                            yOffset = 0,
                            Zoffset = zOffeset,
                            paintboothSide = "rightSideDoorDrawings"
                        };
                        AddDrawingsToAssembly(assembly, doorModel.RemainingSpanceinDepth);
                    }

                    else if (kvp.Key == "frontDoorsDrawingList")
                    {
                        double smallPanelCount = PaintBoothService.smallPanelsWidthFrontDoors > 0 ? 1 : 0;
                        int panelcount = (int)(PaintBoothService.noOfPanelsInFrontDoor + smallPanelCount);
                        double zOffeset = 0;
                        if (Math.Ceiling(PaintBoothService.totalPanelsforH) == PaintBoothService.noOfPanelsforH + 1)
                            zOffeset = panelheight;
                        else
                            zOffeset = panelheight;

                        AssemblyValueModel assembly = new()
                        {
                            combinedDrawing = combinedDrawing,
                            drawings = kvp.Value,
                            panelcount = panelcount,
                            xoffset = 0,
                            yOffset = 0,
                            Zoffset = zOffeset,
                            paintboothSide = "frontDoorsDrawingList"
                        };
                        AddDrawingsToAssembly(assembly, SameSpaceBetweenDoors);
                    }
                    else if (kvp.Key == "D3PanelRightDrawings" || kvp.Key == "D3PanelLeftDrawings")
                    {
                        AssemblyValueModel assembly = new()
                        {
                            combinedDrawing = combinedDrawing,
                            drawings = kvp.Value,
                            panelcount = 0,
                            xoffset = (double)PaintBoothDepth,
                            yOffset = 0,
                            Zoffset = 0,
                            paintboothSide = "D3BothSidePanels"
                        };
                        AddDrawingsToAssembly(assembly, 0);
                    }
                    else if (kvp.Key == "D3PanelRightDrawingsBeforeD" || kvp.Key == "D3PanelLeftDrawingsBeforeD")
                    {
                        AssemblyValueModel assembly = new()
                        {
                            combinedDrawing = combinedDrawing,
                            drawings = kvp.Value,
                            panelcount = 0,
                            xoffset = (double)-D3Panel,
                            yOffset = 0,
                            Zoffset = 0,
                            paintboothSide = "D3BothSidePanelsBeforeD"
                        };
                        AddDrawingsToAssembly(assembly, 0);
                    }
                    else if (kvp.Key == "ComponantEntrySideDoor" || kvp.Key == "ComponantEntryFrontDoor")
                    {
                        AssemblyValueModel assembly = new()
                        {
                            combinedDrawing = combinedDrawing,
                            drawings = kvp.Value,
                            panelcount = 0,
                            xoffset = 0,
                            yOffset = 0,
                            Zoffset = 0,
                            paintboothSide = "ComponantEntrySideDoor"
                        };
                        AddDrawingsToAssembly(assembly, 0);
                    }
                    else if (kvp.Key == "panelsAboveEntryDoors")
                    {


                        AssemblyValueModel assembly = new()
                        {
                            combinedDrawing = combinedDrawing,
                            drawings = kvp.Value,
                            panelcount = 0,
                            xoffset = 0,
                            yOffset = 0,
                            Zoffset = 0,
                            paintboothSide = "panelsAboveEntryDoors"
                        };
                        AddDrawingsToAssembly(assembly, 0);

                    }
                    else if (kvp.Key == "backDrawingList" /*|| kvp.Key == "frontDrawingList"*/ || kvp.Key == "BackPanelsDownDraft")
                    {
                        int panelcount = PaintBoothService.noOfPanelsForBackSide;


                        int Yoffset = 0;
                        double zOffeset = 0;
                        if (Math.Ceiling(PaintBoothService.TotalBackPanels) == PaintBoothService.noOfPanelsForBackSide + 1)
                        {
                            Yoffset = (int)panelWidth;
                            panelcount++;
                        }
                        else if (Math.Ceiling(PaintBoothService.TotalBackPanels) == PaintBoothService.noOfPanelsForBackSide)
                            Yoffset = (int)panelWidth;

                        if (Math.Ceiling(PaintBoothService.totalPanelsforH) == PaintBoothService.noOfPanelsforH + 1)
                            zOffeset = panelheight;
                        else if (Math.Ceiling(PaintBoothService.totalPanelsforH) == PaintBoothService.noOfPanelsforH)
                            zOffeset = panelheight;

                        AssemblyValueModel assembly = new()
                        {
                            combinedDrawing = combinedDrawing,
                            drawings = kvp.Value,
                            panelcount = panelcount,
                            xoffset = 0,
                            yOffset = Yoffset,
                            //Zoffset = zOffeset,
                            Zoffset = DraftSubType == "8" || DraftSubType == "9" || DraftSubType == "1" || DraftSubType == "2" || DraftSubType == "3" ? 0 : zOffeset,
                            paintboothSide = "BackAndFrontPanels"
                        };
                        if (DraftSubType == "4" || DraftSubType == "5" || DraftSubType == "6" || DraftSubType == "7")
                            assembly.xoffset = (double)PaintBoothDepth;
                        AddDrawingsToAssembly(assembly, 0);
                    }
                    else if (kvp.Key == "frontDrawingList")
                    {
                        int panelcount = PaintBoothService.noOfPanelsForBackSide;


                        int Yoffset = 0;
                        double zOffeset = 0;
                        if (Math.Ceiling(PaintBoothService.TotalBackPanels) == PaintBoothService.noOfPanelsForBackSide + 1)
                        {
                            Yoffset = (int)panelWidth;
                            panelcount++;
                        }
                        else if (Math.Ceiling(PaintBoothService.TotalBackPanels) == PaintBoothService.noOfPanelsForBackSide)
                            Yoffset = (int)panelWidth;

                        if (Math.Ceiling(PaintBoothService.totalPanelsforH) == PaintBoothService.noOfPanelsforH + 1)
                            zOffeset = panelheight;
                        else if (Math.Ceiling(PaintBoothService.totalPanelsforH) == PaintBoothService.noOfPanelsforH)
                            zOffeset = panelheight;

                        AssemblyValueModel assembly = new()
                        {
                            combinedDrawing = combinedDrawing,
                            drawings = kvp.Value,
                            panelcount = panelcount,
                            xoffset = 0,
                            yOffset = Yoffset,
                            Zoffset = zOffeset,
                            paintboothSide = "FrontPanels"
                        };

                        AddDrawingsToAssembly(assembly, 0);
                    }

                    else if (kvp.Key == "panelsAboveFrontEntryDoors")
                    {
                        int panelcount = (int)PaintBoothService.noOfPanelsAboveCompEntryDoor;
                        int Yoffset = 0;
                        double zOffeset = doorModel.doorHeight;
                        if (Math.Ceiling(PaintBoothService.totalPanelsAboveCompEntryDoor) == PaintBoothService.noOfPanelsAboveCompEntryDoor + 1)
                        {
                            Yoffset = (int)panelWidth;
                            panelcount++;
                        }
                        else if (Math.Ceiling(PaintBoothService.totalPanelsAboveCompEntryDoor) == PaintBoothService.noOfPanelsAboveCompEntryDoor)
                            Yoffset = (int)panelWidth;

                        if (Math.Ceiling(PaintBoothService.totalPanelsforH) == PaintBoothService.noOfPanelsforH + 1)
                            zOffeset = doorModel.doorHeight;

                        AssemblyValueModel assembly = new()
                        {
                            combinedDrawing = combinedDrawing,
                            drawings = kvp.Value,
                            panelcount = panelcount,
                            xoffset = 0,
                            yOffset = Yoffset,
                            Zoffset = zOffeset,
                            paintboothSide = "panelsAboveFrontEntryDoors"
                        };
                        AddDrawingsToAssembly(assembly, doorModel.yOffsetForFrontDoors);
                    }
                    else if (kvp.Key == "backDrawingListBeforeExtractionC")//back side panels above Extraction chambers
                    {

                        // panels per width row = full panels + 1 small (if exists)
                        int panelsPerRow = PaintBoothService.noOfPanelsForBackSide
                                         + (PaintBoothService.smallPanelWidthForBackSide > 0 ? 1 : 0);

                        int Yoffset = 0;
                        double zOffeset = extractionCHeight;

                        if (Math.Ceiling(PaintBoothService.TotalBackPanels) == PaintBoothService.noOfPanelsForBackSide + 1)
                            Yoffset = (int)panelWidth;
                        else if (Math.Ceiling(PaintBoothService.TotalBackPanels) == PaintBoothService.noOfPanelsForBackSide)
                            Yoffset = (int)panelWidth;

                        AssemblyValueModel assembly = new()
                        {
                            combinedDrawing = combinedDrawing,
                            drawings = kvp.Value,
                            panelcount = panelsPerRow,
                            xoffset = (double)-D3Panel,
                            yOffset = 0,
                            Zoffset = zOffeset,
                            paintboothSide = "backSidePanelsAboveEC"
                        };
                        AddDrawingsToAssembly(assembly, 0);

                    }
                    else if (kvp.Key == "FilterDrawings")
                    {
                        int yOffset = 600;
                        int zOffset = PaintBoothDesignBusiness.selectedBaffleHeight;
                        int panelCount = PaintBoothDesignBusiness.bafflePanelCount;

                        AssemblyValueModel assembly = new()
                        {
                            combinedDrawing = combinedDrawing,
                            drawings = kvp.Value,
                            panelcount = panelCount,
                            xoffset = 0,
                            yOffset = yOffset,
                            Zoffset = zOffset,
                            paintboothSide = "BackAndFrontPanels"
                        };
                        AddDrawingsToAssembly(assembly, 0);
                    }

                    // ══════════════════════════════════════════════════════
                    // FAS BACK PANEL — fixed X=0, tiles Y, fixed Z=boothH
                    // ══════════════════════════════════════════════════════
                    else if (kvp.Key == "backDrawingListInTopSide")
                    {
                        int panelcount = PaintBoothService.noOfPanelsForBackSide;
                        int Yoffset = 0;
                        if (Math.Ceiling(PaintBoothService.TotalBackPanels) == PaintBoothService.noOfPanelsForBackSide + 1)
                        {
                            Yoffset = (int)panelWidth;
                            panelcount++;
                        }
                        else if (Math.Ceiling(PaintBoothService.TotalBackPanels) == PaintBoothService.noOfPanelsForBackSide)
                            Yoffset = (int)panelWidth;

                        AssemblyValueModel assembly = new()
                        {
                            combinedDrawing = combinedDrawing,
                            drawings = kvp.Value,
                            panelcount = panelcount,
                            xoffset = 0,                        // back face X=0
                            yOffset = Yoffset,
                            Zoffset = (double)PaintboothHeight, // ← top of booth
                            paintboothSide = "FASBackFrontPanels"      // ← new dedicated side
                        };
                        AddDrawingsToAssembly(assembly, 0);
                    }

                    // ══════════════════════════════════════════════════════
                    // FAS FRONT PANEL — fixed X=D, tiles Y, fixed Z=boothH
                    // ══════════════════════════════════════════════════════
                    else if (kvp.Key == "FrontDrawingListInTopSide")
                    {
                        int panelcount = PaintBoothService.noOfPanelsForBackSide;
                        int Yoffset = 0;
                        if (Math.Ceiling(PaintBoothService.TotalBackPanels) == PaintBoothService.noOfPanelsForBackSide + 1)
                        {
                            Yoffset = (int)panelWidth;
                            panelcount++;
                        }
                        else if (Math.Ceiling(PaintBoothService.TotalBackPanels) == PaintBoothService.noOfPanelsForBackSide)
                            Yoffset = (int)panelWidth;

                        AssemblyValueModel assembly = new()
                        {
                            combinedDrawing = combinedDrawing,
                            drawings = kvp.Value,
                            panelcount = panelcount,
                            xoffset = 0,                        // ← back to 0, panels already at correct X internally
                            yOffset = Yoffset,
                            Zoffset = (double)PaintboothHeight,
                            paintboothSide = "FASBackFrontPanels"
                        };
                        AddDrawingsToAssembly(assembly, 0);
                    }

                    // ══════════════════════════════════════════════════════
                    // FAS RIGHT PANEL — tiles X, fixed Y=0, fixed Z=boothH
                    // ══════════════════════════════════════════════════════
                    else if (kvp.Key == "RightPanelsListInTopSideForFAS")
                    {
                        int panelcount = PaintBoothService.noOfPanelsforD;
                        if (Math.Ceiling(PaintBoothService.totalPanelsforD) == PaintBoothService.noOfPanelsforD + 1)
                            panelcount++;
                        else if (Math.Floor(PaintBoothService.totalPanelsforD) == PaintBoothService.noOfPanelsforD)
                            panelcount++;

                        AssemblyValueModel assembly = new()
                        {
                            combinedDrawing = combinedDrawing,
                            drawings = kvp.Value,
                            panelcount = panelcount,
                            xoffset = 0,
                            yOffset = 0,                        // right side Y=0
                            Zoffset = (double)PaintboothHeight, // ← top of booth
                            paintboothSide = "FASRightLeftPanels"      // ← new dedicated side
                        };
                        AddDrawingsToAssembly(assembly, 0);
                    }

                    // ══════════════════════════════════════════════════════
                    // FAS LEFT PANEL — tiles X, fixed Y=W, fixed Z=boothH
                    // ══════════════════════════════════════════════════════
                    else if (kvp.Key == "LeftPanelsListInTopSideForFAS")
                    {
                        int panelcount = PaintBoothService.noOfPanelsforD;
                        if (Math.Ceiling(PaintBoothService.totalPanelsforD) == PaintBoothService.noOfPanelsforD + 1)
                            panelcount++;
                        else if (Math.Floor(PaintBoothService.totalPanelsforD) == PaintBoothService.noOfPanelsforD)
                            panelcount++;

                        AssemblyValueModel assembly = new()
                        {
                            combinedDrawing = combinedDrawing,
                            drawings = kvp.Value,
                            panelcount = panelcount,
                            xoffset = 0,
                            yOffset = 0,  // left side Y=W
                            Zoffset = (double)PaintboothHeight, // ← top of booth
                            paintboothSide = "FASRightLeftPanels"      // ← new dedicated side
                        };
                        AddDrawingsToAssembly(assembly, 0);
                    }

                    else if (kvp.Key == "TopAssemblyForFAS")
                    {
                        int panelcount = PaintBoothService.noOfPanelsforD;
                        double Yoffset = 0;
                        if (Math.Floor(PaintBoothService.totalPanelsforD) == PaintBoothService.noOfPanelsforD + 1)
                            panelcount++;
                        if (Math.Ceiling(PaintBoothService.totalPanelsforW) == PaintBoothService.noOfPanelsforW + 1)
                        {
                            Yoffset = panelheight;
                            panelcount++;
                        }
                        else if (Math.Ceiling(PaintBoothService.totalPanelsforW) == PaintBoothService.noOfPanelsforW)
                            Yoffset = panelheight;

                        AssemblyValueModel assembly = new()
                        {
                            combinedDrawing = combinedDrawing,
                            drawings = kvp.Value,
                            panelcount = panelcount,
                            xoffset = 0,
                            yOffset = Yoffset,
                            Zoffset = 0,
                            paintboothSide = "TopAssemblyForFAS"
                        };
                        AddDrawingsToAssembly(assembly, 0);
                    }
                    else if (kvp.Key == "FrontECBackDrawings")
                    {
                        int panelcount = PaintBoothService.noOfPanelsForBackSide;
                        int Yoffset = 0;
                        double zOffeset = 0;
                        if (Math.Ceiling(PaintBoothService.TotalBackPanels) == PaintBoothService.noOfPanelsForBackSide + 1)
                        { Yoffset = (int)panelWidth; panelcount++; }
                        else if (Math.Ceiling(PaintBoothService.TotalBackPanels) == PaintBoothService.noOfPanelsForBackSide)
                        { Yoffset = (int)panelWidth; }

                        if (Math.Ceiling(PaintBoothService.totalPanelsforH) == PaintBoothService.noOfPanelsforH + 1)
                            zOffeset = panelheight;
                        else
                            zOffeset = panelheight;

                        AssemblyValueModel assembly = new()
                        {
                            combinedDrawing = combinedDrawing,
                            drawings = kvp.Value,
                            panelcount = panelcount,
                            xoffset = -(double)D3Panel,
                            yOffset = Yoffset,
                            //Zoffset = zOffeset,
                            Zoffset = DraftSubType == "8" || DraftSubType == "9" ? 0 : zOffeset,
                            paintboothSide = "BackAndFrontPanels"
                        };
                        AddDrawingsToAssembly(assembly, 0);
                    }
                    else if (kvp.Key == "FrontECInnerDrawings")
                    {
                        //    int panelcount = PaintBoothService.noOfPanelsForBackSide;
                        //    int Yoffset = 0;
                        //    double zOffeset = extractionCHeight;
                        //    if (Math.Ceiling(PaintBoothService.TotalBackPanels) == PaintBoothService.noOfPanelsForBackSide + 1)
                        //    {
                        //        Yoffset = (int)panelWidth;
                        //        panelcount++;
                        //    }
                        //    else if (Math.Ceiling(PaintBoothService.TotalBackPanels) == PaintBoothService.noOfPanelsForBackSide)
                        //        Yoffset = (int)panelWidth;

                        //    AssemblyValueModel assembly = new()
                        //    {
                        //        combinedDrawing = combinedDrawing,
                        //        drawings = kvp.Value,
                        //        panelcount = panelcount,
                        //        xoffset = (double)D3Panel,
                        //        yOffset = Yoffset,
                        //        Zoffset = zOffeset,
                        //        paintboothSide = "backDrawingListInTopSide"
                        //    };
                        //    AddDrawingsToAssembly(assembly, 0);
                        int panelsPerRow = PaintBoothService.noOfPanelsForBackSide
                                             + (PaintBoothService.smallPanelWidthForBackSide > 0 ? 1 : 0);

                        int Yoffset = 0;
                        double zOffeset = extractionCHeight;

                        if (Math.Ceiling(PaintBoothService.TotalBackPanels) == PaintBoothService.noOfPanelsForBackSide + 1)
                            Yoffset = (int)panelWidth;
                        else if (Math.Ceiling(PaintBoothService.TotalBackPanels) == PaintBoothService.noOfPanelsForBackSide)
                            Yoffset = (int)panelWidth;

                        AssemblyValueModel assembly = new()
                        {
                            combinedDrawing = combinedDrawing,
                            drawings = kvp.Value,
                            panelcount = panelsPerRow,        // ✅ correct row width
                            xoffset = (double)D3Panel,
                            yOffset = 0,
                            Zoffset = zOffeset,
                            paintboothSide = "backSidePanelsAboveEC"
                        };
                        AddDrawingsToAssembly(assembly, 0);

                    }
                    else if (kvp.Key == "FrontFilterDrawings")
                    {
                        int yOffset = 600;
                        int zOffset = PaintBoothDesignBusiness.selectedBaffleHeight;
                        int panelCount = PaintBoothDesignBusiness.bafflePanelCount;

                        AssemblyValueModel assembly = new()
                        {
                            combinedDrawing = combinedDrawing,
                            drawings = kvp.Value,
                            panelcount = panelCount,
                            xoffset = -(double)D3Panel,
                            yOffset = yOffset,
                            Zoffset = zOffset,
                            paintboothSide = "BackAndFrontPanels"
                        };
                        AddDrawingsToAssembly(assembly, 0);
                    }
                    else
                    {
                        AssemblyValueModel assembly = new()
                        {
                            combinedDrawing = combinedDrawing,
                            drawings = kvp.Value,
                            panelcount = -1,
                            xoffset = 0,
                            yOffset = 0,
                            Zoffset = 0
                        };
                        AddDrawingsToAssembly(assembly, 0);
                    }
                }
                return combinedDrawing;
            }
            catch (Exception ex)
            {
                _Ex.SaveException("PaintBoothDesignController", "CombineAssemblies2", ex.Message, userId);
                throw;
            }
        }

        #region Assembly calculations
        private void AddDrawingsToAssembly(AssemblyValueModel model, double DoorWidthForHinge)
        {
            try
            {
                if (!model.combinedDrawing.Blocks.Any(b => b.Name.Contains("Hinge")))
                {
                    foreach (var d in model.drawings)
                    {
                        foreach (var blk in d.Blocks)
                        {
                            if (!model.combinedDrawing.Blocks.Contains(blk.Name))
                                model.combinedDrawing.Blocks.Add(blk);
                        }
                    }
                }
                double x = 0;
                int i = 0, j = 1;
                double z = 0;
                double y = 0;
                double? PaintboothWidth = HttpContext.Session.GetInt32("PaintboothWidth");
                double? D3Panel = HttpContext.Session.GetInt32("D3Panel");
                double? PaintBoothDepth = HttpContext.Session.GetInt32("PaintboothDepth");

                foreach (var drawing in model.drawings)
                {
                    string uniqueBlockName = "Block_" + Guid.NewGuid();

                    if (model.paintboothSide == "BottomRightLeftPanels")
                    {
                        if (i == model.panelcount * j)
                        {
                            x = 0;
                            z = model.Zoffset * j;
                            j++;
                        }
                    }
                    else if (model.paintboothSide == "D3BothSidePanels")
                    {
                        x = model.xoffset;
                    }
                    else if (model.paintboothSide == "D3BothSidePanelsBeforeD")
                    {
                        x = model.xoffset;
                    }
                    else if (model.paintboothSide == "frontDoorsDrawingList")
                    {
                        x = 0;
                        if (i % 2 == 0)
                        {
                            y = 0;
                            if (i > 0)
                                z += model.Zoffset;
                        }
                        else
                            y = (double)PaintboothWidth - DoorWidthForHinge;
                    }
                    else if (model.paintboothSide == "rightSideDoorDrawings")
                    {


                        double fullPanelWidth = HttpContext.Session.GetInt32("settingPanelWidth") ?? 0;
                        double smallWidth = PaintBoothService.smallPanelsWidthDoors;
                        bool isAfterDoor = model.xoffset > 0;  // ✅ detect if this is the mirrored span

                        int posInRow = (model.panelcount > 0) ? (i % model.panelcount) : i;
                        int rowIndex = (model.panelcount > 0) ? (i / model.panelcount) : 0;

                        y = 0;
                        z = model.Zoffset * rowIndex;

                        if (isAfterDoor && smallWidth > 0)
                        {
                            // ✅ First slot is small panel, rest are full width
                            if (posInRow == 0)
                                x = model.xoffset;                                        // small panel starts at xoffset
                            else
                                x = model.xoffset + smallWidth + (fullPanelWidth * (posInRow - 1)); // full panels after small
                        }
                        else
                        {
                            // ✅ Before door — all full width (original behaviour)
                            x = model.xoffset + (fullPanelWidth * posInRow);
                        }
                    }
                    else if (model.paintboothSide == "TopAssembly")
                    {
                        if (i == 0)
                            x = model.xoffset;
                        if (i == model.panelcount * j)
                        {
                            x = model.xoffset;
                            y = model.yOffset * j;
                            j++;
                        }
                    }
                    else if (model.paintboothSide == "TopAssemblyForFAS")
                    {
                        if (i == 0)
                            x = model.xoffset;
                        if (i == model.panelcount * j)
                        {
                            x = model.xoffset;
                            y = model.yOffset * j;
                            j++;
                        }
                    }
                    else if (model.paintboothSide == "FilterAssembly")
                    {
                        if (i == 0)
                            x = model.xoffset;
                        if (i == model.panelcount * j)
                        {
                            x = model.xoffset;
                            y = 710.0 * j;
                            j++;
                        }
                    }
                    else if (model.paintboothSide == "BackAndFrontPanels")
                    {
                        if (i == 0 || i == (model.panelcount * j) + 1)
                            y = 0;
                        else
                            y += model.yOffset;

                        if (i == model.panelcount * j)
                        {
                            z = model.Zoffset * j;
                            y = 0;
                            j++;
                        }
                        x = 0;
                    }
                    else if (model.paintboothSide == "FrontPanels")
                    {
                        if (i == 0 || i == (model.panelcount * j) + 1)
                            y = 0;
                        else
                            y += model.yOffset;

                        if (i == model.panelcount * j)
                        {
                            z = model.Zoffset * j;
                            y = 0;
                            j++;
                        }
                        x = 0;
                    }
                    // ── NEW: FAS Back/Front panels ────────────────────────
                    // X fixed, Z fixed at boothHeight, Y tiles across W
                    else if (model.paintboothSide == "FASBackFrontPanels")
                    {
                        x = model.xoffset;          // fixed — 0 for back, D for front
                        z = model.Zoffset;          // fixed — always boothHeight, never * j

                        if (i == 0)
                            y = 0;
                        else if (i == model.panelcount * j)
                        {
                            y = 0;
                            j++;
                        }
                        else
                            y += model.yOffset;
                    }

                    // ── NEW: FAS Right/Left panels ────────────────────────
                    // Y fixed, Z fixed at boothHeight, X tiles via x += drawingWidth
                    else if (model.paintboothSide == "FASRightLeftPanels")
                    {
                        y = model.yOffset;          // fixed — 0 for right, W for left
                        z = model.Zoffset;          // fixed — always boothHeight, never * j

                        if (i == 0)
                            x = model.xoffset;      // start X at xoffset (0)
                                                    // x accumulates via x += drawingWidth at bottom of loop
                    }

                    else if (model.paintboothSide == "panelsAboveFrontEntryDoors")
                    {
                        if (i == 0 || i == (model.panelcount * j) + 1)
                        {
                            y = DoorWidthForHinge;
                            z = model.Zoffset;
                        }
                        else
                            y += model.yOffset;

                        if (i == model.panelcount * j)
                        {
                            z = model.Zoffset * j;
                            y = 0;
                            j++;
                        }
                        x = 0;
                    }
                    else if (model.paintboothSide == "FrontDrawingListInTopSide")
                    {
                        x = model.xoffset;
                        y = model.yOffset * i;
                        z = model.Zoffset;
                    }
                    else if (model.paintboothSide == "backDrawingListInTopSide")
                    {
                        x = model.xoffset;
                        y = model.yOffset * i;
                        z = model.Zoffset;
                    }
                    else if (model.paintboothSide == "backSidePanelsAboveEC")
                    {

                        double yStep = HttpContext.Session.GetInt32("settingPanelWidth") ?? 0;
                        double zStep = HttpContext.Session.GetInt32("settingPanelHeight") ?? 0;

                        x = model.xoffset;

                        int posInRow = (model.panelcount > 0) ? (i % model.panelcount) : i;
                        int rowIndex = (model.panelcount > 0) ? (i / model.panelcount) : 0;

                        y = model.yOffset + (yStep * posInRow);   // ✅ tiles across W
                        z = model.Zoffset + (zStep * rowIndex);   // ✅ steps up per row
                    }
                    else if (model.paintboothSide == "TopRightLeftPanelsforFAS" && i == 0)
                    {
                        x = model.xoffset;
                        z = model.Zoffset;
                    }
                    else if (model.yOffset != 0 && model.Zoffset == -1)
                    {
                        y = model.yOffset * i;
                        x = 0;
                    }
                    else if (model.paintboothSide == "ComponantEntrySideDoor")
                    {
                        x = y = z = 0;
                    }
                    else if (model.paintboothSide == "panelsAboveEntryDoors")
                    {
                        x = y = z = 0;

                        //double xStep = HttpContext.Session.GetInt32("settingPanelWidth") ?? 0;
                        //double zStep = HttpContext.Session.GetInt32("settingPanelHeight") ?? 0;

                        //y = model.yOffset;   // fixed Y — 0 for right side, W for left side

                        //int posInRow = (model.panelcount > 0) ? (i % model.panelcount) : i;
                        //int rowIndex = (model.panelcount > 0) ? (i / model.panelcount) : 0;

                        //x = 0;                        // ✅ tiles across X (depth)
                        //z = model.Zoffset + (zStep * rowIndex);      // ✅ steps up per row

                    }

                    Block blk = new Block(uniqueBlockName);
                    blk.Entities.AddRange(drawing.Entities);
                    model.combinedDrawing.Blocks.Add(blk);

                    double drawingWidth = CalculateDrawingWidth(drawing);
                    BlockReference blkReference = new BlockReference(x, y, z, blk.Name, 0);
                    model.combinedDrawing.Entities.Add(blkReference);

                    x += drawingWidth;
                    i++;
                }
            }
            catch (Exception ex)
            {
                throw;
            }
        }
        private double CalculateDrawingWidth(DesignDocument drawing)
        {
            double minX = double.MaxValue;
            double maxX = double.MinValue;

            foreach (var entity in drawing.Entities)
            {
                if (entity.BoxMin.X < minX) minX = entity.BoxMin.X;
                else if (entity.BoxMax.X > maxX) maxX = entity.BoxMax.X;

            }

            return maxX - minX;
        }
        #endregion

        public IActionResult FilterFrameCalculations()
        {

            try
            {
                var model = new PaintBoothModel
                {
                    FilterArea = double.TryParse(
                                 HttpContext.Session.GetString("FilterArea"),
                                 out var fa) ? fa : 0,
                    W = double.TryParse(
                                 HttpContext.Session.GetString("FF_W"),
                                 out var w) ? w : 0,
                    H = double.TryParse(
                                 HttpContext.Session.GetString("FF_H"),
                                 out var h) ? h : 0,
                    D = double.TryParse(
                                 HttpContext.Session.GetString("FF_D"),
                                 out var d) ? d : 0,
                    Lights = HttpContext.Session.GetInt32("FF_Lights") ?? 0
                };
                ViewBag.Scale = ReadSheetScale(HttpContext.Session.GetString("SalesNo") ?? "");
                //ViewBag.ActivePage = "PaintboothDesign";
                return View(model);
            }
            catch (Exception ex)
            {
                _Ex.SaveException("PaintBoothDesignController", "FilterFrameCalculations", ex.Message, userId);
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        public IActionResult FilterFrameBox(PaintBoothModel model)
        {
            string tempFolderPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            try
            {
                int? settingPanelWidth = HttpContext.Session.GetInt32("settingPanelWidth");
                int? settingPanelHeight = HttpContext.Session.GetInt32("settingPanelHeight");

                if (settingPanelWidth == null || settingPanelHeight == null)
                    return BadRequest("Session expired. Please go back and search again.");

                double W = (double)settingPanelHeight.Value;
                double H = model.H;
                double FilterAreaValue = model.FilterArea;
                double filterBaseArea = W * H;

                if (filterBaseArea <= FilterAreaValue)
                    return RedirectToAction("Index");

                string salesNo = HttpContext.Session.GetString("SalesNo") ?? "Drawing";
                string zipFileName = $"{salesNo}.zip";

                Directory.CreateDirectory(tempFolderPath);
                string zipFilePath = Path.Combine(tempFolderPath, zipFileName);

                using (var zip = ZipFile.Open(zipFilePath, ZipArchiveMode.Create))
                {
                    foreach (var filePath in AllFilesPath)
                    {
                        if (string.IsNullOrWhiteSpace(filePath)) continue;
                        if (!System.IO.File.Exists(filePath)) continue;
                        zip.CreateEntryFromFile(filePath, Path.GetFileName(filePath));
                    }
                }

                byte[] zipBytes = System.IO.File.ReadAllBytes(zipFilePath);
                System.IO.File.Delete(zipFilePath);

                return File(zipBytes, "application/zip", zipFileName);
            }
            catch (Exception ex)
            {
                _Ex.SaveException("PaintBoothDesignController", "FilterFrameBox", ex.Message, userId);
                return RedirectToAction(nameof(Index));
            }
            finally
            {
                if (Directory.Exists(tempFolderPath))
                    Directory.Delete(tempFolderPath, recursive: true);
            }
        }

        // ── 3D / 2D viewer ────────────────────────────────────────
        private string ViewerFolder(string salesNo)
        {
            var safe = string.Join("_", salesNo.Split(Path.GetInvalidFileNameChars()));
            var dir = Path.GetFullPath(Path.Combine(_configuration["FolderPathConfig:DrawingPath"], "Viewer", safe));
            Directory.CreateDirectory(dir);
            return dir;
        }
        private int ReadSheetScale(string salesNo)
        {
            var f = Path.Combine(ViewerFolder(salesNo), "booth_scale.txt");
            return System.IO.File.Exists(f) && int.TryParse(System.IO.File.ReadAllText(f), out var n) ? n : 1;
        }
        [Authorize]
        [HttpGet]
        public IActionResult Model3D(string salesNo)
        {
            var f = Path.Combine(ViewerFolder(salesNo), "booth_3d.html");
            return System.IO.File.Exists(f) ? PhysicalFile(f, "text/html") : NotFound("Save the design first.");
        }

        [Authorize]
        [HttpGet]
        public IActionResult Dxf(string salesNo)
        {
            var f = Path.Combine(ViewerFolder(salesNo), "booth_ga.dxf");
            return System.IO.File.Exists(f) ? PhysicalFile(f, "application/octet-stream") : NotFound("Save the design first.");
        }

        private static DesignDocument CloneDoc(DesignDocument src)
        {
            var dst = new DesignDocument { Units = src.Units };

            // 1) layers first — entities reference them by name
            foreach (Layer l in src.Layers)
                if (!dst.Layers.Any(x => x.Name == l.Name))
                    dst.Layers.Add(new Layer(l.Name, l.Color));

            // 2) blocks (STEP hinges, handles, blower etc.)
            foreach (var b in src.Blocks)
                if (!dst.Blocks.Contains(b.Name)) dst.Blocks.Add(b);

            // 3) entities — safety net for any layer name still missing
            foreach (Entity e in src.Entities)
            {
                Entity c = (Entity)e.Clone();
                if (!string.IsNullOrEmpty(c.LayerName) && !dst.Layers.Any(x => x.Name == c.LayerName))
                    dst.Layers.Add(new Layer(c.LayerName));
                dst.Entities.Add(c);
            }
            return dst;
        }

        private static ControlPanelModel MapControlPanel(ControlPanelDetails cp)
        {
            if (cp == null) return new ControlPanelModel();   // nothing saved yet → defaults

            return new ControlPanelModel
            {
                IsRequired = cp.IsRequired,
                PanelType = cp.PanelType ?? "Wall",
                Enclosure = cp.Enclosure ?? "NFLP",
                IPRating = cp.IPRating ?? "IP54",
                StarterType = cp.StarterType ?? "Star-Delta",

                Side = cp.Side ?? "Right",
                OffsetAlong = (double)(cp.OffsetAlong ?? 500),
                DistanceFromBooth = (double)(cp.DistanceFromBooth ?? 1000),
                MountHeight = (double)(cp.MountHeight ?? 800),

                Width = (double)(cp.Width ?? 600),
                Height = (double)(cp.Height ?? 800),
                Depth = (double)(cp.Depth ?? 300),
                SheetThickness = cp.SheetThickness ?? "1.6",
                PanelShade = cp.PanelShade ?? "RAL 7032",

                IncomerType = cp.IncomerType ?? "MCB",
                IncomerRating = (double)(cp.IncomerRating ?? 0),
                ControlVoltage = cp.ControlVoltage ?? "230V AC",
                ConnectedLoadKW = (double)(cp.ConnectedLoadKW ?? 0),

                Ammeter = cp.Ammeter,
                Voltmeter = cp.Voltmeter,
                IndicationLamps = cp.IndicationLamps,
                HourMeter = cp.HourMeter,
                EmergencyStop = cp.EmergencyStop,
                BlowerGunInterlock = cp.BlowerGunInterlock,
                DPSwitch = cp.DPSwitch,
                DoorLimitSwitch = cp.DoorLimitSwitch,
                FireAlarmInterface = cp.FireAlarmInterface,
                PLCWithHMI = cp.PLCWithHMI,

                TrayWidth = cp.TrayWidth ?? "100",
                TrayType = cp.TrayType ?? "Perforated GI",
                TrayLength = (double)(cp.TrayLength ?? 0)
            };
        }

        [Authorize]
        [HttpGet]
        public IActionResult Drawings(string salesNo)
        {
            if (string.IsNullOrWhiteSpace(salesNo))
                return RedirectToAction(nameof(Index));
            ViewBag.Scale = ReadSheetScale(salesNo);
            return View("Drawings", salesNo);
        }

    }
    public class AssemblyValueModel
    {
        public DesignDocument combinedDrawing { get; set; }
        public List<DesignDocument> drawings { get; set; }
        public double xoffset { get; set; }
        public double yOffset { get; set; }
        public double Zoffset { get; set; }
        public int panelcount { get; set; }
        public string paintboothSide { get; set; }

    }

}
