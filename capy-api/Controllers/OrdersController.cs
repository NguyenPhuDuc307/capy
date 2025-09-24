using capy_api.Data;
using capy_api.Dtos;
using capy_api.Models;
using capy_api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace capy_api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IFileService _fileService;

    public OrdersController(ApplicationDbContext context, IFileService fileService)
    {
        _context = context;
        _fileService = fileService;
    }

    // GET: api/Orders
    [HttpGet]
    public async Task<ActionResult<IEnumerable<OrderResponseDto>>> GetOrders(string? q)
    {
        var query = _context.Order
            .Include(o => o.Customer)
            .Include(o => o.OrderDetails)
                .ThenInclude(od => od.Product)
            .AsQueryable();

        // Search by order code or customer name
        if (!string.IsNullOrEmpty(q))
        {
            query = query.Where(o => o.OrderCode!.Contains(q) || o.Customer!.Name!.Contains(q));
        }

        var orders = await query
            .Select(o => new OrderResponseDto
            {
                Id = o.Id,
                OrderCode = o.OrderCode,
                CustomerId = o.CustomerId,
                CustomerName = o.Customer!.Name,
                CustomerEmail = o.Customer.Email,
                Status = o.Status,
                InvoiceFilePath = o.InvoiceFileUrl,
                OrderDetails = o.OrderDetails.Select(od => new OrderDetailDto
                {
                    Id = od.Id,
                    ProductId = od.ProductId,
                    ProductName = od.Product!.Name
                }).ToList()
            })
            .ToListAsync();

        return Ok(orders);
    }

    // GET: api/Orders/5
    [HttpGet("{id}")]
    public async Task<ActionResult<OrderResponseDto>> GetOrder(int id)
    {
        var order = await _context.Order
            .Include(o => o.Customer)
            .Include(o => o.OrderDetails)
                .ThenInclude(od => od.Product)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null)
        {
            return NotFound();
        }

        var orderDto = new OrderResponseDto
        {
            Id = order.Id,
            OrderCode = order.OrderCode,
            CustomerId = order.CustomerId,
            CustomerName = order.Customer!.Name,
            CustomerEmail = order.Customer.Email,
            Status = order.Status,
            InvoiceFilePath = order.InvoiceFileUrl,
            OrderDetails = order.OrderDetails.Select(od => new OrderDetailDto
            {
                Id = od.Id,
                ProductId = od.ProductId,
                ProductName = od.Product!.Name
            }).ToList()
        };

        return Ok(orderDto);
    }

    // POST: api/Orders
    [HttpPost]
    public async Task<ActionResult<OrderResponseDto>> PostOrder([FromForm] OrderCreateDto orderDto)
    {
        // Validate customer exists
        var customer = await _context.Customer.FindAsync(orderDto.CustomerId);
        if (customer == null)
        {
            return BadRequest("Customer not found");
        }

        // Validate products exist
        if (orderDto.ProductIds == null || !orderDto.ProductIds.Any())
        {
            return BadRequest("At least one product must be specified");
        }

        var products = await _context.Product
            .Where(p => orderDto.ProductIds.Contains(p.Id))
            .ToListAsync();

        if (products.Count != orderDto.ProductIds.Count)
        {
            return BadRequest("One or more products not found");
        }

        // Handle invoice file upload
        string? invoiceFileUrl = orderDto.InvoiceFile != null
            ? await _fileService.UploadFileAsync(orderDto.InvoiceFile, "invoices")
            : null;

        // Create order
        var order = new Order
        {
            OrderCode = orderDto.OrderCode ?? $"ORD-{DateTime.Now:yyyyMMddHHmmss}",
            CustomerId = orderDto.CustomerId,
            Status = "Pending",
            InvoiceFileUrl = invoiceFileUrl
        };

        // Create order details
        foreach (var productId in orderDto.ProductIds)
        {
            order.OrderDetails.Add(new OrderDetails
            {
                ProductId = productId
            });
        }

        _context.Order.Add(order);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetOrder), new { id = order.Id }, new { Id = order.Id, OrderCode = order.OrderCode });
    }

    // PUT: api/Orders/5
    [HttpPut("{id}")]
    public async Task<IActionResult> PutOrder(int id, [FromForm] OrderUpdateDto orderDto)
    {
        var order = await _context.Order
            .Include(o => o.OrderDetails)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null)
        {
            return NotFound();
        }

        // Validate customer exists
        var customer = await _context.Customer.FindAsync(orderDto.CustomerId);
        if (customer == null)
        {
            return BadRequest("Customer not found");
        }

        // Handle invoice file upload
        if (orderDto.InvoiceFile != null)
        {
            // Delete old invoice file if exists
            if (!string.IsNullOrEmpty(order.InvoiceFileUrl))
            {
                var oldFileName = Path.GetFileName(order.InvoiceFileUrl);
                await _fileService.DeleteFileAsync(oldFileName, "invoices");
            }
            order.InvoiceFileUrl = await _fileService.UploadFileAsync(orderDto.InvoiceFile, "invoices");
        }

        // Update order properties
        order.OrderCode = orderDto.OrderCode ?? order.OrderCode;
        order.CustomerId = orderDto.CustomerId;
        order.Status = orderDto.Status ?? order.Status;

        // Update order details
        if (orderDto.ProductIds != null && orderDto.ProductIds.Any())
        {
            // Validate products exist
            var products = await _context.Product
                .Where(p => orderDto.ProductIds.Contains(p.Id))
                .ToListAsync();

            if (products.Count != orderDto.ProductIds.Count)
            {
                return BadRequest("One or more products not found");
            }

            // Remove existing order details
            _context.OrderDetails.RemoveRange(order.OrderDetails);

            // Add new order details
            foreach (var productId in orderDto.ProductIds)
            {
                order.OrderDetails.Add(new OrderDetails
                {
                    OrderId = order.Id,
                    ProductId = productId
                });
            }
        }

        await _context.SaveChangesAsync();

        return NoContent();
    }

    // DELETE: api/Orders/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteOrder(int id)
    {
        var order = await _context.Order.Include(o => o.OrderDetails).FirstOrDefaultAsync(o => o.Id == id);
        if (order == null) return NotFound();

        // Delete invoice file if exists
        if (!string.IsNullOrEmpty(order.InvoiceFileUrl))
        {
            var fileName = Path.GetFileName(order.InvoiceFileUrl);
            await _fileService.DeleteFileAsync(fileName, "invoices");
        }

        _context.OrderDetails.RemoveRange(order.OrderDetails);
        _context.Order.Remove(order);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    // GET: api/Orders/5/invoice
    [HttpGet("{id}/invoice")]
    public async Task<IActionResult> DownloadInvoice(int id)
    {
        var order = await _context.Order.FindAsync(id);
        if (order == null || string.IsNullOrEmpty(order.InvoiceFileUrl))
            return NotFound();

        var fileName = Path.GetFileName(order.InvoiceFileUrl);
        var fileBytes = await _fileService.DownloadFileAsync(fileName, "invoices");
        var contentType = _fileService.GetContentType(fileName);

        return File(fileBytes, contentType, fileName);
    }
}