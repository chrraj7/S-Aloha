namespace Tafarina.Api.Core.Auth;

/// <summary>Rôle applicatif et groupes AD directs d'un compte de l'annuaire.</summary>
public record DirectoryAccount(string Role, IReadOnlyCollection<string> Groups);

/// <summary>R6 : annuaire injoignable (serveur absent, connexion ou compte de service refusés).</summary>
public class DirectoryUnavailableException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>Vérification d'un mot de passe dans l'annuaire, pour la connexion.</summary>
public interface IAuthenticator
{
    /// <summary>Le compte authentifié, ou null (identifiants invalides, compte hors des groupes) ; lève <see cref="DirectoryUnavailableException"/> si l'annuaire est injoignable.</summary>
    Task<(string Username, string DisplayName, string Role, IReadOnlyCollection<string> Groups)?> AuthenticateAsync(string username, string password);
}

/// <summary>Membre d'un groupe AD de rôle (ADM-10) : compte, nom, rôle le plus élevé, groupes AD directs.</summary>
public record RosterEntry(string Username, string DisplayName, string Role, IReadOnlyList<string> RoleGroups, IReadOnlyList<string> Groups);

/// <summary>ADM-10 : les membres des groupes AD de rôle, lus en direct dans l'annuaire.</summary>
public interface IDirectoryRoster
{
    /// <summary>Lève <see cref="DirectoryUnavailableException"/> si l'annuaire est injoignable.</summary>
    Task<List<RosterEntry>> RoleMembersAsync();
}

/// <summary>Annuaire des comptes, pour connaître le rôle d'un autre utilisateur que soi (INC-13).</summary>
public interface IUserDirectory
{
    /// <summary>Le compte, ou null s'il n'existe pas ou n'est dans aucun groupe autorisé ; lève une exception si l'annuaire est injoignable.</summary>
    Task<DirectoryAccount?> FindAsync(string username);
}

/// <summary>
/// RED-08, OPT-24 : les comptes de l'annuaire parmi des noms relevés dans un texte (forme <c>prenom.nom</c>), pour qu'un
/// compte ne soit pas pris pour un nom d'hôte. Tout compte de l'annuaire compte, qu'il ait un rôle dans l'application ou non.
/// </summary>
public interface IAccountDirectory
{
    /// <summary>Les noms qui sont des comptes, dans la graphie reçue ; lève <see cref="DirectoryUnavailableException"/> si l'annuaire est injoignable.</summary>
    Task<IReadOnlyList<string>> ExistingAsync(IReadOnlyCollection<string> names);
}
