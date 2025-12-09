using Microsoft.AspNetCore.Mvc.Rendering;

namespace AddonManage.Models
{
    public class AddOnEditModel
    {
        public int AddonId { get; set; }

        public int? LocationId { get; set; }
        public int? ProgramId { get; set; }

        public string AddonTitle { get; set; }
        public string AddonType { get; set; }   // G2, G1, Other
        public string ShortText { get; set; }
        public List<AddonDetailModel> Details { get; set; }
        public string DescriptionText { get; set; }

        public List<ProgramSelectionModel> Programs { get; set; }

        public List<SelectListItem> LocationList { get; set; } = new List<SelectListItem>();
        public List<SelectListItem> ProgramList { get; set; } = new List<SelectListItem>();
    }
}
