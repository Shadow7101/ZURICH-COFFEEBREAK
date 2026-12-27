namespace CoffeeBreak.Domain.Model.DTO.Location;

public record CountryItem(int Id, string Name, string Code);

public record StateItem(int Id, string Name, string Code, int CountryId);
