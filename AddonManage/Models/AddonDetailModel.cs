namespace AddonManage.Models
{
    public class AddonDetailModel
    {
        public int DetailId { get; set; }
        public string RoadTestType { get; set; }
        public string CityOfRoadTest { get; set; }
        public string LocalTestCenter { get; set; }

        public decimal Price { get; set; }
        public decimal InstructorShare { get; set; }
        public decimal LocationShare { get; set; }
    }

}
