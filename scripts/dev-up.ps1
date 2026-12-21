$ErrorActionPreference = 'Stop'

$repositoryRoot = Resolve-Path (Join-Path $PSScriptRoot '..')
$secretDirectory = Join-Path $repositoryRoot 'deploy\secrets'
$secretPath = Join-Path $secretDirectory 'postgres_password'

if (-not (Test-Path -LiteralPath $secretPath)) {
    New-Item -ItemType Directory -Path $secretDirectory -Force | Out-Null
    $bytes = New-Object byte[] 32
    $random = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    try {
        $random.GetBytes($bytes)
    }
    finally {
        $random.Dispose()
    }
    [System.IO.File]::WriteAllText($secretPath, [Convert]::ToBase64String($bytes))
}

Push-Location $repositoryRoot
try {
    docker compose --env-file deploy/env.example -f deploy/compose.yaml up --build @args
    if ($LASTEXITCODE -ne 0) {
        throw "Docker Compose exited with code $LASTEXITCODE."
    }
}
finally {
    Pop-Location
}
