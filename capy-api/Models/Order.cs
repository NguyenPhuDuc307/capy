namespace capy_api.Models;

public class Order
{
    public int Id { get; set; }
    public string? OrderCode { get; set; }
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public string? InvoiceFileUrl { get; set; }
    public string? Status { get; set; }
    public ICollection<OrderDetails> OrderDetails { get; set; } = new List<OrderDetails>();
}