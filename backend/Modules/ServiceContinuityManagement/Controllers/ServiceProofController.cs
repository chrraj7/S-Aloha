using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Organisation;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Modules.ServiceConfigurationManagement;

namespace Tafarina.Api.Modules.ServiceContinuityManagement;

/// <summary>
/// Preuve de continuité d'un service (F20, étape 5b) : son niveau de préparation, sa dernière épreuve et ses écarts
/// (SCM-20, SCM-34), et la preuve à confirmer (SCM-37).
/// </summary>
[ApiController]
[Route("api/services/{id:int}")]
[Authorize(Policy = "User")]
public class ServiceProofController(AppDbContext db, PerimeterAccess access, OrganisationClock clock) : ControllerBase
{
    private string Me => User.Identity?.Name ?? "";
    private string MyDisplay => User.FindFirst("displayName")?.Value ?? Me;

    /// <summary>
    /// Le niveau du service et ce qui lui manque, sa dernière épreuve avec ses écarts, et — s'il est éprouvé — les
    /// changements et incidents majeurs survenus depuis, qui demandent de confirmer la preuve. Le catalogue se lit de tous ;
    /// l'exercice de la dernière épreuve n'est nommé que si on le voit.
    /// </summary>
    [HttpGet("continuity-proof")]
    public async Task<IActionResult> Get(int id)
    {
        var scope = await access.GetAsync();
        var service = await db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
        if (service is null) return NotFound();
        var preparation = (await Resilience.PreparationAsync(db, scope, [service], clock.Today))[0];
        var proofs = await ExerciseProofs.LastAsync(db, [id]);
        var causes = (await ExerciseProofs.CausesAsync(db, proofs)).GetValueOrDefault(id) ?? [];
        var proof = proofs.GetValueOrDefault(id);
        var readiness = ReconstructionCapacity.Of(service, preparation, proof, clock.Today, causes.Count > 0);
        var confirmation = await db.ProofConfirmations.AsNoTracking().Where(c => c.ServiceId == id).OrderByDescending(c => c.ConfirmedAt).FirstOrDefaultAsync();
        var seen = proof is not null && scope.Sees(proof.PerimeterId);
        return Ok(new
        {
            readiness.Level, readiness.LevelName, readiness.Missing,
            LastProof = proof is null ? null : new
            {
                ExerciseId = seen ? proof.ExerciseId : (int?)null, Reference = seen ? proof.Reference : null, proof.Format, proof.PerformedOn,
                proof.RecoveryHours, proof.DataLossHours, proof.Complete, proof.NotRecovered, proof.Gaps,
            },
            ToConfirm = readiness.ProofToConfirm,
            // Les causes ne se lisent que d'un service éprouvé ; chacune mène à sa fiche, que son lecteur la voie ou non.
            Causes = readiness.ProofToConfirm ? causes : [],
            Confirmation = confirmation is null ? null : new { confirmation.ConfirmedAt, By = confirmation.ConfirmedByDisplayName, confirmation.Reason },
            CanConfirm = scope.ManagerOn(service.PerimeterId),
        });
    }

    /// <summary>
    /// SCM-37 : « preuve maintenue » — un gestionnaire du périmètre du service atteste, avec un motif tracé, que l'épreuve
    /// vaut encore malgré ce qui est survenu depuis. Le signal tombe ; un nouvel événement le relance.
    /// </summary>
    [HttpPost("proof-confirmation")]
    public async Task<IActionResult> Confirm(int id, ProofConfirmationDto dto)
    {
        var scope = await access.GetAsync();
        var service = await db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
        if (service is null) return NotFound();
        if (!scope.ManagerOn(service.PerimeterId)) return Forbid();
        if (string.IsNullOrWhiteSpace(dto.Reason)) return BadRequest(new { message = "Donner le motif pour lequel la preuve est maintenue." });
        if (dto.Reason.Trim().Length > 500) return BadRequest(new { message = "Le motif dépasse 500 caractères." });
        var preparation = (await Resilience.PreparationAsync(db, scope, [service], clock.Today))[0];
        var proofs = await ExerciseProofs.LastAsync(db, [id]);
        var causes = (await ExerciseProofs.CausesAsync(db, proofs)).GetValueOrDefault(id) ?? [];
        if (!ReconstructionCapacity.Of(service, preparation, proofs.GetValueOrDefault(id), clock.Today, causes.Count > 0).ProofToConfirm)
            return BadRequest(new { message = "Ce service n'a pas de preuve à confirmer." });
        db.ProofConfirmations.Add(new ProofConfirmation { ServiceId = id, ConfirmedAt = clock.UtcNow, ConfirmedBy = Me, ConfirmedByDisplayName = MyDisplay, Reason = dto.Reason.Trim() });
        await db.SaveChangesAsync();
        return await Get(id);
    }
}
