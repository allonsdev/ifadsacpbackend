using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using sacpapi.Data;
using sacpapi.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace sacpapi.Controllers
{
    [ApiController]
    [Route("/[controller]")]
    public class BusinessUnitController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly string? connectionString;

        public BusinessUnitController(ApplicationDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
            connectionString = _configuration.GetConnectionString("DefaultConnectionString");
        }

        // ════════════════════════════════════════════════════════════════════════════
        #region SBU — CRUD
        // ════════════════════════════════════════════════════════════════════════════

        [HttpGet("GetAllSBU")]
        public async Task<IActionResult> GetAllSBU()
        {
            return Ok(await _context.SchoolBusinessUnitv2.OrderByDescending(x => x.CreatedAt).ToListAsync());
        }

        [HttpGet("GetSBU/{id}")]
        public async Task<IActionResult> GetSBUById(int id)
        {
            var sbu = await _context.SchoolBusinessUnitv2.FindAsync(id);
            if (sbu == null) return NotFound($"SBU record with Id '{id}' not found.");
            return Ok(sbu);
        }

        [HttpPost("AddSBU")]
        public async Task<IActionResult> AddSBU([FromBody] SchoolBusinessUnitsV2 item)
        {
            if (item == null) return BadRequest("SBU data is required.");

            if (await _context.SchoolBusinessUnitv2.AnyAsync(x => x.Name == item.Name))
                return Conflict("Duplicate School Business Unit Name. Please use a different name.");

            item.CreatedAt = DateTime.Now;
            _context.SchoolBusinessUnitv2.Add(item);
            await _context.SaveChangesAsync();
            return Ok(new { message = "SBU record added successfully.", id = item.Id });
        }

        [HttpPut("UpdateSBU/{id}")]
        public async Task<IActionResult> UpdateSBU(int id, [FromBody] SchoolBusinessUnitsV2 updated)
        {
            if (updated == null || id != updated.Id) return BadRequest("ID mismatch.");

            var existing = await _context.SchoolBusinessUnitv2.FindAsync(id);
            if (existing == null)
                return NotFound($"SBU record with Id '{id}' not found.");

            existing.Name = updated.Name;
            existing.Province = updated.Province;
            existing.District = updated.District;
            existing.Ward = updated.Ward;
            existing.Village = updated.Village;
            existing.Latitude = updated.Latitude;
            existing.Longitude = updated.Longitude;
            existing.NumberOfHouseholds = updated.NumberOfHouseholds;
            existing.NumberOfIndividuals = updated.NumberOfIndividuals;
            existing.Men = updated.Men;
            existing.Women = updated.Women;
            existing.Youth = updated.Youth;

            await _context.SaveChangesAsync();
            return Ok(new { message = "SBU record updated successfully." });
        }

        [HttpDelete("DeleteSBU/{id}")]
        public async Task<IActionResult> DeleteSBU(int id)
        {
            var existing = await _context.SchoolBusinessUnitv2.FindAsync(id);
            if (existing == null)
                return NotFound($"SBU record with Id '{id}' not found.");

            _context.SchoolBusinessUnitv2.Remove(existing);
            await _context.SaveChangesAsync();
            return Ok(new { message = "SBU record deleted successfully." });
        }

        #endregion

        // ════════════════════════════════════════════════════════════════════════════
        #region YBU — CRUD
        // ════════════════════════════════════════════════════════════════════════════

        [HttpGet("GetAllYBU")]
        public async Task<IActionResult> GetAllYBU()
        {
            return Ok(await _context.YouthBusinessUnits.OrderByDescending(x => x.CreatedAt).ToListAsync());
        }

        [HttpGet("GetYBU/{id}")]
        public async Task<IActionResult> GetYBUById(int id)
        {
            var ybu = await _context.YouthBusinessUnits.FindAsync(id);
            if (ybu == null) return NotFound($"YBU record with Id '{id}' not found.");
            return Ok(ybu);
        }

        [HttpPost("AddYBU")]
        public async Task<IActionResult> AddYBU([FromBody] YouthBusinessUnit item)
        {
            if (item == null) return BadRequest("YBU data is required.");

            if (await _context.YouthBusinessUnits.AnyAsync(x => x.Name == item.Name))
                return Conflict("Duplicate Youth Business Unit Name. Please use a different name.");

            item.CreatedAt = DateTime.Now;
            _context.YouthBusinessUnits.Add(item);
            await _context.SaveChangesAsync();
            return Ok(new { message = "YBU record added successfully.", id = item.Id });
        }

        [HttpPut("UpdateYBU/{id}")]
        public async Task<IActionResult> UpdateYBU(int id, [FromBody] YouthBusinessUnit updated)
        {
            if (updated == null || id != updated.Id) return BadRequest("ID mismatch.");

            var existing = await _context.YouthBusinessUnits.FindAsync(id);
            if (existing == null)
                return NotFound($"YBU record with Id '{id}' not found.");

            existing.Name = updated.Name;
            existing.Province = updated.Province;
            existing.District = updated.District;
            existing.Ward = updated.Ward;
            existing.Village = updated.Village;
            existing.Latitude = updated.Latitude;
            existing.Longitude = updated.Longitude;
            existing.NumberOfHouseholds = updated.NumberOfHouseholds;
            existing.NumberOfIndividuals = updated.NumberOfIndividuals;
            existing.Men = updated.Men;
            existing.Women = updated.Women;
            existing.Youth = updated.Youth;

            await _context.SaveChangesAsync();
            return Ok(new { message = "YBU record updated successfully." });
        }

        [HttpDelete("DeleteYBU/{id}")]
        public async Task<IActionResult> DeleteYBU(int id)
        {
            var existing = await _context.YouthBusinessUnits.FindAsync(id);
            if (existing == null)
                return NotFound($"YBU record with Id '{id}' not found.");

            _context.YouthBusinessUnits.Remove(existing);
            await _context.SaveChangesAsync();
            return Ok(new { message = "YBU record deleted successfully." });
        }

        #endregion
    }
}
