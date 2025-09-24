using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using capy_api.Data;
using capy_api.Models;
using Microsoft.AspNetCore.Authorization;

namespace capy_api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class CustomersController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public CustomersController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/Customers
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Customer>>> GetCustomer(string? q)
        {
            if (!string.IsNullOrEmpty(q))
            {
                return await _context.Customer
                    .Where(c => c.Name != null && c.Name.ToLower().Contains(q.ToLower()))
                    .ToListAsync();
            }
            return await _context.Customer.ToListAsync();
        }

        // GET: api/Customers/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Customer>> GetCustomer(int id)
        {
            var customer = await _context.Customer.FindAsync(id);

            if (customer == null)
            {
                return NotFound();
            }

            return customer;
        }

        // PUT: api/Customers/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        public async Task<IActionResult> PutCustomer(int id, Customer customer)
        {

            var foundCustomer = await _context.Customer.FindAsync(id);
            if (foundCustomer == null)
            {
                return NotFound();
            }

            foundCustomer.Name = customer.Name;
            foundCustomer.Email = customer.Email;
            foundCustomer.Phone = customer.Phone;
            foundCustomer.Address = customer.Address;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // POST: api/Customers
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        public async Task<ActionResult<Customer>> PostCustomer(Customer customer)
        {
            _context.Customer.Add(customer);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetCustomer", new { id = customer.Id }, customer);
        }

        // DELETE: api/Customers/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCustomer(int id)
        {
            var customer = await _context.Customer.FindAsync(id);
            if (customer == null)
            {
                return NotFound();
            }

            _context.Customer.Remove(customer);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
