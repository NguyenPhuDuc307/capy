using capy_api.Controllers;
using capy_api.Data;
using capy_api.Dtos;
using capy_api.Models;
using capy_api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using System.Text;
using Xunit;

namespace capy_api.Tests.Controllers;

public class OrdersControllerTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly Mock<IFileService> _mockFileService;
    private readonly OrdersController _controller;

    public OrdersControllerTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _mockFileService = new Mock<IFileService>();
        _controller = new OrdersController(_context, _mockFileService.Object);

        SeedDatabase();
    }

    private void SeedDatabase()
    {
        var customer = new Customer
        {
            Id = 1,
            Name = "Test Customer",
            Email = "test@example.com",
            Phone = "123456789",
            Address = "Test Address"
        };

        var product1 = new Product
        {
            Id = 1,
            Name = "Product 1",
            Description = "Description 1",
            Price = 100
        };

        var product2 = new Product
        {
            Id = 2,
            Name = "Product 2",
            Description = "Description 2",
            Price = 200
        };

        _context.Customer.Add(customer);
        _context.Product.AddRange(product1, product2);
        _context.SaveChanges();
    }

    [Fact]
    public async Task GetOrders_ReturnsAllOrders()
    {
        // Arrange
        var order = new Order
        {
            Id = 1,
            OrderCode = "ORD-001",
            CustomerId = 1,
            Status = "Pending",
            OrderDetails = new List<OrderDetails>
            {
                new OrderDetails { ProductId = 1 }
            }
        };
        _context.Order.Add(order);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.GetOrders(null);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var orders = Assert.IsAssignableFrom<IEnumerable<OrderResponseDto>>(okResult.Value);
        Assert.Single(orders);
    }

    [Fact]
    public async Task GetOrders_WithSearchQuery_ReturnsFilteredOrders()
    {
        // Arrange
        var order1 = new Order
        {
            Id = 2,
            OrderCode = "ABC-001",
            CustomerId = 1,
            Status = "Pending"
        };
        var order2 = new Order
        {
            Id = 3,
            OrderCode = "XYZ-001",
            CustomerId = 1,
            Status = "Pending"
        };
        _context.Order.AddRange(order1, order2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.GetOrders("ABC");

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var orders = Assert.IsAssignableFrom<IEnumerable<OrderResponseDto>>(okResult.Value);
        Assert.Single(orders);
        Assert.Equal("ABC-001", orders.First().OrderCode);
    }

    [Fact]
    public async Task GetOrder_ExistingId_ReturnsOrder()
    {
        // Arrange
        var order = new Order
        {
            Id = 4,
            OrderCode = "ORD-004",
            CustomerId = 1,
            Status = "Pending",
            OrderDetails = new List<OrderDetails>
            {
                new OrderDetails { ProductId = 1 }
            }
        };
        _context.Order.Add(order);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.GetOrder(4);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var orderDto = Assert.IsType<OrderResponseDto>(okResult.Value);
        Assert.Equal("ORD-004", orderDto.OrderCode);
    }

    [Fact]
    public async Task GetOrder_NonExistingId_ReturnsNotFound()
    {
        // Act
        var result = await _controller.GetOrder(999);

        // Assert
        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task PostOrder_ValidData_CreatesOrder()
    {
        // Arrange
        var orderDto = new OrderCreateDto
        {
            OrderCode = "TEST-001",
            CustomerId = 1,
            ProductIds = new List<int> { 1, 2 }
        };
        _mockFileService.Setup(x => x.UploadFileAsync(It.IsAny<IFormFile>(), "invoices"))
                       .ReturnsAsync("uploaded-file.pdf");

        // Act
        var result = await _controller.PostOrder(orderDto);

        // Assert
        var createdResult = Assert.IsType<CreatedAtActionResult>(result.Result);
        var response = createdResult.Value;
        Assert.NotNull(response);

        var orderInDb = await _context.Order.Include(o => o.OrderDetails)
                                           .FirstOrDefaultAsync(o => o.OrderCode == "TEST-001");
        Assert.NotNull(orderInDb);
        Assert.Equal(2, orderInDb.OrderDetails.Count);
    }

    [Fact]
    public async Task PostOrder_InvalidCustomer_ReturnsBadRequest()
    {
        // Arrange
        var orderDto = new OrderCreateDto
        {
            OrderCode = "TEST-002",
            CustomerId = 999, // Non-existent customer
            ProductIds = new List<int> { 1 }
        };

        // Act
        var result = await _controller.PostOrder(orderDto);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal("Customer not found", badRequestResult.Value);
    }

    [Fact]
    public async Task PostOrder_NoProducts_ReturnsBadRequest()
    {
        // Arrange
        var orderDto = new OrderCreateDto
        {
            OrderCode = "TEST-003",
            CustomerId = 1,
            ProductIds = new List<int>() // Empty product list
        };

        // Act
        var result = await _controller.PostOrder(orderDto);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal("At least one product must be specified", badRequestResult.Value);
    }

    [Fact]
    public async Task PostOrder_InvalidProducts_ReturnsBadRequest()
    {
        // Arrange
        var orderDto = new OrderCreateDto
        {
            OrderCode = "TEST-004",
            CustomerId = 1,
            ProductIds = new List<int> { 1, 999 } // One invalid product
        };

        // Act
        var result = await _controller.PostOrder(orderDto);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal("One or more products not found", badRequestResult.Value);
    }

    [Fact]
    public async Task PostOrder_WithInvoiceFile_UploadsFile()
    {
        // Arrange
        var mockFile = CreateMockFile("invoice.pdf", "test content");
        var orderDto = new OrderCreateDto
        {
            CustomerId = 1,
            ProductIds = new List<int> { 1 },
            InvoiceFile = mockFile
        };
        _mockFileService.Setup(x => x.UploadFileAsync(mockFile, "invoices"))
                       .ReturnsAsync("uploaded-invoice.pdf");

        // Act
        var result = await _controller.PostOrder(orderDto);

        // Assert
        Assert.IsType<CreatedAtActionResult>(result.Result);
        _mockFileService.Verify(x => x.UploadFileAsync(mockFile, "invoices"), Times.Once);
    }

    [Fact]
    public async Task PutOrder_ValidData_UpdatesOrder()
    {
        // Arrange
        var order = new Order
        {
            Id = 5,
            OrderCode = "ORD-005",
            CustomerId = 1,
            Status = "Pending",
            OrderDetails = new List<OrderDetails>
            {
                new OrderDetails { ProductId = 1 }
            }
        };
        _context.Order.Add(order);
        await _context.SaveChangesAsync();

        var updateDto = new OrderUpdateDto
        {
            OrderCode = "ORD-005-UPDATED",
            CustomerId = 1,
            Status = "Completed",
            ProductIds = new List<int> { 2 }
        };

        // Act
        var result = await _controller.PutOrder(5, updateDto);

        // Assert
        Assert.IsType<NoContentResult>(result);

        var updatedOrder = await _context.Order.Include(o => o.OrderDetails)
                                              .FirstOrDefaultAsync(o => o.Id == 5);
        Assert.Equal("ORD-005-UPDATED", updatedOrder!.OrderCode);
        Assert.Equal("Completed", updatedOrder.Status);
        Assert.Single(updatedOrder.OrderDetails);
        Assert.Equal(2, updatedOrder.OrderDetails.First().ProductId);
    }

    [Fact]
    public async Task PutOrder_NonExistingOrder_ReturnsNotFound()
    {
        // Arrange
        var updateDto = new OrderUpdateDto
        {
            CustomerId = 1,
            Status = "Completed"
        };

        // Act
        var result = await _controller.PutOrder(999, updateDto);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task PutOrder_InvalidCustomer_ReturnsBadRequest()
    {
        // Arrange
        var order = new Order
        {
            Id = 6,
            OrderCode = "ORD-006",
            CustomerId = 1,
            Status = "Pending"
        };
        _context.Order.Add(order);
        await _context.SaveChangesAsync();

        var updateDto = new OrderUpdateDto
        {
            CustomerId = 999, // Non-existent customer
            Status = "Completed"
        };

        // Act
        var result = await _controller.PutOrder(6, updateDto);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("Customer not found", badRequestResult.Value);
    }

    [Fact]
    public async Task PutOrder_WithNewInvoiceFile_UpdatesFile()
    {
        // Arrange
        var order = new Order
        {
            Id = 7,
            OrderCode = "ORD-007",
            CustomerId = 1,
            Status = "Pending",
            InvoiceFileUrl = "old-invoice.pdf"
        };
        _context.Order.Add(order);
        await _context.SaveChangesAsync();

        var mockFile = CreateMockFile("new-invoice.pdf", "new content");
        var updateDto = new OrderUpdateDto
        {
            CustomerId = 1,
            InvoiceFile = mockFile
        };

        _mockFileService.Setup(x => x.DeleteFileAsync("old-invoice.pdf", "invoices"))
                       .ReturnsAsync(true);
        _mockFileService.Setup(x => x.UploadFileAsync(mockFile, "invoices"))
                       .ReturnsAsync("new-invoice.pdf");

        // Act
        var result = await _controller.PutOrder(7, updateDto);

        // Assert
        Assert.IsType<NoContentResult>(result);
        _mockFileService.Verify(x => x.DeleteFileAsync("old-invoice.pdf", "invoices"), Times.Once);
        _mockFileService.Verify(x => x.UploadFileAsync(mockFile, "invoices"), Times.Once);
    }

    [Fact]
    public async Task DeleteOrder_ExistingOrder_DeletesOrder()
    {
        // Arrange
        var order = new Order
        {
            Id = 8,
            OrderCode = "ORD-008",
            CustomerId = 1,
            Status = "Pending",
            InvoiceFileUrl = "invoice-to-delete.pdf",
            OrderDetails = new List<OrderDetails>
            {
                new OrderDetails { ProductId = 1 }
            }
        };
        _context.Order.Add(order);
        await _context.SaveChangesAsync();

        _mockFileService.Setup(x => x.DeleteFileAsync("invoice-to-delete.pdf", "invoices"))
                       .ReturnsAsync(true);

        // Act
        var result = await _controller.DeleteOrder(8);

        // Assert
        Assert.IsType<NoContentResult>(result);
        
        var deletedOrder = await _context.Order.FindAsync(8);
        Assert.Null(deletedOrder);
        
        _mockFileService.Verify(x => x.DeleteFileAsync("invoice-to-delete.pdf", "invoices"), Times.Once);
    }

    [Fact]
    public async Task DeleteOrder_NonExistingOrder_ReturnsNotFound()
    {
        // Act
        var result = await _controller.DeleteOrder(999);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task DownloadInvoice_ExistingOrderWithInvoice_ReturnsFile()
    {
        // Arrange
        var order = new Order
        {
            Id = 9,
            OrderCode = "ORD-009",
            CustomerId = 1,
            Status = "Pending",
            InvoiceFileUrl = "download-test.pdf"
        };
        _context.Order.Add(order);
        await _context.SaveChangesAsync();

        var fileContent = Encoding.UTF8.GetBytes("PDF content");
        _mockFileService.Setup(x => x.DownloadFileAsync("download-test.pdf", "invoices"))
                       .ReturnsAsync(fileContent);
        _mockFileService.Setup(x => x.GetContentType("download-test.pdf"))
                       .Returns("application/pdf");

        // Act
        var result = await _controller.DownloadInvoice(9);

        // Assert
        var fileResult = Assert.IsType<FileContentResult>(result);
        Assert.Equal("application/pdf", fileResult.ContentType);
        Assert.Equal("download-test.pdf", fileResult.FileDownloadName);
        Assert.Equal(fileContent, fileResult.FileContents);
    }

    [Fact]
    public async Task DownloadInvoice_NonExistingOrder_ReturnsNotFound()
    {
        // Act
        var result = await _controller.DownloadInvoice(999);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task DownloadInvoice_OrderWithoutInvoice_ReturnsNotFound()
    {
        // Arrange
        var order = new Order
        {
            Id = 10,
            OrderCode = "ORD-010",
            CustomerId = 1,
            Status = "Pending",
            InvoiceFileUrl = null // No invoice file
        };
        _context.Order.Add(order);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.DownloadInvoice(10);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task PostOrder_WithoutOrderCode_GeneratesOrderCode()
    {
        // Arrange
        var orderDto = new OrderCreateDto
        {
            OrderCode = null, // No order code provided
            CustomerId = 1,
            ProductIds = new List<int> { 1 }
        };

        // Act
        var result = await _controller.PostOrder(orderDto);

        // Assert
        var createdResult = Assert.IsType<CreatedAtActionResult>(result.Result);
        var response = createdResult.Value;
        Assert.NotNull(response);

        var orderInDb = await _context.Order.OrderBy(o => o.Id).LastAsync();
        Assert.NotNull(orderInDb.OrderCode);
        Assert.StartsWith("ORD-", orderInDb.OrderCode);
    }

    private static IFormFile CreateMockFile(string fileName, string content)
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        var stream = new MemoryStream(bytes);

        var mockFile = new Mock<IFormFile>();
        mockFile.Setup(f => f.FileName).Returns(fileName);
        mockFile.Setup(f => f.Length).Returns(bytes.Length);
        mockFile.Setup(f => f.OpenReadStream()).Returns(stream);
        mockFile.Setup(f => f.CopyToAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
               .Returns((Stream target, CancellationToken token) =>
               {
                   stream.Position = 0;
                   return stream.CopyToAsync(target, token);
               });

        return mockFile.Object;
    }

    public void Dispose()
    {
        _context.Dispose();
        GC.SuppressFinalize(this);
    }
}