using System.Globalization;
using System.Text.RegularExpressions;
using CoffeeBreak.Domain.Model.DTO.CoffeeBreak;
using CoffeeBreak.Domain.Model.Entities.CoffeeBreak;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using PdfSharp.Fonts;

namespace CoffeeBreak.Application.Orders;

/// <summary>Desenha o PDF de um pedido: cabeçalho com o logo, dados do evento, itens, total e, em outra página, o histórico.</summary>
public static class OrderPdfDocument
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("pt-BR");
    private static readonly Color HeadingColor = Color.Parse("#E5E5E5");
    private static readonly Color StripeColor = Color.Parse("#DCEEFF");
    private static readonly string Logo = LoadLogo();

    // O PDFsharp só aceita definir o resolvedor de fontes antes do primeiro uso.
    static OrderPdfDocument() => GlobalFontSettings.FontResolver ??= new ConsolasFontResolver();

    /// <param name="history">Em ordem cronológica, com as datas já no mesmo fuso.</param>
    /// <param name="issuedAt">Data e hora da emissão, já no fuso de quem lê.</param>
    /// <param name="createdAt">Data de criação do pedido, no mesmo fuso.</param>
    public static byte[] Render(OrderResponse order, IReadOnlyList<OrderHistoryItem> history, DateTime createdAt,
        DateTime issuedAt)
    {
        var document = new Document();
        document.Info.Title = order.Number;
        var normal = document.Styles[StyleNames.Normal]!;
        normal.Font.Name = "Consolas";
        normal.Font.Size = 11;

        var section = document.AddSection();
        section.PageSetup = document.DefaultPageSetup.Clone();
        section.PageSetup.PageFormat = PageFormat.A4;
        section.PageSetup.TopMargin = Unit.FromCentimeter(4);
        section.PageSetup.BottomMargin = Unit.FromCentimeter(2.5);
        section.PageSetup.LeftMargin = Unit.FromCentimeter(1.5);
        section.PageSetup.RightMargin = Unit.FromCentimeter(1.5);

        Header(section, order);
        Summary(section, order, createdAt);
        section.AddParagraph().Format.SpaceAfter = Unit.FromCentimeter(0.4);
        Items(section, order);
        History(section, history);
        Footer(section, order, issuedAt);

        var renderer = new PdfDocumentRenderer { Document = document };
        renderer.RenderDocument();
        using var stream = new MemoryStream();
        renderer.PdfDocument.Save(stream, false);
        return stream.ToArray();
    }

    private static void Header(Section section, OrderResponse order)
    {
        var table = section.Headers.Primary.AddTable();
        table.AddColumn(Unit.FromCentimeter(9));
        table.AddColumn(Unit.FromCentimeter(9));
        var row = table.AddRow();

        var image = row.Cells[0].AddImage(Logo);
        image.Width = Unit.FromCentimeter(4);
        image.LockAspectRatio = true;

        var title = row.Cells[1].AddParagraph("Coffee Break");
        title.Format.Font.Size = 18;
        title.Format.Font.Bold = true;
        title.Format.Alignment = ParagraphAlignment.Right;
        StatusBadge(row.Cells[1], order.Status);
    }

    /// <summary>Etiqueta à direita, com as mesmas cores da tela (list.css).</summary>
    private static void StatusBadge(Cell cell, OrderStatus status)
    {
        var (background, text) = status switch
        {
            OrderStatus.PendingCECOApproval => ("#F59E0B", "#111827"),
            OrderStatus.PendingSupplierApproval => ("#9333EA", "#FFFFFF"),
            OrderStatus.Approved => ("#16A34A", "#111827"),
            OrderStatus.Rejected => ("#DC2626", "#FFFFFF"),
            OrderStatus.Received => ("#2563EB", "#FFFFFF"),
            OrderStatus.Cancelled => ("#374151", "#FFFFFF"),
            _ => ("#D1D5DB", "#111827")
        };
        var badge = cell.AddParagraph(StatusName(status));
        badge.Format.Alignment = ParagraphAlignment.Center;
        badge.Format.LeftIndent = Unit.FromCentimeter(4); // o fundo ocupa só o lado direito da célula
        badge.Format.SpaceBefore = Unit.FromCentimeter(0.15);
        badge.Format.Font.Bold = true;
        badge.Format.Font.Color = Color.Parse(text);
        badge.Format.Shading.Color = Color.Parse(background);
    }

    private static void Summary(Section section, OrderResponse order, DateTime createdAt)
    {
        var table = section.AddTable();
        table.Borders.Width = 0.75;
        table.AddColumn(Unit.FromCentimeter(9));
        table.AddColumn(Unit.FromCentimeter(9));

        Pair(table, "Número", order.Number, "Data", createdAt.ToString("dd/MM/yyyy", Culture));
        Pair(table, "Unidade", order.UnitName, "Endereço", Lines(order.EventLocationName, order.EventAddress));
        // O centro de custo do projeto de origem corresponde aqui à equipe.
        Pair(table, "Equipe", order.TeamName, "Fornecedor", order.SupplierName);
        Pair(table, "Data do evento", order.EventDate?.ToString("dd/MM/yyyy", Culture),
            "Horário do evento", order.EventStartTime?.ToString("HH:mm", Culture));
    }

    private static void Pair(Table table, string leftName, string? left, string rightName, string? right)
    {
        var heading = table.AddRow();
        heading.Format.Font.Bold = true;
        heading.Shading.Color = HeadingColor;
        heading.KeepWith = 1;
        heading.Cells[0].AddParagraph(leftName);
        heading.Cells[1].AddParagraph(rightName);

        var values = table.AddRow();
        values.Cells[0].AddParagraph(left ?? string.Empty);
        values.Cells[1].AddParagraph(right ?? string.Empty);
    }

    private static void Items(Section section, OrderResponse order)
    {
        var table = section.AddTable();
        table.Borders.Width = 0.75;
        table.AddColumn(Unit.FromCentimeter(1.5)).Format.Alignment = ParagraphAlignment.Center;
        table.AddColumn(Unit.FromCentimeter(7.8));
        table.AddColumn(Unit.FromCentimeter(3.2)).Format.Alignment = ParagraphAlignment.Right;
        table.AddColumn(Unit.FromCentimeter(2)).Format.Alignment = ParagraphAlignment.Center;
        table.AddColumn(Unit.FromCentimeter(3.5)).Format.Alignment = ParagraphAlignment.Right;

        var heading = table.AddRow();
        heading.HeadingFormat = true; // repete em cada página
        heading.Format.Font.Bold = true;
        heading.Shading.Color = HeadingColor;
        string[] titles = ["Item", "Descrição", "Preço unit.", "Quant.", "Total"];
        for (var column = 0; column < titles.Length; column++)
            heading.Cells[column].AddParagraph(titles[column]);

        for (var index = 0; index < order.Items.Count; index++)
        {
            var item = order.Items[index];
            var row = table.AddRow();
            if (index % 2 == 1)
                row.Shading.Color = StripeColor;
            row.Cells[0].AddParagraph((index + 1).ToString("00", Culture));
            row.Cells[1].AddParagraph(item.ProductName);
            row.Cells[2].AddParagraph(item.UnitPrice.ToString("C", Culture));
            row.Cells[3].AddParagraph(item.Quantity.ToString(Culture));
            row.Cells[4].AddParagraph(item.TotalPrice.ToString("C", Culture));
        }

        var total = table.AddRow();
        total.Format.Font.Bold = true;
        total.Shading.Color = HeadingColor;
        total.Cells[0].MergeRight = 3;
        total.Cells[0].Format.Alignment = ParagraphAlignment.Left;
        total.Cells[0].AddParagraph("Total");
        total.Cells[4].AddParagraph(order.TotalAmount.ToString("C", Culture));
    }

    private static void History(Section section, IReadOnlyList<OrderHistoryItem> history)
    {
        section.AddPageBreak();
        var title = section.AddParagraph("Histórico de aprovação");
        title.Format.Font.Size = 14;
        title.Format.Font.Bold = true;
        title.Format.SpaceAfter = Unit.FromCentimeter(0.3);

        if (history.Count == 0)
        {
            section.AddParagraph("Nenhuma decisão registrada.");
            return;
        }

        var table = section.AddTable();
        table.Borders.Width = 0.75;
        table.AddColumn(Unit.FromCentimeter(3.2));
        table.AddColumn(Unit.FromCentimeter(4));
        table.AddColumn(Unit.FromCentimeter(4));
        table.AddColumn(Unit.FromCentimeter(6.8));

        var heading = table.AddRow();
        heading.HeadingFormat = true;
        heading.Format.Font.Bold = true;
        heading.Shading.Color = HeadingColor;
        string[] titles = ["Data e hora", "Ação", "Responsável", "Justificativa"];
        for (var column = 0; column < titles.Length; column++)
            heading.Cells[column].AddParagraph(titles[column]);

        for (var index = 0; index < history.Count; index++)
        {
            var entry = history[index];
            var row = table.AddRow();
            if (index % 2 == 1)
                row.Shading.Color = StripeColor;
            row.Cells[0].AddParagraph(entry.OccurredAt.ToString("dd/MM/yyyy HH:mm", Culture));
            row.Cells[1].AddParagraph(ActionName(entry.Action));
            if (entry.OnBehalfOfSupplier)
                row.Cells[1].AddParagraph("(em nome do fornecedor)");
            row.Cells[2].AddParagraph(entry.ActorName);
            row.Cells[3].AddParagraph(Breakable(entry.Reason));
        }
    }

    /// <summary>O MigraDoc não quebra uma palavra maior que a coluna: ela é partida para não sair da página.</summary>
    private static string Breakable(string? text)
        => Regex.Replace(text ?? string.Empty, @"\S{30}(?=\S)", "$0 ");

    /// <summary>Os mesmos nomes da tela (orders.ts).</summary>
    private static string ActionName(ApprovalAction action) => action switch
    {
        ApprovalAction.Submit => "Submissão",
        ApprovalAction.ApproveCeco => "Aprovação CECO",
        ApprovalAction.ApproveSupplier => "Aprovação do fornecedor",
        ApprovalAction.Reject => "Rejeição",
        ApprovalAction.Cancel => "Cancelamento",
        ApprovalAction.Receive => "Recebimento",
        _ => action.ToString()
    };

    private static void Footer(Section section, OrderResponse order, DateTime issuedAt)
    {
        var table = section.Footers.Primary.AddTable();
        table.AddColumn(Unit.FromCentimeter(6));
        table.AddColumn(Unit.FromCentimeter(6));
        table.AddColumn(Unit.FromCentimeter(6));
        var row = table.AddRow();

        var page = row.Cells[0].AddParagraph("Página ");
        page.AddPageField();
        page.AddText(" de ");
        page.AddNumPagesField();

        row.Cells[1].AddParagraph(order.Number).Format.Alignment = ParagraphAlignment.Center;
        row.Cells[2].AddParagraph(issuedAt.ToString("dd/MM/yyyy HH:mm", Culture)).Format.Alignment = ParagraphAlignment.Right;
    }

    private static string Lines(params string?[] values)
        => string.Join('\n', values.Where(x => !string.IsNullOrWhiteSpace(x)));

    private static string StatusName(OrderStatus status) => status switch
    {
        OrderStatus.PendingCECOApproval => "Aguardando CECO",
        OrderStatus.PendingSupplierApproval => "Aguardando fornecedor",
        OrderStatus.Approved => "Aprovado",
        OrderStatus.Rejected => "Rejeitado",
        OrderStatus.Received => "Recebido",
        OrderStatus.Cancelled => "Cancelado",
        _ => "Rascunho"
    };

    /// <summary>O logo vai embutido no assembly, no formato que o MigraDoc aceita sem arquivo em disco.</summary>
    private static string LoadLogo()
    {
        using var source = typeof(OrderPdfDocument).Assembly.GetManifestResourceStream("zurich-logo.png")!;
        using var buffer = new MemoryStream();
        source.CopyTo(buffer);
        return "base64:" + Convert.ToBase64String(buffer.ToArray());
    }

    /// <summary>Usa a Consolas instalada no Windows.</summary>
    private sealed class ConsolasFontResolver : IFontResolver
    {
        private static readonly string Fonts = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);

        public FontResolverInfo ResolveTypeface(string familyName, bool isBold, bool isItalic)
            => new(isBold ? "consolab.ttf" : "consola.ttf");

        public byte[] GetFont(string faceName) => File.ReadAllBytes(Path.Combine(Fonts, faceName));
    }
}
