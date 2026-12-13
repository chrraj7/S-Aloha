using SAloha.Api.Core.Auth;

namespace SAloha.Api.Tests;

/// <summary>Members of the role groups for the tests (ADM-10); <see cref="Unavailable"/> simulates an unreachable directory.</summary>
public sealed class FakeRoster : IDirectoryRoster
{
    public static List<RosterEntry> Members { get; } = [];
    public static bool Unavailable { get; set; }

    public Task<List<RosterEntry>> RoleMembersAsync() => Unavailable
        ? throw new DirectoryUnavailableException("Annuaire injoignable (test).")
        : Task.FromResult(Members.ToList());
}
