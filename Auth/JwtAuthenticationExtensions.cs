using System.Security.Claims;
using Clinic.Api.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Api.Auth;

public static class JwtAuthenticationExtensions
{
    public static IServiceCollection AddClinicJwtAuthentication(
        this IServiceCollection services,
        JwtTokenService tokenService)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = tokenService.CreateValidationParameters();
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = ValidateTokenAsync
                };
            });

        return services;
    }

    private static async Task ValidateTokenAsync(TokenValidatedContext context)
    {
        var userIdValue = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdValue, out var userId))
        {
            context.Fail("The token does not contain a valid user id.");
            return;
        }

        var db = context.HttpContext.RequestServices.GetRequiredService<ClinicDbContext>();
        if (!await db.Users.AnyAsync(
                user => user.Id == userId && user.IsActive,
                context.HttpContext.RequestAborted))
        {
            context.Fail("The account is inactive.");
            return;
        }

        var currentRoles = await (from link in db.UserRoles
                                  join role in db.Roles on link.RoleId equals role.Id
                                  where link.UserId == userId
                                  select role.Name).ToListAsync(context.HttpContext.RequestAborted);

        if (context.Principal?.Identity is not ClaimsIdentity identity)
            return;

        foreach (var existingRole in identity.FindAll(ClaimTypes.Role).ToArray())
            identity.RemoveClaim(existingRole);
        foreach (var role in currentRoles)
            identity.AddClaim(new Claim(ClaimTypes.Role, role));
    }
}
