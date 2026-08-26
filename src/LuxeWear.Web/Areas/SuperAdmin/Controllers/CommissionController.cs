using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using LuxeWear.Domain.Entities.Finance;
using LuxeWear.Domain.Enums;
using LuxeWear.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace LuxeWear.Web.Areas.SuperAdmin.Controllers;

[Area("SuperAdmin")]
[Authorize(Roles = Roles.SuperAdmin)]
public class CommissionController : Controller
{
    private readonly ICommissionService _commissionService;
    private readonly ApplicationDbContext _db;

    public CommissionController(ICommissionService commissionService, ApplicationDbContext db)
    {
        _commissionService = commissionService;
        _db = db;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var to = DateTime.UtcNow;
        var from = to.AddDays(-30);
        var report = await _commissionService.GetReportAsync(from, to, cancellationToken);
        var rules = await _db.CommissionRules
            .AsNoTracking()
            .Where(r => !r.IsDeleted)
            .OrderByDescending(r => r.Priority)
            .ThenBy(r => r.Name)
            .ToListAsync(cancellationToken);

        ViewBag.From = from;
        ViewBag.To = to;
        ViewBag.Rules = rules;
        return View(report.Data ?? Array.Empty<Application.DTOs.Admin.CommissionReportDto>());
    }

    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        await PopulateLookupsAsync(cancellationToken);
        return View(new CommissionRule
        {
            Id = Guid.Empty,
            IsActive = true,
            Type = CommissionType.Promotional,
            Percentage = 5m,
            Priority = 1,
            StartDate = DateTime.UtcNow.Date
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CommissionRule model, CancellationToken cancellationToken)
    {
        NormalizeRule(model);
        if (!TryValidateRule(model, out var error))
        {
            TempData["Error"] = error;
            await PopulateLookupsAsync(cancellationToken);
            return View(model);
        }

        model.Id = Guid.NewGuid();
        model.CreatedAt = DateTime.UtcNow;
        _db.CommissionRules.Add(model);
        await _db.SaveChangesAsync(cancellationToken);
        TempData["Success"] = "Commission rule created.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var rule = await _db.CommissionRules.FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted, cancellationToken);
        if (rule is null) return NotFound();
        await PopulateLookupsAsync(cancellationToken);
        return View(rule);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, CommissionRule model, CancellationToken cancellationToken)
    {
        var rule = await _db.CommissionRules.FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted, cancellationToken);
        if (rule is null) return NotFound();

        NormalizeRule(model);
        if (!TryValidateRule(model, out var error))
        {
            TempData["Error"] = error;
            model.Id = id;
            await PopulateLookupsAsync(cancellationToken);
            return View(model);
        }

        rule.Name = model.Name.Trim();
        rule.Type = model.Type;
        rule.ProductId = model.ProductId;
        rule.CategoryId = model.CategoryId;
        rule.BrandId = model.BrandId;
        rule.SellerId = model.SellerId;
        rule.Percentage = model.Percentage;
        rule.FixedAmount = model.FixedAmount;
        rule.StartDate = model.StartDate;
        rule.EndDate = model.EndDate;
        rule.IsActive = model.IsActive;
        rule.Priority = model.Priority;
        rule.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
        TempData["Success"] = "Commission rule updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var rule = await _db.CommissionRules.FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted, cancellationToken);
        if (rule is null) return NotFound();

        rule.IsDeleted = true;
        rule.IsActive = false;
        rule.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
        TempData["Success"] = "Commission rule deleted.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(Guid id, CancellationToken cancellationToken)
    {
        var rule = await _db.CommissionRules.FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted, cancellationToken);
        if (rule is null) return NotFound();

        rule.IsActive = !rule.IsActive;
        rule.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
        TempData["Success"] = rule.IsActive ? "Rule activated." : "Rule deactivated.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateLookupsAsync(CancellationToken cancellationToken)
    {
        ViewBag.Products = new SelectList(
            await _db.Products.AsNoTracking().Where(p => !p.IsDeleted).OrderBy(p => p.Name).Select(p => new { p.Id, p.Name }).ToListAsync(cancellationToken),
            "Id", "Name");
        ViewBag.Categories = new SelectList(
            await _db.Categories.AsNoTracking().Where(c => !c.IsDeleted).OrderBy(c => c.Name).Select(c => new { c.Id, c.Name }).ToListAsync(cancellationToken),
            "Id", "Name");
        ViewBag.Brands = new SelectList(
            await _db.Brands.AsNoTracking().Where(b => !b.IsDeleted).OrderBy(b => b.Name).Select(b => new { b.Id, b.Name }).ToListAsync(cancellationToken),
            "Id", "Name");
        ViewBag.CommissionTypes = Enum.GetValues<CommissionType>()
            .Select(t => new SelectListItem(t.ToString(), ((int)t).ToString()));
    }

    private static void NormalizeRule(CommissionRule model)
    {
        model.Name = model.Name?.Trim() ?? string.Empty;
        model.SellerId = string.IsNullOrWhiteSpace(model.SellerId) ? null : model.SellerId.Trim();
        model.ProductId = model.Type == CommissionType.Product ? model.ProductId : null;
        model.CategoryId = model.Type == CommissionType.Category ? model.CategoryId : null;
        model.BrandId = model.Type == CommissionType.Brand ? model.BrandId : null;
        if (model.Type != CommissionType.Seller)
            model.SellerId = null;
    }

    private static bool TryValidateRule(CommissionRule model, out string? error)
    {
        if (string.IsNullOrWhiteSpace(model.Name))
        {
            error = "Name is required.";
            return false;
        }

        if (model.Percentage < 0 || model.Percentage > 100)
        {
            error = "Percentage must be between 0 and 100.";
            return false;
        }

        if (model.Type == CommissionType.Product && model.ProductId is null)
        {
            error = "Select a product for product commission rules.";
            return false;
        }

        if (model.Type == CommissionType.Category && model.CategoryId is null)
        {
            error = "Select a category for category commission rules.";
            return false;
        }

        if (model.Type == CommissionType.Brand && model.BrandId is null)
        {
            error = "Select a brand for brand commission rules.";
            return false;
        }

        if (model.EndDate.HasValue && model.EndDate.Value.Date < model.StartDate.Date)
        {
            error = "End date cannot be before start date.";
            return false;
        }

        error = null;
        return true;
    }
}
