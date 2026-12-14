# Authenticode signing of the DTCE Tool Kit exe (owner, 14 December 2026: Trend Micro flagged the unsigned
# DTCE-Tool-Kit-Admin.exe of the Store package as TSC_GENCLEAN; "Oo" to preparing code signing in the build).
# The certificate never lives in the repository: it comes only from GitHub secrets (environment variables).
# Without signing secrets the exe is left unsigned and the build goes on, as before.
#   Azure Trusted Signing: TRUSTED_SIGNING_ENDPOINT, TRUSTED_SIGNING_ACCOUNT, TRUSTED_SIGNING_PROFILE
#                          + AZURE_TENANT_ID, AZURE_CLIENT_ID, AZURE_CLIENT_SECRET (app registration with the signer role)
#   Certificate file:      CODESIGN_PFX_BASE64 (base64 of the .pfx), CODESIGN_PFX_PASSWORD
param([Parameter(Mandatory=$true)][string]$Path)
$ErrorActionPreference='Stop'
$timestamp='http://timestamp.acs.microsoft.com'
function Find-SignTool{
 $sdk=Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\bin'
 $tool=Get-ChildItem $sdk -Recurse -Filter signtool.exe -ErrorAction SilentlyContinue | Where-Object {$_.FullName -match '\\x64\\signtool.exe$'} | Sort-Object FullName -Descending | Select-Object -First 1
 if(!$tool){throw 'Windows SDK signtool.exe not installed.'}
 $tool.FullName}
$trusted=$env:TRUSTED_SIGNING_ENDPOINT -and $env:TRUSTED_SIGNING_ACCOUNT -and $env:TRUSTED_SIGNING_PROFILE
$pfx=[bool]$env:CODESIGN_PFX_BASE64
if(-not $trusted -and -not $pfx){Write-Output "Code signing not configured (no signing secrets): $([IO.Path]::GetFileName($Path)) left unsigned.";return}
$signtool=Find-SignTool
$temp=Join-Path ($(if($env:RUNNER_TEMP){$env:RUNNER_TEMP}else{[IO.Path]::GetTempPath()})) ('dtce-sign-'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force $temp | Out-Null
try{
 if($trusted){
  $nupkg=Join-Path $temp 'client.zip'
  Invoke-WebRequest -UseBasicParsing 'https://www.nuget.org/api/v2/package/Microsoft.Trusted.Signing.Client' -OutFile $nupkg
  Expand-Archive $nupkg (Join-Path $temp 'client') -Force
  $dlib=Get-ChildItem (Join-Path $temp 'client') -Recurse -Filter Azure.CodeSigning.Dlib.dll | Where-Object {$_.FullName -match '\\x64\\'} | Select-Object -First 1
  if(!$dlib){throw 'Azure.CodeSigning.Dlib.dll not found in the Trusted Signing client package.'}
  $metadata=Join-Path $temp 'metadata.json'
  [IO.File]::WriteAllText($metadata,(@{Endpoint=$env:TRUSTED_SIGNING_ENDPOINT;CodeSigningAccountName=$env:TRUSTED_SIGNING_ACCOUNT;CertificateProfileName=$env:TRUSTED_SIGNING_PROFILE}|ConvertTo-Json))
  & $signtool sign /v /fd SHA256 /tr $timestamp /td SHA256 /dlib $dlib.FullName /dmdf $metadata $Path
 } else {
  $file=Join-Path $temp 'codesign.pfx'
  [IO.File]::WriteAllBytes($file,[Convert]::FromBase64String($env:CODESIGN_PFX_BASE64))
  & $signtool sign /fd SHA256 /tr $timestamp /td SHA256 /f $file /p $env:CODESIGN_PFX_PASSWORD $Path
 }
 if($LASTEXITCODE -ne 0){throw "signtool failed for $Path"}
 $signature=Get-AuthenticodeSignature -LiteralPath $Path
 if($signature.Status -ne 'Valid'){throw "Signature of $Path is $($signature.Status): $($signature.StatusMessage)"}
 Write-Output "Signed $([IO.Path]::GetFileName($Path)): $($signature.SignerCertificate.Subject)"
} finally { Remove-Item -Recurse -Force $temp -ErrorAction SilentlyContinue }
