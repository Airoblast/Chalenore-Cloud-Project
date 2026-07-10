using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SMSWizardREST.Data;
using SharedModels.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SMSWizardREST.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class MonthEndDatesController : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<IEnumerable<MonthEndDates>>> GetMonthEndDates()
        {
            using (var dbContext = new AppDbContext())
            {
                var list = await dbContext.MonthEndDates
                    .OrderByDescending(m => m.EndDate)
                    .ToListAsync();
                return Ok(list);
            }
        }

        [HttpGet("current")]
        public async Task<ActionResult<MonthEndDates>> GetCurrentMonthEndDates()
        {
            using (var dbContext = new AppDbContext())
            {
                var today = DateTime.Today;
                var current = await dbContext.MonthEndDates
                    .FirstOrDefaultAsync(m => today >= m.DateFrom && today <= m.EndDate);
                if (current == null)
                {
                    // Fallback: get the latest entry by EndDate
                    current = await dbContext.MonthEndDates
                        .OrderByDescending(m => m.EndDate)
                        .FirstOrDefaultAsync();
                }

                if (current == null)
                {
                    return NotFound("No month end dates found.");
                }

                return Ok(current);
            }
        }

        [HttpPost]
        public async Task<ActionResult<MonthEndDates>> CreateMonthEndDates([FromBody] MonthEndDates model)
        {
            if (model == null)
            {
                return BadRequest("Invalid data.");
            }

            using (var dbContext = new AppDbContext())
            {
                // Check if short code already exists to prevent duplicate key exception
                var exists = await dbContext.MonthEndDates.AnyAsync(m => m.ShortCode == model.ShortCode);
                if (exists)
                {
                    return BadRequest($"Month end with short code '{model.ShortCode}' already exists.");
                }

                dbContext.MonthEndDates.Add(model);
                await dbContext.SaveChangesAsync();
                return CreatedAtAction(nameof(GetMonthEndDates), new { id = model.ID }, model);
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateMonthEndDates(int id, [FromBody] MonthEndDates model)
        {
            if (model == null || id != model.ID)
            {
                return BadRequest("Invalid request data.");
            }

            using (var dbContext = new AppDbContext())
            {
                var existing = await dbContext.MonthEndDates.FindAsync(id);
                if (existing == null)
                {
                    return NotFound();
                }

                // Check duplicate short code for other records
                var duplicate = await dbContext.MonthEndDates.AnyAsync(m => m.ShortCode == model.ShortCode && m.ID != id);
                if (duplicate)
                {
                    return BadRequest($"Another month end with short code '{model.ShortCode}' already exists.");
                }

                existing.MonthName = model.MonthName;
                existing.ShortCode = model.ShortCode;
                existing.DateFrom = model.DateFrom;
                existing.EndDate = model.EndDate;

                await dbContext.SaveChangesAsync();
                return NoContent();
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteMonthEndDates(int id)
        {
            using (var dbContext = new AppDbContext())
            {
                var existing = await dbContext.MonthEndDates.FindAsync(id);
                if (existing == null)
                {
                    return NotFound();
                }

                dbContext.MonthEndDates.Remove(existing);
                await dbContext.SaveChangesAsync();
                return NoContent();
            }
        }
    }
}
