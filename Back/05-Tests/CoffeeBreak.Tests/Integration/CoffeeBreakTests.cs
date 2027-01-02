using System.Net;
using CoffeeBreak.Application.Orders;
using CoffeeBreak.Domain.Model.DTO.CoffeeBreak;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.Entities.CoffeeBreak;
using CoffeeBreak.Domain.Model.More;
using CoffeeBreak.Persistence;
using CoffeeBreak.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CoffeeBreak.Tests.Integration;

public class CoffeeBreakTests(ApiFactory factory) : ApiTest(factory)
{
    private const int List = SecurityActionIds.List, Read = SecurityActionIds.Read, Create = SecurityActionIds.Create,
        Update = SecurityActionIds.Update, Delete = SecurityActionIds.Delete, Approve = SecurityActionIds.Approve;

    private Task<TestUser> Manager() => CreateUser(roleId: ProtectedAccounts.FacilitiesRoleId);

    private record Setup(Guid Unit, Guid Team, Guid Location, Guid Supplier, Guid Brand, Guid Category, Guid Product,
        TestUser Facilities, TestUser Ceco, TestUser Vendor, Guid VendorRole);

    private static string Cnpj()
    {
        var root = string.Concat(Enumerable.Range(0, 12).Select(_ => Random.Shared.Next(10)));
        for (var digit = 0; digit <= 9; digit++)
            for (var last = 0; last <= 9; last++)
                if (OrderRules.IsValidCnpj($"{root}{digit}{last}"))
                    return $"{root}{digit}{last}";
        throw new InvalidOperationException();
    }

    private static DateOnly Future => DateOnly.FromDateTime(DateTime.Today.AddDays(20));

    private Task<Guid> CreateSupplier() => Admin.Create("api/suppliers",
        new { name = Unique("forn"), legalName = Unique("razao"), cnpj = Cnpj(), email = "forn@exemplo.com" });

    private async Task<Setup> Arrange()
    {
        var unit = await CreateUnit();
        var team = await CreateTeam(unit);
        var facilitiesRole = await CreateRole();
        await Grant(facilitiesRole, "/orders", ScopeIds.Unit, List, Read, Create, Update, Delete);
        foreach (var url in new[] { "/products", "/suppliers", "/event-locations", "/brands", "/categories", "/supplier-units", "/supplier-users" })
            await Grant(facilitiesRole, url, ScopeIds.Unit, List, Read, Create, Update, Delete);
        var cecoRole = await CreateRole();
        await Grant(cecoRole, "/orders", ScopeIds.Team, List, Read, Approve);
        var vendorRole = await CreateRole();
        await Grant(vendorRole, "/orders", ScopeIds.Own, List, Read, Approve);
        await Grant(vendorRole, "/products", ScopeIds.Own, List, Read, Create, Update);
        await Grant(vendorRole, "/suppliers", ScopeIds.Own, List, Read);

        var facilities = await CreateUser(unit, team, facilitiesRole);
        var ceco = await CreateUser(unit, team, cecoRole);
        var vendor = await CreateUser(roleId: vendorRole);

        var supplier = await CreateSupplier();
        await facilities.Api.Create<object>("api/supplier-units", new { supplierId = supplier, unitId = unit });
        await facilities.Api.Create<object>("api/supplier-users", new { supplierId = supplier, userId = vendor.Id });
        var brand = await facilities.Api.Create("api/brands", new { name = Unique("marca") });
        var category = await facilities.Api.Create("api/categories", new { name = Unique("categoria") });
        var location = await facilities.Api.Create("api/event-locations", new
        {
            unitId = unit, name = Unique("sala"), location = "Rua Um", number = "10", city = "São Paulo", stateId = 35, maxPeople = 50
        });
        var product = await vendor.Api.Create("api/products", new
        {
            supplierId = supplier, brandId = brand, categoryId = category, name = Unique("pao"), unitPrice = 4.5, quantityPerPerson = 99
        });
        var current = await facilities.Api.Get<ProductResponse>($"api/products/{product}");
        Assert.Equal(1, current.QuantityPerPerson); // o fornecedor não define o limite
        await facilities.Api.Put($"api/products/{product}", new
        {
            supplierId = supplier, brandId = brand, categoryId = category, name = current.Name, unitPrice = 4.5,
            quantityPerPerson = 3, version = current.Version
        });

        return new Setup(unit, team, location, supplier, brand, category, product, facilities, ceco, vendor, vendorRole);
    }

    private static object Header(Setup s, int people = 20, DateOnly? date = null, byte[]? version = null) => new
    {
        title = "Encontro de corretores", unitId = s.Unit, teamId = s.Team, eventLocationId = s.Location,
        supplierId = s.Supplier, eventDate = date ?? Future, eventStartTime = "09:00:00", quantityOfPerson = people, version
    };

    private static Task<OrderResponse> Order(ApiClient api, Guid id) => api.Get<OrderResponse>($"api/orders/{id}");

    private async Task<Guid> Draft(Setup s, int quantity = 60)
    {
        var id = await s.Facilities.Api.Create("api/orders", Header(s));
        var order = await Order(s.Facilities.Api, id);
        await s.Facilities.Api.Post($"api/orders/{id}/items", new { productId = s.Product, quantity, version = order.Version }, HttpStatusCode.OK);
        return id;
    }

    private static async Task Act(ApiClient api, Guid id, string action, HttpStatusCode expected = HttpStatusCode.NoContent,
        string? reason = null)
    {
        var version = (await Order(api, id)).Version;
        await api.Post($"api/orders/{id}/{action}", new { version, reason }, expected);
    }

    [Fact]
    public async Task Pedido_percorre_o_fluxo_ate_a_aprovacao()
    {
        var s = await Arrange();
        var id = await Draft(s);
        var draft = await Order(s.Facilities.Api, id);
        Assert.Matches(@"^CB-\d{4}-\d{6}$", draft.Number);
        Assert.Equal((270m, 60L), (draft.TotalAmount, draft.Items.Single().MaximumQuantity));
        Assert.Empty(draft.Issues);
        Assert.Contains("submit", draft.AllowedActions);

        await s.Vendor.Api.Get($"api/orders/{id}", HttpStatusCode.NotFound);
        await s.Facilities.Api.Get($"api/orders/{id}/pdf", HttpStatusCode.BadRequest); // rascunho não tem PDF
        await Act(s.Facilities.Api, id, "submit");
        await s.Facilities.Api.Get($"api/orders/{id}/pdf", HttpStatusCode.OK);
        await s.Vendor.Api.Get($"api/orders/{id}/pdf", HttpStatusCode.NotFound);
        await s.Vendor.Api.Get($"api/orders/{id}", HttpStatusCode.NotFound); // antes da CECO o fornecedor não vê
        Assert.True(Factory.Emails.CountFor(s.Ceco.Email) == 1);

        var waiting = await s.Ceco.Api.Get<PagedResult<OrderShort>>("api/orders?pendingMyApproval=true");
        Assert.Equal(id, Assert.Single(waiting.Items).Id);
        await Act(s.Ceco.Api, id, "approve", reason: "  De acordo.  ");
        Assert.True(Factory.Emails.CountFor(s.Vendor.Email) == 1);
        await Act(s.Vendor.Api, id, "approve");

        var approved = await Order(s.Facilities.Api, id);
        Assert.Equal(OrderStatus.Approved, approved.Status);
        var history = await s.Facilities.Api.Get<List<OrderHistoryItem>>($"api/orders/{id}/history");
        Assert.Equal([ApprovalAction.Submit, ApprovalAction.ApproveCeco, ApprovalAction.ApproveSupplier], history.Select(x => x.Action));
        Assert.Equal([null, "De acordo.", null], history.Select(x => x.Reason));

        // O preço foi copiado na submissão.
        var product = await s.Facilities.Api.Get<ProductResponse>($"api/products/{s.Product}");
        await s.Vendor.Api.Put($"api/products/{s.Product}", new
        {
            supplierId = s.Supplier, brandId = s.Brand, categoryId = s.Category, name = product.Name, unitPrice = 10,
            quantityPerPerson = 1, version = product.Version
        });
        Assert.Equal(270m, (await Order(s.Facilities.Api, id)).TotalAmount);
        Assert.Equal(3, (await s.Facilities.Api.Get<ProductResponse>($"api/products/{s.Product}")).QuantityPerPerson);
        await s.Facilities.Api.Delete($"api/products/{s.Product}", HttpStatusCode.BadRequest);

        var sorted = await s.Facilities.Api.Get<PagedResult<OrderShort>>("api/orders?sort=title&descending=true");
        Assert.Equal(1, sorted.TotalCount);
        Assert.Equal(1, sorted.Items.Single().ItemCount);
        // Enviado o pedido, a data da listagem é a do envio.
        Assert.Equal(approved.SubmittedAt, sorted.Items.Single().RequestedAt);
        Assert.NotEqual(sorted.Items.Single().CreatedAt, sorted.Items.Single().RequestedAt);

        // Todas as colunas da tela de pedidos, inclusive as que vêm de outra tabela ou são calculadas.
        foreach (var column in new[] { "number", "title", "eventDate", "unitName", "supplierName", "itemCount", "totalAmount", "status", "createdByName", "requestedAt" })
            Assert.Equal(1, (await s.Facilities.Api.Get<PagedResult<OrderShort>>($"api/orders?sort={column}")).TotalCount);
    }

    [Fact]
    public async Task Imagem_do_produto_segue_as_permissoes_do_produto()
    {
        var s = await Arrange();
        var url = $"api/products/{s.Product}/image";
        byte[] png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];
        async Task Upload(ApiClient api, byte[] content, HttpStatusCode expected)
        {
            var form = new MultipartFormDataContent { { new ByteArrayContent(content), "file", "foto.png" } };
            var response = await api.SendRaw(HttpMethod.Put, url, configure: r => r.Content = form);
            Assert.Equal(expected, response.StatusCode);
        }

        await s.Vendor.Api.Get(url, HttpStatusCode.NotFound);
        var before = await s.Vendor.Api.Get<ProductResponse>($"api/products/{s.Product}");
        Assert.Null(before.ImageVersion);

        // Conteúdo que não é imagem e arquivo grande demais são recusados, qualquer que seja o nome.
        await Upload(s.Vendor.Api, "<svg onload='x'/>"u8.ToArray(), HttpStatusCode.BadRequest);
        await Upload(s.Vendor.Api, [.. png, .. new byte[2 * 1024 * 1024]], HttpStatusCode.BadRequest);
        // Quem só decide pedidos não altera o produto.
        await Upload(s.Ceco.Api, png, HttpStatusCode.Forbidden);

        async Task<bool> Listed() => (await s.Vendor.Api
            .Get<PagedResult<ProductShort>>($"api/products?supplierId={s.Supplier}&sort=hasImage&descending=true"))
            .Items.Single(x => x.Id == s.Product).HasImage;
        Assert.False(await Listed());

        await Upload(s.Vendor.Api, png, HttpStatusCode.NoContent);
        Assert.True(await Listed());
        var response = await s.Vendor.Api.SendRaw(HttpMethod.Get, url);
        Assert.Equal("image/png", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal(png, await response.Content.ReadAsByteArrayAsync());

        // Trocar a imagem não muda a versão do produto que está em edição.
        var after = await s.Vendor.Api.Get<ProductResponse>($"api/products/{s.Product}");
        Assert.NotNull(after.ImageVersion);
        Assert.Equal(before.Version, after.Version);

        // Quem monta o pedido vê a imagem sem privilégio em produtos; quem não cria pedidos, não.
        var option = (await s.Facilities.Api.Get<List<ProductOption>>($"api/orders/options/products?supplierId={s.Supplier}"))
            .Single(x => x.Id == s.Product);
        Assert.NotNull(option.ImageVersion);
        await s.Facilities.Api.Get($"api/orders/options/products/{s.Product}/image", HttpStatusCode.OK);
        await s.Ceco.Api.Get($"api/orders/options/products/{s.Product}/image", HttpStatusCode.Forbidden);

        await s.Vendor.Api.Delete(url);
        await s.Vendor.Api.Get(url, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Listagem_informa_as_acoes_de_cada_pedido()
    {
        var s = await Arrange();
        var id = await Draft(s);
        async Task<OrderShort> Listed(ApiClient api)
            => (await api.Get<PagedResult<OrderShort>>("api/orders")).Items.Single(x => x.Id == id);

        var draft = await Listed(s.Facilities.Api);
        Assert.Equal(["edit", "submit", "cancel"], draft.AllowedActions);

        // A versão da listagem serve para enviar sem abrir o pedido.
        await s.Facilities.Api.Post($"api/orders/{id}/submit", new { version = draft.Version }, HttpStatusCode.NoContent);
        Assert.Equal(["cancel"], (await Listed(s.Facilities.Api)).AllowedActions);
        Assert.Empty((await Listed(s.Ceco.Api)).AllowedActions);
    }

    [Fact]
    public async Task Submissao_recusa_o_que_viola_as_regras()
    {
        var s = await Arrange();
        var id = await s.Facilities.Api.Create("api/orders", new { title = "Só o começo", unitId = s.Unit });
        await Act(s.Facilities.Api, id, "submit", HttpStatusCode.BadRequest);

        id = await Draft(s);
        var order = await Order(s.Facilities.Api, id);
        // Acima do limite e produto repetido somando.
        await s.Facilities.Api.Post($"api/orders/{id}/items", new { productId = s.Product, quantity = 1, version = order.Version }, HttpStatusCode.BadRequest);
        // Menos participantes: mantém a quantidade e sinaliza.
        await s.Facilities.Api.Put($"api/orders/{id}", Header(s, people: 10, version: order.Version));
        order = await Order(s.Facilities.Api, id);
        Assert.Equal(60, order.Items.Single().Quantity);
        Assert.NotNull(order.Items.Single().Issue);
        await Act(s.Facilities.Api, id, "submit", HttpStatusCode.BadRequest);
        // Capacidade e antecedência.
        await s.Facilities.Api.Put($"api/orders/{id}", Header(s, people: 51, version: order.Version));
        await Act(s.Facilities.Api, id, "submit", HttpStatusCode.BadRequest);
        await s.Facilities.Api.Put($"api/orders/{id}",
            Header(s, date: DateOnly.FromDateTime(DateTime.Today.AddDays(1)), version: (await Order(s.Facilities.Api, id)).Version));
        Assert.Single((await Order(s.Facilities.Api, id)).Issues);
        await Act(s.Facilities.Api, id, "submit", HttpStatusCode.BadRequest);

        // Versão antiga.
        await s.Facilities.Api.Put($"api/orders/{id}", Header(s, version: order.Version), HttpStatusCode.Conflict);

        // Sem aprovador do fornecedor.
        await s.Facilities.Api.Put($"api/orders/{id}", Header(s, version: (await Order(s.Facilities.Api, id)).Version));
        await s.Facilities.Api.Delete($"api/supplier-users/{s.Supplier}/{s.Vendor.Id}");
        await Act(s.Facilities.Api, id, "submit", HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Aprovacao_exige_a_equipe_o_fornecedor_e_outra_pessoa()
    {
        var s = await Arrange();
        var id = await Draft(s);
        await Act(s.Facilities.Api, id, "submit");

        var role = await CreateRole();
        await Grant(role, "/orders", ScopeIds.Unit, List, Read, Approve);
        var outsider = await CreateUser(unitId: s.Unit, roleId: role);
        await Act(outsider.Api, id, "approve", HttpStatusCode.Forbidden); // mesma unidade, outra equipe
        await s.Facilities.Api.Post($"api/orders/{id}/approve", new { version = (await Order(s.Facilities.Api, id)).Version }, HttpStatusCode.Forbidden);

        await Act(s.Ceco.Api, id, "reject", HttpStatusCode.BadRequest); // sem justificativa
        await Act(s.Ceco.Api, id, "reject", HttpStatusCode.BadRequest, new string('x', 256)); // longa demais
        await Act(Admin, id, "approve"); // o Administrador age na CECO
        await Act(Admin, id, "approve", HttpStatusCode.BadRequest); // no lugar do fornecedor, só com justificativa

        // Evento já passado não é aprovado, só rejeitado.
        using (var scope = Factory.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Orders.Where(x => x.Id == id)
                .ExecuteUpdateAsync(x => x.SetProperty(o => o.EventDate, new DateOnly(2020, 1, 1)));
        await Act(s.Vendor.Api, id, "approve", HttpStatusCode.BadRequest);
        await Act(s.Vendor.Api, id, "reject", reason: "Sem disponibilidade na data.");
        Assert.Equal(OrderStatus.Rejected, (await Order(s.Facilities.Api, id)).Status);
        await Act(s.Facilities.Api, id, "cancel", HttpStatusCode.BadRequest, "Já foi rejeitado.");
    }

    [Fact]
    public async Task Quem_cria_com_escopo_proprio_clona_nas_suas_equipes()
    {
        var s = await Arrange();
        var id = await Draft(s);
        await Act(s.Facilities.Api, id, "submit");

        var role = await CreateRole();
        await Grant(role, "/orders", ScopeIds.Team, List, Read);
        await Grant(role, "/orders", ScopeIds.Own, Create);
        var member = await CreateUser(s.Unit, s.Team, role);

        Assert.Contains("clone", (await Order(member.Api, id)).AllowedActions);
        await member.Api.Send(HttpMethod.Post, $"api/orders/{id}/clone", HttpStatusCode.Created, new { });

        // Sem equipe na unidade do pedido, o botão não aparece e a API recusa.
        var unitRole = await CreateRole();
        await Grant(unitRole, "/orders", ScopeIds.Unit, List, Read);
        await Grant(unitRole, "/orders", ScopeIds.Own, Create);
        var outsider = await CreateUser(unitId: s.Unit, roleId: unitRole);
        Assert.DoesNotContain("clone", (await Order(outsider.Api, id)).AllowedActions);
        await outsider.Api.Send(HttpMethod.Post, $"api/orders/{id}/clone", HttpStatusCode.Forbidden, new { });
    }

    [Fact]
    public async Task Feriado_cadastrado_adia_a_data_minima()
    {
        var s = await Arrange();
        var today = DateOnly.FromDateTime(DateTime.Today);
        // Um feriado não pode afetar os outros testes: todos usam eventos a 20 dias.
        var event_ = OrderRules.EarliestEventDate(today, 3);
        var id = await s.Facilities.Api.Create("api/orders", Header(s, date: event_));
        Assert.DoesNotContain((await Order(s.Facilities.Api, id)).Issues, x => x.StartsWith("A data mínima"));

        var day = today.AddDays(1);
        while (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            day = day.AddDays(1);
        await s.Facilities.Api.Post("api/holidays", new { date = day, name = "Feriado" }, HttpStatusCode.Forbidden);
        var holiday = await Admin.Create("api/holidays", new { date = day, name = "Feriado de teste" });
        await Admin.Post("api/holidays", new { date = day, name = "Repetido" }, HttpStatusCode.BadRequest);
        Assert.Contains((await Order(s.Facilities.Api, id)).Issues, x => x.StartsWith("A data mínima"));

        await Admin.Delete($"api/holidays/{holiday}");
        Assert.DoesNotContain((await Order(s.Facilities.Api, id)).Issues, x => x.StartsWith("A data mínima"));
    }

    [Fact]
    public async Task Cancela_e_clona()
    {
        var s = await Arrange();
        var id = await Draft(s);
        await Act(s.Facilities.Api, id, "submit");
        await Act(s.Ceco.Api, id, "approve");
        await Act(s.Vendor.Api, id, "approve");

        await Act(s.Ceco.Api, id, "cancel", HttpStatusCode.Forbidden, "Não vai acontecer.");
        // Depois da aprovação, nem o autor cancela: só quem administra o módulo.
        await Act(s.Facilities.Api, id, "cancel", HttpStatusCode.Forbidden, "Evento adiado pela área.");
        await Act((await Manager()).Api, id, "cancel", reason: "Evento adiado pela área.");
        Assert.Equal(OrderStatus.Cancelled, (await Order(s.Facilities.Api, id)).Status);

        var response = await s.Facilities.Api.Send(HttpMethod.Post, $"api/orders/{id}/clone", HttpStatusCode.Created, new { });
        var clone = Guid.Parse((await response.Content.ReadAsStringAsync()).Split('"')[3]);
        var copy = await Order(s.Facilities.Api, clone);
        Assert.Equal((OrderStatus.Draft, 60, (Guid?)id), (copy.Status, copy.Items.Single().Quantity, copy.ClonedFromOrderId));
        Assert.Empty(await s.Facilities.Api.Get<List<OrderHistoryItem>>($"api/orders/{clone}/history"));

        var item = copy.Items.Single().Id;
        await s.Facilities.Api.Send(HttpMethod.Delete, $"api/orders/{clone}/items/{item}", HttpStatusCode.OK, new { version = copy.Version });
        Assert.Empty((await Order(s.Facilities.Api, clone)).Items);
    }

    [Fact]
    public async Task Item_do_pedido_registra_quem_criou_e_quem_alterou()
    {
        var s = await Arrange();
        var id = await Draft(s, quantity: 10);

        var created = await Item(id);
        Assert.NotEqual(Guid.Empty, created.CreatedById);
        Assert.NotEqual(default, created.CreatedAt);
        Assert.Null(created.UpdatedById);

        var order = await Order(s.Facilities.Api, id);
        await s.Facilities.Api.Post($"api/orders/{id}/items", new { productId = s.Product, quantity = 5, version = order.Version }, HttpStatusCode.OK);

        var updated = await Item(id);
        Assert.Equal((created.CreatedById, created.CreatedAt, (Guid?)created.CreatedById),
            (updated.CreatedById, updated.CreatedAt, updated.UpdatedById));
        Assert.NotNull(updated.UpdatedAt);
    }

    private async Task<OrderItem> Item(Guid orderId)
    {
        using var scope = Factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().OrderItems.AsNoTracking()
            .SingleAsync(x => x.OrderId == orderId);
    }

    private async Task SetEventDate(Guid id, DateOnly date)
    {
        using var scope = Factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Orders.Where(x => x.Id == id)
            .ExecuteUpdateAsync(x => x.SetProperty(o => o.EventDate, date));
    }

    [Fact]
    public async Task Facilities_decide_as_duas_etapas_inclusive_do_proprio_pedido()
    {
        var s = await Arrange();
        var manager = await CreateUser(s.Unit, s.Team, ProtectedAccounts.FacilitiesRoleId);
        var id = await manager.Api.Create("api/orders", Header(s));
        var order = await Order(manager.Api, id);
        await manager.Api.Post($"api/orders/{id}/items", new { productId = s.Product, quantity = 10, version = order.Version }, HttpStatusCode.OK);
        await Act(manager.Api, id, "submit");

        await Act(manager.Api, id, "approve");
        Assert.Contains("onBehalf", (await Order(manager.Api, id)).AllowedActions);
        await Act(manager.Api, id, "approve", HttpStatusCode.BadRequest);
        await Act(manager.Api, id, "approve", reason: "Fornecedor confirmou por telefone.");

        var last = (await manager.Api.Get<List<OrderHistoryItem>>($"api/orders/{id}/history")).Last();
        Assert.Equal((ApprovalAction.ApproveSupplier, true, "Fornecedor confirmou por telefone."),
            (last.Action, last.OnBehalfOfSupplier, last.Reason));
    }

    [Fact]
    public async Task Recebimento_confirma_a_entrega_e_encerra_o_pedido()
    {
        var s = await Arrange();
        var receiver = await CreateUser(roleId: ProtectedAccounts.ReceivingRoleId);
        var id = await Draft(s);
        await receiver.Api.Get($"api/orders/{id}", HttpStatusCode.NotFound); // não vê rascunho
        await Act(s.Facilities.Api, id, "submit");
        await Act(s.Ceco.Api, id, "approve");
        await Act(s.Vendor.Api, id, "approve");

        Assert.DoesNotContain("receive", (await Order(receiver.Api, id)).AllowedActions);
        await Act(receiver.Api, id, "receive", HttpStatusCode.BadRequest); // antes do dia do evento
        await SetEventDate(id, DateOnly.FromDateTime(DateTime.Today.AddDays(-1)));
        Assert.Equal(["receive"], (await Order(receiver.Api, id)).AllowedActions);
        await Act(s.Ceco.Api, id, "receive", HttpStatusCode.Forbidden);
        await Act(receiver.Api, id, "receive");

        Assert.Equal(OrderStatus.Received, (await Order(receiver.Api, id)).Status);
        await Act(Admin, id, "cancel", HttpStatusCode.BadRequest, "Já foi recebido.");
    }

    [Fact]
    public async Task Sem_aprovacao_CECO_a_tempo_o_sistema_cancela()
    {
        var s = await Arrange();
        var late = await Draft(s);
        await Act(s.Facilities.Api, late, "submit");
        var withSupplier = await Draft(s);
        await Act(s.Facilities.Api, withSupplier, "submit");
        await Act(s.Ceco.Api, withSupplier, "approve");
        var today = DateOnly.FromDateTime(DateTime.Today);
        await SetEventDate(late, today);
        await SetEventDate(withSupplier, today);

        await Act(Admin, late, "approve", HttpStatusCode.BadRequest); // vale mesmo antes de o serviço rodar

        using (var scope = Factory.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<OrderService>().CancelExpired(default);

        Assert.Equal(OrderStatus.Cancelled, (await Order(s.Facilities.Api, late)).Status);
        Assert.Equal(OrderStatus.PendingSupplierApproval, (await Order(s.Facilities.Api, withSupplier)).Status);
        var last = (await s.Facilities.Api.Get<List<OrderHistoryItem>>($"api/orders/{late}/history")).Last();
        Assert.Equal((ApprovalAction.Cancel, "Sistema"), (last.Action, last.ActorName));
        Assert.StartsWith("Cancelado automaticamente", last.Reason);
    }

    [Fact]
    public async Task Perfis_do_modulo_sao_protegidos()
    {
        var s = await Arrange();
        await Admin.Delete($"api/roles/{ProtectedAccounts.FacilitiesRoleId}", HttpStatusCode.BadRequest);
        await Admin.Post("api/user-roles", new { userId = s.Vendor.Id, roleId = ProtectedAccounts.ReceivingRoleId }, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Fornecedor_so_alcanca_os_proprios_dados()
    {
        var s = await Arrange();
        var other = await CreateSupplier();
        var otherProduct = await s.Facilities.Api.Create("api/products", new
        {
            supplierId = other, brandId = s.Brand, categoryId = s.Category, name = Unique("suco"), unitPrice = 1
        });

        var products = await s.Vendor.Api.Get<PagedResult<ProductShort>>("api/products");
        Assert.Equal(s.Product, Assert.Single(products.Items).Id);
        await s.Vendor.Api.Get($"api/products/{otherProduct}", HttpStatusCode.NotFound);
        await s.Vendor.Api.Get($"api/suppliers/{other}", HttpStatusCode.NotFound);
        await s.Vendor.Api.Post("api/products",
            new { supplierId = other, brandId = s.Brand, categoryId = s.Category, name = Unique("x"), unitPrice = 1 }, HttpStatusCode.Forbidden);
        await s.Vendor.Api.Get("api/orders/options/units", HttpStatusCode.Forbidden);

        // Fornecedor, marcas e categorias são de usuários internos, mesmo que o perfil dê o privilégio.
        var greedy = await CreateRole();
        foreach (var url in new[] { "/suppliers", "/brands", "/categories" })
            await Grant(greedy, url, ScopeIds.Tenant, List, Read, Create, Update, Delete);
        await Admin.Post("api/user-roles", new { userId = s.Vendor.Id, roleId = greedy }, HttpStatusCode.Created);
        var own = await s.Vendor.Api.Get<SupplierResponse>($"api/suppliers/{s.Supplier}");
        await s.Vendor.Api.Put($"api/suppliers/{s.Supplier}", new
        {
            name = "outro", legalName = own.LegalName, cnpj = own.Cnpj, email = own.Email, version = own.Version
        }, HttpStatusCode.Forbidden);
        foreach (var (route, id) in new[] { ("brands", s.Brand), ("categories", s.Category) })
        {
            await s.Vendor.Api.Post($"api/{route}", new { name = Unique("novo") }, HttpStatusCode.Forbidden);
            await s.Vendor.Api.Put($"api/{route}/{id}", new { name = Unique("novo"), version = new byte[8] }, HttpStatusCode.Forbidden);
            await s.Vendor.Api.Delete($"api/{route}/{id}", HttpStatusCode.Forbidden);
        }

        // O formulário de produto funciona só com privilégio em produtos, e traz apenas o próprio fornecedor.
        var productsRole = await CreateRole();
        await Grant(productsRole, "/products", ScopeIds.Own, List, Read, Create, Update);
        var seller = await CreateUser(roleId: productsRole);
        await s.Facilities.Api.Create<object>("api/supplier-users", new { supplierId = s.Supplier, userId = seller.Id });
        await seller.Api.Get("api/suppliers", HttpStatusCode.Forbidden);
        var suppliers = await seller.Api.Get<List<OrderOption>>("api/products/options/suppliers");
        Assert.Equal(s.Supplier, Assert.Single(suppliers).Id);
        Assert.Contains(await seller.Api.Get<List<OrderOption>>("api/products/options/brands"), x => x.Id == s.Brand);
        Assert.Contains(await seller.Api.Get<List<OrderOption>>("api/products/options/categories"), x => x.Id == s.Category);
        Assert.Contains(await s.Facilities.Api.Get<List<OrderOption>>("api/products/options/suppliers"), x => x.Id == other);
        await s.Ceco.Api.Get("api/products/options/suppliers", HttpStatusCode.Forbidden);

        // Facilities com escopo Unidade vê o que o fornecedor cadastrou.
        var all = await s.Facilities.Api.Get<PagedResult<ProductShort>>($"api/products?supplierId={s.Supplier}");
        Assert.Equal(s.Product, Assert.Single(all.Items).Id);

        // Fornecedor não tem unidade, equipe nem perfil interno, e vice-versa.
        await Admin.Post("api/user-units", new { userId = s.Vendor.Id, unitId = s.Unit }, HttpStatusCode.BadRequest);
        await Admin.Post("api/user-teams", new { userId = s.Vendor.Id, teamId = s.Team }, HttpStatusCode.BadRequest);
        await Admin.Post("api/user-roles", new { userId = s.Vendor.Id, roleId = ProtectedAccounts.UserRoleId }, HttpStatusCode.BadRequest);
        await s.Facilities.Api.Post("api/supplier-users", new { supplierId = s.Supplier, userId = s.Ceco.Id }, HttpStatusCode.BadRequest);
        var candidates = await s.Facilities.Api.Get<List<SupplierUserCandidate>>("api/supplier-users/candidates");
        Assert.DoesNotContain(candidates, x => x.Id == s.Ceco.Id);

        // Exclusões bloqueadas.
        await Admin.Delete($"api/suppliers/{s.Supplier}", HttpStatusCode.BadRequest);
        await Admin.Delete($"api/brands/{s.Brand}", HttpStatusCode.BadRequest);
        await s.Facilities.Api.Post("api/suppliers",
            new { name = "x1", legalName = "x1", cnpj = "11.222.333/0001-82", email = "a@b.com" }, HttpStatusCode.BadRequest);
    }
}
