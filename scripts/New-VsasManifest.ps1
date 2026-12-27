# Emit a Windows JSON feed for a VSAS-hosted, signed vsFluid MSIX.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Package,
    [Parameter(Mandatory)][uri]$PackageUrl,
    [Parameter(Mandatory)][uri]$FeedUrl,
    [string]$Notes = ''
)
$ErrorActionPreference = 'Stop'
foreach ($url in @($FeedUrl,$PackageUrl)) {
    if (!$url.IsAbsoluteUri -or $url.Scheme -ne 'https' -or $url.UserInfo -or $url.Fragment) {
        throw 'Both URLs must use HTTPS without credentials or fragments.'
    }
}
if ($PackageUrl.Authority -ne $FeedUrl.Authority -or !$PackageUrl.AbsolutePath.EndsWith('.msix',[StringComparison]::OrdinalIgnoreCase)) {
    throw 'The MSIX must be on the same host and port as the feed.'
}
$file = Get-Item -LiteralPath $Package
if ($file.Extension -ne '.msix' -or $file.Length -gt 512MB) { throw 'Expected an MSIX of at most 512 MB.' }
if ((Get-AuthenticodeSignature -LiteralPath $file.FullName).Status -ne 'Valid') {
    throw 'Sign the Windows package with a trusted publisher certificate before publishing.'
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::OpenRead($file.FullName)
try {
    $reader = [IO.StreamReader]::new($archive.GetEntry('AppxManifest.xml').Open())
    try { $identity = ([xml]$reader.ReadToEnd()).Package.Identity } finally { $reader.Dispose() }
    if ($identity.Name -cne 'Vainsoft.vsFluid' -or $identity.Publisher -cne 'CN=Vainsoft' -or $identity.ProcessorArchitecture -cne 'x64') {
        throw 'Unexpected package identity, publisher or architecture.'
    }
    $version = [version]$identity.Version
} finally { $archive.Dispose() }
$json = [ordered]@{
    version = $version.ToString(4)
    package = $PackageUrl.AbsoluteUri
    sha256 = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
    notes = $Notes
} | ConvertTo-Json
if ([Text.Encoding]::UTF8.GetByteCount($json) -gt 65530) { throw 'Shorten the release notes to fit the 64 KiB limit.' }
$json
