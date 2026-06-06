using Exercise6.Data;
using Exercise6.DTOs;
using Exercise6.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Exercise6.Controllers;

public class BedAssignmentsController :ControllerBase
{
    private readonly ApbdContext _context;

    public BedAssignmentsController(ApbdContext context)
    {
        _context = context;
    }

    [HttpPost("{pesel}/bedassignments")]
    public async Task<IActionResult> AssignBed(string pesel, [FromBody] BedAssigmentDto request)
    {
        var patient = await _context.Patients
            .FirstOrDefaultAsync(p => p.Pesel == pesel);

        if (patient == null)
            return NotFound(new { message = "Patient not found" });
        var ward = await _context.Wards
            .FirstOrDefaultAsync(w => w.Name == request.Ward);

        if (ward == null)
            return NotFound(new { message = "Ward not found" });

        var bedType = await _context.BedTypes
            .FirstOrDefaultAsync(bt => bt.Name == request.BedType);

        if (bedType == null)
            return NotFound(new { message = "Bed type not found" });
        var bed = await _context.Beds
            .Include(b => b.Room)
            .Where(b =>
                b.BedTypeId == bedType.Id &&
                b.Room.WardId == ward.Id)
            .Where(b =>
                !_context.BedAssignments.Any(a =>
                    a.BedId == b.Id &&
                    (
                        // overlap check
                        (request.To == null || a.From < request.To) &&
                        (a.To == null || a.To > request.From)
                    )
                ))
            .FirstOrDefaultAsync();
        if (bed == null)
        {
            return NotFound(new
            {
                message = "No available bed for selected ward, bed type and time range"
            });
        }
        var assignment = new BedAssignment
        {
            PatientPesel = patient.Pesel,
            BedId = bed.Id,
            From = request.From,
            To = request.To
        };

        _context.BedAssignments.Add(assignment);
        await _context.SaveChangesAsync();
        return Ok(new
        {
            message = "Bed assigned successfully",
            patientPesel = patient.Pesel,
            bedId = bed.Id,
            from = assignment.From,
            to = assignment.To
        });
    }
}