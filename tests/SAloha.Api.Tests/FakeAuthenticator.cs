using SAloha.Api.Core.Auth;

namespace SAloha.Api.Tests;

/// <summary>
/// Test sign-in (S5): the password <see cref="Password"/> opens a session for
/// any account, with the role given by <see cref="FakeUserDirectory"/>; any other
/// password goes through the real LDAP service, unreachable in tests (R6: 503).
/// </summary>
public sealed class FakeAuthenticator(LdapService ldap, FakeUserDirectory directory) : IAuthenticator
{
    public const string Password = "mot-de-passe-de-test";

    public async Task<(string Username, string DisplayName, string Role, IReadOnlyCollection<string> Groups)?> AuthenticateAsync(string username, string password)
    {
        if (password != Password) return await ldap.AuthenticateAsync(username, password);
        var account = await directory.FindAsync(username);
        return account is null ? null : (username, username, account.Role, account.Groups);
    }
}
