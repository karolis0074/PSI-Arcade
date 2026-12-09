using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using SportMatch.API.Controllers;
using SportMatch.API.Models;
using SportMatch.API.Repositories;

namespace SportMatch.API.Tests.Unit.Controllers;

// unit tests: SportFieldsController gets a fake repository made by NSubstitute, so only the controller is tested
public class SportFieldsControllerTests
{
    private readonly ISportFieldRepository _repository = Substitute.For<ISportFieldRepository>();
    private readonly SportFieldsController _controller;

    public SportFieldsControllerTests()
    {
        _controller = new SportFieldsController(_repository);
    }

    [Fact]
    public async Task GetAll_PassesFiltersToRepositoryAndReturnsResults()
    {
        // arrange
        IReadOnlyList<SportField> fields = new List<SportField> { new() { Id = 1, City = "Vilnius" } };
        _repository.SearchAsync("Vilnius", "Football", "M").Returns(fields);

        // act
        var result = await _controller.GetAll("Vilnius", "Football", "M");

        // assert
        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Same(fields, ok.Value);
    }

    [Fact]
    public async Task GetAll_NoFilters_SearchesWithNulls()
    {
        // arrange
        _repository.SearchAsync(null, null, null).Returns(new List<SportField>());

        // act
        var result = await _controller.GetAll();

        // assert
        Assert.IsType<OkObjectResult>(result);
        await _repository.Received(1).SearchAsync(null, null, null);
    }

    [Fact]
    public async Task GetById_ExistingField_ReturnsOkWithField()
    {
        // arrange
        var field = new SportField { Id = 3, Name = "Central" };
        _repository.GetByIdAsync(3).Returns(field);

        // act
        var result = await _controller.GetById(3);

        // assert
        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Same(field, ok.Value);
    }

    [Fact]
    public async Task GetById_UnknownField_ReturnsNotFound()
    {
        // arrange
        _repository.GetByIdAsync(99).Returns((SportField?)null);

        // act
        var result = await _controller.GetById(99);

        // assert
        Assert.IsType<NotFoundResult>(result);
    }
}
