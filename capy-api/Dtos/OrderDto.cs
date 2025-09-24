namespace capy_api.Dtos;

public class OrderCreateDto
{
    public string? OrderCode { get; set; }
    public int CustomerId { get; set; }
    public List<int>? ProductIds { get; set; }
    public IFormFile? InvoiceFile { get; set; }
}

public class OrderUpdateDto
{
    public string? OrderCode { get; set; }
    public int CustomerId { get; set; }
    public string? Status { get; set; }
    public List<int>? ProductIds { get; set; }
    public IFormFile? InvoiceFile { get; set; }
}

public class OrderResponseDto
{
    public int Id { get; set; }
    public string? OrderCode { get; set; }
    public int CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public string? CustomerEmail { get; set; }
    public string? Status { get; set; }
    public string? InvoiceFilePath { get; set; }
    public List<OrderDetailDto>? OrderDetails { get; set; }
}

public class OrderDetailDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string? ProductName { get; set; }
}