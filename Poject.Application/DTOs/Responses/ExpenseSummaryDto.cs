namespace Project.Application.DTOs.Responses
{
    public class ExpenseSummaryDto
    {
        public decimal TotalAmount { get; set; }
        public int TotalCount { get; set; }
        public IEnumerable<CategorySummaryDto> ByCategory { get; set; } = new List<CategorySummaryDto>();
    }
}
