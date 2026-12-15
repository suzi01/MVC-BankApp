namespace BankingWeb.Core.Models;

public class PaginatedList<T>(IEnumerable<T> items, int pageIndex, int totalPages)
{
    public IEnumerable<T> Items { get; set; } = items;
    public int TotalPages { get; set; } = totalPages;
    public int PageIndex { get; set; } = pageIndex;
    public bool HasPrevious => PageIndex > 1;
    public bool HasNext => PageIndex < TotalPages;
}