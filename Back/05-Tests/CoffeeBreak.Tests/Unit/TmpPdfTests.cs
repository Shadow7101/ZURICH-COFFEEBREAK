using CoffeeBreak.Application.Orders;
using CoffeeBreak.Domain.Model.DTO.CoffeeBreak;
using CoffeeBreak.Domain.Model.Entities.CoffeeBreak;
namespace CoffeeBreak.Tests.Unit;
public class TmpPdfTests
{
    [Xunit.Fact]
    public void Tmp()
    {
        foreach (var status in new[] { OrderStatus.PendingSupplierApproval, OrderStatus.Cancelled })
            File.WriteAllBytes("C:/Users/wilso/AppData/Local/Temp/claude/s/103895636851/scratchpad/status-" + (int)status + ".pdf", OrderPdfDocument.Render(new OrderResponse
            {
                Number = "CB-2026-000001", Status = status, UnitName = "Unidade",
                Items = [new OrderItemResponse { ProductName = "Pão de queijo", Quantity = 60, UnitPrice = 4.5m, TotalPrice = 270m }]
            }, DateTime.Now, DateTime.Now));
    }
}
