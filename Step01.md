# Criando o projeto

### 1) Passos iniciais DOS
```shell
md Back
md Front
cd Back
md 01-FrontEnd
md 02-Application
md 03-Domain
md 04-Data
cd 01-FrontEnd
dotnet new webapi --use-controllers -o CoffeeBreak.API
cd .\CoffeeBreak.API\
dotnet add package Microsoft.AspNetCore.OpenApi
dotnet add package Swashbuckle.AspNetCore.SwaggerUI
```


2) Ajustes em `launchSettings.json` (\Back\01-FrontEnd\CoffeeBreak.API\Properties)
```json
{
  "$schema": "https://json.schemastore.org/launchsettings.json",
  "profiles": {
    "http": {
      "commandName": "Project",
      "dotnetRunMessages": true,
      "launchBrowser": true,
      "launchUrl": "swagger",
      "applicationUrl": "https://localhost:5001;http://localhost:5000",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    },
    "https": {
      "commandName": "Project",
      "dotnetRunMessages": true,
      "launchBrowser": true,
      "launchUrl": "swagger",
      "applicationUrl": "https://localhost:5001;http://localhost:5000",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    }
  }
}
```

3) Ajustes no Program.cs (\Back\01-FrontEnd\CoffeeBreak.API\Program.cs)
```csharp
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

// Configuração do OpenAPI
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    // Disponibiliza o documento OpenAPI
    app.MapOpenApi();

    // Habilita a interface do Swagger
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint(
            "/openapi/v1.json",
            "ProEvents API v1"
        );
    });
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
```
4) Criando certificado de ambiente de desenvolvimento
```shell
dotnet dev-certs https --trust
```

5) Rodando aplicacao.
```shell
dotnet run 
```
6) Criando as outras classes 
```shell
cd ..
cd ..
cd 02-Application
dotnet new classlib -n CoffeeBreak.Application
cd ..
cd 03-Domain
dotnet new classlib -n CoffeeBreak.Domain
cd ..
cd 04-Data
dotnet new classlib -n CoffeeBreak.Persistence
cd ..
dotnet new sln --name CoffeeBreak  
dotnet sln add .\01-FrontEnd\CoffeeBreak.API\CoffeeBreak.API.csproj
dotnet sln add .\02-Application\CoffeeBreak.Application\CoffeeBreak.Application.csproj
dotnet sln add .\03-Domain\CoffeeBreak.Domain\CoffeeBreak.Domain.csproj
dotnet sln add .\04-Data\CoffeeBreak.Persistence\CoffeeBreak.Persistence.csproj
dotnet build
```