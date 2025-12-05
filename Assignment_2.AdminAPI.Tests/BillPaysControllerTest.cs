using Assignment_2.AdminAPI.Controllers;
using Assignment_2.AdminAPI.DTOs;
using Assignment_2.AdminAPI.Repositories;
using Assignment_2.Models;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace Assignment_2.AdminAPI.Tests;

public class BillPaysControllerTests
{
    private readonly Mock<IBillPayRepository> _mockRepository;
    private readonly BillPaysController _controller;

    public BillPaysControllerTests()
    {
        _mockRepository = new Mock<IBillPayRepository>();
        _controller = new BillPaysController(_mockRepository.Object);
    }

    [Fact]
    public async Task GetBillPays_WithExistingBillPays_ReturnsOkResultWithBillPayDtos()
    {
        // Arrange
        var billPays = new List<BillPay>
        {
            new BillPay
            {
                BillPayID = 1,
                AccountNumber = 4100,
                PayeeID = 1,
                Amount = 100.50m,
                ScheduleTimeUtc = DateTime.UtcNow,
                Period = "M",
                IsBlocked = false,
                Payee = new Payee { PayeeID = 1, Name = "Test Payee 1" }
            },
            new BillPay
            {
                BillPayID = 2,
                AccountNumber = 4101,
                PayeeID = 2,
                Amount = 250.75m,
                ScheduleTimeUtc = DateTime.UtcNow.AddDays(1),
                Period = "S",
                IsBlocked = true,
                Payee = new Payee { PayeeID = 2, Name = "Test Payee 2" }
            }
        };
        _mockRepository.Setup(r => r.GetAllAsync()).ReturnsAsync(billPays);

        // Act
        var result = await _controller.GetBillPays();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var returnedBillPays = Assert.IsAssignableFrom<IEnumerable<BillPayDto>>(okResult.Value);
        Assert.Equal(2, returnedBillPays.Count());
    }

    [Fact]
    public async Task GetBillPays_WithNoBillPays_ReturnsOkResultWithEmptyList()
    {
        // Arrange
        _mockRepository.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<BillPay>());

        // Act
        var result = await _controller.GetBillPays();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var returnedBillPays = Assert.IsAssignableFrom<IEnumerable<BillPayDto>>(okResult.Value);
        Assert.Empty(returnedBillPays);
    }

    [Fact]
    public async Task GetBillPays_MapsPropertiesCorrectly()
    {
        // Arrange
        var scheduleTime = new DateTime(2025, 10, 15, 10, 30, 0, DateTimeKind.Utc);
        var billPays = new List<BillPay>
        {
            new BillPay
            {
                BillPayID = 5,
                AccountNumber = 4200,
                PayeeID = 10,
                Amount = 500.99m,
                ScheduleTimeUtc = scheduleTime,
                Period = "M",
                IsBlocked = true,
                Payee = new Payee { PayeeID = 10, Name = "Electric Company" }
            }
        };
        _mockRepository.Setup(r => r.GetAllAsync()).ReturnsAsync(billPays);

        // Act
        var result = await _controller.GetBillPays();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var returnedBillPays = Assert.IsAssignableFrom<IEnumerable<BillPayDto>>(okResult.Value);
        var billPayDto = returnedBillPays.First();

        Assert.Equal(5, billPayDto.BillPayID);
        Assert.Equal(4200, billPayDto.AccountNumber);
        Assert.Equal(10, billPayDto.PayeeID);
        Assert.Equal("Electric Company", billPayDto.PayeeName);
        Assert.Equal(500.99m, billPayDto.Amount);
        Assert.Equal(scheduleTime, billPayDto.ScheduleTimeUtc);
        Assert.Equal("M", billPayDto.Period);
        Assert.True(billPayDto.IsBlocked);
    }

    [Fact]
    public async Task BlockBillPay_WithExistingId_ReturnsNoContent()
    {
        // Arrange
        var billPay = new BillPay { BillPayID = 1, IsBlocked = true };
        _mockRepository.Setup(r => r.BlockAsync(1)).ReturnsAsync(billPay);

        // Act
        var result = await _controller.BlockBillPay(1);

        // Assert
        Assert.IsType<NoContentResult>(result);
        _mockRepository.Verify(r => r.BlockAsync(1), Times.Once);
    }

    [Theory]
    [InlineData(999)]
    [InlineData(-1)]
    public async Task BlockBillPay_WithInvalidId_ReturnsNotFound(int billPayId)
    {
        // Arrange
        _mockRepository.Setup(r => r.BlockAsync(billPayId)).ReturnsAsync((BillPay)null);

        // Act
        var result = await _controller.BlockBillPay(billPayId);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task UnblockBillPay_WithExistingId_ReturnsNoContent()
    {
        // Arrange
        var billPay = new BillPay { BillPayID = 1, IsBlocked = false };
        _mockRepository.Setup(r => r.UnblockAsync(1)).ReturnsAsync(billPay);

        // Act
        var result = await _controller.UnblockBillPay(1);

        // Assert
        Assert.IsType<NoContentResult>(result);
        _mockRepository.Verify(r => r.UnblockAsync(1), Times.Once);
    }

    [Theory]
    [InlineData(999)]
    [InlineData(0)]
    public async Task UnblockBillPay_WithInvalidId_ReturnsNotFound(int billPayId)
    {
        // Arrange
        _mockRepository.Setup(r => r.UnblockAsync(billPayId)).ReturnsAsync((BillPay)null);

        // Act
        var result = await _controller.UnblockBillPay(billPayId);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }
}