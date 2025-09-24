using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using capy_api.Controllers;
using capy_api.Data;
using capy_api.Models;
using System.Text;

namespace capy_api.Tests.Controllers
{
    public class ProductsControllerTests : IDisposable
    {
        private readonly ApplicationDbContext _context;
        private readonly ProductsController _controller;

        public ProductsControllerTests()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new ApplicationDbContext(options);
            _controller = new ProductsController(_context);

            // Seed test data
            _context.Product.AddRange(new List<Product>
            {
                new Product { Id = 1, Name = "Product 1", Price = 100, Stock = 10 },
                new Product { Id = 2, Name = "Test Product", Price = 200, Stock = 20 }
            });
            _context.SaveChanges();
        }

        [Fact]
        public async Task GetProduct_ReturnsCorrectResults()
        {
            // Test all products
            var allResult = await _controller.GetProduct(null);
            Assert.Equal(2, ((IEnumerable<Product>)allResult.Value!).Count());

            // Test filtered products  
            var filteredResult = await _controller.GetProduct("test");
            Assert.Single((IEnumerable<Product>)filteredResult.Value!);
        }

        [Fact]
        public async Task GetProductById_ReturnsCorrectResult()
        {
            // Valid ID
            var validResult = await _controller.GetProduct(1);
            Assert.Equal(1, ((Product)validResult.Value!).Id);

            // Invalid ID
            var invalidResult = await _controller.GetProduct(999);
            Assert.IsType<NotFoundResult>(invalidResult.Result);
        }

        [Fact]
        public async Task PostProduct_CreatesProduct()
        {
            var product = new Product { Name = "New Product", Price = 300, Stock = 30 };
            var result = await _controller.PostProduct(product);
            Assert.IsType<CreatedAtActionResult>(result.Result);
        }

        [Fact]
        public async Task PutProduct_UpdatesOrReturnsNotFound()
        {
            var updateProduct = new Product { Name = "Updated", Price = 500, Stock = 50 };

            // Valid update
            var validResult = await _controller.PutProduct(1, updateProduct);
            Assert.IsType<NoContentResult>(validResult);

            // Invalid ID
            var invalidResult = await _controller.PutProduct(999, updateProduct);
            Assert.IsType<NotFoundResult>(invalidResult);
        }

        [Fact]
        public async Task DeleteProduct_DeletesOrReturnsNotFound()
        {
            // Valid delete
            var validResult = await _controller.DeleteProduct(2);
            Assert.IsType<NoContentResult>(validResult);

            // Invalid ID
            var invalidResult = await _controller.DeleteProduct(999);
            Assert.IsType<NotFoundResult>(invalidResult);
        }

        [Fact]
        public async Task ImportProducts_HandlesAllScenarios()
        {
            // Null file
            var nullResult = await _controller.ImportProducts(null!);
            Assert.IsType<BadRequestObjectResult>(nullResult.Result);

            // Empty file
            var emptyFile = new FormFile(new MemoryStream(), 0, 0, "file", "empty.csv");
            var emptyResult = await _controller.ImportProducts(emptyFile);
            Assert.IsType<BadRequestObjectResult>(emptyResult.Result);

            // Valid CSV
            var csvContent = "Name,Description,Price,Stock,Category\n\"Test Import\",\"Desc\",100,10,\"Cat\"";
            var stream = new MemoryStream(Encoding.UTF8.GetBytes(csvContent));
            var validFile = new FormFile(stream, 0, stream.Length, "file", "test.csv");
            var validResult = await _controller.ImportProducts(validFile);
            var okResult = Assert.IsType<OkObjectResult>(validResult.Result);

            // Check count property
            var response = okResult.Value;
            var countProp = response!.GetType().GetProperty("count");
            Assert.Equal(1, countProp!.GetValue(response));

            // Invalid data (less than 5 columns)
            var invalidCsv = "Name,Description,Price\n\"Invalid\",\"Desc\",abc";
            var invalidStream = new MemoryStream(Encoding.UTF8.GetBytes(invalidCsv));
            var invalidFile = new FormFile(invalidStream, 0, invalidStream.Length, "file", "invalid.csv");
            var invalidResult = await _controller.ImportProducts(invalidFile);
            Assert.IsType<OkObjectResult>(invalidResult.Result);

            // CSV with exactly 5 columns but invalid numbers - to cover Product creation
            var fiveColumnCsv = "Name,Description,Price,Stock,Category\n\"Test Product\",\"Test Desc\",invalid_price,invalid_stock,\"Test Cat\"";
            var fiveColStream = new MemoryStream(Encoding.UTF8.GetBytes(fiveColumnCsv));
            var fiveColFile = new FormFile(fiveColStream, 0, fiveColStream.Length, "file", "fivecol.csv");
            var fiveColResult = await _controller.ImportProducts(fiveColFile);
            var fiveColOkResult = Assert.IsType<OkObjectResult>(fiveColResult.Result);
            var fiveColResponse = fiveColOkResult.Value;
            var fiveColCountProp = fiveColResponse!.GetType().GetProperty("count");
            Assert.Equal(1, fiveColCountProp!.GetValue(fiveColResponse));
            Assert.IsType<OkObjectResult>(invalidResult.Result);
        }

        public void Dispose() => _context.Dispose();
    }
}