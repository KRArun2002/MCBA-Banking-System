using Assignment_2.AdminAPI.Controllers;
using Assignment_2.AdminAPI.DTOs;
using Assignment_2.AdminAPI.Repositories;
using Assignment_2.Models;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace Assignment_2.AdminAPI.Tests;

public class PayeesControllerTests
{
    private readonly Mock<IPayeeRepository> _mockRepository;
    private readonly PayeesController _controller;

    public PayeesControllerTests()
    {
        _mockRepository = new Mock<IPayeeRepository>();
        _controller = new PayeesController(_mockRepository.Object);
    }

    [Fact]
    public async Task GetPayees_WithNoPostcode_ReturnsAllPayees()
    {
        // Arrange
        var payees = new List<Payee>
        {
            CreatePayee(1, "Payee 1", "3000"),
            CreatePayee(2, "Payee 2", "3001")
        };
        _mockRepository.Setup(r => r.GetAllAsync()).ReturnsAsync(payees);

        // Act
        var result = await _controller.GetPayees();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var returnedPayees = Assert.IsAssignableFrom<IEnumerable<PayeeDto>>(okResult.Value);
        Assert.Equal(2, returnedPayees.Count());
    }

    [Theory]
    [InlineData("3000")]
    [InlineData("2000")]
    public async Task GetPayees_WithPostcode_ReturnsFilteredPayees(string postcode)
    {
        // Arrange
        var payees = new List<Payee> { CreatePayee(1, "Payee 1", postcode) };
        _mockRepository.Setup(r => r.GetByPostcodeAsync(postcode)).ReturnsAsync(payees);

        // Act
        var result = await _controller.GetPayees(postcode);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var returnedPayees = Assert.IsAssignableFrom<IEnumerable<PayeeDto>>(okResult.Value);
        Assert.Single(returnedPayees);
        Assert.Equal(postcode, returnedPayees.First().Postcode);
    }

    [Fact]
    public async Task GetPayee_WithExistingId_ReturnsPayeeDto()
    {
        // Arrange
        var payee = CreatePayee(1, "Test Payee", "3000");
        _mockRepository.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(payee);

        // Act
        var result = await _controller.GetPayee(1);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var returnedPayee = Assert.IsType<PayeeDto>(okResult.Value);
        Assert.Equal(1, returnedPayee.PayeeID);
        Assert.Equal("Test Payee", returnedPayee.Name);
    }

    [Theory]
    [InlineData(999)]
    [InlineData(-1)]
    public async Task GetPayee_WithInvalidId_ReturnsNotFound(int payeeId)
    {
        // Arrange
        _mockRepository.Setup(r => r.GetByIdAsync(payeeId)).ReturnsAsync((Payee)null);

        // Act
        var result = await _controller.GetPayee(payeeId);

        // Assert
        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task UpdatePayee_WithValidData_ReturnsNoContent()
    {
        // Arrange
        var existingPayee = CreatePayee(1, "Old Name", "3000");
        var updatedDto = new PayeeDto
        {
            PayeeID = 1,
            Name = "New Name",
            Address = "New Address",
            City = "New City",
            State = "VIC",
            Postcode = "3001",
            Phone = "0400000000"
        };
        _mockRepository.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(existingPayee);
        _mockRepository.Setup(r => r.UpdateAsync(It.IsAny<Payee>())).ReturnsAsync(existingPayee);

        // Act
        var result = await _controller.UpdatePayee(1, updatedDto);

        // Assert
        Assert.IsType<NoContentResult>(result);
        Assert.Equal("New Name", existingPayee.Name);
        _mockRepository.Verify(r => r.UpdateAsync(It.IsAny<Payee>()), Times.Once);
    }

    [Fact]
    public async Task UpdatePayee_WithMismatchedId_ReturnsBadRequest()
    {
        // Arrange
        var payeeDto = new PayeeDto { PayeeID = 2, Name = "Test" };

        // Act
        var result = await _controller.UpdatePayee(1, payeeDto);

        // Assert
        Assert.IsType<BadRequestResult>(result);
        _mockRepository.Verify(r => r.UpdateAsync(It.IsAny<Payee>()), Times.Never);
    }

    [Fact]
    public async Task UpdatePayee_WithNonExistentPayee_ReturnsNotFound()
    {
        // Arrange
        var payeeDto = new PayeeDto
        {
            PayeeID = 999,
            Name = "Test",
            Address = "Test",
            City = "Test",
            State = "VIC",
            Postcode = "3000",
            Phone = "0400000000"
        };
        _mockRepository.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((Payee)null);

        // Act
        var result = await _controller.UpdatePayee(999, payeeDto);

        // Assert
        Assert.IsType<NotFoundResult>(result);
        _mockRepository.Verify(r => r.UpdateAsync(It.IsAny<Payee>()), Times.Never);
    }

    private Payee CreatePayee(int id, string name, string postcode)
    {
        return new Payee
        {
            PayeeID = id,
            Name = name,
            Address = $"{id} Test Street",
            City = "Melbourne",
            State = "VIC",
            Postcode = postcode,
            Phone = "0400000000"
        };
    }
}