namespace AddonManage.Models
{
    public class AddonMasterModel
    {
        public int AddonId { get; set; }
        public string AddonType { get; set; }
        public string ShortText { get; set; }
        public int LocationId { get; set; }
        public string DescriptionText { get; set; }

        public List<AddonDetailModel> Details { get; set; } = new List<AddonDetailModel>();
        public List<ProgramSelectionModel> Programs { get; set; } = new List<ProgramSelectionModel>();

        public string DetailsJson { get; set; }
    }


}
