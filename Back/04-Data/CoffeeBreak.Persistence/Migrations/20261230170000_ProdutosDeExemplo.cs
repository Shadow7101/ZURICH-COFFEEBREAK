using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoffeeBreak.Persistence.Migrations;

/// <summary>
/// Fornecedores de teste e seus produtos, com as marcas e categorias que usam. Só insere o que ainda não existe,
/// para valer tanto em banco vazio quanto em banco com esses cadastros.
/// </summary>
public partial class _20261230170000_ProdutosDeExemplo : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            declare @admin uniqueidentifier = 'DA304DC7-E3FD-49E2-81C6-697A414EDE45';
            declare @unit uniqueidentifier = '7A1F0C52-3B9D-4E6A-8C41-2D5E9B7F1B01';
            declare @now datetime = getutcdate();

            insert into Brands (BrandId, Name, Description, CreatedAt, CreatedById, IsDeleted, IsActive)
            select v.Id, v.Name, v.Description, @now, @admin, 0, 1
            from (values
                (cast('0D59494B-A2C4-4036-A401-6ED326BF7853' as uniqueidentifier), N'Casa do Grão', N'Cafés especiais e acompanhamentos.'),
                (cast('3C1FEE8D-27E5-4B9A-93F3-9C34BFAD1A68' as uniqueidentifier), N'Vale Verde', N'Sucos e bebidas naturais.'),
                (cast('2FF5B639-FE1B-4A94-8A3B-32E4FA86C8F5' as uniqueidentifier), N'Forno da Serra', N'Pães, bolos e salgados.'),
                (cast('6AEEF811-CA06-45B0-9E67-621DBC296DA1' as uniqueidentifier), N'Doce Campo', N'Frutas e doces.'),
                (cast('AF591BDB-E0B9-4D70-BBD5-1D00D6FAD777' as uniqueidentifier), N'Coca-cola', cast(null as nvarchar(255))),
                (cast('6F1EB9B7-DDED-479D-A646-2B95609A9305' as uniqueidentifier), N'Minalba', cast(null as nvarchar(255))),
                (cast('76CB8691-3964-4B38-878E-494A266CCA52' as uniqueidentifier), N'Toddy', cast(null as nvarchar(255)))
            ) v (Id, Name, Description)
            where not exists (select 1 from Brands t where t.BrandId = v.Id or (t.Name = v.Name and t.IsDeleted = 0));

            insert into Categories (CategoryId, Name, Description, CreatedAt, CreatedById, IsDeleted, IsActive)
            select v.Id, v.Name, v.Description, @now, @admin, 0, 1
            from (values
                (cast('312E04F5-8FF1-4C5A-B976-7E08D8AF0DB5' as uniqueidentifier), N'Bebidas quentes', N'Café, chá e chocolate.'),
                (cast('B120079F-43E7-4389-BA21-87479196B67F' as uniqueidentifier), N'Bebidas frias', N'Sucos e águas.'),
                (cast('940138AF-69A2-41D6-AA49-156B285DD926' as uniqueidentifier), N'Salgados', N'Salgados assados e sanduíches.'),
                (cast('2B5BBBD6-A199-4A53-9DF0-BF73F062D26A' as uniqueidentifier), N'Doces e frutas', N'Bolos, doces e frutas.')
            ) v (Id, Name, Description)
            where not exists (select 1 from Categories t where t.CategoryId = v.Id or (t.Name = v.Name and t.IsDeleted = 0));

            insert into Suppliers (SupplierId, Name, LegalName, Cnpj, Email, Description, CreatedAt, CreatedById, IsDeleted, IsActive)
            select v.Id, v.Name, v.LegalName, v.Cnpj, v.Email, N'Criado para testes.', @now, @admin, 0, 1
            from (values
                (cast('975EB7A1-1116-4DFC-8200-172B841CFF46' as uniqueidentifier), N'Fornecedor de Teste 01', N'Fornecedor de Teste 01 Ltda', N'11222333000181', N'pedidos.fornecedor@example01.com'),
                (cast('455121AE-2D80-49DA-BF6C-28F6223C4A93' as uniqueidentifier), N'Fornecedor de Teste 02', N'Fornecedor de Teste 02 Ltda', N'56215999000140', N'pedidos.fornecedor@example02.com')
            ) v (Id, Name, LegalName, Cnpj, Email)
            where not exists (select 1 from Suppliers s where s.SupplierId = v.Id or (s.Cnpj = v.Cnpj and s.IsDeleted = 0));

            -- Os dois atendem a unidade do seed.
            insert into SupplierUnits (SupplierId, UnitId, CreatedAt, CreatedById)
            select s.SupplierId, u.UnitId, @now, @admin
            from Suppliers s
            join BusinessUnits u on u.UnitId = @unit
            where s.SupplierId in ('975EB7A1-1116-4DFC-8200-172B841CFF46', '455121AE-2D80-49DA-BF6C-28F6223C4A93') and s.IsDeleted = 0
                and not exists (select 1 from SupplierUnits x where x.SupplierId = s.SupplierId and x.UnitId = u.UnitId);

            -- Medida: 1 unidade, 2 pacote, 3 bandeja, 4 litro.
            insert into Products (ProductId, SupplierId, BrandId, CategoryId, Name, Description, UnitPrice, QuantityPerPerson,
                                  UnitOfMeasure, CreatedAt, CreatedById, IsDeleted, IsActive)
            select v.Id, v.SupplierId, b.BrandId, c.CategoryId, v.Name, v.Description, v.Price, v.PerPerson, v.Measure, @now, @admin, 0, 1
            from (values
                ('C1C76188-A561-41FB-BF11-32BCE48E4BBD', '975EB7A1-1116-4DFC-8200-172B841CFF46', N'Água mineral 500 ml', N'Sem gás.', N'Vale Verde', N'Bebidas frias', 3.50, 2, 1),
                ('B731B6DD-F9FC-418B-AA47-F7BA66E499C2', '975EB7A1-1116-4DFC-8200-172B841CFF46', N'Bolo caseiro', N'Bandeja com 12 fatias.', N'Forno da Serra', N'Doces e frutas', 45.00, 1, 3),
                ('226A0D11-60B3-4F3A-840F-E02F8D85A787', '975EB7A1-1116-4DFC-8200-172B841CFF46', N'Café coado', N'Garrafa térmica de 1 litro.', N'Casa do Grão', N'Bebidas quentes', 28.00, 1, 4),
                ('891F67C2-5574-466B-B712-A1EBDBAC06F2', '975EB7A1-1116-4DFC-8200-172B841CFF46', N'Chá de ervas', N'Garrafa térmica de 1 litro.', N'Casa do Grão', N'Bebidas quentes', 22.00, 1, 4),
                ('AF94D2B0-8340-417E-8B86-EDCDB8442B84', '975EB7A1-1116-4DFC-8200-172B841CFF46', N'Frutas da estação', N'Bandeja para 10 pessoas.', N'Doce Campo', N'Doces e frutas', 65.00, 1, 3),
                ('DD05790B-27A6-4980-A18C-7B38749E6722', '975EB7A1-1116-4DFC-8200-172B841CFF46', N'Mini sanduíche natural', N'Frango ou vegetariano.', N'Forno da Serra', N'Salgados', 7.90, 2, 1),
                ('31AAF74C-49E4-4922-BB74-730A8E57CEF7', '975EB7A1-1116-4DFC-8200-172B841CFF46', N'Pão de queijo', N'Unidade de 40 g.', N'Forno da Serra', N'Salgados', 2.80, 4, 1),
                ('A7562CAD-90B9-459F-8BAA-C5B491875C64', '975EB7A1-1116-4DFC-8200-172B841CFF46', N'Suco de laranja', N'Suco natural, 1 litro.', N'Vale Verde', N'Bebidas frias', 18.50, 1, 4),
                ('593DC35B-CEE5-4439-8A95-544B8D977B0F', '975EB7A1-1116-4DFC-8200-172B841CFF46', N'Café descafeinado', N'Garrafa térmica de 1 litro.', N'Casa do Grão', N'Bebidas quentes', 30.00, 1, 4),
                ('8EC3AE59-56D1-4AAC-8B39-19FCF46EB49A', '975EB7A1-1116-4DFC-8200-172B841CFF46', N'Café com leite', N'Garrafa térmica de 1 litro.', N'Casa do Grão', N'Bebidas quentes', 32.00, 1, 4),
                ('0713629E-5785-4EDA-8A6E-E24E76D1BECE', '975EB7A1-1116-4DFC-8200-172B841CFF46', N'Chocolate quente', N'Garrafa térmica de 1 litro.', N'Casa do Grão', N'Bebidas quentes', 34.00, 1, 4),
                ('F801784C-A776-45BB-83CC-CAA5983E08A6', '975EB7A1-1116-4DFC-8200-172B841CFF46', N'Chá mate quente', N'Garrafa térmica de 1 litro.', N'Casa do Grão', N'Bebidas quentes', 22.00, 1, 4),
                ('50E7DF99-B46E-4010-862C-F54EF2758D46', '975EB7A1-1116-4DFC-8200-172B841CFF46', N'Suco de uva integral', N'Suco integral, 1 litro.', N'Vale Verde', N'Bebidas frias', 21.00, 1, 4),
                ('99EF9CBD-2A42-40D8-8372-F2110C1F8C94', '975EB7A1-1116-4DFC-8200-172B841CFF46', N'Suco de maracujá', N'Suco natural, 1 litro.', N'Vale Verde', N'Bebidas frias', 19.00, 1, 4),
                ('7D43D32C-1E6A-4FAD-8426-2F36F0CAC7FB', '975EB7A1-1116-4DFC-8200-172B841CFF46', N'Água mineral com gás 500 ml', N'Com gás.', N'Vale Verde', N'Bebidas frias', 3.80, 2, 1),
                ('7C66CE73-A270-415B-8470-6CEA257B76E0', '975EB7A1-1116-4DFC-8200-172B841CFF46', N'Água de coco 330 ml', N'Natural.', N'Vale Verde', N'Bebidas frias', 6.50, 2, 1),
                ('CCA4E9CA-0A49-4DA2-807D-867DFDA11A92', '975EB7A1-1116-4DFC-8200-172B841CFF46', N'Croissant de queijo', N'Unidade de 60 g.', N'Forno da Serra', N'Salgados', 6.90, 2, 1),
                ('83767037-0414-41FD-8408-A322BAC53062', '975EB7A1-1116-4DFC-8200-172B841CFF46', N'Empada de frango', N'Unidade de 50 g.', N'Forno da Serra', N'Salgados', 5.50, 3, 1),
                ('3CD0881B-5F4D-4A97-8748-4B2085FD70E3', '975EB7A1-1116-4DFC-8200-172B841CFF46', N'Quiche de alho-poró', N'Unidade individual.', N'Forno da Serra', N'Salgados', 8.50, 2, 1),
                ('77AA7A03-F5CB-41B3-82D9-DC339C6CC064', '975EB7A1-1116-4DFC-8200-172B841CFF46', N'Esfiha de carne', N'Unidade de 50 g.', N'Forno da Serra', N'Salgados', 4.80, 3, 1),
                ('4EFD830C-6ACF-47AC-8F49-E8E36C6965F3', '975EB7A1-1116-4DFC-8200-172B841CFF46', N'Enroladinho de presunto e queijo', N'Unidade de 50 g.', N'Forno da Serra', N'Salgados', 4.50, 3, 1),
                ('FE330451-C44B-49BF-8013-6A3568097C76', '975EB7A1-1116-4DFC-8200-172B841CFF46', N'Torta salgada de legumes', N'Bandeja com 12 pedaços.', N'Forno da Serra', N'Salgados', 58.00, 1, 3),
                ('545A44D3-94B8-48A9-8FF4-CDC6C2E7481F', '975EB7A1-1116-4DFC-8200-172B841CFF46', N'Bolo de cenoura com chocolate', N'Bandeja com 12 fatias.', N'Forno da Serra', N'Doces e frutas', 52.00, 1, 3),
                ('DF2A1191-0B5B-44FA-8C34-7409C1C284F2', '975EB7A1-1116-4DFC-8200-172B841CFF46', N'Mini brownie', N'Unidade de 30 g.', N'Doce Campo', N'Doces e frutas', 4.20, 2, 1),
                ('B73A7E8E-DA78-46F5-8F1E-EFD32CBA797C', '975EB7A1-1116-4DFC-8200-172B841CFF46', N'Cookie de aveia', N'Pacote com 6 unidades.', N'Doce Campo', N'Doces e frutas', 12.00, 1, 2),
                ('570AA1B9-9610-4B23-851A-340103ECDCC6', '975EB7A1-1116-4DFC-8200-172B841CFF46', N'Salada de frutas', N'Pote individual de 200 ml.', N'Doce Campo', N'Doces e frutas', 9.50, 1, 1),
                ('1240F89C-67E4-45B2-8611-D9248393F9A9', '975EB7A1-1116-4DFC-8200-172B841CFF46', N'Iogurte com granola', N'Pote individual de 150 ml.', N'Doce Campo', N'Doces e frutas', 8.90, 1, 1),
                ('86F69E14-CEC2-4295-88D3-E941FD24F940', '975EB7A1-1116-4DFC-8200-172B841CFF46', N'Brigadeiro gourmet', N'Unidade de 20 g.', N'Doce Campo', N'Doces e frutas', 3.20, 3, 1),
                ('D8383000-6A9C-429E-AA82-A491CDD809B1', '455121AE-2D80-49DA-BF6C-28F6223C4A93', N'Agua Mineral 500 ML', null, N'Minalba', N'Bebidas frias', 6.50, 1, 1),
                ('6218C9BA-B050-4425-A3A1-C322BD5CFFFA', '455121AE-2D80-49DA-BF6C-28F6223C4A93', N'Barra de chocolate com amendoim', null, N'Forno da Serra', N'Doces e frutas', 8.90, 3, 1),
                ('2CC97359-64DA-4795-8357-80D6514234A9', '455121AE-2D80-49DA-BF6C-28F6223C4A93', N'Coca-cola de 350 ml', null, N'Coca-cola', N'Bebidas frias', 7.50, 4, 1),
                ('0F479645-471D-48B6-AD0D-945A5C8E9AC5', '455121AE-2D80-49DA-BF6C-28F6223C4A93', N'Coxinha de frango', N'Coxinha', N'Casa do Grão', N'Salgados', 2.50, 4, 1),
                ('9D6A8B66-8E71-4829-AEF4-CF2689E4C58E', '455121AE-2D80-49DA-BF6C-28F6223C4A93', N'Fanta Laranja 350 ml', null, N'Coca-cola', N'Bebidas frias', 7.90, 4, 1),
                ('F032CEA9-BE7A-4E2B-9F45-BF8EAA4E91C2', '455121AE-2D80-49DA-BF6C-28F6223C4A93', N'Kibe com cremili', N'Kibe 300 mg', N'Casa do Grão', N'Salgados', 3.50, 4, 1),
                ('C7B403F4-C88B-4155-9B87-B3B043410DBE', '455121AE-2D80-49DA-BF6C-28F6223C4A93', N'Pão de queijo', N'Pão de queijo', N'Casa do Grão', N'Salgados', 5.20, 4, 1),
                ('9D98988C-3E5A-40CC-B3EF-8618EB6FABD0', '455121AE-2D80-49DA-BF6C-28F6223C4A93', N'Todynho 250 ml', null, N'Toddy', N'Bebidas frias', 7.60, 8, 1),
                ('E2D9FBB4-85CE-47FE-8E4A-B7FB4076B0BA', '455121AE-2D80-49DA-BF6C-28F6223C4A93', N'Coca-cola Zero 350 ml', N'Lata.', N'Coca-cola', N'Bebidas frias', 7.50, 4, 1),
                ('FF0E794B-9D3A-4D8B-83FD-76BA0CE32F12', '455121AE-2D80-49DA-BF6C-28F6223C4A93', N'Guaraná 350 ml', N'Lata.', N'Coca-cola', N'Bebidas frias', 6.90, 4, 1),
                ('B0845863-188E-4B95-83EA-C528181CF07B', '455121AE-2D80-49DA-BF6C-28F6223C4A93', N'Sprite 350 ml', N'Lata.', N'Coca-cola', N'Bebidas frias', 6.90, 4, 1),
                ('3A3EB5BB-011E-47B7-871C-049DE486A575', '455121AE-2D80-49DA-BF6C-28F6223C4A93', N'Fanta Uva 350 ml', N'Lata.', N'Coca-cola', N'Bebidas frias', 7.90, 4, 1),
                ('93F1DC27-9476-49BC-8DCD-87E8DB1ECB6C', '455121AE-2D80-49DA-BF6C-28F6223C4A93', N'Coca-cola 2 litros', N'Garrafa.', N'Coca-cola', N'Bebidas frias', 16.00, 1, 1),
                ('3D066069-0C99-4465-844F-176E9AA95EE7', '455121AE-2D80-49DA-BF6C-28F6223C4A93', N'Água mineral com gás 500 ml', N'Com gás.', N'Minalba', N'Bebidas frias', 6.90, 1, 1),
                ('707C5AA1-165E-45C5-8ABC-D2044D0AC648', '455121AE-2D80-49DA-BF6C-28F6223C4A93', N'Água mineral 1,5 litro', N'Sem gás.', N'Minalba', N'Bebidas frias', 9.50, 1, 1),
                ('FCB8DA5B-11B1-4664-8707-A9982B7BDB39', '455121AE-2D80-49DA-BF6C-28F6223C4A93', N'Achocolatado zero lactose 250 ml', N'Caixinha.', N'Toddy', N'Bebidas frias', 8.40, 4, 1),
                ('58ABA165-E1D1-476D-805E-F385AEC80FDA', '455121AE-2D80-49DA-BF6C-28F6223C4A93', N'Risole de queijo', N'Unidade de 40 g.', N'Casa do Grão', N'Salgados', 2.70, 4, 1),
                ('9EFEBB60-A8F6-48BB-8247-2BCA3144FC21', '455121AE-2D80-49DA-BF6C-28F6223C4A93', N'Bolinha de queijo', N'Unidade de 25 g.', N'Casa do Grão', N'Salgados', 2.20, 4, 1),
                ('88EB2BA0-EF7A-4E14-84C7-5FCB6C1D2A26', '455121AE-2D80-49DA-BF6C-28F6223C4A93', N'Empada de palmito', N'Unidade de 50 g.', N'Casa do Grão', N'Salgados', 4.90, 4, 1),
                ('23DE2BBF-0F09-4ADF-82D2-F755A3334150', '455121AE-2D80-49DA-BF6C-28F6223C4A93', N'Esfiha de carne', N'Unidade de 50 g.', N'Casa do Grão', N'Salgados', 4.50, 4, 1),
                ('52257584-C355-4B6F-8CE2-BEB6C927BA4E', '455121AE-2D80-49DA-BF6C-28F6223C4A93', N'Enroladinho de salsicha', N'Unidade de 40 g.', N'Casa do Grão', N'Salgados', 3.00, 4, 1),
                ('85FB04CC-00CE-4AA1-8BC5-F7C69A36E53E', '455121AE-2D80-49DA-BF6C-28F6223C4A93', N'Pastel assado de frango', N'Unidade de 50 g.', N'Casa do Grão', N'Salgados', 4.20, 4, 1),
                ('F122DFC4-5BF0-491E-8112-B9BFA971220D', '455121AE-2D80-49DA-BF6C-28F6223C4A93', N'Barra de cereal', N'Unidade de 25 g.', N'Forno da Serra', N'Doces e frutas', 3.90, 3, 1),
                ('7B866D90-C348-4426-8BF9-115E29D7277A', '455121AE-2D80-49DA-BF6C-28F6223C4A93', N'Barra de chocolate ao leite', N'Unidade de 40 g.', N'Forno da Serra', N'Doces e frutas', 7.90, 3, 1),
                ('AF5C9831-1E84-417C-87A0-7C84ADED9C0F', '455121AE-2D80-49DA-BF6C-28F6223C4A93', N'Bolo de chocolate', N'Bandeja com 12 fatias.', N'Forno da Serra', N'Doces e frutas', 48.00, 1, 3),
                ('49EDF64B-29E5-40BA-8FFF-F2430D4D3144', '455121AE-2D80-49DA-BF6C-28F6223C4A93', N'Sonho de creme', N'Unidade de 60 g.', N'Forno da Serra', N'Doces e frutas', 6.50, 2, 1),
                ('DBC9A49A-485C-44F8-8E39-FEC87600F505', '455121AE-2D80-49DA-BF6C-28F6223C4A93', N'Rosquinha de coco', N'Pacote com 200 g.', N'Forno da Serra', N'Doces e frutas', 9.80, 1, 2),
                ('82F243F2-9EFA-4F6F-83B7-868DC69F4B27', '455121AE-2D80-49DA-BF6C-28F6223C4A93', N'Brigadeiro', N'Unidade de 20 g.', N'Forno da Serra', N'Doces e frutas', 2.50, 4, 1)
            ) v (Id, SupplierId, Name, Description, Brand, Category, Price, PerPerson, Measure)
            join Suppliers s on s.SupplierId = v.SupplierId and s.IsDeleted = 0
            join Brands b on b.Name = v.Brand and b.IsDeleted = 0
            join Categories c on c.Name = v.Category and c.IsDeleted = 0
            where not exists (select 1 from Products p
                where p.ProductId = v.Id or (p.SupplierId = v.SupplierId and p.Name = v.Name and p.IsDeleted = 0));
            """);
    }

    /// <summary>Remove só os produtos acrescentados que nenhum pedido usa; o restante pode ser anterior à migration.</summary>
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            delete p from Products p
            where p.ProductId in (
                '593DC35B-CEE5-4439-8A95-544B8D977B0F',
                '8EC3AE59-56D1-4AAC-8B39-19FCF46EB49A',
                '0713629E-5785-4EDA-8A6E-E24E76D1BECE',
                'F801784C-A776-45BB-83CC-CAA5983E08A6',
                '50E7DF99-B46E-4010-862C-F54EF2758D46',
                '99EF9CBD-2A42-40D8-8372-F2110C1F8C94',
                '7D43D32C-1E6A-4FAD-8426-2F36F0CAC7FB',
                '7C66CE73-A270-415B-8470-6CEA257B76E0',
                'CCA4E9CA-0A49-4DA2-807D-867DFDA11A92',
                '83767037-0414-41FD-8408-A322BAC53062',
                '3CD0881B-5F4D-4A97-8748-4B2085FD70E3',
                '77AA7A03-F5CB-41B3-82D9-DC339C6CC064',
                '4EFD830C-6ACF-47AC-8F49-E8E36C6965F3',
                'FE330451-C44B-49BF-8013-6A3568097C76',
                '545A44D3-94B8-48A9-8FF4-CDC6C2E7481F',
                'DF2A1191-0B5B-44FA-8C34-7409C1C284F2',
                'B73A7E8E-DA78-46F5-8F1E-EFD32CBA797C',
                '570AA1B9-9610-4B23-851A-340103ECDCC6',
                '1240F89C-67E4-45B2-8611-D9248393F9A9',
                '86F69E14-CEC2-4295-88D3-E941FD24F940',
                'E2D9FBB4-85CE-47FE-8E4A-B7FB4076B0BA',
                'FF0E794B-9D3A-4D8B-83FD-76BA0CE32F12',
                'B0845863-188E-4B95-83EA-C528181CF07B',
                '3A3EB5BB-011E-47B7-871C-049DE486A575',
                '93F1DC27-9476-49BC-8DCD-87E8DB1ECB6C',
                '3D066069-0C99-4465-844F-176E9AA95EE7',
                '707C5AA1-165E-45C5-8ABC-D2044D0AC648',
                'FCB8DA5B-11B1-4664-8707-A9982B7BDB39',
                '58ABA165-E1D1-476D-805E-F385AEC80FDA',
                '9EFEBB60-A8F6-48BB-8247-2BCA3144FC21',
                '88EB2BA0-EF7A-4E14-84C7-5FCB6C1D2A26',
                '23DE2BBF-0F09-4ADF-82D2-F755A3334150',
                '52257584-C355-4B6F-8CE2-BEB6C927BA4E',
                '85FB04CC-00CE-4AA1-8BC5-F7C69A36E53E',
                'F122DFC4-5BF0-491E-8112-B9BFA971220D',
                '7B866D90-C348-4426-8BF9-115E29D7277A',
                'AF5C9831-1E84-417C-87A0-7C84ADED9C0F',
                '49EDF64B-29E5-40BA-8FFF-F2430D4D3144',
                'DBC9A49A-485C-44F8-8E39-FEC87600F505',
                '82F243F2-9EFA-4F6F-83B7-868DC69F4B27'
            ) and not exists (select 1 from OrderItems i where i.ProductId = p.ProductId);
            """);
    }
}
