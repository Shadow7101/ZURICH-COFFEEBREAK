using CoffeeBreak.Domain.Model.Entities.Location;

namespace CoffeeBreak.Domain.Model.Seed;

public static class Locations
{
    public const int BrazilId = 76;

    public static Country[] Countries => [new Country { Id = BrazilId, Code = "BR", Name = "Brasil" }];

    public static State[] States =>
    [
        new State { Id = 11, CountryId = BrazilId, Code = "RO", Name = "Rondônia" },
        new State { Id = 12, CountryId = BrazilId, Code = "AC", Name = "Acre" },
        new State { Id = 13, CountryId = BrazilId, Code = "AM", Name = "Amazonas" },
        new State { Id = 14, CountryId = BrazilId, Code = "RR", Name = "Roraima" },
        new State { Id = 15, CountryId = BrazilId, Code = "PA", Name = "Pará" },
        new State { Id = 16, CountryId = BrazilId, Code = "AP", Name = "Amapá" },
        new State { Id = 17, CountryId = BrazilId, Code = "TO", Name = "Tocantins" },
        new State { Id = 21, CountryId = BrazilId, Code = "MA", Name = "Maranhão" },
        new State { Id = 22, CountryId = BrazilId, Code = "PI", Name = "Piauí" },
        new State { Id = 23, CountryId = BrazilId, Code = "CE", Name = "Ceará" },
        new State { Id = 24, CountryId = BrazilId, Code = "RN", Name = "Rio Grande do Norte" },
        new State { Id = 25, CountryId = BrazilId, Code = "PB", Name = "Paraíba" },
        new State { Id = 26, CountryId = BrazilId, Code = "PE", Name = "Pernambuco" },
        new State { Id = 27, CountryId = BrazilId, Code = "AL", Name = "Alagoas" },
        new State { Id = 28, CountryId = BrazilId, Code = "SE", Name = "Sergipe" },
        new State { Id = 29, CountryId = BrazilId, Code = "BA", Name = "Bahia" },
        new State { Id = 31, CountryId = BrazilId, Code = "MG", Name = "Minas Gerais" },
        new State { Id = 32, CountryId = BrazilId, Code = "ES", Name = "Espírito Santo" },
        new State { Id = 33, CountryId = BrazilId, Code = "RJ", Name = "Rio de Janeiro" },
        new State { Id = 35, CountryId = BrazilId, Code = "SP", Name = "São Paulo" },
        new State { Id = 41, CountryId = BrazilId, Code = "PR", Name = "Paraná" },
        new State { Id = 42, CountryId = BrazilId, Code = "SC", Name = "Santa Catarina" },
        new State { Id = 43, CountryId = BrazilId, Code = "RS", Name = "Rio Grande do Sul" },
        new State { Id = 50, CountryId = BrazilId, Code = "MS", Name = "Mato Grosso do Sul" },
        new State { Id = 51, CountryId = BrazilId, Code = "MT", Name = "Mato Grosso" },
        new State { Id = 52, CountryId = BrazilId, Code = "GO", Name = "Goiás" },
        new State { Id = 53, CountryId = BrazilId, Code = "DF", Name = "Distrito Federal" },
    ];
}
