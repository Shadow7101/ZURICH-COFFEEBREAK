namespace CoffeeBreak.Domain.Model.DTO.Location;

public record CountryItem(int Id, string Name, string Code, bool IsActive);

public record StateItem(int Id, string Name, string Code, int CountryId, bool IsActive);
