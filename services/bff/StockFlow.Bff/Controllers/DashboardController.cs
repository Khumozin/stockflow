using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockFlow.Bff.Clients;
using StockFlow.Bff.Models;
using StockFlow.Bff.Security;

namespace StockFlow.Bff.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = CognitoAuthenticationExtensions.StaffOrAdmin)]
public class DashboardController : ControllerBase
{
    private const int ListSize = 5;
    private const int LowStockListSize = 10;

    private readonly IInventoryClient _inventory;
    private readonly IPaymentClient _payments;

    public DashboardController(IInventoryClient inventory, IPaymentClient payments)
    {
        _inventory = inventory;
        _payments = payments;
    }

    /// <summary>
    /// One call for the whole dashboard, built from the existing Inventory and Payment endpoints so the
    /// services need nothing extra. Payments are only fetched for Admin.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<DashboardResponse>> Get(CancellationToken ct)
    {
        var isAdmin = User.IsInRole("Admin");
        var productsTask = _inventory.GetProductsAsync(ct);
        var suppliersTask = _inventory.GetSuppliersAsync(ct);
        var movementsTask = _inventory.GetStockMovementsAsync(null, ListSize, ct);
        var paymentsTask = isAdmin ? _payments.GetPaymentsAsync(ct) : Task.FromResult<List<PaymentResponse>?>(null)!;
        await Task.WhenAll(productsTask, suppliersTask, movementsTask, paymentsTask);

        var products = productsTask.Result;
        var supplierNames = suppliersTask.Result.ToDictionary(s => s.Id, s => s.Name);
        var byId = products.ToDictionary(p => p.Id);
        var lowStock = products.Where(p => p.Quantity <= p.ReorderLevel).ToList();

        return Ok(new DashboardResponse
        {
            TotalProducts = products.Count,
            TotalSuppliers = suppliersTask.Result.Count,
            TotalStockValue = products.Sum(p => p.UnitPrice * p.Quantity),
            LowStockCount = lowStock.Count,
            LowStockProducts = lowStock
                .OrderBy(p => p.Quantity)
                .ThenBy(p => p.Name)
                .Take(LowStockListSize)
                .Select(p => new LowStockProduct
                {
                    Id = p.Id,
                    Name = p.Name,
                    Sku = p.Sku,
                    Quantity = p.Quantity,
                    ReorderLevel = p.ReorderLevel,
                    SupplierName = supplierNames.GetValueOrDefault(p.SupplierId, "Unknown supplier"),
                })
                .ToList(),
            RecentMovements = movementsTask.Result.Select(m => StockMovementResponse.From(m, byId)).ToList(),
            RecentPayments = isAdmin ? paymentsTask.Result!.Take(ListSize).ToList() : null,
        });
    }
}
