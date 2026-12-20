using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using PrimasysSACP3.Models;
using sacpapi.Data;
using sacpapi.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace sacpapi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BeneficiaryController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public BeneficiaryController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ─── Helpers ────────────────────────────────────────────────────────────────
        private string? Clean(string v) => string.IsNullOrWhiteSpace(v) ? null : v;
        private int? TryParseInt(string v) => int.TryParse(v, out var i) ? i : null;
        private decimal? TryParseDecimal(string v) => decimal.TryParse(v, out var d) ? d : null;
        private static short TryParseShort(string val) =>
            short.TryParse(val, out var result) ? result : (short)0;
        private DateTime? TryParseDate(string val) =>
            DateTime.TryParse(val, out DateTime result) ? result : null;
        private int? ParseInt(string value) =>
            int.TryParse(value, out var result) ? result : null;
        private bool IsValidName(string name) =>
            System.Text.RegularExpressions.Regex.IsMatch(name ?? "", @"^[A-Za-z]+$");
        private bool IsValidGender(string gender) =>
            gender == "Male" || gender == "Female";

        // ════════════════════════════════════════════════════════════════════════════
        #region BENEFICIARY — CRUD + Upload
        // ════════════════════════════════════════════════════════════════════════════

        [HttpGet("GetBeneficiaries")]
        public async Task<ActionResult<IEnumerable<BeneficiaryV3>>> GetBeneficiaries()
        {
            return await _context.Beneficiaryv3.ToListAsync();
        }

        [HttpGet("GetDistinctAPGGroups")]
        public async Task<ActionResult<IEnumerable<object>>> GetDistinctAPGGroups()
        {
            var result = await _context.Beneficiaryv3
                .GroupBy(b => new { b.ID, b.APGGroup })
                .Select(g => new { ID = g.Key.ID, APGGroup = g.Key.APGGroup })
                .Distinct()
                .ToListAsync();
            return result;
        }

        [HttpPost("AddBeneficiary")]
        public async Task<IActionResult> AddBeneficiary([FromBody] BeneficiaryV3 beneficiary)
        {
            if (beneficiary == null)
                return BadRequest("Beneficiary data is required.");

            _context.Beneficiaryv3.Add(beneficiary);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Beneficiary added successfully.", householdIdentifierNumber = beneficiary.HouseholdIdentifierNumber });
        }

        [HttpPut("UpdateBeneficiary/{householdIdentifierNumber}")]
        public async Task<IActionResult> UpdateBeneficiary(string householdIdentifierNumber, [FromBody] BeneficiaryV3 updated)
        {
            var existing = await _context.Beneficiaryv3
                .FirstOrDefaultAsync(x => x.HouseholdIdentifierNumber == householdIdentifierNumber);

            if (existing == null)
                return NotFound($"Beneficiary with HouseholdIdentifierNumber '{householdIdentifierNumber}' not found.");

            existing.Province = updated.Province;
            existing.District = updated.District;
            existing.Ward = updated.Ward;
            existing.Village = updated.Village;
            existing.Name = updated.Name;
            existing.Surname = updated.Surname;
            existing.Sex = updated.Sex;
            existing.Age = updated.Age;
            existing.DateOfBirth = updated.DateOfBirth;
            existing.SexOfHousehold = updated.SexOfHousehold;
            existing.ContactNumber = updated.ContactNumber;
            existing.DisabilityStatus = updated.DisabilityStatus;
            existing.YouthStatus = updated.YouthStatus;
            existing.LandSize = updated.LandSize;
            existing.ValueChain = updated.ValueChain;
            existing.APGGroup = updated.APGGroup;
            existing.Chairperson = updated.Chairperson;
            existing.Status = updated.Status;

            await _context.SaveChangesAsync();
            return Ok(new { message = "Beneficiary updated successfully." });
        }

        [HttpDelete("DeleteBeneficiary/{householdIdentifierNumber}")]
        public async Task<IActionResult> DeleteBeneficiary(string householdIdentifierNumber)
        {
            var existing = await _context.Beneficiaryv3
                .FirstOrDefaultAsync(x => x.HouseholdIdentifierNumber == householdIdentifierNumber);

            if (existing == null)
                return NotFound($"Beneficiary with HouseholdIdentifierNumber '{householdIdentifierNumber}' not found.");

            _context.Beneficiaryv3.Remove(existing);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Beneficiary deleted successfully." });
        }

        [HttpPost("ExcelUpload")]
        public async Task<IActionResult> UploadExcel(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest("No file uploaded.");

            var uploadFolder = Path.Combine(Directory.GetCurrentDirectory(), "uploads");
            if (!Directory.Exists(uploadFolder)) Directory.CreateDirectory(uploadFolder);

            using (var stream = new FileStream(Path.Combine(uploadFolder, file.FileName), FileMode.Create))
                await file.CopyToAsync(stream);

            var beneficiaries = new List<BeneficiaryV3>();
            var failedList = new List<object>();
            int insertedCount = 0, updatedCount = 0;

            using var memStream = new MemoryStream();
            await file.CopyToAsync(memStream);

            ExcelPackage.License.SetNonCommercialPersonal("Tafadzwa Mazani");
            using var package = new ExcelPackage(memStream);
            var worksheet = package.Workbook.Worksheets.FirstOrDefault();
            if (worksheet == null) return BadRequest("No worksheet found.");

            int rowCount = worksheet.Dimension.Rows;
            int colCount = worksheet.Dimension.Columns;

            var headers = new Dictionary<int, string>();
            for (int col = 1; col <= colCount; col++)
            {
                var h = worksheet.Cells[1, col].Value?.ToString()?.Trim();
                if (!string.IsNullOrEmpty(h)) headers[col] = h;
            }

            for (int row = 2; row <= rowCount; row++)
            {
                var b = new BeneficiaryV3();
                foreach (var kvp in headers)
                {
                    try
                    {
                        switch (kvp.Value)
                        {
                            case "HouseholdIdentifierNumber": b.HouseholdIdentifierNumber = worksheet.Cells[row, kvp.Key].Value?.ToString()?.Trim(); break;
                            case "Province": b.Province = worksheet.Cells[row, kvp.Key].Value?.ToString()?.Trim(); break;
                            case "District": b.District = worksheet.Cells[row, kvp.Key].Value?.ToString()?.Trim(); break;
                            case "Ward": b.Ward = worksheet.Cells[row, kvp.Key].Value?.ToString()?.Trim(); break;
                            case "Village": b.Village = worksheet.Cells[row, kvp.Key].Value?.ToString()?.Trim(); break;
                            case "Name": b.Name = worksheet.Cells[row, kvp.Key].Value?.ToString()?.Trim(); break;
                            case "Surname": b.Surname = worksheet.Cells[row, kvp.Key].Value?.ToString()?.Trim(); break;
                            case "Sex": b.Sex = worksheet.Cells[row, kvp.Key].Value?.ToString()?.Trim(); break;
                            case "Age": if (int.TryParse(worksheet.Cells[row, kvp.Key].Value?.ToString(), out var age)) b.Age = age; break;
                            case "DateOfBirth": if (DateTime.TryParse(worksheet.Cells[row, kvp.Key].Value?.ToString(), out var dob)) b.DateOfBirth = dob; break;
                            case "SexOfHousehold": b.SexOfHousehold = worksheet.Cells[row, kvp.Key].Value?.ToString()?.Trim(); break;
                            case "ContactNumber": b.ContactNumber = worksheet.Cells[row, kvp.Key].Value?.ToString()?.Trim(); break;
                            case "DisabilityStatus": b.DisabilityStatus = worksheet.Cells[row, kvp.Key].Value?.ToString()?.Trim(); break;
                            case "YouthStatus": b.YouthStatus = worksheet.Cells[row, kvp.Key].Value?.ToString()?.Trim(); break;
                            case "LandSize": b.LandSize = worksheet.Cells[row, kvp.Key].Value?.ToString(); break;
                            case "ValueChain": b.ValueChain = worksheet.Cells[row, kvp.Key].Value?.ToString()?.Trim(); break;
                            case "APGGroup": b.APGGroup = worksheet.Cells[row, kvp.Key].Value?.ToString()?.Trim(); break;
                            case "Chairperson": b.Chairperson = worksheet.Cells[row, kvp.Key].Value?.ToString()?.Trim(); break;
                            case "Status": b.Status = worksheet.Cells[row, kvp.Key].Value?.ToString()?.Trim(); break;
                        }
                    }
                    catch { }
                }

                if (string.IsNullOrEmpty(b.Name) || string.IsNullOrEmpty(b.Surname))
                {
                    failedList.Add(new { Row = row, Reason = "Missing Name or Surname" });
                    continue;
                }

                var existing = _context.Beneficiaryv3.FirstOrDefault(x =>
                    x.HouseholdIdentifierNumber == b.HouseholdIdentifierNumber &&
                    x.Name == b.Name && x.Surname == b.Surname);

                if (existing != null)
                {
                    existing.Province = b.Province;
                    existing.District = b.District;
                    existing.Ward = b.Ward;
                    existing.Village = b.Village;
                    existing.Sex = b.Sex;
                    existing.Age = b.Age;
                    existing.DateOfBirth = b.DateOfBirth;
                    existing.SexOfHousehold = b.SexOfHousehold;
                    existing.ContactNumber = b.ContactNumber;
                    existing.DisabilityStatus = b.DisabilityStatus;
                    existing.YouthStatus = b.YouthStatus;
                    existing.LandSize = b.LandSize;
                    existing.ValueChain = b.ValueChain;
                    existing.APGGroup = b.APGGroup;
                    existing.Chairperson = b.Chairperson;
                    existing.Status = b.Status;
                    updatedCount++;
                }
                else
                {
                    _context.Beneficiaryv3.Add(b);
                    insertedCount++;
                }
                beneficiaries.Add(b);
            }

            await _context.SaveChangesAsync();
            return Ok(new
            {
                message = "File uploaded successfully",
                inserted = insertedCount,
                updated = updatedCount,
                failed = failedList.Count,
                failedRecords = failedList
            });
        }

        #endregion

        // ════════════════════════════════════════════════════════════════════════════
        #region VBU — CRUD + Upload
        // ════════════════════════════════════════════════════════════════════════════

        [HttpGet("GetVBU")]
        public async Task<IActionResult> GetAllVBU()
        {
            return Ok(await _context.VBU.ToListAsync());
        }

        [HttpGet("GetVBU/{id}")]
        public async Task<IActionResult> GetVBUById(int id)
        {
            var vbu = await _context.VBU.FindAsync(id);
            if (vbu == null) return NotFound($"VBU record with Id '{id}' not found.");
            return Ok(vbu);
        }

        [HttpPost("AddVBU")]
        public async Task<IActionResult> AddVBU([FromBody] VBUModel vbu)
        {
            if (vbu == null) return BadRequest("VBU data is required.");
            _context.VBU.Add(vbu);
            await _context.SaveChangesAsync();
            return Ok(new { message = "VBU record added successfully.", id = vbu.Id });
        }

        [HttpPut("UpdateVBU/{id}")]
        public async Task<IActionResult> UpdateVBU(int id, [FromBody] VBUModel updated)
        {
            if (id != updated.Id) return BadRequest("ID mismatch.");

            var existing = await _context.VBU.FindAsync(id);
            if (existing == null)
                return NotFound($"VBU record with Id '{id}' not found.");

            existing.Province = updated.Province;
            existing.District = updated.District;
            existing.Ward = updated.Ward;
            existing.Village = updated.Village;
            existing.Name = updated.Name;
            existing.Surname = updated.Surname;
            existing.Sex = updated.Sex;
            existing.Age = updated.Age;
            existing.DateOfBirth = updated.DateOfBirth;
            existing.IdNumber = updated.IdNumber;
            existing.ContactNumber = updated.ContactNumber;
            existing.MaritalStatus = updated.MaritalStatus;
            existing.Disability = updated.Disability;
            existing.HouseholdHeadSex = updated.HouseholdHeadSex;
            existing.VbuLandSize = updated.VbuLandSize;
            existing.AreaUnderProduction = updated.AreaUnderProduction;
            existing.IsVbuMember = updated.IsVbuMember;
            existing.VbuName = updated.VbuName;
            existing.LeadershipPosition = updated.LeadershipPosition;
            existing.SpecifyPosition = updated.SpecifyPosition;

            await _context.SaveChangesAsync();
            return Ok(new { message = "VBU record updated successfully." });
        }

        [HttpDelete("DeleteVBU/{id}")]
        public async Task<IActionResult> DeleteVBU(int id)
        {
            var existing = await _context.VBU.FindAsync(id);
            if (existing == null)
                return NotFound($"VBU record with Id '{id}' not found.");

            _context.VBU.Remove(existing);
            await _context.SaveChangesAsync();
            return Ok(new { message = "VBU record deleted successfully." });
        }

        [HttpPost("VBUExcelUpload")]
        public async Task<IActionResult> UploadExcelVBU(IFormFile file)
        {
            if (file == null || file.Length == 0) return BadRequest("No file uploaded.");

            var vbuList = new List<VBUModel>();
            var failedList = new List<object>();
            int insertedCount = 0, updatedCount = 0;

            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "UploadedFiles", "VBU");
            if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);
            var fileName = $"{Path.GetFileNameWithoutExtension(file.FileName)}_{DateTime.Now:yyyyMMdd_HHmmss}{Path.GetExtension(file.FileName)}";
            using (var stream = new FileStream(Path.Combine(uploadsFolder, fileName), FileMode.Create))
                await file.CopyToAsync(stream);

            using var memStream = new MemoryStream();
            await file.CopyToAsync(memStream);
            ExcelPackage.License.SetNonCommercialPersonal("Tafadzwa Mazani");
            using var package = new ExcelPackage(memStream);
            var worksheet = package.Workbook.Worksheets.FirstOrDefault();
            if (worksheet == null) return BadRequest("No worksheet found.");

            int rowCount = worksheet.Dimension.Rows;
            int colCount = worksheet.Dimension.Columns;
            var headers = new Dictionary<int, string>();
            for (int col = 1; col <= colCount; col++)
            {
                var h = worksheet.Cells[1, col].Value?.ToString()?.Trim();
                if (!string.IsNullOrEmpty(h)) headers[col] = h;
            }

            for (int row = 2; row <= rowCount; row++)
            {
                var vbu = new VBUModel();
                foreach (var kvp in headers)
                {
                    string cv = worksheet.Cells[row, kvp.Key].Value?.ToString()?.Trim();
                    try
                    {
                        switch (kvp.Value)
                        {
                            case "HHD Identifier No": vbu.HhdIdentifierNo = cv; break;
                            case "province": vbu.Province = cv; break;
                            case "district": vbu.District = cv; break;
                            case "Ward": vbu.Ward = double.TryParse(cv, out var w) ? w : null; break;
                            case "Village": vbu.Village = cv; break;
                            case "Name": vbu.Name = cv; break;
                            case "Surname": vbu.Surname = cv; break;
                            case "Sex": vbu.Sex = cv; break;
                            case "Age": vbu.Age = double.TryParse(cv, out var a) ? a : null; break;
                            case "Date of Birth": vbu.DateOfBirth = DateTime.TryParse(cv, out var d) ? d : null; break;
                            case "ID number": vbu.IdNumber = cv; break;
                            case "Contact number": vbu.ContactNumber = double.TryParse(cv, out var c) ? c : null; break;
                            case "Marital status": vbu.MaritalStatus = cv; break;
                            case "Do you have any form of disability?": vbu.Disability = cv; break;
                            case "Sex of household head": vbu.HouseholdHeadSex = cv; break;
                            case "VBU Land Size ": vbu.VbuLandSize = cv; break;
                            case "Area under production": vbu.AreaUnderProduction = cv; break;
                            case "Are you a member of any existing VBU": vbu.IsVbuMember = cv; break;
                            case "what is the name of the VBU?": vbu.VbuName = cv; break;
                            case "Do you have any leadership position in the group? ": vbu.LeadershipPosition = cv; break;
                            case "Specify position": vbu.SpecifyPosition = cv; break;
                        }
                    }
                    catch { }
                }

                if (string.IsNullOrEmpty(vbu.Name) && string.IsNullOrEmpty(vbu.Surname))
                {
                    failedList.Add(new { Row = row, Reason = "Missing Name and Surname" });
                    continue;
                }

                var existing = _context.VBU.FirstOrDefault(x =>
                    x.HhdIdentifierNo == vbu.HhdIdentifierNo &&
                    x.Province == vbu.Province &&
                    x.District == vbu.District &&
                    x.Ward == vbu.Ward);

                if (existing != null)
                {
                    existing.Village = vbu.Village;
                    existing.Name = vbu.Name;
                    existing.Surname = vbu.Surname;
                    existing.Sex = vbu.Sex;
                    existing.Age = vbu.Age;
                    existing.DateOfBirth = vbu.DateOfBirth;
                    existing.IdNumber = vbu.IdNumber;
                    existing.ContactNumber = vbu.ContactNumber;
                    existing.MaritalStatus = vbu.MaritalStatus;
                    existing.Disability = vbu.Disability;
                    existing.HouseholdHeadSex = vbu.HouseholdHeadSex;
                    existing.VbuLandSize = vbu.VbuLandSize;
                    existing.AreaUnderProduction = vbu.AreaUnderProduction;
                    existing.IsVbuMember = vbu.IsVbuMember;
                    existing.VbuName = vbu.VbuName;
                    existing.LeadershipPosition = vbu.LeadershipPosition;
                    existing.SpecifyPosition = vbu.SpecifyPosition;
                    updatedCount++;
                }
                else
                {
                    _context.VBU.Add(vbu);
                    insertedCount++;
                }
                vbuList.Add(vbu);
            }

            await _context.SaveChangesAsync();
            return Ok(new
            {
                message = "Excel processed",
                inserted = insertedCount,
                updated = updatedCount,
                failed = failedList.Count,
                failedRecords = failedList
            });
        }

        #endregion

        // ════════════════════════════════════════════════════════════════════════════
        #region MSE — CRUD + Upload
        // ════════════════════════════════════════════════════════════════════════════

        [HttpGet("GetMSE")]
        public async Task<IActionResult> GetAllMSE()
        {
            return Ok(await _context.MSEInfos.ToListAsync());
        }

        [HttpGet("GetMSE/{id}")]
        public async Task<IActionResult> GetMSEById(int id)
        {
            var mse = await _context.MSEInfos.FindAsync(id);
            if (mse == null) return NotFound($"MSE record with Id '{id}' not found.");
            return Ok(mse);
        }

        [HttpPost("AddMSE")]
        public async Task<IActionResult> AddMSE([FromBody] MSEInfo mse)
        {
            if (mse == null) return BadRequest("MSE data is required.");
            _context.MSEInfos.Add(mse);
            await _context.SaveChangesAsync();
            return Ok(new { message = "MSE record added successfully.", id = mse.Id });
        }

        [HttpPut("UpdateMSE/{id}")]
        public async Task<IActionResult> UpdateMSE(int id, [FromBody] MSEInfo updated)
        {
            if (id != updated.Id) return BadRequest("ID mismatch.");

            var existing = await _context.MSEInfos.FindAsync(id);
            if (existing == null)
                return NotFound($"MSE record with Id '{id}' not found.");

            existing.NameOfBusiness = updated.NameOfBusiness;
            existing.TradingName = updated.TradingName;
            existing.RegistrationStatus = updated.RegistrationStatus;
            existing.ContactPerson = updated.ContactPerson;
            existing.PhysicalAddress = updated.PhysicalAddress;
            existing.YearsOfOperation = updated.YearsOfOperation;
            existing.OwnerSex = updated.OwnerSex;
            existing.OwnerAge = updated.OwnerAge;
            existing.OwnerDOB = updated.OwnerDOB;
            existing.ContactNo = updated.ContactNo;
            existing.Province = updated.Province;
            existing.District = updated.District;
            existing.Ward = updated.Ward;
            existing.GPS = updated.GPS;
            existing.GPSLatitude = updated.GPSLatitude;
            existing.GPSLongitude = updated.GPSLongitude;
            existing.GPSAltitude = updated.GPSAltitude;
            existing.GPSPrecision = updated.GPSPrecision;
            existing.NumberOfMales = updated.NumberOfMales;
            existing.NumberOfFemales = updated.NumberOfFemales;
            existing.Total = updated.Total;
            existing.MaleBeneficiaries = updated.MaleBeneficiaries;
            existing.FemaleBeneficiaries = updated.FemaleBeneficiaries;

            await _context.SaveChangesAsync();
            return Ok(new { message = "MSE record updated successfully." });
        }

        [HttpDelete("DeleteMSE/{id}")]
        public async Task<IActionResult> DeleteMSE(int id)
        {
            var existing = await _context.MSEInfos.FindAsync(id);
            if (existing == null)
                return NotFound($"MSE record with Id '{id}' not found.");

            _context.MSEInfos.Remove(existing);
            await _context.SaveChangesAsync();
            return Ok(new { message = "MSE record deleted successfully." });
        }

        [HttpPost("MseExcelUpload")]
        public async Task<IActionResult> UploadExcelMSE(IFormFile file)
        {
            if (file == null || file.Length == 0) return BadRequest("No file uploaded.");

            var mseList = new List<MSEInfo>();
            var failedList = new List<object>();
            int insertedCount = 0, updatedCount = 0;

            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "UploadedFiles", "MSE");
            if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);
            var fileName = $"{Path.GetFileNameWithoutExtension(file.FileName)}_{DateTime.Now:yyyyMMdd_HHmmss}{Path.GetExtension(file.FileName)}";
            using (var stream = new FileStream(Path.Combine(uploadsFolder, fileName), FileMode.Create))
                await file.CopyToAsync(stream);

            using var memStream = new MemoryStream();
            await file.CopyToAsync(memStream);
            ExcelPackage.License.SetNonCommercialPersonal("Tafadzwa Mazani");
            using var package = new ExcelPackage(memStream);
            var worksheet = package.Workbook.Worksheets.FirstOrDefault();
            if (worksheet == null) return BadRequest("No worksheet found.");

            int rowCount = worksheet.Dimension.Rows;
            int colCount = worksheet.Dimension.Columns;
            var headers = new Dictionary<int, string>();
            for (int col = 1; col <= colCount; col++)
            {
                var h = worksheet.Cells[1, col].Value?.ToString()?.Trim();
                if (!string.IsNullOrEmpty(h)) headers[col] = h;
            }

            for (int row = 2; row <= rowCount; row++)
            {
                var mse = new MSEInfo();
                foreach (var kvp in headers)
                {
                    string cv = worksheet.Cells[row, kvp.Key].Value?.ToString()?.Trim();
                    try
                    {
                        switch (kvp.Value)
                        {
                            case "NameOfBusiness": mse.NameOfBusiness = cv; break;
                            case "TradingName": mse.TradingName = cv; break;
                            case "RegistrationStatus": mse.RegistrationStatus = cv; break;
                            case "ContactPerson": mse.ContactPerson = cv; break;
                            case "PhysicalAddress": mse.PhysicalAddress = cv; break;
                            case "YearsOfOperation": mse.YearsOfOperation = cv; break;
                            case "OwnerSex": mse.OwnerSex = cv; break;
                            case "OwnerAge": mse.OwnerAge = cv; break;
                            case "OwnerDOB": mse.OwnerDOB = cv; break;
                            case "ContactNo": mse.ContactNo = cv; break;
                            case "Province": mse.Province = cv; break;
                            case "District": mse.District = cv; break;
                            case "Ward": mse.Ward = cv; break;
                            case "GPS": mse.GPS = cv; break;
                            case "GPSLatitude": mse.GPSLatitude = cv; break;
                            case "GPSLongitude": mse.GPSLongitude = cv; break;
                            case "GPSAltitude": mse.GPSAltitude = cv; break;
                            case "GPSPrecision": mse.GPSPrecision = cv; break;
                            case "NumberOfMales": int.TryParse(cv, out var m); mse.NumberOfMales = m; break;
                            case "NumberOfFemales": int.TryParse(cv, out var f); mse.NumberOfFemales = f; break;
                            case "Total": int.TryParse(cv, out var t); mse.Total = t; break;
                            case "MaleBeneficiaries": int.TryParse(cv, out var mb); mse.MaleBeneficiaries = mb; break;
                            case "FemaleBeneficiaries": int.TryParse(cv, out var fb); mse.FemaleBeneficiaries = fb; break;
                        }
                    }
                    catch { }
                }

                if (string.IsNullOrEmpty(mse.NameOfBusiness) && string.IsNullOrEmpty(mse.TradingName))
                {
                    failedList.Add(new { Row = row, Reason = "Missing NameOfBusiness and TradingName" });
                    continue;
                }

                var existing = _context.MSEInfos.FirstOrDefault(x =>
                    x.NameOfBusiness == mse.NameOfBusiness &&
                    x.TradingName == mse.TradingName &&
                    x.Province == mse.Province &&
                    x.Ward == mse.Ward &&
                    x.ContactPerson == mse.ContactPerson);

                if (existing != null)
                {
                    existing.RegistrationStatus = mse.RegistrationStatus;
                    existing.PhysicalAddress = mse.PhysicalAddress;
                    existing.YearsOfOperation = mse.YearsOfOperation;
                    existing.OwnerSex = mse.OwnerSex;
                    existing.OwnerAge = mse.OwnerAge;
                    existing.OwnerDOB = mse.OwnerDOB;
                    existing.ContactNo = mse.ContactNo;
                    existing.District = mse.District;
                    existing.GPS = mse.GPS;
                    existing.GPSLatitude = mse.GPSLatitude;
                    existing.GPSLongitude = mse.GPSLongitude;
                    existing.GPSAltitude = mse.GPSAltitude;
                    existing.GPSPrecision = mse.GPSPrecision;
                    existing.NumberOfMales = mse.NumberOfMales;
                    existing.NumberOfFemales = mse.NumberOfFemales;
                    existing.Total = mse.Total;
                    existing.MaleBeneficiaries = mse.MaleBeneficiaries;
                    existing.FemaleBeneficiaries = mse.FemaleBeneficiaries;
                    updatedCount++;
                }
                else
                {
                    _context.MSEInfos.Add(mse);
                    insertedCount++;
                }
                mseList.Add(mse);
            }

            await _context.SaveChangesAsync();
            return Ok(new
            {
                message = "Excel processed",
                inserted = insertedCount,
                updated = updatedCount,
                failed = failedList.Count,
                failedRecords = failedList
            });
        }

        #endregion

        // ════════════════════════════════════════════════════════════════════════════
        #region WATER USERS — CRUD + Upload
        // ════════════════════════════════════════════════════════════════════════════

        [HttpGet("wateruser")]
        public async Task<IActionResult> GetAllWaterUsers()
        {
            return Ok(await _context.WaterUsers.OrderByDescending(x => x.CreatedAt).ToListAsync());
        }

        [HttpPost("AddWaterUser")]
        public async Task<IActionResult> AddWaterUser([FromBody] WaterUser item)
        {
            if (item == null) return BadRequest("Water user data is required.");
            item.CreatedAt = DateTime.Now;
            _context.WaterUsers.Add(item);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Water user added successfully.", householdIdentifier = item.HouseholdIdentifier });
        }

        [HttpPut("UpdateWaterUser/{householdIdentifier}/{nameOfTheWaterPoint}")]
        public async Task<IActionResult> UpdateWaterUser(string householdIdentifier, string nameOfTheWaterPoint, [FromBody] WaterUser updated)
        {
            var existing = await _context.WaterUsers
                .FirstOrDefaultAsync(x =>
                    x.HouseholdIdentifier == householdIdentifier &&
                    x.NameOfTheWaterPoint == nameOfTheWaterPoint);

            if (existing == null)
                return NotFound($"Water user with HouseholdIdentifier '{householdIdentifier}' at water point '{nameOfTheWaterPoint}' not found.");

            existing.Province = updated.Province;
            existing.District = updated.District;
            existing.Ward = updated.Ward;
            existing.FirstNameOfHhh = updated.FirstNameOfHhh;
            existing.SurnameOfHhh = updated.SurnameOfHhh;
            existing.Gender = updated.Gender;
            existing.Yob = updated.Yob;
            existing.AgeStatus = updated.AgeStatus;
            existing.ContactNumber = updated.ContactNumber;
            existing.GenderOfHhh = updated.GenderOfHhh;
            existing.PwdStatus = updated.PwdStatus;
            existing.FamilySize = updated.FamilySize;
            existing.Male = updated.Male;
            existing.Female = updated.Female;
            existing.NumberOfLivestockOwnedAccessingTheWaterPoint = updated.NumberOfLivestockOwnedAccessingTheWaterPoint;

            await _context.SaveChangesAsync();
            return Ok(new { message = "Water user updated successfully." });
        }

        [HttpDelete("DeleteWaterUser/{householdIdentifier}/{nameOfTheWaterPoint}")]
        public async Task<IActionResult> DeleteWaterUser(string householdIdentifier, string nameOfTheWaterPoint)
        {
            var existing = await _context.WaterUsers
                .FirstOrDefaultAsync(x =>
                    x.HouseholdIdentifier == householdIdentifier &&
                    x.NameOfTheWaterPoint == nameOfTheWaterPoint);

            if (existing == null)
                return NotFound($"Water user with HouseholdIdentifier '{householdIdentifier}' at water point '{nameOfTheWaterPoint}' not found.");

            _context.WaterUsers.Remove(existing);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Water user deleted successfully." });
        }

        [HttpPost("WaterUsersExcelUpload")]
        public async Task<IActionResult> UploadExcelWaterUsers(IFormFile file)
        {
            if (file == null || file.Length == 0) return BadRequest("No file uploaded.");

            var list = new List<WaterUser>();
            var failedList = new List<object>();
            int insertedCount = 0, updatedCount = 0;

            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "UploadedFiles", "WaterUsers");
            if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);
            var fileName = $"{Path.GetFileNameWithoutExtension(file.FileName)}_{DateTime.Now:yyyyMMdd_HHmmss}{Path.GetExtension(file.FileName)}";
            using (var stream = new FileStream(Path.Combine(uploadsFolder, fileName), FileMode.Create))
                await file.CopyToAsync(stream);

            using var memStream = new MemoryStream();
            await file.CopyToAsync(memStream);
            ExcelPackage.License.SetNonCommercialPersonal("Tafadzwa Mazani");
            using var package = new ExcelPackage(memStream);
            var worksheet = package.Workbook.Worksheets.FirstOrDefault();
            if (worksheet == null) return BadRequest("No worksheet found.");

            int rowCount = worksheet.Dimension.Rows;
            int colCount = worksheet.Dimension.Columns;
            var headers = new Dictionary<int, string>();
            for (int col = 1; col <= colCount; col++)
            {
                var h = worksheet.Cells[1, col].Value?.ToString()?.Trim();
                if (!string.IsNullOrEmpty(h)) headers[col] = h;
            }

            for (int row = 2; row <= rowCount; row++)
            {
                var item = new WaterUser();
                foreach (var kvp in headers)
                {
                    string value = worksheet.Cells[row, kvp.Key].Value?.ToString()?.Trim();
                    try
                    {
                        switch (kvp.Value)
                        {
                            case "Province": item.Province = Clean(value); break;
                            case "District": item.District = Clean(value); break;
                            case "Ward": item.Ward = Clean(value); break;
                            case "NameOfTheWaterPoint": item.NameOfTheWaterPoint = Clean(value); break;
                            case "FirstNameOfHhh": item.FirstNameOfHhh = Clean(value); break;
                            case "SurnameOfHhh": item.SurnameOfHhh = Clean(value); break;
                            case "HouseholdIdentifier": item.HouseholdIdentifier = Clean(value); break;
                            case "Gender": item.Gender = Clean(value); break;
                            case "Yob": item.Yob = TryParseInt(value); break;
                            case "AgeStatus": item.AgeStatus = Clean(value); break;
                            case "ContactNumber": item.ContactNumber = Clean(value); break;
                            case "GenderOfHhh": item.GenderOfHhh = Clean(value); break;
                            case "PwdStatus": item.PwdStatus = Clean(value); break;
                            case "FamilySize": item.FamilySize = TryParseInt(value); break;
                            case "Male": item.Male = TryParseInt(value); break;
                            case "Female": item.Female = TryParseInt(value); break;
                            case "NumberOfLivestockOwnedAccessingTheWaterPoint":
                                item.NumberOfLivestockOwnedAccessingTheWaterPoint = TryParseInt(value); break;
                        }
                    }
                    catch { }
                }

                if (string.IsNullOrEmpty(item.HouseholdIdentifier))
                {
                    failedList.Add(new { Row = row, Reason = "Missing HouseholdIdentifier" });
                    continue;
                }

                var existing = _context.WaterUsers.FirstOrDefault(x =>
                    x.HouseholdIdentifier == item.HouseholdIdentifier &&
                    x.NameOfTheWaterPoint == item.NameOfTheWaterPoint);

                if (existing != null)
                {
                    existing.Province = item.Province;
                    existing.District = item.District;
                    existing.Ward = item.Ward;
                    existing.FirstNameOfHhh = item.FirstNameOfHhh;
                    existing.SurnameOfHhh = item.SurnameOfHhh;
                    existing.Gender = item.Gender;
                    existing.Yob = item.Yob;
                    existing.AgeStatus = item.AgeStatus;
                    existing.ContactNumber = item.ContactNumber;
                    existing.GenderOfHhh = item.GenderOfHhh;
                    existing.PwdStatus = item.PwdStatus;
                    existing.FamilySize = item.FamilySize;
                    existing.Male = item.Male;
                    existing.Female = item.Female;
                    existing.NumberOfLivestockOwnedAccessingTheWaterPoint = item.NumberOfLivestockOwnedAccessingTheWaterPoint;
                    updatedCount++;
                }
                else
                {
                    item.CreatedAt = DateTime.Now;
                    _context.WaterUsers.Add(item);
                    insertedCount++;
                }
                list.Add(item);
            }

            await _context.SaveChangesAsync();
            return Ok(new
            {
                message = "Excel processed",
                inserted = insertedCount,
                updated = updatedCount,
                failed = failedList.Count,
                failedRecords = failedList
            });
        }

        #endregion

        // ════════════════════════════════════════════════════════════════════════════
        #region ROAD USERS — CRUD + Upload
        // ════════════════════════════════════════════════════════════════════════════

        [HttpGet("roaduser")]
        public async Task<IActionResult> GetAllRoadUsers()
        {
            return Ok(await _context.RoadUsers.OrderByDescending(x => x.CreatedAt).ToListAsync());
        }

        [HttpPost("AddRoadUser")]
        public async Task<IActionResult> AddRoadUser([FromBody] RoadUser item)
        {
            if (item == null) return BadRequest("Road user data is required.");
            item.CreatedAt = DateTime.Now;
            _context.RoadUsers.Add(item);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Road user added successfully.", nationalIdNumber = item.NationalIdNumber });
        }

        [HttpPut("UpdateRoadUser/{nationalIdNumber}")]
        public async Task<IActionResult> UpdateRoadUser(string nationalIdNumber, [FromBody] RoadUser updated)
        {
            var existing = await _context.RoadUsers
                .FirstOrDefaultAsync(x => x.NationalIdNumber == nationalIdNumber);

            if (existing == null)
                return NotFound($"Road user with NationalIdNumber '{nationalIdNumber}' not found.");

            existing.Province = updated.Province;
            existing.District = updated.District;
            existing.Ward = updated.Ward;
            existing.FirstName = updated.FirstName;
            existing.Surname = updated.Surname;
            existing.GenderOfHhh = updated.GenderOfHhh;
            existing.Yob = updated.Yob;
            existing.YouthStatus = updated.YouthStatus;
            existing.MaritalStatus = updated.MaritalStatus;
            existing.PwdStatus = updated.PwdStatus;
            existing.NumberOfHouseholdMembers = updated.NumberOfHouseholdMembers;
            existing.Male = updated.Male;
            existing.Female = updated.Female;
            existing.NameOfPlaceWhereTheRoadWasRehabilitated = updated.NameOfPlaceWhereTheRoadWasRehabilitated;
            existing.ContactNumber = updated.ContactNumber;

            await _context.SaveChangesAsync();
            return Ok(new { message = "Road user updated successfully." });
        }

        [HttpDelete("DeleteRoadUser/{nationalIdNumber}")]
        public async Task<IActionResult> DeleteRoadUser(string nationalIdNumber)
        {
            var existing = await _context.RoadUsers
                .FirstOrDefaultAsync(x => x.NationalIdNumber == nationalIdNumber);

            if (existing == null)
                return NotFound($"Road user with NationalIdNumber '{nationalIdNumber}' not found.");

            _context.RoadUsers.Remove(existing);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Road user deleted successfully." });
        }

        [HttpPost("RoadUsersExcelUpload")]
        public async Task<IActionResult> UploadExcelRoadUsers(IFormFile file)
        {
            if (file == null || file.Length == 0) return BadRequest("No file uploaded.");

            var list = new List<RoadUser>();
            var failedList = new List<object>();
            int inserted = 0, updated = 0;

            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "UploadedFiles", "RoadUser");
            if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);
            var fileName = $"{Path.GetFileNameWithoutExtension(file.FileName)}_{DateTime.Now:yyyyMMdd_HHmmss}{Path.GetExtension(file.FileName)}";
            using (var stream = new FileStream(Path.Combine(uploadsFolder, fileName), FileMode.Create))
                await file.CopyToAsync(stream);

            using var memStream = new MemoryStream();
            await file.CopyToAsync(memStream);
            ExcelPackage.License.SetNonCommercialPersonal("Tafadzwa Mazani");
            using var package = new ExcelPackage(memStream);
            var ws = package.Workbook.Worksheets.FirstOrDefault();
            if (ws == null) return BadRequest("No worksheet.");

            int rows = ws.Dimension.Rows;
            int cols = ws.Dimension.Columns;
            var headers = new Dictionary<int, string>();
            for (int c = 1; c <= cols; c++)
            {
                var h = ws.Cells[1, c].Text.Trim();
                if (!string.IsNullOrEmpty(h)) headers[c] = h;
            }

            for (int r = 2; r <= rows; r++)
            {
                var item = new RoadUser();
                foreach (var h in headers)
                {
                    var val = ws.Cells[r, h.Key].Text.Trim();
                    switch (h.Value)
                    {
                        case "Province": item.Province = Clean(val); break;
                        case "District": item.District = Clean(val); break;
                        case "Ward": item.Ward = Clean(val); break;
                        case "FirstName": item.FirstName = Clean(val); break;
                        case "Surname": item.Surname = Clean(val); break;
                        case "NationalIdNumber": item.NationalIdNumber = Clean(val); break;
                        case "GenderOfHhh": item.GenderOfHhh = Clean(val); break;
                        case "Yob": item.Yob = TryParseInt(val); break;
                        case "YouthStatus": item.YouthStatus = Clean(val); break;
                        case "MaritalStatus": item.MaritalStatus = Clean(val); break;
                        case "PwdStatus": item.PwdStatus = Clean(val); break;
                        case "NumberOfHouseholdMembers": item.NumberOfHouseholdMembers = TryParseInt(val); break;
                        case "Male": item.Male = TryParseInt(val); break;
                        case "Female": item.Female = TryParseInt(val); break;
                        case "NameOfPlaceWhereTheRoadWasRehabilitated": item.NameOfPlaceWhereTheRoadWasRehabilitated = Clean(val); break;
                        case "ContactNumber": item.ContactNumber = Clean(val); break;
                    }
                }

                if (string.IsNullOrEmpty(item.NationalIdNumber))
                {
                    failedList.Add(new { Row = r, Reason = "Missing NationalIdNumber" });
                    continue;
                }

                var existing = _context.RoadUsers.FirstOrDefault(x => x.NationalIdNumber == item.NationalIdNumber);
                if (existing != null)
                {
                    existing.Province = item.Province;
                    existing.District = item.District;
                    existing.Ward = item.Ward;
                    existing.FirstName = item.FirstName;
                    existing.Surname = item.Surname;
                    existing.GenderOfHhh = item.GenderOfHhh;
                    existing.Yob = item.Yob;
                    existing.YouthStatus = item.YouthStatus;
                    existing.MaritalStatus = item.MaritalStatus;
                    existing.PwdStatus = item.PwdStatus;
                    existing.NumberOfHouseholdMembers = item.NumberOfHouseholdMembers;
                    existing.Male = item.Male;
                    existing.Female = item.Female;
                    existing.NameOfPlaceWhereTheRoadWasRehabilitated = item.NameOfPlaceWhereTheRoadWasRehabilitated;
                    existing.ContactNumber = item.ContactNumber;
                    updated++;
                }
                else
                {
                    item.CreatedAt = DateTime.Now;
                    _context.RoadUsers.Add(item);
                    inserted++;
                }
                list.Add(item);
            }

            await _context.SaveChangesAsync();
            return Ok(new { inserted, updated, failed = failedList.Count, failedList });
        }

        #endregion

        // ════════════════════════════════════════════════════════════════════════════
        #region SBU — CRUD + Upload
        // ════════════════════════════════════════════════════════════════════════════

        [HttpGet("sbu")]
        public async Task<IActionResult> GetAllSBU()
        {
            return Ok(await _context.SchoolBusinessUnits.OrderByDescending(x => x.CreatedAt).ToListAsync());
        }

        [HttpPost("AddSBU")]
        public async Task<IActionResult> AddSBU([FromBody] SchoolBusinessUnit item)
        {
            if (item == null) return BadRequest("SBU data is required.");
            item.CreatedAt = DateTime.Now;
            _context.SchoolBusinessUnits.Add(item);
            await _context.SaveChangesAsync();
            return Ok(new { message = "SBU record added successfully.", nameOfSchoolBusinessUnit = item.NameOfSchoolBusinessUnit });
        }

        [HttpPut("UpdateSBU/{nameOfSchoolBusinessUnit}/{district}")]
        public async Task<IActionResult> UpdateSBU(string nameOfSchoolBusinessUnit, string district, [FromBody] SchoolBusinessUnit updated)
        {
            var existing = await _context.SchoolBusinessUnits
                .FirstOrDefaultAsync(x =>
                    x.NameOfSchoolBusinessUnit == nameOfSchoolBusinessUnit &&
                    x.District == district);

            if (existing == null)
                return NotFound($"SBU '{nameOfSchoolBusinessUnit}' in district '{district}' not found.");

            existing.Province = updated.Province;
            existing.Ward = updated.Ward;
            existing.NumberOfFemaleStudents = updated.NumberOfFemaleStudents;
            existing.NumberOfMaleStudents = updated.NumberOfMaleStudents;
            existing.NameOfSchoolHead = updated.NameOfSchoolHead;
            existing.ContactNumberOfTheSchoolHead = updated.ContactNumberOfTheSchoolHead;
            existing.Latitude = updated.Latitude;
            existing.Longitude = updated.Longitude;

            await _context.SaveChangesAsync();
            return Ok(new { message = "SBU record updated successfully." });
        }

        [HttpDelete("DeleteSBU/{nameOfSchoolBusinessUnit}/{district}")]
        public async Task<IActionResult> DeleteSBU(string nameOfSchoolBusinessUnit, string district)
        {
            var existing = await _context.SchoolBusinessUnits
                .FirstOrDefaultAsync(x =>
                    x.NameOfSchoolBusinessUnit == nameOfSchoolBusinessUnit &&
                    x.District == district);

            if (existing == null)
                return NotFound($"SBU '{nameOfSchoolBusinessUnit}' in district '{district}' not found.");

            _context.SchoolBusinessUnits.Remove(existing);
            await _context.SaveChangesAsync();
            return Ok(new { message = "SBU record deleted successfully." });
        }

        [HttpPost("SBUExcelUpload")]
        public async Task<IActionResult> UploadExcelSBU(IFormFile file)
        {
            if (file == null || file.Length == 0) return BadRequest("No file uploaded.");

            var list = new List<SchoolBusinessUnit>();
            var failed = new List<object>();
            int inserted = 0, updated = 0;

            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "UploadedFiles", "SBU");
            if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);
            var fileName = $"{Path.GetFileNameWithoutExtension(file.FileName)}_{DateTime.Now:yyyyMMdd_HHmmss}{Path.GetExtension(file.FileName)}";
            using (var streams = new FileStream(Path.Combine(uploadsFolder, fileName), FileMode.Create))
                await file.CopyToAsync(streams);

            using var stream = new MemoryStream();
            await file.CopyToAsync(stream);
            ExcelPackage.License.SetNonCommercialPersonal("Tafadzwa Mazani");
            using var package = new ExcelPackage(stream);
            var ws = package.Workbook.Worksheets.FirstOrDefault();
            if (ws?.Dimension == null) return BadRequest("Invalid or empty Excel file.");

            int rows = ws.Dimension.Rows;
            int cols = ws.Dimension.Columns;
            var headers = new Dictionary<int, string>();
            for (int c = 1; c <= cols; c++) headers[c] = ws.Cells[1, c].Text.Trim();

            for (int r = 2; r <= rows; r++)
            {
                var item = new SchoolBusinessUnit();
                foreach (var h in headers)
                {
                    var val = ws.Cells[r, h.Key].Text.Trim();
                    switch (h.Value)
                    {
                        case "Province": item.Province = Clean(val); break;
                        case "District": item.District = Clean(val); break;
                        case "Ward": item.Ward = Clean(val); break;
                        case "NameOfSchoolBusinessUnit": item.NameOfSchoolBusinessUnit = Clean(val); break;
                        case "NumberOfFemaleStudents": item.NumberOfFemaleStudents = TryParseInt(val); break;
                        case "NumberOfMaleStudents": item.NumberOfMaleStudents = TryParseInt(val); break;
                        case "NameOfSchoolHead": item.NameOfSchoolHead = Clean(val); break;
                        case "ContactNumberOfTheSchoolHead": item.ContactNumberOfTheSchoolHead = Clean(val); break;
                        case "Latitude": item.Latitude = TryParseDecimal(val); break;
                        case "Longitude": item.Longitude = TryParseDecimal(val); break;
                    }
                }

                if (string.IsNullOrEmpty(item.NameOfSchoolBusinessUnit) || string.IsNullOrEmpty(item.District))
                {
                    failed.Add(new { Row = r, Reason = "Missing NameOfSchoolBusinessUnit or District" });
                    continue;
                }

                var existing = _context.SchoolBusinessUnits.FirstOrDefault(x =>
                    x.NameOfSchoolBusinessUnit == item.NameOfSchoolBusinessUnit &&
                    x.District == item.District);

                if (existing != null)
                {
                    existing.Province = item.Province;
                    existing.Ward = item.Ward;
                    existing.NumberOfFemaleStudents = item.NumberOfFemaleStudents;
                    existing.NumberOfMaleStudents = item.NumberOfMaleStudents;
                    existing.NameOfSchoolHead = item.NameOfSchoolHead;
                    existing.ContactNumberOfTheSchoolHead = item.ContactNumberOfTheSchoolHead;
                    existing.Latitude = item.Latitude;
                    existing.Longitude = item.Longitude;
                    updated++;
                }
                else
                {
                    item.CreatedAt = DateTime.Now;
                    _context.SchoolBusinessUnits.Add(item);
                    inserted++;
                }
                list.Add(item);
            }

            await _context.SaveChangesAsync();
            return Ok(new { inserted, updated, failed = failed.Count });
        }

        #endregion

        // ════════════════════════════════════════════════════════════════════════════
        #region YBU — CRUD + Upload
        // ════════════════════════════════════════════════════════════════════════════

        [HttpGet("GetAllYBUMembers")]
        public async Task<IActionResult> GetAllYBUMembers()
        {
            return Ok(await _context.SacpYbuMembers.OrderBy(x => x.Province).ThenBy(x => x.District).ToListAsync());
        }

        [HttpPost("AddYBU")]
        public async Task<IActionResult> AddYBU([FromBody] SacpYbuMember item)
        {
            if (item == null) return BadRequest("YBU member data is required.");
            item.CreatedAt = DateTime.Now;
            _context.SacpYbuMembers.Add(item);
            await _context.SaveChangesAsync();
            return Ok(new { message = "YBU member added successfully.", hhdIdentifierNo = item.HhdIdentifierNo });
        }

        [HttpPut("UpdateYBU/{hhdIdentifierNo}/{idNumber}")]
        public async Task<IActionResult> UpdateYBU(string hhdIdentifierNo, string idNumber, [FromBody] SacpYbuMember updated)
        {
            var existing = await _context.SacpYbuMembers
                .FirstOrDefaultAsync(x =>
                    x.HhdIdentifierNo == hhdIdentifierNo &&
                    x.IdNumber == idNumber);

            if (existing == null)
                return NotFound($"YBU member with HhdIdentifierNo '{hhdIdentifierNo}' / IdNumber '{idNumber}' not found.");

            existing.Province = updated.Province;
            existing.District = updated.District;
            existing.Ward = updated.Ward;
            existing.Village = updated.Village;
            existing.Name = updated.Name;
            existing.Surname = updated.Surname;
            existing.Sex = updated.Sex;
            existing.Age = updated.Age;
            existing.DateOfBirth = updated.DateOfBirth;
            existing.ContactNumber = updated.ContactNumber;
            existing.MaritalStatus = updated.MaritalStatus;
            existing.Disability = updated.Disability;
            existing.HouseholdHeadSex = updated.HouseholdHeadSex;
            existing.VbuLandSize = updated.VbuLandSize;
            existing.AreaUnderProduction = updated.AreaUnderProduction;
            existing.IsVbuMember = updated.IsVbuMember;
            existing.VbuName = updated.VbuName;
            existing.LeadershipPosition = updated.LeadershipPosition;
            existing.SpecifyPosition = updated.SpecifyPosition;

            await _context.SaveChangesAsync();
            return Ok(new { message = "YBU member updated successfully." });
        }

        [HttpDelete("DeleteYBU/{hhdIdentifierNo}/{idNumber}")]
        public async Task<IActionResult> DeleteYBU(string hhdIdentifierNo, string idNumber)
        {
            var existing = await _context.SacpYbuMembers
                .FirstOrDefaultAsync(x =>
                    x.HhdIdentifierNo == hhdIdentifierNo &&
                    x.IdNumber == idNumber);

            if (existing == null)
                return NotFound($"YBU member with HhdIdentifierNo '{hhdIdentifierNo}' / IdNumber '{idNumber}' not found.");

            _context.SacpYbuMembers.Remove(existing);
            await _context.SaveChangesAsync();
            return Ok(new { message = "YBU member deleted successfully." });
        }

        [HttpPost("YBUExcelUpload")]
        public async Task<IActionResult> UploadExcelYBU(IFormFile file)
        {
            if (file == null || file.Length == 0) return BadRequest("No file uploaded.");

            var list = new List<SacpYbuMember>();
            var failed = new List<object>();
            int inserted = 0, updated = 0;

            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "UploadedFiles", "YBU");
            if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);
            var fileName = $"{Path.GetFileNameWithoutExtension(file.FileName)}_{DateTime.Now:yyyyMMdd_HHmmss}{Path.GetExtension(file.FileName)}";
            using (var saveStream = new FileStream(Path.Combine(uploadsFolder, fileName), FileMode.Create))
                await file.CopyToAsync(saveStream);

            using var stream = new MemoryStream();
            await file.CopyToAsync(stream);
            ExcelPackage.License.SetNonCommercialPersonal("Tafadzwa Mazani");
            using var package = new ExcelPackage(stream);
            var ws = package.Workbook.Worksheets.FirstOrDefault();
            if (ws?.Dimension == null) return BadRequest("The workbook appears to be empty.");

            int rows = ws.Dimension.Rows;
            int cols = ws.Dimension.Columns;
            var headers = new Dictionary<int, string>();
            for (int c = 1; c <= cols; c++) headers[c] = ws.Cells[1, c].Text.Trim();

            for (int r = 2; r <= rows; r++)
            {
                var item = new SacpYbuMember();
                foreach (var h in headers)
                {
                    var val = ws.Cells[r, h.Key].Text.Trim();
                    switch (h.Value)
                    {
                        case "HhdIdentifierNo": item.HhdIdentifierNo = Clean(val); break;
                        case "Province": item.Province = Clean(val); break;
                        case "District": item.District = Clean(val); break;
                        case "Ward": item.Ward = TryParseShort(val); break;
                        case "Village": item.Village = Clean(val); break;
                        case "Name": item.Name = Clean(val); break;
                        case "Surname": item.Surname = Clean(val); break;
                        case "Sex": item.Sex = Clean(val); break;
                        case "Age": item.Age = TryParseShort(val); break;
                        case "DateOfBirth": item.DateOfBirth = (DateTime)TryParseDate(val); break;
                        case "IdNumber": item.IdNumber = Clean(val); break;
                        case "ContactNumber": item.ContactNumber = Clean(val); break;
                        case "MaritalStatus": item.MaritalStatus = Clean(val); break;
                        case "Disability": item.Disability = Clean(val); break;
                        case "HouseholdHeadSex": item.HouseholdHeadSex = Clean(val); break;
                        case "VbuLandSize": item.VbuLandSize = (decimal)TryParseDecimal(val); break;
                        case "AreaUnderProduction": item.AreaUnderProduction = (decimal)TryParseDecimal(val); break;
                        case "IsVbuMember": item.IsVbuMember = Clean(val); break;
                        case "VbuName": item.VbuName = Clean(val); break;
                        case "LeadershipPosition": item.LeadershipPosition = Clean(val); break;
                        case "SpecifyPosition": item.SpecifyPosition = Clean(val); break;
                    }
                }

                if (string.IsNullOrEmpty(item.IdNumber) || string.IsNullOrEmpty(item.HhdIdentifierNo))
                {
                    failed.Add(new { Row = r, Reason = "Missing IdNumber or HhdIdentifierNo" });
                    continue;
                }

                var existing = _context.SacpYbuMembers.FirstOrDefault(x =>
                    x.IdNumber == item.IdNumber &&
                    x.HhdIdentifierNo == item.HhdIdentifierNo);

                if (existing != null)
                {
                    existing.Province = item.Province;
                    existing.District = item.District;
                    existing.Ward = item.Ward;
                    existing.Village = item.Village;
                    existing.Name = item.Name;
                    existing.Surname = item.Surname;
                    existing.Sex = item.Sex;
                    existing.Age = item.Age;
                    existing.DateOfBirth = item.DateOfBirth;
                    existing.ContactNumber = item.ContactNumber;
                    existing.MaritalStatus = item.MaritalStatus;
                    existing.Disability = item.Disability;
                    existing.HouseholdHeadSex = item.HouseholdHeadSex;
                    existing.VbuLandSize = item.VbuLandSize;
                    existing.AreaUnderProduction = item.AreaUnderProduction;
                    existing.IsVbuMember = item.IsVbuMember;
                    existing.VbuName = item.VbuName;
                    existing.LeadershipPosition = item.LeadershipPosition;
                    existing.SpecifyPosition = item.SpecifyPosition;
                    updated++;
                }
                else
                {
                    item.CreatedAt = DateTime.Now;
                    _context.SacpYbuMembers.Add(item);
                    inserted++;
                }
                list.Add(item);
            }

            await _context.SaveChangesAsync();
            return Ok(new { inserted, updated, failed = failed.Count, failedRows = failed });
        }

        #endregion

        // ════════════════════════════════════════════════════════════════════════════
        #region IRRIGATION — CRUD + Upload
        // ════════════════════════════════════════════════════════════════════════════

        [HttpGet("irrigation")]
        public async Task<IActionResult> GetAllIrrigationSchemes()
        {
            return Ok(await _context.IrrigationScheme.OrderByDescending(x => x.Id).ToListAsync());
        }

        [HttpPost("AddIrrigation")]
        public async Task<IActionResult> AddIrrigation([FromBody] IrrigationSchemesDatabase item)
        {
            if (item == null) return BadRequest("Irrigation data is required.");
            _context.IrrigationScheme.Add(item);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Irrigation record added successfully.", householdIdentifier = item.HouseholdIdentifier });
        }

        [HttpPut("UpdateIrrigation/{householdIdentifier}/{irrigationScheme}")]
        public async Task<IActionResult> UpdateIrrigation(string householdIdentifier, string irrigationScheme, [FromBody] IrrigationSchemesDatabase updated)
        {
            var existing = await _context.IrrigationScheme
                .FirstOrDefaultAsync(x =>
                    x.HouseholdIdentifier == householdIdentifier &&
                    x.IrrigationScheme == irrigationScheme);

            if (existing == null)
                return NotFound($"Irrigation record with HouseholdIdentifier '{householdIdentifier}' in scheme '{irrigationScheme}' not found.");

            existing.Province = updated.Province;
            existing.District = updated.District;
            existing.Ward = updated.Ward;
            existing.FirstName = updated.FirstName;
            existing.Surname = updated.Surname;
            existing.GenderOfRegisteredPerson = updated.GenderOfRegisteredPerson;
            existing.YearOfBirth = updated.YearOfBirth;
            existing.YouthStatus = updated.YouthStatus;
            existing.MaritalStatus = updated.MaritalStatus;
            existing.ContactNumber = updated.ContactNumber;
            existing.GenderOfHouseholdHead = updated.GenderOfHouseholdHead;
            existing.PwD = updated.PwD;
            existing.FamilySize = updated.FamilySize;
            existing.Male = updated.Male;
            existing.Female = updated.Female;
            existing.ImcPosition = updated.ImcPosition;
            existing.LeadershipPosition = updated.LeadershipPosition;
            existing.NameOfChairperson = updated.NameOfChairperson;
            existing.ContactNumberOfChairperson = updated.ContactNumberOfChairperson;

            await _context.SaveChangesAsync();
            return Ok(new { message = "Irrigation record updated successfully." });
        }

        [HttpDelete("DeleteIrrigation/{householdIdentifier}/{irrigationScheme}")]
        public async Task<IActionResult> DeleteIrrigation(string householdIdentifier, string irrigationScheme)
        {
            var existing = await _context.IrrigationScheme
                .FirstOrDefaultAsync(x =>
                    x.HouseholdIdentifier == householdIdentifier &&
                    x.IrrigationScheme == irrigationScheme);

            if (existing == null)
                return NotFound($"Irrigation record with HouseholdIdentifier '{householdIdentifier}' in scheme '{irrigationScheme}' not found.");

            _context.IrrigationScheme.Remove(existing);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Irrigation record deleted successfully." });
        }

        [HttpPost("IrrigationExcelUpload")]
        public async Task<IActionResult> UploadExcelIrrigation(IFormFile file)
        {
            if (file == null || file.Length == 0) return BadRequest("No file uploaded.");

            var failed = new List<object>();
            int inserted = 0, updated = 0;

            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "UploadedFiles", "Irrigation");
            if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);
            var fileName = $"{Path.GetFileNameWithoutExtension(file.FileName)}_{DateTime.Now:yyyyMMdd_HHmmss}{Path.GetExtension(file.FileName)}";
            using (var streams = new FileStream(Path.Combine(uploadsFolder, fileName), FileMode.Create))
                await file.CopyToAsync(streams);

            using var stream = new MemoryStream();
            await file.CopyToAsync(stream);
            ExcelPackage.License.SetNonCommercialPersonal("Tafadzwa Mazani");
            using var package = new ExcelPackage(stream);
            var ws = package.Workbook.Worksheets.FirstOrDefault();
            if (ws == null) return BadRequest("Invalid Excel file.");

            int rows = ws.Dimension.Rows;
            int cols = ws.Dimension.Columns;
            var headers = new Dictionary<int, string>();
            for (int c = 1; c <= cols; c++) headers[c] = ws.Cells[1, c].Text.Trim();

            var existingData = await _context.IrrigationScheme.ToListAsync();

            for (int r = 2; r <= rows; r++)
            {
                var item = new IrrigationSchemesDatabase();
                foreach (var h in headers)
                {
                    var val = ws.Cells[r, h.Key].Text.Trim();
                    switch (h.Value)
                    {
                        case "Province": item.Province = Clean(val); break;
                        case "District": item.District = Clean(val); break;
                        case "Ward": item.Ward = Clean(val); break;
                        case "IrrigationScheme": item.IrrigationScheme = Clean(val); break;
                        case "FirstName": item.FirstName = Clean(val); break;
                        case "Surname": item.Surname = Clean(val); break;
                        case "HouseholdIdentifier": item.HouseholdIdentifier = Clean(val); break;
                        case "GenderOfRegisteredPerson": item.GenderOfRegisteredPerson = val; break;
                        case "YearOfBirth": item.YearOfBirth = ParseInt(val); break;
                        case "YouthStatus": item.YouthStatus = val; break;
                        case "MaritalStatus": item.MaritalStatus = val; break;
                        case "ContactNumber": item.ContactNumber = Clean(val); break;
                        case "GenderOfHouseholdHead": item.GenderOfHouseholdHead = val; break;
                        case "PwD": item.PwD = val; break;
                        case "FamilySize": item.FamilySize = ParseInt(val); break;
                        case "Male": item.Male = ParseInt(val); break;
                        case "Female": item.Female = ParseInt(val); break;
                        case "ImcPosition": item.ImcPosition = Clean(val); break;
                        case "LeadershipPosition": item.LeadershipPosition = Clean(val); break;
                        case "NameOfChairperson": item.NameOfChairperson = Clean(val); break;
                        case "ContactNumberOfChairperson": item.ContactNumberOfChairperson = Clean(val); break;
                    }
                }

                if (string.IsNullOrEmpty(item.FirstName) || string.IsNullOrEmpty(item.Surname) ||
                    !IsValidName(item.FirstName) || !IsValidName(item.Surname) ||
                    !IsValidGender(item.GenderOfRegisteredPerson))
                {
                    failed.Add(new { Row = r, Reason = "Validation failed" });
                    continue;
                }

                var existing = existingData.FirstOrDefault(x =>
                    x.FirstName == item.FirstName &&
                    x.Surname == item.Surname &&
                    x.ContactNumber == item.ContactNumber &&
                    x.IrrigationScheme == item.IrrigationScheme);

                if (existing != null)
                {
                    existing.Province = item.Province;
                    existing.District = item.District;
                    existing.Ward = item.Ward;
                    existing.YearOfBirth = item.YearOfBirth;
                    existing.YouthStatus = item.YouthStatus;
                    existing.MaritalStatus = item.MaritalStatus;
                    existing.GenderOfHouseholdHead = item.GenderOfHouseholdHead;
                    existing.PwD = item.PwD;
                    existing.FamilySize = item.FamilySize;
                    existing.Male = item.Male;
                    existing.Female = item.Female;
                    existing.ImcPosition = item.ImcPosition;
                    existing.LeadershipPosition = item.LeadershipPosition;
                    existing.NameOfChairperson = item.NameOfChairperson;
                    existing.ContactNumberOfChairperson = item.ContactNumberOfChairperson;
                    updated++;
                }
                else
                {
                    _context.IrrigationScheme.Add(item);
                    inserted++;
                }
            }

            await _context.SaveChangesAsync();
            return Ok(new { inserted, updated, failed = failed.Count });
        }

        #endregion

        // ════════════════════════════════════════════════════════════════════════════
        #region EMPLOYMENT — CRUD + Upload
        // ════════════════════════════════════════════════════════════════════════════

        [HttpGet("employee")]
        public async Task<IActionResult> GetAllEmploymentRecords()
        {
            return Ok(await _context.EmploymentRecords.ToListAsync());
        }

        [HttpPost("AddEmployment")]
        public async Task<IActionResult> AddEmployment([FromBody] EmploymentRecord item)
        {
            if (item == null) return BadRequest("Employment data is required.");
            _context.EmploymentRecords.Add(item);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Employment record added successfully.", nationalIdNumber = item.NationalIdNumber });
        }

        [HttpPut("UpdateEmployment/{nationalIdNumber}")]
        public async Task<IActionResult> UpdateEmployment(string nationalIdNumber, [FromBody] EmploymentRecord updated)
        {
            var existing = await _context.EmploymentRecords
                .FirstOrDefaultAsync(x => x.NationalIdNumber == nationalIdNumber);

            if (existing == null)
            
            await _context.SaveChangesAsync();
            return Ok(new { message = "Employment record updated successfully." });
        }

        [HttpDelete("DeleteEmployment/{nationalIdNumber}")]
        public async Task<IActionResult> DeleteEmployment(string nationalIdNumber)
        {
            var existing = await _context.EmploymentRecords
                .FirstOrDefaultAsync(x => x.NationalIdNumber == nationalIdNumber);

            if (existing == null)
                return NotFound($"Employment record with NationalIdNumber '{nationalIdNumber}' not found.");

            _context.EmploymentRecords.Remove(existing);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Employment record deleted successfully." });
        }

        [HttpPost("EmploymentExcelUpload")]
        public async Task<IActionResult> UploadExcelEmployment(IFormFile file)
        {
            if (file == null || file.Length == 0) return BadRequest("No file uploaded.");

            int inserted = 0, updated = 0;
            var failed = new List<object>();
            var list = new List<EmploymentRecord>();

            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "UploadedFiles", "Employee");
            if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);
            var fileName = $"{Path.GetFileNameWithoutExtension(file.FileName)}_{DateTime.Now:yyyyMMdd_HHmmss}{Path.GetExtension(file.FileName)}";
            using (var streamFile = new FileStream(Path.Combine(uploadsFolder, fileName), FileMode.Create))
                await file.CopyToAsync(streamFile);

            using var stream = new MemoryStream();
            await file.CopyToAsync(stream);
            ExcelPackage.License.SetNonCommercialPersonal("Tafadzwa Mazani");
            using var package = new ExcelPackage(stream);
            var ws = package.Workbook.Worksheets.FirstOrDefault();
            if (ws == null) return BadRequest("No worksheet found in the Excel file.");

            int rows = ws.Dimension.Rows;
            int cols = ws.Dimension.Columns;
            var headers = new Dictionary<int, string>();
            for (int c = 1; c <= cols; c++) headers[c] = ws.Cells[1, c].Text.Trim();

            for (int r = 2; r <= rows; r++)
            {
                var item = new EmploymentRecord();
                foreach (var h in headers)
                {
                    var val = ws.Cells[r, h.Key].Text.Trim();
                    switch (h.Value)
                    {
                        case "Province": item.Province = Clean(val); break;
                        case "District": item.District = Clean(val); break;
                        case "Ward": item.Ward = Clean(val); break;
                        case "NameOfVillage": item.NameOfVillage = Clean(val); break;
                        case "FirstName": item.FirstName = Clean(val); break;
                        case "Surname": item.Surname = Clean(val); break;
                        case "NationalIdNumber": item.NationalIdNumber = val; break;
                        case "Gender": item.Gender = val; break;
                        case "Yob": item.Yob = TryParseInt(val); break;
                        case "YouthStatus": item.YouthStatus = Clean(val); break;
                        case "MaritalStatus": item.MaritalStatus = Clean(val); break;
                        case "ContactNumber": item.ContactNumber = Clean(val); break;
                        case "GenderOfHhh": item.GenderOfHhh = val; break;
                        case "PwDStatus": item.PwDStatus = Clean(val); break;
                        case "FamilySize": item.FamilySize = TryParseInt(val); break;
                        case "Male": item.Male = TryParseInt(val); break;
                        case "Female": item.Female = TryParseInt(val); break;
                        case "Employer": item.Employer = Clean(val); break;
                        case "TypeOfEmployment": item.TypeOfEmployment = Clean(val); break;
                        case "DurationOfEmploymentWorkContract": item.DurationOfEmploymentWorkContract = Clean(val); break;
                        case "MainServiceRendered": item.MainServiceRendered = Clean(val); break;
                        case "Designation": item.Designation = Clean(val); break;
                        case "AnnualIncomeUsd": item.AnnualIncomeUsd = TryParseDecimal(val); break;
                        case "HaveYouReceivedAnyTrainingFromSacp": item.HaveYouReceivedAnyTrainingFromSacp = Clean(val); break;
                        case "SpecifyTrainingMostBeneficial": item.SpecifyTrainingMostBeneficial = Clean(val); break;
                    }
                }

                if (string.IsNullOrEmpty(item.FirstName) || string.IsNullOrEmpty(item.Surname) ||
                    string.IsNullOrEmpty(item.NationalIdNumber) || string.IsNullOrEmpty(item.Gender))
                {
                    failed.Add(new { Row = r, Reason = "Missing required fields" });
                    continue;
                }

                var existing = _context.EmploymentRecords.FirstOrDefault(x => x.NationalIdNumber == item.NationalIdNumber);
                if (existing != null)
                {
                    existing.Province = item.Province;
                    existing.District = item.District;
                    existing.Ward = item.Ward;
                    existing.NameOfVillage = item.NameOfVillage;
                    existing.FirstName = item.FirstName;
                    existing.Surname = item.Surname;
                    existing.Gender = item.Gender;
                    existing.Yob = item.Yob;
                    existing.YouthStatus = item.YouthStatus;
                    existing.MaritalStatus = item.MaritalStatus;
                    existing.ContactNumber = item.ContactNumber;
                    existing.GenderOfHhh = item.GenderOfHhh;
                    existing.PwDStatus = item.PwDStatus;
                    existing.FamilySize = item.FamilySize;
                    existing.Male = item.Male;
                    existing.Female = item.Female;
                    existing.Employer = item.Employer;
                    existing.TypeOfEmployment = item.TypeOfEmployment;
                    existing.DurationOfEmploymentWorkContract = item.DurationOfEmploymentWorkContract;
                    existing.MainServiceRendered = item.MainServiceRendered;
                    existing.Designation = item.Designation;
                    existing.AnnualIncomeUsd = item.AnnualIncomeUsd;
                    existing.HaveYouReceivedAnyTrainingFromSacp = item.HaveYouReceivedAnyTrainingFromSacp;
                    existing.SpecifyTrainingMostBeneficial = item.SpecifyTrainingMostBeneficial;
                    updated++;
                }
                else
                {
                    _context.EmploymentRecords.Add(item);
                    inserted++;
                }
                list.Add(item);
            }

            await _context.SaveChangesAsync();
            return Ok(new { inserted, updated, failed = failed.Count });
        }

        #endregion

        // ════════════════════════════════════════════════════════════════════════════
        #region DASHBOARD
        // ════════════════════════════════════════════════════════════════════════════

        [HttpGet("dashboard")]
        public async Task<IActionResult> GetActivityReport()
        {
            var sql = @"
                SELECT TOP (100) PERCENT sa.Description AS Activity,
                       CAST(COUNT(p.ParticipantId) AS INT) AS Achievement,
                       CAST(ar.target AS INT) AS Target
                FROM dbo.GeneralActivities AS ga
                INNER JOIN dbo.SubActivity AS sa ON ga.ActivityId = sa.Id
                INNER JOIN dbo.activity_report AS ar ON sa.Id = ar.activity_id
                LEFT OUTER JOIN (
                    SELECT Gtid, CAST(ParticipantNationalId AS NVARCHAR(50)) AS ParticipantId FROM dbo.tblParticipants
                    UNION ALL
                    SELECT Gtid, CAST(Id AS NVARCHAR(50)) AS ParticipantId FROM dbo.StakeholderParticipants
                ) AS p ON ga.Id = p.Gtid
                WHERE sa.Description IN (
                    'Financial Literacy Training','BDS Training','CSA','GALS',
                    'Nutrition & SBCC','SHEP Training','NRM & ESS training',
                    'CSA Training-Crop Production','CSA Training-Livestock Production',
                    'Training on income-generating activities or business Management (BDS, FL)'
                )
                GROUP BY sa.Description, ar.target
                ORDER BY Activity";

            var result = await _context.Dash.FromSqlRaw(sql).AsNoTracking().ToListAsync();
            return Ok(result);
        }

        #endregion
    }
}