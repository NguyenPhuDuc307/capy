using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using capy_api.Controllers;
using capy_api.Data;
using capy_api.Models;

namespace capy_api.Tests.Controllers
{
    public class CustomersControllerTests : IDisposable
    {
        private readonly ApplicationDbContext _context;
        private readonly CustomersController _controller;

        public CustomersControllerTests()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new ApplicationDbContext(options);
            _controller = new CustomersController(_context);

            // Seed test data
            SeedTestData();
        }

        private void SeedTestData()
        {
            var customers = new List<Customer>
            {
                new Customer { Id = 1, Name = "Customer 1", Email = "customer1@test.com", Phone = "123456789", Address = "Address 1", CreatedAt = DateTime.Now },
                new Customer { Id = 2, Name = "Customer 2", Email = "customer2@test.com", Phone = "987654321", Address = "Address 2", CreatedAt = DateTime.Now },
                new Customer { Id = 3, Name = "Test Customer", Email = "test@test.com", Phone = "555555555", Address = "Test Address", CreatedAt = DateTime.Now }
            };

            _context.Customer.AddRange(customers);
            _context.SaveChanges();
        }

        [Fact]
        public async Task GetCustomer_WithoutQuery_ReturnsAllCustomers()
        {
            // Act
            var result = await _controller.GetCustomer(null);

            // Assert
            var actionResult = Assert.IsType<ActionResult<IEnumerable<Customer>>>(result);
            var customers = Assert.IsAssignableFrom<IEnumerable<Customer>>(actionResult.Value);
            Assert.Equal(3, customers.Count());
        }

        [Fact]
        public async Task GetCustomer_WithQuery_ReturnsFilteredCustomers()
        {
            // Act
            var result = await _controller.GetCustomer("test");

            // Assert
            var actionResult = Assert.IsType<ActionResult<IEnumerable<Customer>>>(result);
            var customers = Assert.IsAssignableFrom<IEnumerable<Customer>>(actionResult.Value);
            Assert.Single(customers);
            Assert.Contains(customers, c => c.Name != null && c.Name.Contains("Test"));
        }

        [Fact]
        public async Task GetCustomer_WithEmptyQuery_ReturnsAllCustomers()
        {
            // Act
            var result = await _controller.GetCustomer("");

            // Assert
            var actionResult = Assert.IsType<ActionResult<IEnumerable<Customer>>>(result);
            var customers = Assert.IsAssignableFrom<IEnumerable<Customer>>(actionResult.Value);
            Assert.Equal(3, customers.Count());
        }

        [Fact]
        public async Task GetCustomer_WithId_ReturnsCustomer()
        {
            // Act
            var result = await _controller.GetCustomer(1);

            // Assert
            var actionResult = Assert.IsType<ActionResult<Customer>>(result);
            var customer = Assert.IsType<Customer>(actionResult.Value);
            Assert.Equal(1, customer.Id);
            Assert.Equal("Customer 1", customer.Name);
        }

        [Fact]
        public async Task GetCustomer_WithInvalidId_ReturnsNotFound()
        {
            // Act
            var result = await _controller.GetCustomer(999);

            // Assert
            var actionResult = Assert.IsType<ActionResult<Customer>>(result);
            Assert.IsType<NotFoundResult>(actionResult.Result);
        }

        [Fact]
        public async Task PostCustomer_ValidCustomer_ReturnsCreatedCustomer()
        {
            // Arrange
            var newCustomer = new Customer
            {
                Name = "New Customer",
                Email = "new@test.com",
                Phone = "111111111",
                Address = "New Address",
                CreatedAt = DateTime.Now
            };

            // Act
            var result = await _controller.PostCustomer(newCustomer);

            // Assert
            var actionResult = Assert.IsType<ActionResult<Customer>>(result);
            var createdResult = Assert.IsType<CreatedAtActionResult>(actionResult.Result);
            var customer = Assert.IsType<Customer>(createdResult.Value);
            Assert.Equal("New Customer", customer.Name);
        }

        [Fact]
        public async Task PutCustomer_ValidCustomer_ReturnsNoContent()
        {
            // Arrange
            var updateCustomer = new Customer
            {
                Name = "Updated Customer",
                Email = "updated@test.com",
                Phone = "222222222",
                Address = "Updated Address"
            };

            // Act
            var result = await _controller.PutCustomer(1, updateCustomer);

            // Assert
            Assert.IsType<NoContentResult>(result);

            var updatedCustomer = await _context.Customer.FindAsync(1);
            Assert.NotNull(updatedCustomer);
            Assert.Equal("Updated Customer", updatedCustomer.Name);
            Assert.Equal("updated@test.com", updatedCustomer.Email);
        }

        [Fact]
        public async Task PutCustomer_InvalidId_ReturnsNotFound()
        {
            // Arrange
            var updateCustomer = new Customer { Name = "Test" };

            // Act
            var result = await _controller.PutCustomer(999, updateCustomer);

            // Assert
            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task DeleteCustomer_ValidId_ReturnsNoContent()
        {
            // Act
            var result = await _controller.DeleteCustomer(1);

            // Assert
            Assert.IsType<NoContentResult>(result);

            var deletedCustomer = await _context.Customer.FindAsync(1);
            Assert.Null(deletedCustomer);
        }

        [Fact]
        public async Task DeleteCustomer_InvalidId_ReturnsNotFound()
        {
            // Act
            var result = await _controller.DeleteCustomer(999);

            // Assert
            Assert.IsType<NotFoundResult>(result);
        }

        public void Dispose()
        {
            _context.Dispose();
        }
    }
}