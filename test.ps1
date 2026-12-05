# Builds the solution and runs every test, as CI does, with the app tests on the platform asked for.
# Asks for the platform when it isn't given: .\test.ps1 or .\test.ps1 -Platform Phone
param(
    [ValidateSet('Windows', 'Phone', 'Both')]
    [string] $Platform
)

if (-not $Platform) {
    $choice = $Host.UI.PromptForChoice('App tests', 'Which platform should the app tests run on?', @('&Windows', '&Phone', '&Both'), -1)
    $Platform = @('Windows', 'Phone', 'Both')[$choice]
}

# The script runs in the caller's process: restore the variable, or every later dotnet test in that
# terminal would take the PC's sound or the phone. And dotnet test --solution needs global.json's
# runner, which it finds from the current folder.
$previous = $env:NERADIO_APP_TESTS
Push-Location $PSScriptRoot
try {
    $env:NERADIO_APP_TESTS = if ($Platform -eq 'Both') { 'windows,phone' } else { $Platform }
    dotnet build Neradio.slnx
    if ($LASTEXITCODE -eq 0) {
        dotnet test --solution Neradio.Tests.slnf --no-build
    }
}
finally {
    $env:NERADIO_APP_TESTS = $previous
    Pop-Location
}
exit $LASTEXITCODE
