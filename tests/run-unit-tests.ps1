$ErrorActionPreference = "Stop"
$tests = Split-Path -Parent $MyInvocation.MyCommand.Path
$src = Join-Path (Split-Path -Parent $tests) "src"
$bin = Join-Path $tests "bin"
New-Item -ItemType Directory -Path $bin -Force | Out-Null
$csc = Join-Path $env:SystemRoot "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$out = Join-Path $bin "UnitTests.exe"
& $csc /nologo /target:exe /optimize+ /platform:anycpu "/out:$out" /r:System.dll /r:System.Core.dll (Join-Path $src "Core.cs") (Join-Path $tests "TestRunner.cs")
if ($LASTEXITCODE -ne 0) { throw "Could not compile unit tests." }
& $out
exit $LASTEXITCODE
