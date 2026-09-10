using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace ERP.Api;

// Shared by /api/signup, /api/login, /api/dev/token (customer-facing, "Jwt" config
// section) and /api/admin/auth/login, /api/dev/platform-staff (staff-facing,
// "AdminJwt" section, a distinct signing key/audience — see Program.cs's second
// JWT Bearer scheme registration) so a customer-org token can never satisfy an
// admin endpoint's [Authorize(AuthenticationSchemes = "AdminAuth")] or vice versa.
internal static class JwtTokenIssuer
{
    public static string Issue(IConfiguration configuration, IEnumerable<Claim> claims, string configSection = "Jwt")
    {
        var jwt = configuration.GetSection(configSection);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["SigningKey"]!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: jwt["Issuer"],
            audience: jwt["Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
