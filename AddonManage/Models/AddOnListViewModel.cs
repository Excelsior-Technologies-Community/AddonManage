using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;

namespace AddonManage.Models
{
    public class AddOnListViewModel
    {
        public string QuickSearch { get; set; }
        public int? LocationId { get; set; }
        public int? ProgramId { get; set; }
        public string AddonType { get; set; }

        public List<SelectListItem> LocationList { get; set; } = new List<SelectListItem>();
        public List<SelectListItem> ProgramList { get; set; } = new List<SelectListItem>();

        public List<AddonListItemModel> AddOns { get; set; } = new List<AddonListItemModel>();
    }
}
