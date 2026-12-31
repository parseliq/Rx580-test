dotnet build ".\src\RX580GtaLauncher.csproj" -c Release
if ($LASTEXITCODE -ne 0) {
    throw "Derleme başarısız oldu."
}
