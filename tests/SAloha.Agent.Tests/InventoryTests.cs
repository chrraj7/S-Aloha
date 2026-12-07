using System.Text;
using System.Text.Json;
using SAloha.Agent;
using SAloha.Agent.Inventory;

namespace SAloha.Agent.Tests;

/// <summary>CFG-63 : lecture de l'inventaire — Linux (os-release, paquets, services), SMBIOS, Windows, et rien d'un utilisateur.</summary>
public class InventoryTests
{
    [Fact]
    public void Linux_systeme_paquets_et_services()
    {
        Assert.Equal("Ubuntu 24.04.1 LTS", LinuxInventory.OsName("NAME=\"Ubuntu\"\nVERSION_ID=\"24.04\"\nPRETTY_NAME=\"Ubuntu 24.04.1 LTS\"\n"));
        Assert.Equal("Alpine Linux 3.21.0", LinuxInventory.OsName("# commentaire\nNAME='Alpine Linux'\nVERSION_ID=3.21.0\n"));
        Assert.Null(LinuxInventory.OsName(null));

        var packages = LinuxInventory.Packages("openssh-server\t1:9.6p1-3ubuntu13\ncurl\t8.5.0-2\nmusl-1.2.5-r1\n\nsans-version\n").ToList();
        Assert.Equal([new SoftwareInfo("openssh-server", "1:9.6p1-3ubuntu13"), new SoftwareInfo("curl", "8.5.0-2"),
            new SoftwareInfo("musl", "1.2.5-r1")], packages);

        var services = LinuxInventory.Services("ssh.service loaded active running OpenBSD Secure Shell server\n"
            + "cron.service loaded active running Regular background program processing daemon\nsystemd-journald.socket loaded active running\n").ToList();
        Assert.Equal(["ssh", "cron"], services);
    }

    [Fact]
    public void Doublons_et_limites_de_l_api()
    {
        var software = PostInventory.Distinct([new SoftwareInfo("Zoom", "6.1"), new SoftwareInfo("zoom", "6.1"), new SoftwareInfo("7-Zip", "24.08")]);
        Assert.Equal(["7-Zip", "Zoom"], software.Select(s => s.Name));
        Assert.Equal(AgentInfo.MaxSoftware, PostInventory.Distinct(Enumerable.Range(0, 6000).Select(i => new SoftwareInfo($"p{i}", "1"))).Count);
        Assert.Equal(["cron", "ssh"], PostInventory.Distinct(["ssh", "cron", "SSH"]));
        Assert.Equal(AgentInfo.MaxServices, PostInventory.Distinct(Enumerable.Range(0, 400).Select(i => $"s{i}")).Count);
    }

    [Fact]
    public void Valeurs_de_remplissage_du_micrologiciel_ecartees()
    {
        Assert.Null(PostInventory.Useful("To Be Filled By O.E.M."));
        Assert.Null(PostInventory.Useful(" Default string\n"));
        Assert.Null(PostInventory.Useful("0"));
        Assert.Equal("5CG1234XYZ", PostInventory.Useful("5CG1234XYZ\n"));
        Assert.Equal("workstation", PostInventory.KindOfChassis(10)); // portable
        Assert.Equal("workstation", PostInventory.KindOfChassis(3)); // bureau
        Assert.Equal("server", PostInventory.KindOfChassis(23)); // serveur en baie
        Assert.Null(PostInventory.KindOfChassis(1)); // autre (machine virtuelle)
    }

    [Fact]
    public void Smbios_constructeur_modele_serie_et_chassis()
    {
        var raw = Raw(
            Structure(0, [0x01, 0x02], "Dell Inc.", "1.2.3"), // BIOS : ignoré
            Structure(1, [0x01, 0x02, 0x03, 0x04], "Dell Inc.", "Latitude 7450", "1.0", "5CG1234XYZ"),
            Structure(3, [0x01, 0x8A], "Dell Inc."), // châssis 10 (portable), bit de verrou levé
            Structure(127, []));
        var info = Smbios.Parse(raw);
        Assert.Equal(new Smbios.Info("Dell Inc.", "Latitude 7450", "5CG1234XYZ", 10), info);

        var filler = Smbios.Parse(Raw(Structure(1, [0x01, 0x02, 0x00, 0x03], "To Be Filled By O.E.M.", "System Product Name", "Default string")));
        Assert.Equal(new Smbios.Info(null, null, null, null), filler);
        Assert.Equal(new Smbios.Info(null, null, null, null), Smbios.Parse([1, 2, 3]));
        // Table tronquée : on garde ce qui a été lu, sans lever.
        Assert.Equal("Dell Inc.", Smbios.Parse(raw[..(raw.Length - 12)]).Manufacturer);
    }

    [Fact]
    public void Windows_nom_du_systeme_et_type()
    {
        Assert.Equal(("Windows 11 Pro", "24H2"), WindowsFacts.OsName("Windows 10 Pro", "26100", "24H2"));
        Assert.Equal(("Windows 10 Enterprise", "22H2"), WindowsFacts.OsName("Windows 10 Enterprise", "19045", "22H2"));
        Assert.Equal(("Windows Server 2022 Standard", null), WindowsFacts.OsName("Windows Server 2022 Standard", "20348", null));
        Assert.Equal("workstation", WindowsFacts.KindOfProduct("WinNT"));
        Assert.Equal("server", WindowsFacts.KindOfProduct("ServerNT"));
        Assert.Equal("server", WindowsFacts.KindOfProduct("LanmanNT"));
        Assert.Null(WindowsFacts.KindOfProduct(null));
    }

    [Fact]
    public void Le_rapport_ne_porte_aucune_donnee_d_utilisateur()
    {
        var report = new Report("pc-01", "pc-01.corp.local", "corp.local", "Windows 11 Pro", "24H2", "workstation", "Dell Inc.",
            "Latitude 7450", "5CG1234XYZ", [new NetworkInterfaceInfo("Ethernet", "00:1A:2B:3C:4D:5E", ["10.58.0.21"])],
            [new SoftwareInfo("7-Zip", "24.08")], ["WinDefend"], "1.2.0");
        var keys = JsonDocument.Parse(JsonSerializer.Serialize(report, JsonSerializerOptions.Web)).RootElement.EnumerateObject().Select(p => p.Name).ToList();
        // Exactement le contrat de POST /api/agent/report (AgentReportDto) : ni compte, ni profil, ni fichier.
        Assert.Equal(["hostname", "fqdn", "domain", "operatingSystem", "osVersion", "kind", "manufacturer", "model", "serialNumber",
            "interfaces", "software", "services", "agentVersion"], keys);
    }

    /// <summary>Structure SMBIOS : type, longueur, poignée, champs, chaînes, double zéro.</summary>
    private static byte[] Structure(byte type, byte[] fields, params string[] strings)
    {
        var bytes = new List<byte> { type, (byte)(4 + fields.Length), 0x00, 0x00 };
        bytes.AddRange(fields);
        if (strings.Length == 0) bytes.AddRange([0, 0]);
        foreach (var s in strings) { bytes.AddRange(Encoding.ASCII.GetBytes(s)); bytes.Add(0); }
        if (strings.Length > 0) bytes.Add(0);
        return [.. bytes];
    }

    private static byte[] Raw(params byte[][] structures)
    {
        var table = structures.SelectMany(s => s).ToArray();
        return [0, 3, 4, 0, .. BitConverter.GetBytes(table.Length), .. table];
    }
}
