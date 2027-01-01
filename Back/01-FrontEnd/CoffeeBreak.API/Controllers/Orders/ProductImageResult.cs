using CoffeeBreak.Domain.Model.DTO.CoffeeBreak;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace CoffeeBreak.API.Controllers.Orders;

internal static class ProductImageResult
{
    /// <summary>
    /// O navegador guarda a imagem, mas pergunta a cada uso se ela mudou: a permissão é conferida sempre e os bytes
    /// só voltam quando mudam (304 caso contrário).
    /// </summary>
    public static FileContentResult Image(this ControllerBase controller, ProductImageContent image)
    {
        controller.Response.Headers.CacheControl = "private, no-cache";
        controller.Response.Headers.XContentTypeOptions = "nosniff";
        var updatedAt = new DateTimeOffset(DateTime.SpecifyKind(image.UpdatedAt, DateTimeKind.Utc));
        return controller.File(image.Content, image.ContentType, updatedAt,
            new EntityTagHeaderValue($"\"{image.UpdatedAt.Ticks}\""));
    }
}
