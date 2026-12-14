using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using SportMatch.API.Controllers;
using SportMatch.API.Models;
using SportMatch.API.Repositories;

namespace SportMatch.API.Tests.Unit.Controllers;

// unit tests: SportFieldsController gets a fake repository made by NSubstitute, so only the controller is tested
public class SportFieldsControllerTests
{
    private readonly IRepository<SportField> _repository = Substitute.For<IRepository<SportField>>();
    private readonly SportFieldsController _controller;

    // the fake repository filters this list
    private readonly List<SportField> _fields = new()
    {
        new() { Id = 1, City = "Vilnius", GameType = "Football", FieldType = "M" },
        new() { Id = 2, City = "Vilnius", GameType = "Basketball", FieldType = "M" },
        new() { Id = 3, City = "Kaunas", GameType = "Football", FieldType = "S" }
    };

    public SportFieldsControllerTests()
    {
        _repository.FindAsync(Arg.Any<Expression<Func<SportField, bool>>>())
            .Returns(call => _fields.AsQueryable().Where(call.Arg<Expression<Func<SportField, bool>>>()).ToList());
        _controller = new SportFieldsController(_repository);
    }

    private static List<int> Ids(IActionResult result)
    {
        var ok = Assert.IsType<OkObjectResult>(result);
        var fields = Assert.IsAssignableFrom<IEnumerable<SportField>>(ok.Value);
        return fields.Select(field => field.Id).ToList();
    }

    [Fact]
    public async Task GetAll_AllFilters_ReturnsMatchingFields()
    {
        // act
        var result = await _controller.GetAll("Vilnius", "Football", "M");

        // assert
        Assert.Equal(new List<int> { 1 }, Ids(result));
    }

    [Fact]
    public async Task GetAll_FiltersIgnoreCase()
    {
        // act
        var result = await _controller.GetAll("vilnius", "FOOTBALL");

        // assert
        Assert.Equal(new List<int> { 1 }, Ids(result));
    }

    [Fact]
    public async Task GetAll_OneFilter_IgnoresTheOthers()
    {
        // act
        var result = await _controller.GetAll(gameType: "Football");

        // assert
        Assert.Equal(new List<int> { 1, 3 }, Ids(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task GetAll_NoFilters_ReturnsAllFields(string? city)
    {
        // act
        var result = await _controller.GetAll(city);

        // assert
        Assert.Equal(new List<int> { 1, 2, 3 }, Ids(result));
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
