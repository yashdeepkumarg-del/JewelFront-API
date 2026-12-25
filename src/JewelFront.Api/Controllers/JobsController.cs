using JewelFront.Application.DTOs;
using JewelFront.Application.Interfaces;
using JewelFront.Domain.Entities;
using JewelFront.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JewelFront.Api.Controllers;

[ApiController]
[Route("api/v1")]
[Authorize]
public class JobsController : ControllerBase
{
    private readonly IJewelDbContext _db;

    public JobsController(IJewelDbContext db)
    {
        _db = db;
    }

    [HttpGet("suppliers")]
    public async Task<ActionResult<IReadOnlyList<SupplierDto>>> GetSuppliers(
        [FromQuery] bool karigarOnly = false, CancellationToken ct = default)
    {
        var query = _db.Suppliers.Where(s => s.IsActive);
        if (karigarOnly) query = query.Where(s => s.IsKarigar);

        var items = await query
            .OrderBy(s => s.Name)
            .Select(s => new SupplierDto(s.Id, s.Name, s.ContactPerson, s.Phone, s.GstNumber, s.IsKarigar))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("jobs")]
    public async Task<ActionResult<IReadOnlyList<CustomRepairJobDto>>> GetJobs(
        [FromQuery] Guid? branchId,
        [FromQuery] JobStatus? status,
        [FromQuery] string? search,
        CancellationToken ct)
    {
        var query = _db.CustomRepairJobs
            .Include(j => j.Customer)
            .Include(j => j.Karigar)
            .Where(j => j.IsActive);

        if (branchId.HasValue) query = query.Where(j => j.BranchId == branchId.Value);
        if (status.HasValue) query = query.Where(j => j.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToUpperInvariant();
            query = query.Where(j =>
                j.JobNumber.ToUpper().Contains(term) ||
                j.Customer.FullName.ToUpper().Contains(term) ||
                j.Description.ToUpper().Contains(term));
        }

        var items = await query
            .OrderByDescending(j => j.CreatedAtUtc)
            .Take(100)
            .Select(j => new CustomRepairJobDto(
                j.Id, j.BranchId, j.CustomerId, j.Customer.FullName, j.Customer.Phone,
                j.KarigarSupplierId, j.Karigar != null ? j.Karigar.Name : null,
                j.JobNumber, j.JobType, j.Description, j.EstimatedWeightGrams,
                j.Purity, j.AdvancePaid, j.Status, j.DueDateUtc, j.CreatedAtUtc))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpPost("jobs")]
    [Authorize(Roles = "AppAdmin,ShowroomAdmin,CounterCashier")]
    public async Task<ActionResult<CustomRepairJobDto>> CreateJob(
        [FromBody] CreateCustomRepairJobRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Description))
            return BadRequest(new { message = "Job description is required." });

        var branchExists = await _db.Branches.AnyAsync(b => b.Id == request.BranchId && b.IsActive, ct);
        if (!branchExists) return NotFound(new { message = "Showroom not found." });

        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Id == request.CustomerId && c.IsActive, ct);
        if (customer is null) return NotFound(new { message = "Customer not found." });

        Supplier? karigar = null;
        if (request.KarigarSupplierId.HasValue)
        {
            karigar = await _db.Suppliers.FirstOrDefaultAsync(s => s.Id == request.KarigarSupplierId.Value && s.IsActive, ct);
            if (karigar is null) return NotFound(new { message = "Selected Karigar/supplier not found." });
        }

        var job = new CustomRepairJob
        {
            BranchId = request.BranchId,
            CustomerId = customer.Id,
            Customer = customer,
            KarigarSupplierId = karigar?.Id,
            Karigar = karigar,
            JobNumber = $"JOB-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}",
            JobType = request.JobType,
            Description = request.Description.Trim(),
            EstimatedWeightGrams = Math.Round(Math.Max(0m, request.EstimatedWeightGrams), 3),
            Purity = string.IsNullOrWhiteSpace(request.Purity) ? "22K" : request.Purity.Trim().ToUpperInvariant(),
            AdvancePaid = Math.Round(Math.Max(0m, request.AdvancePaid), 2),
            Status = karigar is not null ? JobStatus.AssignedToKarigar : JobStatus.Received,
            DueDateUtc = request.DueDateUtc
        };

        _db.CustomRepairJobs.Add(job);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetJobs), new { branchId = job.BranchId }, new CustomRepairJobDto(
            job.Id, job.BranchId, customer.Id, customer.FullName, customer.Phone,
            karigar?.Id, karigar?.Name, job.JobNumber, job.JobType, job.Description,
            job.EstimatedWeightGrams, job.Purity, job.AdvancePaid, job.Status,
            job.DueDateUtc, job.CreatedAtUtc));
    }

    [HttpPatch("jobs/{id:guid}/status")]
    [Authorize(Roles = "AppAdmin,ShowroomAdmin,CounterCashier")]
    public async Task<ActionResult<CustomRepairJobDto>> UpdateStatus(
        Guid id, [FromBody] UpdateJobStatusRequest request, CancellationToken ct)
    {
        var job = await _db.CustomRepairJobs
            .Include(j => j.Customer)
            .Include(j => j.Karigar)
            .FirstOrDefaultAsync(j => j.Id == id && j.IsActive, ct);

        if (job is null) return NotFound();

        if (request.KarigarSupplierId.HasValue)
        {
            var karigar = await _db.Suppliers.FirstOrDefaultAsync(s => s.Id == request.KarigarSupplierId.Value && s.IsActive, ct);
            if (karigar is null) return NotFound(new { message = "Karigar not found." });
            job.KarigarSupplierId = karigar.Id;
            job.Karigar = karigar;
        }

        job.Status = request.Status;
        job.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return Ok(new CustomRepairJobDto(
            job.Id, job.BranchId, job.CustomerId, job.Customer.FullName, job.Customer.Phone,
            job.KarigarSupplierId, job.Karigar?.Name, job.JobNumber, job.JobType, job.Description,
            job.EstimatedWeightGrams, job.Purity, job.AdvancePaid, job.Status,
            job.DueDateUtc, job.CreatedAtUtc));
    }
}
