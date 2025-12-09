namespace AddonManage.Models
{
    public class ProgramSelectionModel
    {
        public int ProgramId { get; set; }
        public string ProgramName { get; set; }

        // Only these TWO checkboxes — nothing duplicated
        public bool IsSelected { get; set; }
        public bool Selected { get; set; }
        public bool IsLocalRoadTestInclude { get; set; }
    }


}
