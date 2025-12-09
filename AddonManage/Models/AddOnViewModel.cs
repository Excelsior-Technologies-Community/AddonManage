namespace AddonManage.Models
{
    public class AddOnViewModel
    {
        public int AddonId { get; set; }

        public string AddonTitle { get; set; }
        public string ShortText { get; set; }
        public string AddonType { get; set; }

        public string LocationName { get; set; }
        public string ProgramName { get; set; }
        public string? DescriptionText { get; internal set; }
    }

}
