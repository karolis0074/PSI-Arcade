using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SportMatch.API.Exceptions;
using SportMatch.API.Models;

namespace SportMatch.API.Data;

public static class SportFieldSeeder
{
    public static async Task SeedIfEmptyAsync(AppDbContext dbContext)
    {
        if (await dbContext.SportFields.AnyAsync())
            return;

        try
        {
            await using var stream = File.OpenRead("Data/sportfields.json");

            var fields = await JsonSerializer.DeserializeAsync<List<SportField>>(
                stream,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (fields is null || fields.Count == 0)
                throw new SportFieldDataException("sportfields.json contains no sport fields.");

            dbContext.SportFields.AddRange(fields);
            await dbContext.SaveChangesAsync();
        }
        catch (FileNotFoundException ex)
        {
            throw new SportFieldDataException("sportfields.json was not found.", ex);
        }
        catch (JsonException ex)
        {
            throw new SportFieldDataException("sportfields.json is not valid JSON.", ex);
        }
    }
}
