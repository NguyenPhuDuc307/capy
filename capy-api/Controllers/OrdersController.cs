using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using capy_api.Data;
using capy_api.Models;
using capy_api.Dtos;
using capy_api.Services;

namespace capy_api.Controllers;

[Route("api/[controller]")]
[ApiController]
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
    public async Task<ActionResult<IEnumerable<Order>>> GetOrders()
    {
        return await _context.Order
            .Include(o => o.Customer)
            .ToListAsync();
    }

    // GET: api/Orders/5
    [HttpGet("{id}")]
    public async Task<ActionResult<Order>> GetOrder(int id)
    {
        var order = await _context.Order
            .Include(o => o.Customer)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null)
        {
            return NotFound();
        }

        return order;
    }

    // PUT: api/Orders/5
    [HttpPut("{id}")]
    public async Task<IActionResult> PutOrder(int id, Order order)
    {
        var foundOrder = await _context.Order.FindAsync(id);
        if (foundOrder == null)
        {
            return NotFound();
        }

        foundOrder.OrderCode = order.OrderCode;
        foundOrder.CustomerId = order.CustomerId;
        foundOrder.InvoiceFileUrl = order.InvoiceFileUrl;
        foundOrder.Status = order.Status;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    // POST: api/Orders
    [HttpPost]
    public async Task<ActionResult<Order>> PostOrder(Order order)
    {
        _context.Order.Add(order);
        await _context.SaveChangesAsync();

        return CreatedAtAction("GetOrder", new { id = order.Id }, order);
    }

    // DELETE: api/Orders/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteOrder(int id)
    {
        var order = await _context.Order.FindAsync(id);
        if (order == null)
        {
            return NotFound();
        }

        _context.Order.Remove(order);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
