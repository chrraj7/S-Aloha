namespace SAloha.Api.Core.Auth;

/// <summary>Application role and direct AD groups of a directory account.</summary>
public record DirectoryAccount(string Role, IReadOnlyCollection<string> Groups);

/// <summary>R6: unreachable directory (server absent, connection or service account refused).</summary>
public class DirectoryUnavailableException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>Checking a password in the directory, for sign-in.</summary>
public interface IAuthenticator
{
    /// <summary>The authenticated account, or null (invalid credentials, account outside the groups); raises <see cref="DirectoryUnavailableException"/> if the directory is unreachable.</summary>
    Task<(string Username, string DisplayName, string Role, IReadOnlyCollection<string> Groups)?> AuthenticateAsync(string username, string password);
}

/// <summary>Member of an AD role group (ADM-10): account, name, highest role, direct AD groups.</summary>
public record RosterEntry(string Username, string DisplayName, string Role, IReadOnlyList<string> RoleGroups, IReadOnlyList<string> Groups);

/// <summary>ADM-10: the members of the AD role groups, read live from the directory.</summary>
public interface IDirectoryRoster
{
    /// <summary>Raises <see cref="DirectoryUnavailableException"/> if the directory is unreachable.</summary>
    Task<List<RosterEntry>> RoleMembersAsync();
}

/// <summary>Directory of accounts, to know the role of another user than oneself (INC-13).</summary>
public interface IUserDirectory
{
    /// <summary>The account, or null if it does not exist or is in no allowed group; raises an exception if the directory is unreachable.</summary>
    Task<DirectoryAccount?> FindAsync(string username);
}

/// <summary>
/// RED-08, OPT-24: the directory accounts among names found in a text (<c>firstname.lastname</c> form), so that an
/// account is not taken for a host name. Every directory account counts, whether it has a role in the application or not.
/// </summary>
public interface IAccountDirectory
{
    /// <summary>The names that are accounts, in the spelling received; raises <see cref="DirectoryUnavailableException"/> if the directory is unreachable.</summary>
    Task<IReadOnlyList<string>> ExistingAsync(IReadOnlyCollection<string> names);
}
