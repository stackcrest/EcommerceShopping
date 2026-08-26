namespace LuxeWear.Application.DTOs.Admin;

public class DashboardStatsDto
{
    public decimal TotalSales { get; set; }
    public decimal Revenue { get; set; }
    public int Orders { get; set; }
    public int Customers { get; set; }
    public int ActiveUsers { get; set; }
    public int NewUsers { get; set; }
    public long ProductViews { get; set; }
    public decimal ConversionRate { get; set; }
    public decimal CartAbandonment { get; set; }
    public int LowStockCount { get; set; }
}

public class SalesChartDto
{
    public string Label { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public decimal Sales { get; set; }
    public int OrderCount { get; set; }
}

public class CommissionReportDto
{
    public Guid? ProductId { get; set; }
    public string? ProductName { get; set; }
    public string? BrandName { get; set; }
    public string? CategoryName { get; set; }
    public decimal TotalSales { get; set; }
    public decimal CommissionAmount { get; set; }
    public decimal AveragePercentage { get; set; }
    public int TransactionCount { get; set; }
    public DateTime From { get; set; }
    public DateTime To { get; set; }
}
