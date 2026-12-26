# Which spellings of the unsigned publisher both makeappx (package rules) and the side-by-side
# reader (the exe's <msix> element) take. Diagnostic: prints a table, never fails.
$mk = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x64\makeappx.exe" | Sort-Object FullName -Descending | Select-Object -First 1
Add-Type @"
using System; using System.Runtime.InteropServices;
public static class ActCtx2 {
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
$oid = "OID.2.25.311729368913984317654407730594956997722"
$candidates = @(
  "CN=Ostrov, $oid=1",
  "CN=Ostrov, $oid=`"1`"",
  "$oid=1, CN=Ostrov",
  "$oid=`"1`", CN=Ostrov",
  "CN=`"Ostrov`", $oid=1",
  "CN=Ostrov, $oid=1, O=Ostrov",
  "O=Ostrov, $oid=1",
  "CN=Ostrov,$oid=`"1`"",
  "CN=Ostrov + $oid=1",
  "CN=Ostrov; $oid=1",
  "CN=Ostrov, $oid=01",
  "CN=Ostrov, OID.2.25.311729368913984317654407730594956997722=1 "
)
$appx = Get-Content windows/package/AppxManifest.xml -Raw
$sxs = Get-Content windows/src/Ostrov/app.manifest -Raw
$tmp = Join-Path $env:RUNNER_TEMP "publisher"
$i = 0
foreach ($c in $candidates) {
  $x = [Security.SecurityElement]::Escape($c)
  $d = Join-Path $tmp "p$i"; $i++
  New-Item -ItemType Directory -Force (Join-Path $d "Assets") | Out-Null
  Copy-Item windows/package/Assets/* (Join-Path $d "Assets")
  Set-Content (Join-Path $d "AppxManifest.xml") ([regex]::Replace($appx, 'Publisher="[^"]*"', "Publisher=`"$x`"")) -Encoding utf8
  & $mk.FullName pack /o /nv /d $d /p "$d.msix" *> "$d.log"
  $pack = if ($LASTEXITCODE -eq 0) { "ok" } else { "no" }
  Set-Content "$d.manifest" ([regex]::Replace($sxs, 'publisher="[^"]*"', "publisher=`"$x`"")) -Encoding utf8
  $e = [ActCtx2]::Try("$d.manifest")
  $act = if ($e -eq 0) { "ok" } else { "no" }
  Write-Output ("makeappx {0}  sxs {1}  {2}" -f $pack, $act, $c)
}
