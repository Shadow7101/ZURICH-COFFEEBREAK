using System.Globalization;
using System.Text.RegularExpressions;
using CoffeeBreak.Domain.Model.DTO.CoffeeBreak;
using CoffeeBreak.Domain.Model.Entities.CoffeeBreak;

namespace CoffeeBreak.Domain.Model.More;

/// <summary>O que o arquivo pede para um produto, já conferido.</summary>
public record ProductValues(
    string Name, Guid BrandId, Guid CategoryId, decimal UnitPrice, UnitOfMeasure UnitOfMeasure, int QuantityPerPerson,
    string? Description, bool IsActive);

/// <summary>Uma linha analisada: o resultado exibido e, quando há o que gravar, os valores.</summary>
public class PlannedRow
{
    public ProductImportRow Row { get; } = new();
    public ProductValues? Values { get; set; }
    internal bool Keyless { get; set; }
    internal bool Renames { get; set; }
}

/// <summary>Quem importa e o que existe no momento da análise.</summary>
public record ProductSheetContext(
    IReadOnlyList<Product> Products, IReadOnlyList<Brand> Brands, IReadOnlyList<Category> Categories,
    IReadOnlyDictionary<int, Guid> AlreadyCreated, bool CanCreate, bool CanUpdate, bool IsSupplierUser);

/// <summary>
/// A planilha de produtos de um fornecedor: as colunas, a exportação e a análise da importação. Não grava nada.
/// </summary>
public static partial class ProductSheet
{
    private const string KeyColumn = "Chave", VersionColumn = "Versão", NameColumn = "Nome", BrandColumn = "Marca",
        CategoryColumn = "Categoria", PriceColumn = "Preço", UnitColumn = "Unidade de medida",
        LimitColumn = "Limite por participante", DescriptionColumn = "Descrição", ActiveColumn = "Ativo";

    private static readonly string[] Columns =
        [KeyColumn, VersionColumn, NameColumn, BrandColumn, CategoryColumn, PriceColumn, UnitColumn, LimitColumn, DescriptionColumn, ActiveColumn];

    private static readonly string[] Required = [KeyColumn, VersionColumn, NameColumn, BrandColumn, CategoryColumn, PriceColumn];

    private static readonly Dictionary<UnitOfMeasure, string> Units = new()
    {
        [UnitOfMeasure.Unit] = "Unidade",
        [UnitOfMeasure.Package] = "Pacote",
        [UnitOfMeasure.Tray] = "Bandeja",
        [UnitOfMeasure.Liter] = "Litro"
    };

    /// <summary>Os produtos precisam vir com marca e categoria carregadas.</summary>
    public static byte[] Export(IEnumerable<Product> products)
        => Csv.Write(new[] { Columns }.Concat(products.Select(x => new[]
        {
            x.Id.ToString(), Convert.ToBase64String(x.RowVersion), x.Name, x.Brand!.Name, x.Category!.Name,
            Price(x.UnitPrice), Units[x.UnitOfMeasure], x.QuantityPerPerson.ToString(CultureInfo.InvariantCulture),
            x.Description ?? string.Empty, YesNo(x.IsActive)
        })));

    public static List<PlannedRow> Analyze(byte[] content, ProductSheetContext context)
    {
        var lines = Csv.Read(content);
        var columns = ReadHeader(lines.FirstOrDefault() ?? []);
        var byId = context.Products.ToDictionary(x => x.Id);
        var byName = context.Products.Where(x => !x.IsDeleted)
            .GroupBy(x => Csv.Key(x.Name)).ToDictionary(x => x.Key, x => x.First());

        var planned = new List<PlannedRow>();
        for (var i = 1; i < lines.Count; i++)
        {
            var cells = lines[i];
            if (cells.All(string.IsNullOrWhiteSpace))
                continue;
            planned.Add(AnalyzeRow(i + 1, cells, columns, byId, byName, context));
        }
        if (planned.Count == 0)
            throw new BusinessException("O arquivo não tem nenhuma linha de produto.");

        MarkRepetitions(planned);
        return planned;
    }

    private static Dictionary<string, int> ReadHeader(List<string> header)
    {
        var known = Columns.ToDictionary(Csv.HeaderKey);
        var columns = new Dictionary<string, int>();
        for (var i = 0; i < header.Count; i++)
        {
            if (!known.TryGetValue(Csv.HeaderKey(header[i]), out var column))
                throw new BusinessException($"Coluna desconhecida no arquivo: \"{header[i]}\". Use o arquivo exportado como modelo.");
            if (!columns.TryAdd(column, i))
                throw new BusinessException($"Coluna repetida no arquivo: \"{column}\".");
        }

        var missing = Required.Where(x => !columns.ContainsKey(x)).ToList();
        if (missing.Count > 0)
            throw new BusinessException($"Faltam colunas no arquivo: {string.Join(", ", missing)}. Use o arquivo exportado como modelo.");
        return columns;
    }

    private static PlannedRow AnalyzeRow(int line, List<string> cells, Dictionary<string, int> columns,
        Dictionary<Guid, Product> byId, Dictionary<string, Product> byName, ProductSheetContext context)
    {
        var planned = new PlannedRow();
        var row = planned.Row;
        row.Line = line;
        row.Status = ProductImportStatus.Invalid;

        if (cells.Count != columns.Values.Count)
        {
            row.Messages.Add("A linha tem um número de colunas diferente do cabeçalho.");
            return planned;
        }

        // Nulo: a coluna não veio no arquivo, e o valor atual é mantido.
        string? Cell(string column) => columns.TryGetValue(column, out var i) ? cells[i].Trim() : null;

        var key = Cell(KeyColumn)!;
        var name = Cell(NameColumn)!;
        row.Name = name;
        planned.Keyless = key.Length == 0;

        // A chave informada tem de ser de um produto deste fornecedor: chave desconhecida nunca vira cadastro novo.
        Product? current = null;
        if (!planned.Keyless)
        {
            if (!Guid.TryParse(key, out var id) || !byId.TryGetValue(id, out current))
            {
                row.Messages.Add("Chave inválida ou de um produto que não é deste fornecedor. Para cadastrar um produto novo, deixe a chave em branco.");
                return planned;
            }
            row.ProductId = current.Id;
            if (current.IsDeleted)
            {
                row.Messages.Add("O produto desta chave foi excluído e não é recriado.");
                return planned;
            }
        }
        else if (context.AlreadyCreated.TryGetValue(line, out var created) && byId.ContainsKey(created))
        {
            row.ProductId = created;
            row.Status = ProductImportStatus.Unchanged;
            row.Messages.Add("Já cadastrado por uma importação anterior deste mesmo arquivo.");
            return planned;
        }

        var errors = row.Messages;
        if (name.Length is < 2 or > 150)
            errors.Add("O nome deve ter de 2 a 150 caracteres.");

        // Sem a chave, o nome é o que indica um produto já cadastrado.
        var existing = current ?? (byName.TryGetValue(Csv.Key(name), out var found) ? found : null);

        var brand = Find(context.Brands, Cell(BrandColumn)!, x => x.Name);
        if (brand == null || (!brand.IsActive && brand.Id != existing?.BrandId))
            errors.Add($"Marca inexistente ou inativa: \"{Cell(BrandColumn)}\".");
        var category = Find(context.Categories, Cell(CategoryColumn)!, x => x.Name);
        if (category == null || (!category.IsActive && category.Id != existing?.CategoryId))
            errors.Add($"Categoria inexistente ou inativa: \"{Cell(CategoryColumn)}\".");

        if (!TryPrice(Cell(PriceColumn)!, out var price))
            errors.Add("Preço inválido. Use um valor de 0 a 9999999,99, com até duas casas.");

        var unit = existing?.UnitOfMeasure ?? UnitOfMeasure.Unit;
        var unitText = Cell(UnitColumn);
        if (!string.IsNullOrEmpty(unitText))
        {
            var match = Units.Where(x => Csv.HeaderKey(x.Value) == Csv.HeaderKey(unitText)).ToList();
            if (match.Count == 1)
                unit = match[0].Key;
            else
                errors.Add($"Unidade de medida inválida. Use {string.Join(", ", Units.Values)}.");
        }

        var limit = existing?.QuantityPerPerson ?? 1;
        var limitText = Cell(LimitColumn);
        if (!string.IsNullOrEmpty(limitText))
        {
            if (!int.TryParse(limitText, NumberStyles.None, CultureInfo.InvariantCulture, out var informed) || informed is < 1 or > 1000)
                errors.Add("O limite por participante deve ser um número de 1 a 1000.");
            else if (!context.IsSupplierUser)
                limit = informed;
        }

        var description = existing?.Description;
        var descriptionText = Cell(DescriptionColumn);
        if (descriptionText != null)
            description = descriptionText.Length == 0 ? null : Lines(descriptionText);
        if (description?.Length > 2000)
            errors.Add("A descrição deve ter no máximo 2000 caracteres.");

        var active = existing?.IsActive ?? true;
        var activeText = Cell(ActiveColumn);
        if (!string.IsNullOrEmpty(activeText))
        {
            switch (Csv.HeaderKey(activeText))
            {
                case "SIM": active = true; break;
                case "NAO": active = false; break;
                default: errors.Add("A coluna Ativo aceita Sim ou Não."); break;
            }
        }

        if (errors.Count > 0)
            return planned;

        var values = new ProductValues(name, brand!.Id, category!.Id, price, unit, limit, description, active);
        if (existing == null)
        {
            if (!context.CanCreate)
            {
                errors.Add("Você não tem permissão para cadastrar produtos.");
                return planned;
            }
            row.Status = ProductImportStatus.New;
            planned.Values = values;
            if (byId.Values.Any(x => x.IsDeleted && Csv.Key(x.Name) == Csv.Key(name)))
                errors.Add("Há um produto excluído com este nome; será cadastrado um novo.");
            return planned;
        }

        var changes = Compare(existing, values, context);
        if (planned.Keyless)
        {
            row.ProductId = existing.Id;
            if (changes.Count == 0)
            {
                row.Status = ProductImportStatus.Unchanged;
                errors.Add("Já cadastrado com os mesmos dados.");
            }
            else
            {
                row.Status = ProductImportStatus.Duplicate;
                errors.Add("Já existe um produto com este nome. Para alterá-lo, use a linha exportada, que tem a chave.");
            }
            return planned;
        }

        if (changes.Count == 0)
        {
            row.Status = ProductImportStatus.Unchanged;
            return planned;
        }

        if (Cell(VersionColumn) != Convert.ToBase64String(existing.RowVersion))
            errors.Add("O produto foi alterado depois da exportação (ou a versão foi apagada). Exporte novamente.");
        else if (!context.CanUpdate)
            errors.Add("Você não tem permissão para alterar produtos.");
        else if (byName.TryGetValue(Csv.Key(name), out var owner) && owner.Id != existing.Id)
        {
            row.Status = ProductImportStatus.Duplicate;
            errors.Add("Outro produto do fornecedor já tem este nome.");
        }
        else
        {
            row.Status = ProductImportStatus.Update;
            row.Changes = changes;
            planned.Values = values;
            planned.Renames = Csv.Key(name) != Csv.Key(existing.Name);
        }
        return planned;
    }

    /// <summary>A mesma chave ou o mesmo nome em mais de uma linha: não há como saber qual vale.</summary>
    private static void MarkRepetitions(List<PlannedRow> planned)
    {
        foreach (var group in planned.Where(x => !x.Keyless && x.Row.ProductId != null).GroupBy(x => x.Row.ProductId).Where(x => x.Count() > 1))
            foreach (var item in group)
                Reject(item, ProductImportStatus.Invalid, "A mesma chave aparece em mais de uma linha.");

        foreach (var group in planned.Where(x => x.Row.Name.Length > 0).GroupBy(x => Csv.Key(x.Row.Name)).Where(x => x.Count() > 1))
            foreach (var item in group.Where(x => x.Row.Status != ProductImportStatus.Invalid && (x.Keyless || x.Renames)))
                Reject(item, ProductImportStatus.Duplicate, "O mesmo nome aparece em mais de uma linha.");
    }

    private static void Reject(PlannedRow item, ProductImportStatus status, string message)
    {
        item.Row.Status = status;
        item.Row.Changes = [];
        item.Row.Messages = [message];
        item.Values = null;
    }

    private static List<ProductFieldChange> Compare(Product current, ProductValues values, ProductSheetContext context)
    {
        var changes = new List<ProductFieldChange>();

        void Add(string field, string from, string to)
        {
            if (from != to)
                changes.Add(new ProductFieldChange(field, from, to));
        }

        string Brand(Guid id) => context.Brands.FirstOrDefault(x => x.Id == id)?.Name ?? string.Empty;
        string Category(Guid id) => context.Categories.FirstOrDefault(x => x.Id == id)?.Name ?? string.Empty;

        Add(NameColumn, current.Name, values.Name);
        if (current.BrandId != values.BrandId)
            Add(BrandColumn, Brand(current.BrandId), Brand(values.BrandId));
        if (current.CategoryId != values.CategoryId)
            Add(CategoryColumn, Category(current.CategoryId), Category(values.CategoryId));
        Add(PriceColumn, Price(current.UnitPrice), Price(values.UnitPrice));
        Add(UnitColumn, Units[current.UnitOfMeasure], Units[values.UnitOfMeasure]);
        Add(LimitColumn, current.QuantityPerPerson.ToString(CultureInfo.InvariantCulture),
            values.QuantityPerPerson.ToString(CultureInfo.InvariantCulture));
        Add(DescriptionColumn, Lines(current.Description ?? string.Empty), values.Description ?? string.Empty);
        Add(ActiveColumn, YesNo(current.IsActive), YesNo(values.IsActive));
        return changes;
    }

    private static T? Find<T>(IEnumerable<T> items, string name, Func<T, string> of) where T : class
        => items.FirstOrDefault(x => Csv.Key(of(x)) == Csv.Key(name));

    private static string Lines(string text) => text.Replace("\r\n", "\n").Replace('\r', '\n').Trim();

    private static string Price(decimal value) => value.ToString("F2", CultureInfo.InvariantCulture).Replace('.', ',');

    private static string YesNo(bool value) => value ? "Sim" : "Não";

    /// <summary>"1234,5", "1.234,50", "R$ 1.234" e "1234.50".</summary>
    public static bool TryPrice(string text, out decimal price)
    {
        price = 0;
        var value = text.Replace("R$", string.Empty).Replace(" ", string.Empty).Replace("\u00A0", string.Empty);
        if (value.Contains(',') || Thousands().IsMatch(value))
            value = value.Replace(".", string.Empty).Replace(',', '.');
        return Decimal().IsMatch(value)
            && decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out price)
            && price <= 9_999_999.99m;
    }

    [GeneratedRegex(@"^\d{1,3}(\.\d{3})+$")]
    private static partial Regex Thousands();

    [GeneratedRegex(@"^\d+(\.\d{1,2})?$")]
    private static partial Regex Decimal();
}
