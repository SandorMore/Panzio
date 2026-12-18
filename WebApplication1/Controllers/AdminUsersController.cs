using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.DTOs;
using WebApplication1.Models;

namespace WebApplication1.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/users")]
public sealed class AdminUsersController(
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole<int>> roleManager,
    panzioDbContext context) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AdminUserResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        var users = await userManager.Users
            .AsNoTracking()
            .OrderBy(user => user.Email)
            .ToListAsync(cancellationToken);
        var results = new List<AdminUserResponse>(users.Count);

        foreach (var user in users)
        {
            var guestId = await context.Guests
                .Where(guest => guest.UserId == user.Id)
                .Select(guest => (int?)guest.Id)
                .FirstOrDefaultAsync(cancellationToken);
            var lockoutEnd = await userManager.GetLockoutEndDateAsync(user);
            results.Add(new AdminUserResponse(
                user.Id,
                user.Email ?? string.Empty,
                user.PhoneNumber,
                guestId,
                (await userManager.GetRolesAsync(user)).ToArray(),
                lockoutEnd > DateTimeOffset.UtcNow));
        }

        return Ok(results);
    }

    [HttpGet("roles")]
    public async Task<ActionResult<IReadOnlyList<string>>> GetRoles(CancellationToken cancellationToken)
    {
        var roles = await roleManager.Roles
            .AsNoTracking()
            .Select(role => role.Name!)
            .OrderBy(name => name)
            .ToListAsync(cancellationToken);
        return Ok(roles);
    }

    [HttpPut("{id:int}/role")]
    public async Task<ActionResult<AdminUserResponse>> SetRole(
        int id,
        AssignRoleRequest request,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
            return NotFound("Nincs ilyen felhasználó.");

        if (!await roleManager.RoleExistsAsync(request.Role))
            return BadRequest("Ismeretlen szerepkör.");

        var existingRoles = await userManager.GetRolesAsync(user);
        if (existingRoles.Contains("Admin") &&
            request.Role != "Admin" &&
            (User.FindFirstValue(ClaimTypes.NameIdentifier) == user.Id.ToString() ||
             (await userManager.GetUsersInRoleAsync("Admin")).Count <= 1))
            return UnprocessableEntity("Az utolsó adminisztrátor vagy a saját admin szerepkör nem távolítható el.");

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var removeResult = await userManager.RemoveFromRolesAsync(user, existingRoles);
        if (!removeResult.Succeeded)
            return BadRequest(new ValidationProblemDetails(removeResult.Errors
                .GroupBy(error => error.Code)
                .ToDictionary(group => group.Key, group => group.Select(error => error.Description).ToArray())));

        var addResult = await userManager.AddToRoleAsync(user, request.Role);
        if (!addResult.Succeeded)
            return BadRequest(new ValidationProblemDetails(addResult.Errors
                .GroupBy(error => error.Code)
                .ToDictionary(group => group.Key, group => group.Select(error => error.Description).ToArray())));

        await transaction.CommitAsync(cancellationToken);
        var guestId = await context.Guests
            .Where(guest => guest.UserId == user.Id)
            .Select(guest => (int?)guest.Id)
            .FirstOrDefaultAsync(cancellationToken);
        var lockoutEnd = await userManager.GetLockoutEndDateAsync(user);
        return Ok(new AdminUserResponse(
            user.Id,
            user.Email ?? string.Empty,
            user.PhoneNumber,
            guestId,
            (await userManager.GetRolesAsync(user)).ToArray(),
            lockoutEnd > DateTimeOffset.UtcNow));
    }
}
