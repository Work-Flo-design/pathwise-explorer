param(
    [Parameter(Mandatory)]
    [string] $Package
)

$ErrorActionPreference = 'Stop'
$archive = Get-Item -LiteralPath $Package
if ($archive.PSIsContainer -or $archive.Name -cnotmatch '^Pathwise-Explorer-\d+\.\d+\.\d+\.zip$') {
    throw 'Das Programm-ZIP muss den Namen Pathwise-Explorer-X.Y.Z.zip haben.'
}

$source = Get-Content -LiteralPath (Join-Path $PSScriptRoot '../src/Pathwise.Core/ProgramUpdates.cs') -Raw
$publicKey = [regex]::Match($source, 'SigningPublicKey = "([A-Za-z0-9+/=]+)"').Groups[1].Value
$key = [Security.Cryptography.CngKey]::Open('PathWise Explorer Update Signing v1')
try {
    if ($key.ExportPolicy -ne [Security.Cryptography.CngExportPolicies]::None) {
        throw 'Der private Release-Schlüssel muss im Windows-Schlüsselspeicher geschützt sein.'
    }
    $signer = [Security.Cryptography.ECDsaCng]::new($key)
    try {
        if ([Convert]::ToBase64String($signer.ExportSubjectPublicKeyInfo()) -cne $publicKey) {
            throw 'Der Release-Schlüssel entspricht nicht dem öffentlichen Schlüssel im Updater.'
        }
        $file = $archive.OpenRead()
        try {
            $algorithm = [Security.Cryptography.HashAlgorithmName]::SHA256
            $format = [Security.Cryptography.DSASignatureFormat]::IeeeP1363FixedFieldConcatenation
            $signature = $signer.SignData($file, $algorithm, $format)
            $file.Position = 0
            if (!$signer.VerifyData($file, $signature, $algorithm, $format)) {
                throw 'Die erzeugte Update-Signatur ist ungültig.'
            }
            [IO.File]::WriteAllBytes($archive.FullName + '.sig', $signature)
        } finally { $file.Dispose() }
    } finally { $signer.Dispose() }
} finally { $key.Dispose() }
