$ErrorActionPreference = "Stop"
$projectDir = $PSScriptRoot
$subject = "CN=DdWidget"
$pfxPath = Join-Path $projectDir "DdWidget_Dev.pfx"
$cerPath = Join-Path $projectDir "DdWidget_Dev.cer"
$propsPath = Join-Path $projectDir "DdWidget.Signing.props"

Write-Host "Creating code-signing cert in CurrentUser\My (subject: $subject)..."

$cert = New-SelfSignedCertificate `
    -CertStoreLocation Cert:\CurrentUser\My `
    -Subject $subject `
    -KeyUsage DigitalSignature `
    -Type CodeSigning `
    -KeyExportPolicy Exportable `
    -KeySpec Signature `
    -KeyLength 2048 `
    -KeyAlgorithm RSA `
    -HashAlgorithm SHA256 `
    -NotAfter (Get-Date).AddYears(5)

$thumbprint = $cert.Thumbprint
Write-Host "Thumbprint: $thumbprint"

$securePwd = ConvertTo-SecureString -String "dev" -Force -AsPlainText
Export-PfxCertificate -Cert $cert -FilePath $pfxPath -Password $securePwd | Out-Null
Export-Certificate -Cert $cert -FilePath $cerPath | Out-Null

$propsContent = @"
<Project>
  <PropertyGroup>
    <AppxPackageSigningEnabled>true</AppxPackageSigningEnabled>
    <PackageCertificateThumbprint>$thumbprint</PackageCertificateThumbprint>
  </PropertyGroup>
</Project>
"@
Set-Content -Path $propsPath -Value $propsContent -Encoding UTF8

Write-Host "Wrote $pfxPath (password: dev), $cerPath, and $propsPath"
Write-Host "Trust DdWidget_Dev.cer (e.g. Import to Cert:\CurrentUser\Root) before installing the MSIX."
