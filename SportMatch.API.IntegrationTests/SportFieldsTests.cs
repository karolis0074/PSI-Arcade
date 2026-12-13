using System.Net;
using System.Net.Http.Json;
using SportMatch.API.Models;

namespace SportMatch.API.IntegrationTests;

// tests only read data, so one app is shared by the whole class
public class SportFieldsTests : IClassFixture<SportMatchFactory>
{
    private readonly HttpClient _client;

    public SportFieldsTests(SportMatchFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetAll_NoFilters_ReturnsSeededFields()
    {
        var fields = await _client.GetFromJsonAsync<List<SportField>>("/sportfields");

        Assert.NotEmpty(fields!);
    }

    [Fact]
    public async Task GetAll_LowercaseFilters_ReturnsOnlyMatchingFields()
    {
        var fields = await _client.GetFromJsonAsync<List<SportField>>("/sportfields?city=vilnius&gameType=football&fieldType=l");

        Assert.NotEmpty(fields!);
        Assert.All(fields!, field =>
        {
            Assert.Equal("Vilnius", field.City);
            Assert.Equal("Football", field.GameType);
            Assert.Equal("L", field.FieldType);
        });
    }

    [Fact]
    public async Task GetAll_UnknownCity_ReturnsEmptyList()
    {
        var fields = await _client.GetFromJsonAsync<List<SportField>>("/sportfields?city=Kaunas");

        Assert.Empty(fields!);
    }

    [Fact]
    public async Task GetById_ExistingId_ReturnsField()
    {
        var response = await _client.GetAsync("/sportfields/1");
        var field = await response.Content.ReadFromJsonAsync<SportField>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, field!.Id);
        Assert.Equal("Vilniaus Abraomo Kulviečio klasikinė gimnazija", field.Name);
    }

    [Fact]
    public async Task GetById_UnknownId_Returns404()
    {
        var response = await _client.GetAsync("/sportfields/99999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
