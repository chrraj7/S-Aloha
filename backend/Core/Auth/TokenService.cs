using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace SAloha.Api.Core.Auth;

public class TokenService(IConfiguration config)
{
    /// <summary>Validity of the token (and of the session cookie).</summary>
    public TimeSpan Lifetime => TimeSpan.FromHours(double.Parse(config["Jwt:ExpiryHours"] ?? "8"));

    /// <summary>
    /// Session token: account, display name, role and AD groups (SOC-10: a record assigned to a
    /// group appears for each of its members).
    /// </summary>
    public string Create(string username, string displayName, string role, IEnumerable<string>? groups = null)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));
        var token = new JwtSecurityToken(
            issuer: config["Jwt:Issuer"],
            audience: config["Jwt:Audience"] ?? config["Jwt:Issuer"],   // S8
            claims: new[]
            {
                new Claim(ClaimTypes.Name, username),
                new Claim("displayName", displayName),
                new Claim(ClaimTypes.Role, role)
            }.Concat((groups ?? []).Select(g => new Claim(Principals.GroupClaim, g))),
            expires: DateTime.UtcNow.Add(Lifetime),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
