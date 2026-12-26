// Package identity for Ostrov.exe. Windows shows its notifications only to apps that have one.
// The identity comes from a tiny unsigned "package with external location" (windows/package,
// packed into identity.msix by CI and carried inside the exe). It holds a manifest and three logos
// and points at the folder Ostrov.exe is in. Windows 11 registers unsigned packages for the current
// user without admin rights. Once it is registered, Ostrov.exe started from that folder runs with
// the identity: the <msix> element in app.manifest names the package.
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Ostrov.Core;
using Windows.Management.Deployment;

namespace Ostrov.Services;

public static class Identity
{
    public const string Name = "Ostrov";
    // The OID marks an unsigned package. The package says OID...=1 (makeappx refuses quotes), the
    // exe's <msix> element says OID...="1" (Windows' side-by-side reader refuses it without): the same name.
    public const string Oid = "OID.2.25.311729368913984317654407730594956997722";
    public const string Publisher = "CN=Ostrov, " + Oid + "=1";

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern int GetCurrentPackageFullName(ref int length, StringBuilder? name);

    /// <summary>The full name of the package this process runs with, or null without one.</summary>
    public static string? Current
    {
        get
        {
            try
            {
                var len = 0;
                if (GetCurrentPackageFullName(ref len, null) != 122) return null;   // 122: buffer too small, so there is one
                var sb = new StringBuilder(len);
                return GetCurrentPackageFullName(ref len, sb) == 0 ? sb.ToString() : null;
            }
            catch { return null; }
        }
    }
    public static bool Has => Current != null;

    /// <summary>This build carries the package (CI builds do; one built without Windows' makeappx doesn't).</summary>
    public static bool Shipped => typeof(Identity).Assembly.GetManifestResourceInfo("identity.msix") != null;

    /// <summary>Windows registers unsigned packages from Windows 11 on.</summary>
    public static bool Supported => Environment.OSVersion.Version.Build >= 22000;

    public static string Folder => Path.GetDirectoryName(Paths.Exe) ?? "";

    /// <summary>The registered package for this user, if any (looked up at most every 3 s: the settings ask often).</summary>
    public static Windows.ApplicationModel.Package? Registered()
    {
        if (DateTime.UtcNow - lookedUp < TimeSpan.FromSeconds(3)) return found;
        // by name and the OID: Windows may keep the publisher string in another spelling
        try { found = new PackageManager().FindPackagesForUser("").FirstOrDefault(p => p.Id.Name == Name && p.Id.Publisher.Contains(Oid)); }
        catch (Exception e) { Log.Warn("identity: lookup: " + e.Message); found = null; }
        lookedUp = DateTime.UtcNow;
        return found;
    }
    static Windows.ApplicationModel.Package? found;
    static DateTime lookedUp;
    static void Forget() => lookedUp = DateTime.MinValue;

    static string? PathOf(Windows.ApplicationModel.Package p)
    {
        try { return p.EffectiveExternalPath; } catch { return null; }
    }

    static string VersionOf(Windows.ApplicationModel.Package p)
    {
        var v = p.Id.Version;
        return $"{v.Major}.{v.Minor}.{v.Build}.{v.Revision}";
    }

    /// <summary>The version in the package this exe carries ("" without one).</summary>
    public static string ShippedVersion
    {
        get
        {
            try
            {
                using var s = typeof(Identity).Assembly.GetManifestResourceStream("identity.msix");
                if (s == null) return "";
                using var zip = new ZipArchive(s, ZipArchiveMode.Read);
                using var r = new StreamReader(zip.GetEntry("AppxManifest.xml")!.Open());
                var m = Regex.Match(r.ReadToEnd(), @"<Identity\b[^>]*\bVersion=""([\d.]+)""");
                return m.Success ? m.Groups[1].Value : "";
            }
            catch { return ""; }
        }
    }

    /// <summary>
    /// on: this process has it. restart: registered for this folder, this process started before.
    /// stale: registered, but for another folder or another version. off: not registered.
    /// unsupported: Windows 10. missing: this build has no package.
    /// </summary>
    public static string State()
    {
        if (Has) return "on";
        if (!Shipped) return "missing";
        var p = Registered();
        if (p == null) return Supported ? "off" : "unsupported";
        return Fits(p) ? "restart" : "stale";
    }

    static bool Fits(Windows.ApplicationModel.Package p)
    {
        var path = PathOf(p);
        var here = path == null || string.Equals(Path.GetFullPath(path).TrimEnd('\\'), Path.GetFullPath(Folder).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
        return here && VersionOf(p) == ShippedVersion;
    }

    [ComImport, Guid("2e941141-7f97-4756-ba1d-9decde894a3d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IApplicationActivationManager
    {
        void ActivateApplication([MarshalAs(UnmanagedType.LPWStr)] string appUserModelId, [MarshalAs(UnmanagedType.LPWStr)] string arguments, int options, out uint processId);
    }
    [ComImport, Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C")]
    class ApplicationActivationManager { }

    /// <summary>
    /// Start Ostrov through its package, so the new copy has the identity. (The exe's own manifest can't
    /// name the package: the side-by-side reader refuses the unsigned publisher's spelling.) False if it failed.
    /// </summary>
    public static bool Activate(string args)
    {
        try
        {
            var p = Registered();
            if (p == null) return false;
            ((IApplicationActivationManager)new ApplicationActivationManager()).ActivateApplication(p.Id.FamilyName + "!Ostrov", args, 0, out var pid);
            Log.Info($"identity: started through the package, pid {pid}");
            return true;
        }
        catch (Exception e) { Log.Warn($"identity: activate: 0x{e.HResult:X8} {e.Message.Trim()}"); return false; }
    }

    /// <summary>Register the package for Ostrov.exe in its folder. Returns null when it worked, else what went wrong.</summary>
    public static async Task<string?> Register()
    {
        if (!Shipped) return "no identity package in this build";
        try
        {
            Forget();
            var old = Registered();
            if (old != null)
            {
                if (Fits(old)) return null;
                await Remove();                                  // another folder or version: the old one goes first
            }
            Directory.CreateDirectory(Paths.Local);
            var msix = Path.Combine(Paths.Local, "identity.msix");
            using (var s = typeof(Identity).Assembly.GetManifestResourceStream("identity.msix")!)
            using (var f = File.Create(msix)) s.CopyTo(f);
            var options = new AddPackageOptions
            {
                ExternalLocationUri = new Uri(Folder.TrimEnd('\\') + "\\"),
                AllowUnsigned = true,
                ForceUpdateFromAnyVersion = true,
            };
            var result = await new PackageManager().AddPackageByUriAsync(new Uri(msix), options);
            Forget();
            if (result.ExtendedErrorCode != null)
                return $"{result.ErrorText} (0x{result.ExtendedErrorCode.HResult:X8})";
            Log.Info($"identity: registered {ShippedVersion} for {Folder}");
            return null;
        }
        catch (Exception e)
        {
            Log.Warn("identity: register: " + e.Message);
            return $"{e.Message.Trim()} (0x{e.HResult:X8})";
        }
    }

    /// <summary>
    /// The settings' "turn off": a process running with the identity can't remove its own package
    /// (Windows closes the package's processes for that), so a hidden PowerShell does it once
    /// Ostrov has quit, then starts it again without.
    /// </summary>
    public static void RemoveAndRestart()
    {
        static string Q(string s) => "'" + s.Replace("'", "''") + "'";
        var script = $"Start-Sleep -Milliseconds 800; Get-AppxPackage -Name {Q(Name)} | Where-Object Publisher -like {Q("*" + Oid + "*")} | Remove-AppxPackage; Start-Process -FilePath {Q(Paths.Exe)}";
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("powershell.exe",
                new[] { "-NoProfile", "-NonInteractive", "-WindowStyle", "Hidden", "-Command", script }) { UseShellExecute = false, CreateNoWindow = true });
            Log.Info("identity: removing, then starting again");
            System.Windows.Application.Current.Shutdown();
        }
        catch (Exception e) { Log.Warn("identity: remove: " + e.Message); }
    }

    /// <summary>Unregister the package (before registering another one; the self-test). Not from a process that has it.</summary>
    public static async Task<string?> Remove()
    {
        try
        {
            var p = Registered();
            if (p == null) return null;
            await new PackageManager().RemovePackageAsync(p.Id.FullName);
            Forget();
            Log.Info("identity: removed");
            return null;
        }
        catch (Exception e)
        {
            Log.Warn("identity: remove: " + e.Message);
            return $"{e.Message.Trim()} (0x{e.HResult:X8})";
        }
    }
}
