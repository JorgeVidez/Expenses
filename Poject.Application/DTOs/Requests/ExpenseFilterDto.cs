namespace Project.Application.DTOs.Requests
{
    public class ExpenseFilterDto
    {
        public string? Category { get; set; }
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
    }
}
