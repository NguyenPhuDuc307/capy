using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using capy_api.Data;
using capy_api.Models;
using System.Text;

namespace capy_api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ProductsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/Products
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Product>>> GetProduct(string? q)
        {
            if (!string.IsNullOrEmpty(q))
            {
                return await _context.Product
                    .Where(c => c.Name != null && c.Name.ToLower().Contains(q.ToLower()))
                    .ToListAsync();
            }
            return await _context.Product.ToListAsync();
        }

        // GET: api/Products/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Product>> GetProduct(int id)
        {
            var product = await _context.Product.FindAsync(id);

            if (product == null)
            {
                return NotFound();
            }

            return product;
        }

        // PUT: api/Products/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        public async Task<IActionResult> PutProduct(int id, Product product)
        {
            var foundProduct = await _context.Product.FindAsync(id);
            if (foundProduct == null)
            {
                return NotFound();
            }

            foundProduct.Name = product.Name;
            foundProduct.Description = product.Description;
            foundProduct.Price = product.Price;
            foundProduct.Stock = product.Stock;
            foundProduct.Category = product.Category;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // POST: api/Products
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        public async Task<ActionResult<Product>> PostProduct(Product product)
        {
            _context.Product.Add(product);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetProduct", new { id = product.Id }, product);
        }

        // DELETE: api/Products/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            var product = await _context.Product.FindAsync(id);
            if (product == null)
            {
                return NotFound();
            }

            _context.Product.Remove(product);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        // POST: api/Products/import
        [HttpPost("import")]
        public async Task<ActionResult<object>> ImportProducts(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest("File không được để trống");
            }

            try
            {
                using var reader = new StreamReader(file.OpenReadStream(), Encoding.UTF8);
                var products = new List<Product>();
                var successCount = 0;

                // Skip header line
                await reader.ReadLineAsync();

                while (!reader.EndOfStream)
                {
                    var line = await reader.ReadLineAsync();
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    var values = line.Split(',');
                    if (values.Length >= 5)
                    {
                        var product = new Product
                        {
                            Name = values[0].Trim().Trim('"'),
                            Description = values[1].Trim().Trim('"'),
                            Price = decimal.TryParse(values[2].Trim(), out var price) ? price : 0,
                            Stock = int.TryParse(values[3].Trim(), out var stock) ? stock : 0,
                            Category = values[4].Trim().Trim('"')
                        };

                        products.Add(product);
                        successCount++;
                    }
                }

                _context.Product.AddRange(products);
                await _context.SaveChangesAsync();

                return Ok(new { 
                    message = $"Import thành công {successCount} sản phẩm",
                    count = successCount 
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Lỗi import: {ex.Message}");
            }
        }
    }
}
