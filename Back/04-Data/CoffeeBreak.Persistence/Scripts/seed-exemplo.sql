/*
  Dados de exemplo do módulo Coffee Break, SOMENTE para desenvolvimento.

  Cada tabela só é preenchida se estiver vazia, então o script pode ser executado de novo sem duplicar nada.
  Não faz parte das migrations: nada daqui chega a um banco em que o script não for executado.

  Pré-requisitos:
  - cadastros e produtos: um fornecedor ativo que atenda a Unidade Administrativa;
  - pedidos: os usuários teste.facilities@, teste.ceco@ e teste.fornecedor@example.com
    (este vinculado ao fornecedor) e a Equipe Administrativa.

  Execução, a partir de Back/:
    sqlcmd -S localhost -E -C -b -d CoffeeBreak -i 04-Data/CoffeeBreak.Persistence/Scripts/seed-exemplo.sql
*/
set nocount on;
set xact_abort on;
set quoted_identifier on;
begin transaction;

declare @admin uniqueidentifier = 'DA304DC7-E3FD-49E2-81C6-697A414EDE45';
declare @unit uniqueidentifier = '7A1F0C52-3B9D-4E6A-8C41-2D5E9B7F1B01';
declare @team uniqueidentifier = '7A1F0C52-3B9D-4E6A-8C41-2D5E9B7F1C01';
declare @now datetime = getutcdate();
declare @today date = cast(getdate() as date);

/* Marcas */
if not exists (select 1 from Brands)
    insert into Brands (BrandId, Name, Description, CreatedAt, CreatedById, IsDeleted, IsActive)
    select newid(), v.Name, v.Description, @now, @admin, 0, 1
    from (values
        (N'Casa do Grão', N'Cafés especiais e acompanhamentos.'),
        (N'Vale Verde', N'Sucos e bebidas naturais.'),
        (N'Forno da Serra', N'Pães, bolos e salgados.'),
        (N'Doce Campo', N'Frutas e doces.')
    ) v (Name, Description);

/* Categorias */
if not exists (select 1 from Categories)
    insert into Categories (CategoryId, Name, Description, CreatedAt, CreatedById, IsDeleted, IsActive)
    select newid(), v.Name, v.Description, @now, @admin, 0, 1
    from (values
        (N'Bebidas quentes', N'Café, chá e chocolate.'),
        (N'Bebidas frias', N'Sucos e águas.'),
        (N'Salgados', N'Salgados assados e sanduíches.'),
        (N'Doces e frutas', N'Bolos, doces e frutas.')
    ) v (Name, Description);

/* Locais de evento (estado 35 = São Paulo) */
if not exists (select 1 from EventLocations)
    insert into EventLocations (EventLocationId, UnitId, Name, Location, Number, Complement, City, StateId, CountryId,
                                MaxPeople, CreatedAt, CreatedById, IsDeleted, IsActive)
    select newid(), @unit, v.Name, N'Avenida de Exemplo', v.Number, v.Complement, N'São Paulo', s.StateId, s.CountryId,
           v.MaxPeople, @now, @admin, 0, 1
    from (values
        (N'Sala de Reuniões 1', N'100', N'3º andar', 12),
        (N'Sala de Treinamento', N'100', N'5º andar', 40),
        (N'Auditório', N'100', N'Térreo', 120)
    ) v (Name, Number, Complement, MaxPeople)
    join States s on s.StateId = 35;

/* Produtos do primeiro fornecedor ativo que atende a unidade */
declare @supplier uniqueidentifier = (
    select top 1 s.SupplierId from Suppliers s
    join SupplierUnits u on u.SupplierId = s.SupplierId and u.UnitId = @unit
    where s.IsDeleted = 0 and s.IsActive = 1 order by s.CreatedAt);

if not exists (select 1 from Products)
begin
    if @supplier is null
        print N'Produtos ignorados: não há fornecedor ativo que atenda a unidade.';
    else
        insert into Products (ProductId, SupplierId, BrandId, CategoryId, Name, Description, UnitPrice, QuantityPerPerson,
                              UnitOfMeasure, CreatedAt, CreatedById, IsDeleted, IsActive)
        select newid(), @supplier, b.BrandId, c.CategoryId, v.Name, v.Description, v.Price, v.PerPerson, v.Measure,
               @now, @admin, 0, 1
        from (values
            -- Medida: 1 unidade, 2 pacote, 3 bandeja, 4 litro.
            (N'Café coado', N'Garrafa térmica de 1 litro.', N'Casa do Grão', N'Bebidas quentes', 28.00, 1, 4),
            (N'Chá de ervas', N'Garrafa térmica de 1 litro.', N'Casa do Grão', N'Bebidas quentes', 22.00, 1, 4),
            (N'Suco de laranja', N'Suco natural, 1 litro.', N'Vale Verde', N'Bebidas frias', 18.50, 1, 4),
            (N'Água mineral 500 ml', N'Sem gás.', N'Vale Verde', N'Bebidas frias', 3.50, 2, 1),
            (N'Pão de queijo', N'Unidade de 40 g.', N'Forno da Serra', N'Salgados', 2.80, 4, 1),
            (N'Mini sanduíche natural', N'Frango ou vegetariano.', N'Forno da Serra', N'Salgados', 7.90, 2, 1),
            (N'Bolo caseiro', N'Bandeja com 12 fatias.', N'Forno da Serra', N'Doces e frutas', 45.00, 1, 3),
            (N'Frutas da estação', N'Bandeja para 10 pessoas.', N'Doce Campo', N'Doces e frutas', 65.00, 1, 3)
        ) v (Name, Description, Brand, Category, Price, PerPerson, Measure)
        join Brands b on b.Name = v.Brand and b.IsDeleted = 0
        join Categories c on c.Name = v.Category and c.IsDeleted = 0;
end

/* Pedidos, itens e histórico */
declare @facilities uniqueidentifier = (select UserId from Users where Email = N'teste.facilities@example.com' and IsDeleted = 0);
declare @ceco uniqueidentifier = (select UserId from Users where Email = N'teste.ceco@example.com' and IsDeleted = 0);
declare @vendor uniqueidentifier = (select UserId from Users where Email = N'teste.fornecedor@example.com' and IsDeleted = 0);
declare @room uniqueidentifier = (
    select top 1 EventLocationId from EventLocations
    where UnitId = @unit and IsDeleted = 0 and IsActive = 1 and MaxPeople >= 30 order by MaxPeople);

if not exists (select 1 from Orders) and not exists (select 1 from OrderItems) and not exists (select 1 from OrderApprovalHistory)
begin
    if @facilities is null or @ceco is null or @vendor is null or @room is null
       or not exists (select 1 from Approvers where UserId = @vendor and SupplierId = @supplier)
       or not exists (select 1 from Products where SupplierId = @supplier and IsDeleted = 0)
        print N'Pedidos ignorados: faltam os usuários de teste, o vínculo do fornecedor, o local ou os produtos.';
    else
    begin
        -- Situação: 1 rascunho, 2 aguarda CECO, 3 aguarda fornecedor, 5 aprovado, 6 rejeitado, 9 cancelado.
        declare @orders table (OrderId uniqueidentifier, Seq int, Title nvarchar(120), Status int, DaysAhead int,
                               People int, Reason nvarchar(2000));
        insert into @orders values
            (newid(), 1, N'Reunião de planejamento', 1, 30, 10, null),
            (newid(), 2, N'Treinamento de integração', 2, 14, 25, null),
            (newid(), 3, N'Workshop de produtos', 3, 16, 30, null),
            (newid(), 4, N'Encontro da equipe', 5, 21, 20, null),
            (newid(), 5, N'Confraternização mensal', 6, 18, 30, N'Fora do orçamento do mês.'),
            (newid(), 6, N'Visita de parceiros', 9, 25, 8, N'Visita adiada pelo parceiro.');

        declare @seq int = 1, @number nvarchar(20);
        while @seq <= 6
        begin
            set @number = concat(N'CB-', year(getdate()), N'-', right(concat(N'000000', next value for OrderNumbers), 6));

            insert into Orders (OrderId, Number, Title, Description, Status, UnitId, TeamId, EventLocationId, SupplierId,
                                EventDate, EventStartTime, QuantityOfPerson, TotalAmount, SubmittedAt, CancellationReason,
                                CancelledAt, CancelledById, CreatedAt, CreatedById, IsDeleted, IsActive)
            select OrderId, @number, Title, N'Pedido de exemplo.', Status, @unit, @team, @room, @supplier,
                   dateadd(day, DaysAhead, @today), '10:00', People, 0,
                   iif(Status = 1, null, dateadd(hour, -5, @now)),
                   iif(Status = 9, Reason, null), iif(Status = 9, dateadd(hour, -1, @now), null),
                   iif(Status = 9, @facilities, null), dateadd(hour, -6, @now), @facilities, 0, 1
            from @orders where Seq = @seq;

            set @seq += 1;
        end

        -- Uma unidade por participante, ou uma a cada 10 para o que é servido em bandeja ou litro.
        -- Nome e medida só são copiados para o item quando o pedido é enviado.
        insert into OrderItems (OrderItemId, OrderId, ProductId, Quantity, UnitPrice, TotalPrice, ProductName, UnitOfMeasure,
                                CreatedAt, CreatedById, IsDeleted, IsActive)
        select newid(), o.OrderId, p.ProductId, q.Quantity, p.UnitPrice, q.Quantity * p.UnitPrice,
               iif(o.Status = 1, null, p.Name), iif(o.Status = 1, null, p.UnitOfMeasure),
               dateadd(hour, -6, @now), @facilities, 0, 1
        from @orders o
        join Products p on p.SupplierId = @supplier and p.IsDeleted = 0 and p.IsActive = 1
             and p.Name in (N'Café coado', N'Pão de queijo', N'Suco de laranja')
        cross apply (select iif(p.UnitOfMeasure in (3, 4), (o.People + 9) / 10, o.People) as Quantity) q;

        update x set TotalAmount = (select coalesce(sum(i.TotalPrice), 0) from OrderItems i where i.OrderId = x.OrderId)
        from Orders x join @orders o on o.OrderId = x.OrderId;

        -- Ação: 1 envio, 2 aprovação CECO, 3 aprovação do fornecedor, 4 rejeição, 5 cancelamento.
        insert into OrderApprovalHistory (OrderApprovalHistoryId, OrderId, Action, FromStatus, ToStatus, ActorUserId, Reason, OccurredAt)
        select newid(), o.OrderId, h.Action, h.FromStatus, h.ToStatus, h.Actor,
               iif(h.Action in (4, 5), o.Reason, null), dateadd(hour, h.HoursAgo, @now)
        from @orders o
        join (values
            (2, 1, 1, 2, @facilities, -5),
            (3, 1, 1, 2, @facilities, -5), (3, 2, 2, 3, @ceco, -3),
            (5, 1, 1, 2, @facilities, -5), (5, 2, 2, 3, @ceco, -3), (5, 3, 3, 5, @vendor, -2),
            (6, 1, 1, 2, @facilities, -5), (6, 4, 2, 6, @ceco, -3),
            (9, 1, 1, 2, @facilities, -5), (9, 5, 2, 9, @facilities, -1)
        ) h (Status, Action, FromStatus, ToStatus, Actor, HoursAgo) on h.Status = o.Status;
    end
end

commit transaction;

select t.Tabela, t.Linhas
from (values
    (N'Brands', (select count(*) from Brands)),
    (N'Categories', (select count(*) from Categories)),
    (N'EventLocations', (select count(*) from EventLocations)),
    (N'Products', (select count(*) from Products)),
    (N'Orders', (select count(*) from Orders)),
    (N'OrderItems', (select count(*) from OrderItems)),
    (N'OrderApprovalHistory', (select count(*) from OrderApprovalHistory))
) t (Tabela, Linhas);
