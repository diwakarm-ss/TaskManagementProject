namespace TaskManagement.Shared.DTOs
{
    public class ProjectSummaryDto
    {
        public int ProjectId { get; set; }
        public int Total { get; set; }
        public int Pending { get; set; }
        public int InProgress { get; set; }
        public int Completed { get; set; }
        public int Overdue { get; set; }
    }
}