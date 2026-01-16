namespace LecturaLeadsFacebook.Models
{
    public class Lead
    {
        public string Id { get; set; }
        public DateTime CreatedTime { get; set; }
        public List<FieldData> FieldData { get; set; }
    }
}