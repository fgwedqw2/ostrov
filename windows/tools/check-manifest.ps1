# Checks app.manifest the way Windows reads it when the exe starts (CreateActCtx), plus
# variants of the <msix> element, so a manifest Windows refuses is caught with a reason.
param([string]$Manifest = "windows/src/Ostrov/app.manifest")
Add-Type @"
using System; using System.Runtime.InteropServices;
public static class ActCtx {
  [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
  public struct ACTCTX { public int cbSize; public uint dwFlags; public string lpSource; public ushort wProcessorArchitecture;
    public ushort wLangId; public string lpAssemblyDirectory; public string lpResourceName; public string lpApplicationName; public IntPtr hModule; }
  [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern IntPtr CreateActCtxW(ref ACTCTX a);
  [DllImport("kernel32.dll")] static extern void ReleaseActCtx(IntPtr h);
  public static int Try(string path) {
    var a = new ACTCTX(); a.cbSize = Marshal.SizeOf(typeof(ACTCTX)); a.lpSource = path;
    var h = CreateActCtxW(ref a);
    if (h == new IntPtr(-1)) return Marshal.GetLastWin32Error();
    ReleaseActCtx(h); return 0;
  }
}
"@
$text = Get-Content $Manifest -Raw
$oid = "OID.2.25.311729368913984317654407730594956997722=1"
$variants = [ordered]@{
  "as is"            = $text
  "no msix element"  = [regex]::Replace($text, '(?s)\s*<msix\b.*?/>', '')
  "publisher CN only" = $text.Replace("CN=Ostrov, $oid", "CN=Ostrov")
  "no space"         = $text.Replace("CN=Ostrov, $oid", "CN=Ostrov,$oid")
  "OID quoted"       = $text.Replace("CN=Ostrov, $oid", "CN=Ostrov, OID.2.25.311729368913984317654407730594956997722=&quot;1&quot;")
}
$dir = Join-Path $env:RUNNER_TEMP "manifests"
New-Item -ItemType Directory -Force $dir | Out-Null
$bad = $false
$i = 0
foreach ($name in $variants.Keys) {
  $file = Join-Path $dir "v$i.manifest"; $i++
  Set-Content -Path $file -Value $variants[$name] -Encoding utf8
  $err = [ActCtx]::Try($file)
  Write-Output ("{0,-20} {1}" -f $name, $(if ($err -eq 0) { "ok" } else { "error $err" }))
  if ($name -eq "as is" -and $err -ne 0) { $bad = $true }
}
Get-WinEvent -FilterHashtable @{ LogName = "Application"; ProviderName = "SideBySide" } -MaxEvents 3 -ErrorAction SilentlyContinue | Format-List TimeCreated, Message
if ($bad) { Write-Error "Windows refuses app.manifest"; exit 1 }
