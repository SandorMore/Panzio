using Microsoft.AspNetCore.Identity;

namespace WebApplication1.Models;

public sealed class ApplicationUser : IdentityUser<int>
{
    public Guest? Guest { get; set; }
}
