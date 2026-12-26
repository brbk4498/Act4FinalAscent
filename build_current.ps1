param(
    [string]$GameDir = 'C:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2',
    [string]$AssetPack,
    [switch]$RunChecks,
    [switch]$LosslessArt
)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $managed = Join-Path $GameDir 'data_sts2_windows_x86_64'
    if (!(Test-Path (Join-Path $managed 'sts2.dll'))) { throw 'Game assemblies not found. Supply -GameDir.' }
    $dotnet = (Get-Command dotnet -ErrorAction Stop).Source
    $sdk = & $dotnet --list-sdks | Select-Object -Last 1
    if ($sdk -notmatch '^([^ ]+) \[(.+)\]') { throw 'A .NET SDK is required.' }
    $compiler = Join-Path $Matches[2] "$($Matches[1])\Roslyn\bincore\csc.dll"
    New-Item -ItemType Directory -Force artifacts,test_build | Out-Null
    $refs = Get-ChildItem -LiteralPath $managed -Filter '*.dll' | Where-Object {
        try { [Reflection.AssemblyName]::GetAssemblyName($_.FullName) | Out-Null; $true } catch { $false }
    } | ForEach-Object { '/r:"' + $_.FullName + '"' }
    $sources = Get-ChildItem src -Recurse -Filter '*.cs' | ForEach-Object { '"' + $_.FullName + '"' }
    $chineseResources = foreach ($locale in @('zhs','zht')) {
        Get-ChildItem (Join-Path $PSScriptRoot "pack\Act4Placeholder\localization\$locale") -File |
            Where-Object { $_.Extension -in '.json','.txt' } |
            ForEach-Object { '/resource:"' + $_.FullName + '",Act4Localization.' + $locale + '.' + $_.Name }
    }
    @('/out:"artifacts\Act4FinalAscent.dll"') + $refs + $chineseResources + $sources | Set-Content -Encoding utf8 test_build\current.rsp
    & $dotnet $compiler /noconfig /nostdlib+ /target:library /langversion:preview /nullable:enable /warnaserror+ /unsafe /optimize+ '@test_build\current.rsp' *> test_build\compile.log
    if ($LASTEXITCODE -ne 0) { Get-Content test_build\compile.log; throw 'Compilation failed.' }
    Write-Host 'Compiled successfully; warnings are in test_build/compile.log.'
    $removalSources = @('"tools\Act4Uninstall.cs"', '"tools\RemovalSafetyChecks.cs"', '"src\Act4Placeholder\Core\Act4RemovalSafety.cs"')
    @('/out:"artifacts\Act4Uninstall.dll"') + $refs + $removalSources | Set-Content -Encoding utf8 test_build\removal.rsp
    & $dotnet $compiler /noconfig /nostdlib+ /target:exe /langversion:preview /nullable:enable /warnaserror+ '@test_build\removal.rsp'
    if ($LASTEXITCODE -ne 0) { throw 'Removal helper compilation failed.' }
    '{"runtimeOptions":{"tfm":"net9.0","framework":{"name":"Microsoft.NETCore.App","version":"9.0.0","rollForward":"LatestPatch"}}}' | Set-Content artifacts\Act4Uninstall.runtimeconfig.json
    if ($RunChecks) {
        @('/out:"test_build\ModeIntegrationChecks.dll"') + $refs + @('"tests\ModeIntegrationChecks.cs"') | Set-Content -Encoding utf8 test_build\checks.rsp
        & $dotnet $compiler /noconfig /nostdlib+ /target:exe /langversion:preview /nullable:enable /warnaserror+ '@test_build\checks.rsp'
        if ($LASTEXITCODE -ne 0) { throw 'Check compilation failed.' }
        '{"runtimeOptions":{"tfm":"net9.0","framework":{"name":"Microsoft.NETCore.App","version":"9.0.0","rollForward":"LatestPatch"}}}' | Set-Content test_build\ModeIntegrationChecks.runtimeconfig.json
        & $dotnet test_build\ModeIntegrationChecks.dll $managed (Join-Path $PSScriptRoot 'artifacts\Act4FinalAscent.dll')
        if ($LASTEXITCODE -ne 0) { throw 'Integration checks failed.' }
        & $dotnet artifacts\Act4Uninstall.dll --self-test --fixture-root (Join-Path $PSScriptRoot 'test_build\removal-fixtures')
        if ($LASTEXITCODE -ne 0) { throw 'Removal safety checks failed.' }
    }
    if ($LosslessArt -and !$AssetPack) { throw '-LosslessArt requires -AssetPack.' }
    if ($AssetPack) {
        if (!(Test-Path -LiteralPath $AssetPack -PathType Leaf)) { throw 'Asset PCK not found.' }
        $version = (Get-Content -LiteralPath Act4FinalAscent.json -Raw | ConvertFrom-Json).version
        $package = Join-Path $PSScriptRoot "artifacts\package-$version\Act4FinalAscent"
        New-Item -ItemType Directory -Force $package | Out-Null
        function RequireAsset([string]$relative) {
            $path = Join-Path $package $relative
            if (Test-Path -LiteralPath $path -PathType Leaf) { return }
            if ($relative -match '^assets/(models|arenas)/.+\.png$' -and
                (Test-Path -LiteralPath ([IO.Path]::ChangeExtension($path, '.webp')) -PathType Leaf)) { return }
            throw "Required asset missing: $relative"
        }
        Copy-Item artifacts\Act4FinalAscent.dll,Act4FinalAscent.json -Destination $package
        Copy-Item -LiteralPath $AssetPack -Destination (Join-Path $package 'Act4FinalAscent.pck')
        Copy-Item -LiteralPath LICENSE -Destination (Join-Path $package 'LICENSE.txt')
        Copy-Item -LiteralPath OPENCC-LICENSE.txt -Destination (Join-Path $package 'OPENCC-LICENSE.txt')
        $assetFolders = @{
            champ = 'assets/models/champ'; collector = 'assets/models/collector';
            automaton = 'assets/models/automaton'; torchHead = 'assets/models/torchHead';
            bronzeOrb = 'assets/models/bronzeOrb'; classicIcons = 'assets/icons/map';
            awakenedOne = 'assets/models/awakenedOne'; timeEater = 'assets/models/timeEater';
            donu = 'assets/models/donu'; deca = 'assets/models/deca';
            classicEncoreIcons = 'assets/icons/classic'; classicVfx = 'assets/vfx/classic';
            classicStages = 'assets/arenas/sts1';
            classicArenas = 'assets/arenas/original'
        }
        foreach ($folder in $assetFolders.Keys) {
            $sourceAssets = Join-Path $PSScriptRoot "artifacts/$folder"
            if (!(Test-Path -LiteralPath $sourceAssets -PathType Container)) { throw "Local classic-boss assets missing: $sourceAssets" }
            $assetDestination = Join-Path $package $assetFolders[$folder]
            New-Item -ItemType Directory -Force $assetDestination | Out-Null
            Get-ChildItem -LiteralPath $sourceAssets -File | Where-Object {
                $_.Name -ne 'preview.png' -and $_.Extension -in '.png','.webp','.json' -and
                !($folder -eq 'classicStages' -and $_.Name -eq 'bottom.png') -and
                !($folder -eq 'classicEncoreIcons' -and $_.Name -match '^(slime|guardian|hexaghost|champ|collector|automaton)-boss|^(modeShift|sharpHide)-power') -and
                !($folder -eq 'classicVfx' -and $_.Name -match '^(ghost-fire|env-fire|combat-flame[456]|combat-laserThin)')
            } | Copy-Item -Destination $assetDestination
        }
        foreach ($name in @('architect-boss.png','architect-bossOutline.png','architect-topbar.png','architect-topbarOutline.png')) {
            Copy-Item -LiteralPath (Join-Path $PSScriptRoot "assets/map-icons/$name") -Destination (Join-Path $package "assets/icons/map/$name") -Force
        }
        foreach ($name in @('champ','collector','automaton','architect')) {
            if (!(Test-Path -LiteralPath (Join-Path $package "assets/icons/map/$name-boss.png") -PathType Leaf)) { throw "Required boss icon missing: $name" }
        }
        $aiDestination = Join-Path $package 'assets/arenas/kiln'
        New-Item -ItemType Directory -Force $aiDestination | Out-Null
        foreach ($name in @('kiln-district.png','collector-throne.png')) {
            Copy-Item -LiteralPath (Join-Path $PSScriptRoot "assets/kiln-district/$name") -Destination $aiDestination
        }
        $cellarDestination = Join-Path $package 'assets/arenas/cinder-cellar'
        New-Item -ItemType Directory -Force $cellarDestination | Out-Null
        foreach ($name in @('cinder-cellar.png','smoke.png')) {
            Copy-Item -LiteralPath (Join-Path $PSScriptRoot "assets/cinder-cellar/$name") -Destination $cellarDestination
        }
        $relicDestination = Join-Path $package 'assets/icons/relics'
        New-Item -ItemType Directory -Force $relicDestination | Out-Null
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'assets/relic-icons/architects-decree.png') -Destination $relicDestination
        # Rebuilding the same version can leave a stale WebP that takes priority over a new PNG.
        foreach ($section in @('models','arenas')) {
            foreach ($png in Get-ChildItem -LiteralPath (Join-Path $package "assets/$section") -Recurse -File -Filter '*.png') {
                $alternate = [IO.Path]::ChangeExtension($png.FullName, '.webp')
                if (Test-Path -LiteralPath $alternate -PathType Leaf) { Remove-Item -LiteralPath $alternate }
            }
        }
        if ($LosslessArt) {
            & python (Join-Path $PSScriptRoot 'tools/CompressClassicArt.py') $package
            if ($LASTEXITCODE -ne 0) { throw 'Lossless art verification failed.' }
        }
        # Validate the files the runtime opens, including every sprite sheet named by clip metadata.
        foreach ($folder in @('champ','collector','automaton','torchHead','awakenedOne','timeEater','donu','deca')) {
            $model = Join-Path $package "assets/models/$folder"
            $clipsPath = Join-Path $model 'clips.json'
            if (!(Test-Path -LiteralPath $clipsPath -PathType Leaf)) { throw "Missing animation metadata: $clipsPath" }
            $clips = Get-Content -LiteralPath $clipsPath -Raw | ConvertFrom-Json
            foreach ($property in $clips.PSObject.Properties) {
                if ($property.Name.StartsWith('_')) { continue }
                RequireAsset "assets/models/$folder/$($property.Name).png"
            }
        }
        $requiredAssets = @(
            'assets/models/bronzeOrb/orb.png',
            'assets/icons/classic/awakened-boss.png',
            'assets/icons/classic/curiosity-power-48.png', 'assets/icons/classic/regen-power-48.png',
            'assets/icons/classic/lessdraw-power-48.png', 'assets/icons/classic/time-power-128.png',
            'assets/vfx/classic/attack-fire.png', 'assets/vfx/classic/combat-stake.png', 'assets/vfx/classic/combat-weightyImpact.png',
            'assets/arenas/sts1/beyond.png',
            'assets/arenas/original/city.png', 'assets/arenas/original/city-glow.png',
            'assets/arenas/original/collector.png', 'assets/arenas/original/collector-glow.png',
            'assets/arenas/kiln/kiln-district.png', 'assets/arenas/kiln/collector-throne.png',
            'assets/arenas/cinder-cellar/cinder-cellar.png',
            'assets/arenas/cinder-cellar/smoke.png',
            'assets/icons/map/architect-bossOutline.png', 'assets/icons/map/architect-topbar.png',
            'assets/icons/map/architect-topbarOutline.png', 'assets/icons/relics/architects-decree.png'
        )
        foreach ($relative in $requiredAssets) {
            RequireAsset $relative
        }
        # The manifest loads this PCK. Raw image and JSON entries are read through
        # Godot FileAccess, preserving lossless WebP without import recompression.
        $packed = Join-Path $package 'Act4FinalAscent.pck.tmp'
        & python (Join-Path $PSScriptRoot 'tools/PackClassicArt.py') (Join-Path $package 'Act4FinalAscent.pck') (Join-Path $package 'assets') $packed --remove-staged
        if ($LASTEXITCODE -ne 0) { throw 'Artwork packing failed.' }
        Move-Item -LiteralPath $packed -Destination (Join-Path $package 'Act4FinalAscent.pck') -Force
        # The package folder is also the Workshop payload. Keep tools and scripts outside it.
        $payloadRootFiles = @('Act4FinalAscent.dll','Act4FinalAscent.json','Act4FinalAscent.pck','LICENSE.txt','OPENCC-LICENSE.txt')
        foreach ($file in Get-ChildItem -LiteralPath $package -File -Recurse -Force) {
            $relative = $file.FullName.Substring($package.Length).TrimStart('\')
            $allowedArt = $relative -match '^assets\\(models\\(champ|collector|automaton|torchHead|bronzeOrb|awakenedOne|timeEater|donu|deca|guardian|slimeBoss|slimeL|slimeAltL|hexaghost)|arenas\\(original|kiln|sts1|cinder-cellar)|icons\\(map|relics|classic)|vfx\\classic)\\[^\\]+\.(png|webp|json)$'
            if ($relative -notin $payloadRootFiles) {
                throw "Unexpected file in mod payload: $relative"
            }
        }
        $archivePath = Join-Path artifacts ("Act4FinalAscent-$version.zip")
        Compress-Archive -Path $package -DestinationPath $archivePath -Force
        Write-Host "Package: $archivePath"
    }
} finally { Pop-Location }
