using System.Net;
using System.Net.Http.Json;
using System.Text;
using CoffeeBreak.Domain.Model.DTO.CoffeeBreak;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.More;
using CoffeeBreak.Tests.Support;

namespace CoffeeBreak.Tests.Integration;

public class ProductImportTests(ApiFactory factory) : ApiTest(factory)
{
    private record Setup(Guid Supplier, string Brand, Guid BrandId, string Category, Guid CategoryId, Guid Product, string Name);

    private static string Cnpj()
    {
        var root = string.Concat(Enumerable.Range(0, 12).Select(_ => Random.Shared.Next(10)));
        for (var digits = 0; digits < 100; digits++)
            if (OrderRules.IsValidCnpj($"{root}{digits:00}"))
                return $"{root}{digits:00}";
        throw new InvalidOperationException();
    }

    private async Task<Setup> Arrange()
    {
        var supplier = await Admin.Create("api/suppliers",
            new { name = Unique("forn"), legalName = Unique("razao"), cnpj = Cnpj(), email = "forn@exemplo.com" });
        var (brand, category, name) = (Unique("marca"), Unique("categoria"), Unique("pao"));
        var brandId = await Admin.Create("api/brands", new { name = brand });
        var categoryId = await Admin.Create("api/categories", new { name = category });
        var product = await Admin.Create("api/products", new
        {
            supplierId = supplier, brandId, categoryId, name, unitPrice = 4.5, quantityPerPerson = 3,
            description = "Linha um\nLinha dois; com ponto e vírgula"
        });
        return new Setup(supplier, brand, brandId, category, categoryId, product, name);
    }

    private static async Task<string> Export(ApiClient api, Guid supplier)
    {
        var response = await api.Send(HttpMethod.Get, $"api/products/export?supplierId={supplier}", HttpStatusCode.OK);
        return Encoding.UTF8.GetString(await response.Content.ReadAsByteArrayAsync()).TrimStart('\uFEFF');
    }

    private static async Task<HttpResponseMessage> Upload(ApiClient api, Guid supplier, string csv)
    {
        await api.InitializeCsrf();
        var form = new MultipartFormDataContent
        {
            { new StringContent(supplier.ToString()), "supplierId" },
            { new ByteArrayContent(Encoding.UTF8.GetBytes(csv)), "file", "produtos.csv" }
        };
        return await api.SendRaw(HttpMethod.Post, "api/products/imports", null, request => request.Content = form);
    }

    private static async Task<ProductImportResponse> Preview(ApiClient api, Guid supplier, string csv)
    {
        var response = await Upload(api, supplier, csv);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<ProductImportResponse>())!;
    }

    private static async Task<ProductImportResponse> Confirm(ApiClient api, Guid import)
    {
        var response = await api.Send(HttpMethod.Post, $"api/products/imports/{import}/confirm", HttpStatusCode.OK, new { });
        return (await response.Content.ReadFromJsonAsync<ProductImportResponse>())!;
    }

    private Task<ProductResponse> Product(Guid id) => Admin.Get<ProductResponse>($"api/products/{id}");

    private async Task<int> Count(Guid supplier)
        => (await Admin.Get<PagedResult<ProductShort>>($"api/products?supplierId={supplier}")).TotalCount;

    private static string NewRow(Setup s, string name, string price = "2,00", string limit = "")
        => $";;{name};{s.Brand};{s.Category};{price};Pacote;{limit};;Sim\r\n";

    [Fact]
    public async Task Reimportar_o_exportado_nao_altera_nada()
    {
        var s = await Arrange();
        var before = await Product(s.Product);

        var preview = await Preview(Admin, s.Supplier, await Export(Admin, s.Supplier));
        var result = await Confirm(Admin, preview.Id);

        Assert.Equal(1, preview.UnchangedCount);
        Assert.Equal(1, result.UnchangedCount);
        var after = await Product(s.Product);
        Assert.Null(after.UpdatedAt);
        Assert.Equal(before.Version, after.Version);
    }

    [Fact]
    public async Task Atualiza_cadastra_e_repetir_nao_duplica()
    {
        var s = await Arrange();
        var added = Unique("bolo");
        var csv = (await Export(Admin, s.Supplier)).Replace(";4,50;", ";5,75;") + NewRow(s, added);

        var preview = await Preview(Admin, s.Supplier, csv);

        Assert.Equal((1, 1), (preview.NewCount, preview.UpdatedCount));
        Assert.Equal(1, await Count(s.Supplier)); // a prévia não grava
        Assert.Contains(preview.Rows.Single(x => x.Status == ProductImportStatus.Update).Changes, x => x is { Field: "Preço", From: "4,50", To: "5,75" });

        var result = await Confirm(Admin, preview.Id);
        var again = await Confirm(Admin, preview.Id); // mesma chave de processamento

        Assert.Equal(result.AppliedAt!.Value, again.AppliedAt!.Value, TimeSpan.FromSeconds(1));
        Assert.Equal(2, await Count(s.Supplier));
        var updated = await Product(s.Product);
        Assert.Equal(5.75m, updated.UnitPrice);
        Assert.Equal(3, updated.QuantityPerPerson);
        Assert.Equal("Linha um\nLinha dois; com ponto e vírgula", updated.Description);

        var repeated = await Preview(Admin, s.Supplier, csv); // mesmo arquivo, já com a versão antiga
        Assert.NotNull(repeated.PreviouslyAppliedAt);
        Assert.Equal((0, 0, 2, 0, 0), (repeated.NewCount, repeated.UpdatedCount, repeated.UnchangedCount, repeated.InvalidCount, repeated.DuplicateCount));
        await Confirm(Admin, repeated.Id);
        Assert.Equal(2, await Count(s.Supplier));

        var history = await Admin.Get<List<ProductImportShort>>($"api/products/imports?supplierId={s.Supplier}");
        Assert.Equal(2, history.Count);
        var report = await Admin.Send(HttpMethod.Get, $"api/products/imports/{preview.Id}/report", HttpStatusCode.OK);
        Assert.Contains("Preço: 4,50 -> 5,75", await report.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Troca_marca_e_categoria_preservando_o_produto()
    {
        var s = await Arrange();
        var other = await Arrange();
        var csv = (await Export(Admin, s.Supplier)).Replace(s.Brand, other.Brand).Replace(s.Category, other.Category);

        var result = await Confirm(Admin, (await Preview(Admin, s.Supplier, csv)).Id);

        Assert.Equal(1, result.UpdatedCount);
        var product = await Product(s.Product);
        Assert.Equal((other.BrandId, other.CategoryId), (product.BrandId, product.CategoryId));
    }

    [Fact]
    public async Task Confirmacoes_simultaneas_aplicam_uma_vez()
    {
        var s = await Arrange();
        var preview = await Preview(Admin, s.Supplier, await Export(Admin, s.Supplier) + NewRow(s, Unique("cafe")));

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ =>
            Admin.SendRaw(HttpMethod.Post, $"api/products/imports/{preview.Id}/confirm", new { })));

        Assert.All(responses, x => Assert.True(x.StatusCode is HttpStatusCode.OK or HttpStatusCode.Conflict, $"{x.StatusCode}"));
        Assert.Equal(2, await Count(s.Supplier));
    }

    [Fact]
    public async Task Chave_desconhecida_ou_de_outro_fornecedor_nao_cadastra()
    {
        var s = await Arrange();
        var other = await Arrange();
        var header = (await Export(Admin, s.Supplier)).Split("\r\n")[0];
        var csv = $"{header}\r\n{Guid.NewGuid()};x;{Unique("a")};{s.Brand};{s.Category};1,00;;;;\r\n"
            + $"{other.Product};x;{Unique("b")};{s.Brand};{s.Category};1,00;;;;\r\n"
            + $"abc;;{Unique("c")};{s.Brand};{s.Category};1,00;;;;\r\n"
            + $";;{Unique("d")};marca que não existe;{s.Category};1,00;;;;\r\n";

        var result = await Confirm(Admin, (await Preview(Admin, s.Supplier, csv)).Id);

        Assert.Equal(4, result.InvalidCount);
        Assert.Equal(1, await Count(s.Supplier));
        Assert.Equal(other.Name, (await Product(other.Product)).Name);
    }

    [Fact]
    public async Task Duplicidades_nao_sao_gravadas()
    {
        var s = await Arrange();
        var twice = Unique("suco");
        var header = (await Export(Admin, s.Supplier)).Split("\r\n")[0];
        var csv = header + "\r\n" + NewRow(s, s.Name.ToUpperInvariant(), "9,99") + NewRow(s, twice) + NewRow(s, $" {twice} ");

        var result = await Confirm(Admin, (await Preview(Admin, s.Supplier, csv)).Id);

        Assert.Equal(3, result.DuplicateCount);
        Assert.Equal(1, await Count(s.Supplier));
        Assert.Equal(4.5m, (await Product(s.Product)).UnitPrice);
    }

    [Fact]
    public async Task Alteracao_feita_depois_da_exportacao_nao_e_sobrescrita()
    {
        var s = await Arrange();
        var csv = (await Export(Admin, s.Supplier)).Replace(";4,50;", ";5,00;");
        var preview = await Preview(Admin, s.Supplier, csv);
        var current = await Product(s.Product);
        await Admin.Put($"api/products/{s.Product}", new
        {
            supplierId = s.Supplier, brandId = s.BrandId, categoryId = s.CategoryId, name = s.Name, unitPrice = 8,
            quantityPerPerson = 3, version = current.Version
        });

        var result = await Confirm(Admin, preview.Id); // mudou entre a prévia e a confirmação

        Assert.Equal((0, 1), (result.UpdatedCount, result.InvalidCount));
        Assert.Equal(8m, (await Product(s.Product)).UnitPrice);
    }

    [Fact]
    public async Task Fornecedor_so_alcanca_o_proprio_e_nao_muda_o_limite()
    {
        var s = await Arrange();
        var other = await Arrange();
        var role = await CreateRole();
        await Grant(role, "/products", ScopeIds.Own,
            SecurityActionIds.List, SecurityActionIds.Read, SecurityActionIds.Create, SecurityActionIds.Update);
        var vendor = await CreateUser(roleId: role);
        await Admin.Create<object>("api/supplier-users", new { supplierId = s.Supplier, userId = vendor.Id });
        var otherImport = await Preview(Admin, other.Supplier, await Export(Admin, other.Supplier));
        var csv = (await Export(vendor.Api, s.Supplier)).Replace(";Unidade;3;", ";Unidade;99;") + NewRow(s, Unique("torta"), limit: "50");

        var result = await Confirm(vendor.Api, (await Preview(vendor.Api, s.Supplier, csv)).Id);

        Assert.Equal((1, 1), (result.NewCount, result.UnchangedCount));
        Assert.Equal(3, (await Product(s.Product)).QuantityPerPerson);
        Assert.Equal(1, (await Product(result.Rows.Single(x => x.Status == ProductImportStatus.New).ProductId!.Value)).QuantityPerPerson);
        await vendor.Api.Get($"api/products/export?supplierId={other.Supplier}", HttpStatusCode.NotFound);
        await vendor.Api.Get($"api/products/imports?supplierId={other.Supplier}", HttpStatusCode.NotFound);
        await vendor.Api.Get($"api/products/imports/{otherImport.Id}", HttpStatusCode.NotFound);
        Assert.Equal(HttpStatusCode.NotFound, (await Upload(vendor.Api, other.Supplier, csv)).StatusCode);
    }

    [Fact]
    public async Task Sem_permissao_de_gravar_so_consulta()
    {
        var s = await Arrange();
        var role = await CreateRole();
        await Grant(role, "/products", ScopeIds.Own, SecurityActionIds.List, SecurityActionIds.Read);
        var reader = await CreateUser(roleId: role);
        var preview = await Preview(Admin, s.Supplier, await Export(Admin, s.Supplier));

        var csv = await Export(reader.Api, s.Supplier);

        Assert.Equal(HttpStatusCode.Forbidden, (await Upload(reader.Api, s.Supplier, csv)).StatusCode);
        await reader.Api.Post($"api/products/imports/{preview.Id}/confirm", new { }, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Cinco_mil_linhas_em_uma_importacao()
    {
        var s = await Arrange();
        var csv = await Export(Admin, s.Supplier)
            + string.Concat(Enumerable.Range(1, Csv.MaxRows - 1).Select(i => NewRow(s, $"item {i}")));

        var result = await Confirm(Admin, (await Preview(Admin, s.Supplier, csv)).Id);
        var repeated = await Preview(Admin, s.Supplier, csv);

        Assert.Equal(Csv.MaxRows - 1, result.NewCount);
        Assert.Equal(Csv.MaxRows, repeated.UnchangedCount);
        Assert.Equal(Csv.MaxRows, await Count(s.Supplier));
    }

    [Fact]
    public async Task Arquivo_fora_do_modelo_e_recusado()
    {
        var s = await Arrange();

        Assert.Equal(HttpStatusCode.BadRequest, (await Upload(Admin, s.Supplier, "Nome;Preço\r\nx;1\r\n")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Upload(Admin, s.Supplier, await Export(Admin, s.Supplier) + "\"aberto")).StatusCode);
    }
}
