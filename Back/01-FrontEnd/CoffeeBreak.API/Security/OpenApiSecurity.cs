using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace CoffeeBreak.API.Security;

/// <summary>Descreve o cookie de sessão no documento OpenAPI, para a documentação saber quais endpoints o exigem.</summary>
public static class OpenApiSecurity
{
    public const string Scheme = "Session";

    /// <summary>No Swagger UI, busca o token CSRF e o envia nas chamadas que alteram estado.</summary>
    public const string SwaggerCsrfInterceptor =
        "(request) => { if (['POST','PUT','PATCH','DELETE'].includes((request.method || '').toUpperCase())) { " +
        "var xhr = new XMLHttpRequest(); xhr.open('GET', '" + CsrfMiddleware.TokenPath + "', false); xhr.send(); " +
        "request.headers['" + CsrfMiddleware.HeaderName + "'] = JSON.parse(xhr.responseText).csrfToken; } return request; }";

    public static OpenApiOptions AddSessionSecurity(this OpenApiOptions options)
    {
        options.AddDocumentTransformer((document, _, _) =>
        {
            document.Components ??= new OpenApiComponents();
            document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
            document.Components.SecuritySchemes[Scheme] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.ApiKey,
                In = ParameterLocation.Cookie,
                Name = SessionCookie.Name,
                Description = "Cookie gravado por POST /api/auth/login. Alterações exigem também o cabeçalho X-CSRF-Token."
            };
            return Task.CompletedTask;
        });

        return options.AddOperationTransformer((operation, context, _) =>
        {
            if (!context.Description.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any())
                operation.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(Scheme, context.Document)] = [] }];
            return Task.CompletedTask;
        });
    }
}
