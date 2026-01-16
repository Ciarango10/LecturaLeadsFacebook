namespace LecturaLeadsFacebook.Models
{
    public class FormLeads
    {
        public string FormId { get; set; }
        public string FormName { get; set; }
        public List<Lead> Leads { get; set; }
        public string PageId { get; set; }
        public string PageName { get; set; }
    }
}