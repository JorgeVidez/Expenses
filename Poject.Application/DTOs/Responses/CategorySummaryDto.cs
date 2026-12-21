namespace Project.Application.DTOs.Responses
{
    public class CategorySummaryDto
    {
        public string Category { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public int ExpenseCount { get; set; }
    }
}
