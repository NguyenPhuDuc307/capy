namespace capy_api.Dtos;

public class OrderCreateDto
{
    public int Id { get; set; }
    public string? OrderCode { get; set; }
    public int CustomerId { get; set; }
    public List<int>? ProductIds { get; set; }
    public IFormFile? InvoiceFile { get; set; }
}