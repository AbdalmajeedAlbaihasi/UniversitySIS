$ErrorActionPreference = 'Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    $solution = 'UniversitySIS.slnx'
    $reports = Join-Path (Get-Location).Path ('TestResults/' + [guid]::NewGuid())
    $coverage = Join-Path $reports 'CoverageReport'
    $floors = [ordered]@{ UnitTests = 82; IntegrationTests = 52 }
    $total = 0
    $inputs = @()
    Write-Host "Reports: $reports"

    dotnet --version
    if ($LASTEXITCODE) { throw 'Check the SDK in global.json.' }
    dotnet tool restore
    if ($LASTEXITCODE) { throw 'Local tool restore failed.' }
    dotnet restore $solution -warnaserror
    if ($LASTEXITCODE) { throw 'Solution restore failed.' }
    dotnet build $solution -c Release --no-restore -warnaserror
    if ($LASTEXITCODE) { throw 'Release build failed.' }

    foreach ($suite in $floors.Keys) {
        $dir = Join-Path $reports $suite
        $project = "UniversitySIS.$suite/UniversitySIS.$suite.csproj"
        dotnet test $project -c Release --no-build --collect 'XPlat Code Coverage' --logger 'trx;LogFileName=result.trx' --results-directory $dir
        if ($LASTEXITCODE) { throw "Failed tests in $suite." }

        $trx = New-Object System.Xml.XmlDocument
        $trx.XmlResolver = $null
        $trx.Load((Join-Path $dir 'result.trx'))
        $c = $trx.TestRun.ResultSummary.Counters
        $n = [int]$c.total
        if ($n -lt $floors[$suite] -or [int]$c.passed -ne $n) {
            throw "Check discovery, skipped tests or failures in $suite. Expected at least $($floors[$suite]) passing tests."
        }
        if ($suite -eq 'IntegrationTests') {
            $security = @($trx.SelectNodes("//*[local-name()='UnitTestResult']") | Where-Object { $_.testName -like '*SecurityTests.*' })
            if ($security.Count -lt 10) { throw 'Expected at least 10 security cases.' }
	    $sqlTests = @($trx.SelectNodes("//*[local-name()='UnitTestResult']") |
    Where-Object { $_.testName -like '*SqlTests.*' })

if ($sqlTests.Count -eq 0) {
    throw 'SQL Server integration tests were not discovered.'
}

Write-Host "SQL Server tests: $($sqlTests.Count)" -ForegroundColor Green
        }
        $total += $n
        $files = @(Get-ChildItem -LiteralPath $dir -Recurse -File -Filter 'coverage.cobertura.xml')
        if (!$files.Count) { throw "Missing coverage for $suite." }
        $byHash = @{}
        foreach ($file in $files) {
            $digest = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
            if (!$byHash.ContainsKey($digest)) { $byHash[$digest] = $file.FullName }
        }
        Write-Host "$suite coverage files: $($files.Count), unique: $($byHash.Count)"
        $inputs += @($byHash.Values)
    }

    dotnet tool run reportgenerator -- "-reports:$($inputs -join ';')" "-targetdir:$coverage" '-reporttypes:Html;TextSummary;Cobertura' '-assemblyfilters:+UniversitySIS.*;-UniversitySIS.UnitTests;-UniversitySIS.IntegrationTests' '-filefilters:-**/*.generated.cs;-**/*.g.cs;-**/Persistence/Migrations/**'
    if ($LASTEXITCODE) { throw 'ReportGenerator failed.' }
    $coverageFile = Join-Path $coverage 'Cobertura.xml'
    $settings = [System.Xml.XmlReaderSettings]::new()
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Ignore
    $settings.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($coverageFile, $settings)
    try {
        if ($reader.MoveToContent() -ne [System.Xml.XmlNodeType]::Element -or $reader.LocalName -ne 'coverage') {
            throw 'Invalid Cobertura root element.'
        }
        $lines = [int]($reader.GetAttribute('lines-valid'))
        if ($lines -lt 1) { throw 'Empty coverage report.' }
        while ($reader.Read()) { }
    }
    finally {
        $reader.Dispose()
    }
    $summary = Get-Content -LiteralPath (Join-Path $coverage 'Summary.txt') -Raw
    Write-Host "Passed $total tests"
    Write-Host $summary
    Write-Host (Join-Path $coverage 'index.html')
    if ($env:GITHUB_STEP_SUMMARY) {
        $message = @("## UniversitySIS | $total tests passed", '', '~~~text', $summary, '~~~')
        Add-Content -LiteralPath $env:GITHUB_STEP_SUMMARY -Value $message -Encoding utf8
    }
}
finally {
    Pop-Location
}
