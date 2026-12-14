using Microsoft.AspNetCore.Mvc;
using SportMatch.API.Models;
using SportMatch.API.Repositories;

namespace SportMatch.API.Controllers;

[ApiController]
[Route("sportfields")]
public class SportFieldsController : ControllerBase
{
    private readonly IRepository<SportField> _sportFieldRepository;

    public SportFieldsController(IRepository<SportField> sportFieldRepository)
    {
        _sportFieldRepository = sportFieldRepository;
    }

    // GET /sportfields
    // GET /sportfields?city=Vilnius&gameType=Football
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? city = null,
        [FromQuery] string? gameType = null,
        [FromQuery] string? fieldType = null)
    {
        // an empty filter matches every field
        var fields = await _sportFieldRepository.FindAsync(field =>
            (string.IsNullOrEmpty(city) || field.City.ToLower() == city.ToLower())
            && (string.IsNullOrEmpty(gameType) || field.GameType.ToLower() == gameType.ToLower())
            && (string.IsNullOrEmpty(fieldType) || field.FieldType.ToLower() == fieldType.ToLower()));

        return Ok(fields);
    }

    // GET /sportfields/1
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var field = await _sportFieldRepository.GetByIdAsync(id);

        if (field is null)
            return NotFound();

        return Ok(field);
    }
}