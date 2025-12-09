using AddonManage.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Data;
using System.Text.Json;

namespace AddonManage.Controllers
{
    public class AddonController : Controller
    {


        private readonly IConfiguration _config;

        public AddonController(IConfiguration config)
        {
            _config = config;

        }
        public IActionResult View(int id)
        {
            AddOnViewModel addon = new AddOnViewModel();

            using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("myconn")))
            {
                conn.Open();

                // 🔹 1) Load Addon Master + Location
                SqlCommand cmd = new SqlCommand(@"
            SELECT a.AddonId, a.ShortText, a.AddonType, a.DescriptionText,
                   l.LocationName
            FROM tbl_AddonMaster a
            LEFT JOIN tbl_Location l ON a.LocationId = l.LocationId
            WHERE a.AddonId = @Id
        ", conn);

                cmd.Parameters.AddWithValue("@Id", id);

                SqlDataReader dr = cmd.ExecuteReader();

                if (dr.Read())
                {
                    addon.AddonId = Convert.ToInt32(dr["AddonId"]);
                    addon.ShortText = dr["ShortText"].ToString();
                    addon.AddonType = dr["AddonType"].ToString();
                    addon.DescriptionText = dr["DescriptionText"].ToString();
                    addon.LocationName = dr["LocationName"].ToString();
                }

                dr.Close();

                // 🔹 2) Load Programs (Many)
                SqlCommand cmd2 = new SqlCommand(@"
              SELECT p.ProgramName
            FROM tbl_AddonProgram ap
            INNER JOIN tbl_Programs p ON ap.ProgramId = p.ProgramId
            WHERE ap.AddonId = @Id
        ", conn);

                cmd2.Parameters.AddWithValue("@Id", id); 

                SqlDataReader dr2 = cmd2.ExecuteReader();
                List<string> programs = new List<string>();

                while (dr2.Read())
                {
                    programs.Add(dr2["ProgramName"].ToString());
                }

                addon.ProgramName = string.Join(", ", programs);

                dr2.Close();
                conn.Close();
            }

            if (addon.AddonId == 0)
                return NotFound();

            return PartialView("_ViewAddOn", addon);
        }




        public IActionResult Index(AddonFilterModel filter)
        {
            ViewBag.Locations = LoadLocations();   // list of SelectListItem
            ViewBag.Programs = LoadPrograms();     // list of ProgramSelectionModel

            // default page size
            if (filter.PageSize <= 0) filter.PageSize = 10;
            if (filter.PageNo <= 0) filter.PageNo = 1;

            var rows = new List<AddonListItemModel>();
            int totalCount = 0;

            using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("myconn")))
            {
                conn.Open();

                // Query: Get paged rows
                using (SqlCommand cmd = new SqlCommand(@"-- put the CTE query here or call a stored proc", conn))
                {
                    cmd.CommandText = @"
WITH Filtered AS
(
    SELECT
        am.AddonId,
        am.ShortText,
        am.AddonType,
        am.DescriptionText,
        l.LocationName,
        COALESCE(p.ProgramName,'') AS ProgramName,
        ROW_NUMBER() OVER (ORDER BY am.AddonId DESC) AS RowNum
    FROM tbl_AddonMaster am
    LEFT JOIN tbl_Location l ON am.LocationId = l.LocationId
    LEFT JOIN tbl_AddonProgram ap ON ap.AddonId = am.AddonId
    LEFT JOIN tbl_Programs p ON ap.ProgramId = p.ProgramId
    WHERE (am.IsDeleted = 0)
      AND (@Search IS NULL OR @Search = '' OR (am.ShortText LIKE '%' + @Search + '%' OR am.DescriptionText LIKE '%' + @Search + '%'))
      AND (@LocationId IS NULL OR am.LocationId = @LocationId)
      AND (@ProgramId IS NULL OR ap.ProgramId = @ProgramId)
      AND (@AddonType IS NULL OR @AddonType = '' OR am.AddonType = @AddonType)
)
SELECT DISTINCT AddonId, ShortText, AddonType, DescriptionText, LocationName, ProgramName, RowNum
FROM Filtered
WHERE RowNum BETWEEN ((@PageNo - 1) * @PageSize + 1) AND (@PageNo * @PageSize);
";
                    cmd.Parameters.AddWithValue("@Search", (object)filter.Search ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@LocationId", (object)filter.LocationId ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@ProgramId", (object)filter.ProgramId ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@AddonType", (object)filter.AddonType ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@PageNo", filter.PageNo);
                    cmd.Parameters.AddWithValue("@PageSize", filter.PageSize);

                    using (SqlDataReader dr = cmd.ExecuteReader())
                    {
                        while (dr.Read())
                        {
                            rows.Add(new AddonListItemModel
                            {
                                AddonId = Convert.ToInt32(dr["AddonId"]),
                                ShortText = dr["ShortText"].ToString(),
                                AddonType = dr["AddonType"].ToString(),
                                DescriptionText = dr["DescriptionText"].ToString(),
                                LocationName = dr["LocationName"].ToString(),
                                ProgramName = dr["ProgramName"].ToString()
                            });
                        }
                    }
                }

                // Get total count for pagination
                using (SqlCommand cnt = new SqlCommand(@"
SELECT COUNT(DISTINCT am.AddonId)
FROM tbl_AddonMaster am
LEFT JOIN tbl_AddonProgram ap ON ap.AddonId = am.AddonId
WHERE am.IsDeleted = 0
  AND (@Search IS NULL OR @Search = '' OR (am.ShortText LIKE '%' + @Search + '%' OR am.DescriptionText LIKE '%' + @Search + '%'))
  AND (@LocationId IS NULL OR am.LocationId = @LocationId)
  AND (@ProgramId IS NULL OR ap.ProgramId = @ProgramId)
  AND (@AddonType IS NULL OR @AddonType = '' OR am.AddonType = @AddonType)
", conn))
                {
                    cnt.Parameters.AddWithValue("@Search", (object)filter.Search ?? DBNull.Value);
                    cnt.Parameters.AddWithValue("@LocationId", (object)filter.LocationId ?? DBNull.Value);
                    cnt.Parameters.AddWithValue("@ProgramId", (object)filter.ProgramId ?? DBNull.Value);
                    cnt.Parameters.AddWithValue("@AddonType", (object)filter.AddonType ?? DBNull.Value);

                    totalCount = Convert.ToInt32(cnt.ExecuteScalar());
                }
            }

            filter.Rows = rows;
            filter.TotalCount = totalCount;
            return View(filter);
        }



        public IActionResult Add()
        {
            AddonMasterModel model = new AddonMasterModel();
            model.Details = new List<AddonDetailModel>();
            model.Programs = LoadPrograms();

            ViewBag.Locations = LoadLocations();
            return View(model);
         }

        [HttpPost]
        public IActionResult Add(AddonMasterModel model, string DetailsJson)
        {
            ViewBag.Locations = LoadLocations();

   
            // Deserialize detail list from JSON
            model.Details = Newtonsoft.Json.JsonConvert.DeserializeObject<List<AddonDetailModel>>(DetailsJson);

            using SqlConnection conn = new SqlConnection(_config.GetConnectionString("myconn"));
            conn.Open();

            // 1️⃣ Insert Master Addon
            SqlCommand cmd = new SqlCommand("SP_Add_Addon", conn);
            cmd.CommandType = CommandType.StoredProcedure;

            cmd.Parameters.AddWithValue("@AddonType", model.AddonType ?? "");
            cmd.Parameters.AddWithValue("@ShortText", model.ShortText ?? "");
            cmd.Parameters.AddWithValue("@DescriptionText", model.DescriptionText ?? "");
               cmd.Parameters.AddWithValue("@LocationId", model.LocationId);

            int addonId = Convert.ToInt32(cmd.ExecuteScalar());

            // 2️⃣ Insert Details
            if (model.Details != null)
            {
                foreach (var d in model.Details)
                {
                    SqlCommand cmdDetail = new SqlCommand(@"
                INSERT INTO tbl_AddonDetailMaster
                (AddonId, CityOfRoadTest, LocalTestCenter, Price, InstructorShare, LocationShare)
                VALUES (@AddonId, @City, @Local, @Price, @Instructor, @LocationShare)
            ", conn);

                    cmdDetail.Parameters.AddWithValue("@AddonId", addonId);
                    cmdDetail.Parameters.AddWithValue("@City", d.CityOfRoadTest ?? "");
                    cmdDetail.Parameters.AddWithValue("@Local", d.LocalTestCenter ?? "");
                    cmdDetail.Parameters.AddWithValue("@Price", d.Price);
                    cmdDetail.Parameters.AddWithValue("@Instructor", d.InstructorShare);
                    cmdDetail.Parameters.AddWithValue("@LocationShare", d.LocationShare);

                    cmdDetail.ExecuteNonQuery();
                }
            }

            // 3️⃣ Insert Program Mapping
            foreach (var p in model.Programs.Where(x => x.IsSelected))
            {
                SqlCommand progCmd = new SqlCommand(@"
            INSERT INTO tbl_AddonProgram
            (AddonId, ProgramId, IsLocalRoadTestInclude)
            VALUES (@AddonId, @ProgramId, @IsLocal)
        ", conn);

                progCmd.Parameters.AddWithValue("@AddonId", addonId);
                progCmd.Parameters.AddWithValue("@ProgramId", p.ProgramId);
                progCmd.Parameters.AddWithValue("@IsLocal", p.IsLocalRoadTestInclude);

                progCmd.ExecuteNonQuery();
            }

            conn.Close();
            TempData["msg"] = "Add-on successfully saved!";
            return RedirectToAction("Add");
        }



        // Load Locations
        private List<SelectListItem> LoadLocations()
        {
            List<SelectListItem> list = new List<SelectListItem>();
            using SqlConnection conn = new SqlConnection(_config.GetConnectionString("myconn"));
            SqlCommand cmd = new SqlCommand("SELECT LocationId,LocationName FROM tbl_Location", conn);
            conn.Open();
            SqlDataReader rd = cmd.ExecuteReader();
            while (rd.Read())
            {
                list.Add(new SelectListItem
                {
                    Value = rd["LocationId"].ToString(),
                    Text = rd["LocationName"].ToString()
                });
            }
            return list;
        }

        // Load Programs
        private List<ProgramSelectionModel> LoadPrograms()
        {
            List<ProgramSelectionModel> list = new List<ProgramSelectionModel>();
            using SqlConnection conn = new SqlConnection(_config.GetConnectionString("myconn"));
            SqlCommand cmd = new SqlCommand("SELECT ProgramId, ProgramName FROM tbl_Programs", conn);
            conn.Open();
            SqlDataReader rd = cmd.ExecuteReader();
            while (rd.Read())
            {
                list.Add(new ProgramSelectionModel
                {
                    ProgramId = Convert.ToInt32(rd["ProgramId"]),
                    ProgramName = rd["ProgramName"].ToString()
                });
            }
            return list;
        }
        public IActionResult ViewDetail(int id)
        {
            AddonMasterModel model = new AddonMasterModel();
            using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("myconn")))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(@"SELECT am.AddonId, am.AddonType, am.ShortText, am.DescriptionText, l.LocationName
                                                FROM tbl_AddonMaster am
                                                LEFT JOIN tbl_Location l ON am.LocationId = l.LocationId
                                                WHERE am.AddonId = @Id", conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    using (SqlDataReader dr = cmd.ExecuteReader())
                    {
                        if (dr.Read())
                        {
                            model.AddonId = Convert.ToInt32(dr["AddonId"]);
                            model.AddonType = dr["AddonType"].ToString();
                            model.ShortText = dr["ShortText"].ToString();
                            model.DescriptionText = dr["DescriptionText"].ToString();
                            // populate other fields as needed
                        }
                    }
                }

                // load detail rows and programs similarly if desired
            }

            return PartialView("_ViewAddonPartial", model); // returns a partial used for modal content
        }
        [HttpPost]
        public IActionResult Delete(int id)
        {
            using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("myconn")))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand("SP_Delete_Addon", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@AddonId", id);
                    cmd.ExecuteNonQuery();
                }
            }
            TempData["msg"] = "Addon removed (soft delete).";
            return RedirectToAction("Index");
        }


        public IActionResult Edit(int id)
        {
            AddOnEditModel model = new AddOnEditModel();
            model.Details = new List<AddonDetailModel>();
            model.Programs = LoadPrograms();

            using SqlConnection conn = new SqlConnection(_config.GetConnectionString("myconn"));
            conn.Open();

            // ----- Load Master -----
            using (SqlCommand cmd = new SqlCommand(@"
        SELECT AddonId, AddonType, ShortText, DescriptionText, LocationId
        FROM tbl_AddonMaster WHERE AddonId = @Id
    ", conn))
            {
                cmd.Parameters.AddWithValue("@Id", id);
                var dr = cmd.ExecuteReader();
                if (dr.Read())
                {
                    model.AddonId = id;
                    model.AddonType = dr["AddonType"].ToString();
                    model.ShortText = dr["ShortText"].ToString();
                    model.DescriptionText = dr["DescriptionText"].ToString();
                    model.LocationId = Convert.ToInt32(dr["LocationId"]);
                }
                dr.Close();
            }

            // ----- Load Details -----
            using (SqlCommand cmd = new SqlCommand(@"
        SELECT * FROM tbl_AddonDetailMaster WHERE AddonId = @Id
    ", conn))
            {
                cmd.Parameters.AddWithValue("@Id", id);
                var dr = cmd.ExecuteReader();
                while (dr.Read())
                {
                    model.Details.Add(new AddonDetailModel
                    {
                        DetailId = Convert.ToInt32(dr["DetailId"]),
                        CityOfRoadTest = dr["CityOfRoadTest"].ToString(),
                        LocalTestCenter = dr["LocalTestCenter"].ToString(),
                        Price = Convert.ToDecimal(dr["Price"]),
                        InstructorShare = Convert.ToDecimal(dr["InstructorShare"]),
                        LocationShare = Convert.ToDecimal(dr["LocationShare"])
                    });
                }
                dr.Close();
            }

            // ----- Load Program Mappings -----
            using (SqlCommand cmd = new SqlCommand(@"
        SELECT ProgramId, IsLocalRoadTestInclude
        FROM tbl_AddonProgram WHERE AddonId = @Id
    ", conn))
            {
                cmd.Parameters.AddWithValue("@Id", id);
                var dr = cmd.ExecuteReader();
                while (dr.Read())
                {
                    int programId = Convert.ToInt32(dr["ProgramId"]);
                    var program = model.Programs.FirstOrDefault(x => x.ProgramId == programId);
                    if (program != null)
                    {
                        program.IsSelected = true;
                        program.IsLocalRoadTestInclude = Convert.ToBoolean(dr["IsLocalRoadTestInclude"]);
                    }
                }
                dr.Close();
            }

            // Dropdown List
            ViewBag.Locations = LoadLocations();

            return View(model);
        }


        [HttpPost]
        public IActionResult Edit(AddOnEditModel model, string DetailsJson)
        {
            model.Details = Newtonsoft.Json.JsonConvert.DeserializeObject<List<AddonDetailModel>>(DetailsJson);

            using SqlConnection conn = new SqlConnection(_config.GetConnectionString("myconn"));
            conn.Open();

            // ----- Update Master -----
            using (SqlCommand cmd = new SqlCommand("SP_Update_AddonMaster", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@AddonId", model.AddonId);
                cmd.Parameters.AddWithValue("@AddonType", model.AddonType);
                cmd.Parameters.AddWithValue("@ShortText", model.ShortText);
                cmd.Parameters.AddWithValue("@DescriptionText", model.DescriptionText);
                cmd.Parameters.AddWithValue("@LocationId", model.LocationId);
                cmd.ExecuteNonQuery();
            }

            // ----- Delete Old Details -----
            new SqlCommand("DELETE FROM tbl_AddonDetailMaster WHERE AddonId = " + model.AddonId, conn).ExecuteNonQuery();

            // ----- Insert New Details -----
            foreach (var d in model.Details)
            {
                SqlCommand cmd = new SqlCommand(@"
            INSERT INTO tbl_AddonDetailMaster
            (AddonId, CityOfRoadTest, LocalTestCenter, Price, InstructorShare, LocationShare)
            VALUES (@AddonId, @City, @Local, @Price, @Instructor, @LocationShare)
        ", conn);

                cmd.Parameters.AddWithValue("@AddonId", model.AddonId);
                cmd.Parameters.AddWithValue("@City", d.CityOfRoadTest);
                cmd.Parameters.AddWithValue("@Local", d.LocalTestCenter);
                cmd.Parameters.AddWithValue("@Price", d.Price);
                cmd.Parameters.AddWithValue("@Instructor", d.InstructorShare);
                cmd.Parameters.AddWithValue("@LocationShare", d.LocationShare);

                cmd.ExecuteNonQuery();
            }

            // ----- Update Program Mappings -----
            new SqlCommand("DELETE FROM tbl_AddonProgram WHERE AddonId = " + model.AddonId, conn).ExecuteNonQuery();

            foreach (var p in model.Programs.Where(x => x.IsSelected))
            {
                SqlCommand cmd = new SqlCommand(@"
            INSERT INTO tbl_AddonProgram (AddonId, ProgramId, IsLocalRoadTestInclude)
            VALUES (@AddonId, @ProgramId, @Local)
        ", conn);

                cmd.Parameters.AddWithValue("@AddonId", model.AddonId);
                cmd.Parameters.AddWithValue("@ProgramId", p.ProgramId);
                cmd.Parameters.AddWithValue("@Local", p.IsLocalRoadTestInclude);

                cmd.ExecuteNonQuery();
            }

            TempData["msg"] = "Add-on updated successfully!";
            return RedirectToAction("Index");
        }



    }
}
