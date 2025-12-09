namespace AddonManage.Models
{
    public class AddonFilterModel
    {
        public string Search { get; set; }
        public int? LocationId { get; set; }
        public int? ProgramId { get; set; }
        public string AddonType { get; set; }  // G2, G1, Other or null/all
        public int PageNo { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public int TotalCount { get; set; }
        public List<AddonListItemModel> Rows { get; set; } = new();
    }
}
