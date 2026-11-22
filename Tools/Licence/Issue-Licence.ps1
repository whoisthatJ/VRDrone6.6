<#
.SYNOPSIS
  The vendor's licence tool: answers a request file (one seat) or a bundle of them (a whole room) with signed licences.

.DESCRIPTION
  Reads -Request (a .ushqyr-request or .ushqyr-requests file made by the simulator), and writes -Out: one licence
  for one request, a bundle for a bundle. The licences are made by the simulator's own code (the three source files
  named below are compiled here), so the tool and the simulator cannot disagree about what a licence says.

  -ValidUntil and -UpdatesUntil are dates (yyyy-MM-dd); leave -ValidUntil out for a licence without an end.
  -Modules: any of training, racing, soccer, scenarios, programming, teacher; all of them when left out.

.EXAMPLE
  pwsh Tools\Licence\Issue-Licence.ps1 -Key E:\keys\ushqyr-licence.pem -Request room12.ushqyr-requests -Customer "School 12, Astana" -UpdatesUntil 2028-09-01 -Out room12.ushqyr-licences
#>
param(
    [Parameter(Mandatory = $true)][string]$Key,
    [Parameter(Mandatory = $true)][string]$Request,
    [Parameter(Mandatory = $true)][string]$Customer,
    [Parameter(Mandatory = $true)][string]$Out,
    [string[]]$Modules = @(),
    [string]$ValidUntil = '',
    [string]$UpdatesUntil = ''
)
$ErrorActionPreference = 'Stop'
$core = Join-Path $PSScriptRoot '..\..\Assets\_Project\Scripts\Edu\Core'
if (-not ('Ushqyr.Edu.Licence' -as [type])) {
    Add-Type -Path (Join-Path $core 'Json.cs'), (Join-Path $core 'LicenseCheck.cs'), (Join-Path $core 'Licence.cs')
}
foreach ($date in @($ValidUntil, $UpdatesUntil)) {
    if ($date -and $date -notmatch '^\d{4}-\d{2}-\d{2}$') { throw "A date is written yyyy-MM-dd: '$date' is not." }
}
# "training,soccer" given as one word (as -File passes it) is the two modules.
$Modules = @($Modules | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
if ($Modules.Count -eq 0) { $Modules = [Ushqyr.Edu.Licence]::AllModules }
foreach ($m in $Modules) { if ([Ushqyr.Edu.Licence]::AllModules -notcontains $m) { throw "There is no module '$m'. Modules: $([Ushqyr.Edu.Licence]::AllModules -join ', ')" } }

$rsa = [System.Security.Cryptography.RSA]::Create()
try {
    $rsa.ImportFromPem([System.IO.File]::ReadAllText($Key))
    $text = [System.IO.File]::ReadAllText($Request)
    $requests = [Ushqyr.Edu.LicenceRequest]::ReadAny($text)
    $files = [System.Collections.Generic.List[string]]::new()
    foreach ($r in $requests) {
        $files.Add([Ushqyr.Edu.Licence]::Issue($r, $Customer, [string[]]$Modules, $ValidUntil, $UpdatesUntil, $rsa, [DateTime]::Now, 0))
        Write-Host ("  licence for seat '{0}' ({1} identifiers)" -f $r.Seat, $r.Fingerprint.Count)
    }
    $bundle = $text.Contains('"requests"')
    $result = if ($bundle) { [Ushqyr.Edu.Licence]::Bundle($files) } else { $files[0] }
    [System.IO.File]::WriteAllText($Out, $result)
    Write-Host ("{0} licence(s) written to {1}" -f $files.Count, $Out)
}
finally { $rsa.Dispose() }
