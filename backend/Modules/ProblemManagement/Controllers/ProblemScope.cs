using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Perimeters;

namespace SAloha.Api.Modules.ProblemManagement;

/// <summary>Analyses and actions follow the perimeter of their problem (PER-05, PER-06).</summary>
public static class ProblemScope
{
    /// <summary>Perimeter of the problem if the user can see it, otherwise null (404).</summary>
    public static async Task<int?> VisiblePerimeterAsync(AppDbContext db, PerimeterAccess access, int problemId)
    {
        var perimeter = await db.Problems.Where(p => p.Id == problemId).Select(p => (int?)p.PerimeterId).FirstOrDefaultAsync();
        return perimeter is not null && (await access.GetAsync()).Sees(perimeter.Value) ? perimeter : null;
    }
}
