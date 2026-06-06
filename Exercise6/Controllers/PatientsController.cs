using Exercise6.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Exercise6.Controllers;

[ApiController]
[Route("api/patients")]
public class PatientsController : ControllerBase
{
    private readonly ApbdContext _context;

    public PatientsController(ApbdContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetPatients([FromQuery] string? search)
    {
        var query = _context.Patients
            .Include(p => p.Admissions)
                .ThenInclude(a => a.Ward)
            .Include(p => p.BedAssignments)
                .ThenInclude(b => b.Bed)
                    .ThenInclude(b => b.BedType)
            .Include(p => p.BedAssignments)
                .ThenInclude(b => b.Bed)
                    .ThenInclude(b => b.Room)
                        .ThenInclude(r => r.Ward)
            .AsQueryable();

        // 🔎 SEARCH (LIKE %text%)
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(p =>
                EF.Functions.Like(p.FirstName, $"%{search}%") ||
                EF.Functions.Like(p.LastName, $"%{search}%"));
        }

        var result = await query
            .Select(p => new
            {
                pesel = p.Pesel,
                firstName = p.FirstName,
                lastName = p.LastName,
                age = p.Age,
                sex = p.Sex ? "Male" : "Female",

                admissions = p.Admissions.Select(a => new
                {
                    id = a.Id,
                    admissionDate = a.AdmissionDate,
                    dischargeDate = a.DischargeDate,
                    ward = new
                    {
                        id = a.Ward.Id,
                        name = a.Ward.Name,
                        description = a.Ward.Description
                    }
                }),

                bedAssignments = p.BedAssignments.Select(b => new
                {
                    id = b.Id,
                    from = b.From,
                    to = b.To,
                    bed = new
                    {
                        id = b.Bed.Id,
                        bedType = new
                        {
                            id = b.Bed.BedType.Id,
                            name = b.Bed.BedType.Name,
                            description = b.Bed.BedType.Description
                        },
                        room = new
                        {
                            id = b.Bed.Room.Id,
                            hasTv = b.Bed.Room.HasTv,
                            ward = new
                            {
                                id = b.Bed.Room.Ward.Id,
                                name = b.Bed.Room.Ward.Name,
                                description = b.Bed.Room.Ward.Description
                            }
                        }
                    }
                })
            })
            .ToListAsync();

        return Ok(result);
    }
}