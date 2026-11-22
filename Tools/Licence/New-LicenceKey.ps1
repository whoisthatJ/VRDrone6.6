<#
.SYNOPSIS
  Makes the vendor's licence key pair. Run it ONCE, on the vendor's own PC, and keep the private key safe.

.DESCRIPTION
  Writes the private key to -PrivateKey (a PEM file; choose a place OUTSIDE this repository, best on a drive that is
  not left in the PC) and the public half as a C# file to -PublicCs. To build it into the simulator, give
  -PublicCs Assets\_Project\Scripts\Edu\Core\LicencePublicKey.cs and rebuild. From that build on, the simulator asks
  for a licence signed with this key.

  Whoever has the private key can issue licences. If it is lost, no new licences can be issued for builds that hold
  its public half; if it leaks, anybody can issue them. It is never needed by the simulator, its installer, or a school.

.EXAMPLE
  pwsh Tools\Licence\New-LicenceKey.ps1 -PrivateKey E:\keys\ushqyr-licence.pem -PublicCs Assets\_Project\Scripts\Edu\Core\LicencePublicKey.cs
#>
param(
    [Parameter(Mandatory = $true)][string]$PrivateKey,
    [Parameter(Mandatory = $true)][string]$PublicCs,
    [int]$Bits = 3072,
    [switch]$Force
)
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$full = [System.IO.Path]::GetFullPath($PrivateKey)
if ($full.StartsWith($repo, [System.StringComparison]::OrdinalIgnoreCase)) { throw "The private key must not be kept inside the repository ($repo). Choose another place." }
if ((Test-Path $full) -and -not $Force) { throw "There is a key at $full already. A new key makes every licence issued with the old one useless in new builds. Use -Force only if that is meant." }
$rsa = [System.Security.Cryptography.RSA]::Create($Bits)
try {
    [System.IO.Directory]::CreateDirectory([System.IO.Path]::GetDirectoryName($full)) | Out-Null
    [System.IO.File]::WriteAllText($full, $rsa.ExportRSAPrivateKeyPem())
    $pub = $rsa.ExportParameters($false)
    $modulus = [Convert]::ToBase64String($pub.Modulus)
    $exponent = [Convert]::ToBase64String($pub.Exponent)
    $cs = @"
namespace Ushqyr.Edu
{
    /// <summary>
    /// The public half of the vendor's licence key, built into the simulator (EDU_PLAN §10). Written by
    /// <c>Tools/Licence/New-LicenceKey.ps1</c> when the key pair is made; the private half never comes near this
    /// repository or any build. While both are empty the build asks for no licence (a development build).
    /// </summary>
    public static class LicencePublicKey
    {
        public const string Modulus = "$modulus";
        public const string Exponent = "$exponent";
    }
}
"@
    [System.IO.File]::WriteAllText([System.IO.Path]::GetFullPath($PublicCs), $cs.Replace("`r`n", "`n"))
    Write-Host "Private key: $full   (keep it safe; it is not in the repository)"
    Write-Host "Public half: $PublicCs"
}
finally { $rsa.Dispose() }
