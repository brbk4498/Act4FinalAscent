param([string]$Sts1Jar = 'E:\GOG Games\Slay the Spire\desktop-1.0.jar')

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
Add-Type -AssemblyName System.Drawing
if (!(Test-Path -LiteralPath $Sts1Jar -PathType Leaf)) { throw "Slay the Spire 1 JAR not found: $Sts1Jar" }
$repo = Split-Path -Parent $PSScriptRoot
$stage = Join-Path $repo 'test_build\sts1_source'
$compiled = Join-Path $repo 'test_build\exporter'
New-Item -ItemType Directory -Force $stage,$compiled | Out-Null

& javac -cp $Sts1Jar -d $compiled (Join-Path $PSScriptRoot 'ExportChamp.java')
if ($LASTEXITCODE -ne 0) { throw 'Animation exporter compilation failed.' }
& javac -cp $Sts1Jar -d $compiled (Join-Path $PSScriptRoot 'ExportClassicStages.java')
if ($LASTEXITCODE -ne 0) { throw 'Stage exporter compilation failed.' }

$models = @(
    @{ Name='awakenedOne'; Root='images/monsters/theForest/awakenedOne'; Texture='AwakenedOne.png' },
    @{ Name='timeEater'; Root='images/monsters/theForest/timeEater'; Texture='TimeEater.png' },
    @{ Name='donu'; Root='images/monsters/theForest/donu'; Texture='Donu.png' },
    @{ Name='deca'; Root='images/monsters/theForest/deca'; Texture='Deca.png' },
    @{ Name='guardian'; Root='images/monsters/theBottom/boss/guardian'; Texture='skeleton.png' },
    @{ Name='slimeBoss'; Root='images/monsters/theBottom/boss/slime'; Texture='skeleton.png' },
    @{ Name='slimeL'; Root='images/monsters/theBottom/slimeL'; Texture='skeleton.png' },
    @{ Name='slimeAltL'; Root='images/monsters/theBottom/slimeAltL'; Texture='skeleton.png' }
)
$static = @(
    @{ From='images/monsters/theBottom/boss/guardian_orb_b.png'; To='guardian/orb-back.png' },
    @{ From='images/monsters/theBottom/boss/guardian_orb_f.png'; To='guardian/orb-front.png' },
    @{ From='images/monsters/theBottom/boss/fire1.png'; To='classicVfx/ghost-fire1.png' },
    @{ From='images/monsters/theBottom/boss/fire2.png'; To='classicVfx/ghost-fire2.png' },
    @{ From='images/vfx/combat/slash_1.png'; To='classicVfx/champ-slash.png' },
    @{ From='images/monsters/theBottom/boss/ghost/core.png'; To='hexaghost/core.png' },
    @{ From='images/monsters/theBottom/boss/ghost/plasma1.png'; To='hexaghost/plasma1.png' },
    @{ From='images/monsters/theBottom/boss/ghost/plasma2.png'; To='hexaghost/plasma2.png' },
    @{ From='images/monsters/theBottom/boss/ghost/plasma3.png'; To='hexaghost/plasma3.png' },
    @{ From='images/monsters/theBottom/boss/ghost/shadow.png'; To='hexaghost/shadow.png' }
)
$bossIcons = @('awakened','timeeater','donu','slime','guardian','hexaghost','champ','collector','automaton')
$vfxRegions = @('attack/fire','attack/poison','attack/shield','combat/stake','combat/weightyImpact',
    'combat/blurWave','combat/laserThick','combat/laserThin','combat/flame4','combat/flame5','combat/flame6',
    'combat/spike2','env/fire1','env/fire2','env/fire3','shine2')

$jar = [System.IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $Sts1Jar).Path)
try {
    function Copy-JarEntry([string]$entryName, [string]$destination) {
        $entry = $jar.GetEntry($entryName)
        if ($null -eq $entry) { throw "Missing source asset: $entryName" }
        New-Item -ItemType Directory -Force (Split-Path -Parent $destination) | Out-Null
        $inputStream = $entry.Open()
        try {
            $outputStream = [System.IO.File]::Create($destination)
            try { $inputStream.CopyTo($outputStream) } finally { $outputStream.Dispose() }
        } finally { $inputStream.Dispose() }
    }
    foreach ($model in $models) {
        $source = Join-Path $stage $model.Name
        foreach ($name in @('skeleton.json','skeleton.atlas',$model.Texture)) {
            Copy-JarEntry "$($model.Root)/$name" (Join-Path $source $name)
        }
    }
    foreach ($asset in $static) {
        Copy-JarEntry $asset.From (Join-Path (Join-Path $repo 'artifacts') $asset.To)
    }
    foreach ($name in $bossIcons) {
        foreach ($kind in @('boss','bossOutline')) {
            $suffix = if ($kind -eq 'boss') { '-boss.png' } else { '-bossOutline.png' }
            Copy-JarEntry "images/ui/map/$kind/$name.png" (Join-Path $repo "artifacts/classicEncoreIcons/$name$suffix")
        }
    }
    foreach ($sceneName in @('bottomScene','beyondScene')) {
        $source = Join-Path $stage $sceneName
        foreach ($entry in $jar.Entries | Where-Object { $_.FullName.StartsWith("$sceneName/") -and $_.FullName -match '\.(atlas|png|jpg)$' }) {
            Copy-JarEntry $entry.FullName (Join-Path $source $entry.Name)
        }
    }

    # STS1 generates many boss effects from regions of its shared VFX atlas.
    # Export only the regions used by these encounters, retaining their original pixels.
    $atlasEntry = $jar.GetEntry('vfx/vfx.atlas')
    if ($null -eq $atlasEntry) { throw 'Missing STS1 VFX atlas.' }
    $reader = [IO.StreamReader]::new($atlasEntry.Open())
    try { $atlasText = $reader.ReadToEnd() } finally { $reader.Dispose() }
    $regionPattern = '(?m)^(?<name>[^\s:\r\n][^:\r\n]*)\r?\n  rotate: (?<rot>true|false)\r?\n  xy: (?<x>\d+), (?<y>\d+)\r?\n  size: (?<w>\d+), (?<h>\d+)'
    $regions = [regex]::Matches($atlasText,$regionPattern)
    foreach ($regionName in $vfxRegions) {
        $match = $regions | Where-Object { $_.Groups['name'].Value -eq $regionName } | Select-Object -First 1
        if ($null -eq $match) { throw "Missing VFX region: $regionName" }
        if ($match.Groups['rot'].Value -ne 'false') { throw "Rotated VFX region needs conversion: $regionName" }
        $page = if ($atlasText.LastIndexOf("`nvfx2.png",$match.Index) -gt $atlasText.LastIndexOf("`nvfx.png",$match.Index)) { 'vfx2.png' } else { 'vfx.png' }
        $pageEntry = $jar.GetEntry("vfx/$page")
        if ($null -eq $pageEntry) { throw "Missing VFX atlas page: $page" }
        $pageStream = $pageEntry.Open()
        try {
            $pageImage = [Drawing.Bitmap]::new($pageStream)
            try {
                $rect = [Drawing.Rectangle]::new([int]$match.Groups['x'].Value,[int]$match.Groups['y'].Value,
                    [int]$match.Groups['w'].Value,[int]$match.Groups['h'].Value)
                $piece = $pageImage.Clone($rect,$pageImage.PixelFormat)
                try {
                    $name = $regionName.Replace('/','-') + '.png'
                    $output = Join-Path $repo "artifacts/classicVfx/$name"
                    New-Item -ItemType Directory -Force (Split-Path -Parent $output) | Out-Null
                    $piece.Save($output,[Drawing.Imaging.ImageFormat]::Png)
                } finally { $piece.Dispose() }
            } finally { $pageImage.Dispose() }
        } finally { $pageStream.Dispose() }
    }

    # Boss-specific power icons are packed in a separate atlas. Restore their
    # original 48/128 canvases, including the atlas padding around the art.
    $powerReader = [IO.StreamReader]::new($jar.GetEntry('powers/powers.atlas').Open())
    try { $powerAtlas = $powerReader.ReadToEnd() } finally { $powerReader.Dispose() }
    $powerPattern = '(?m)^(?<name>[^\s:\r\n][^:\r\n]*)\r?\n  rotate: (?<rot>true|false)\r?\n  xy: (?<x>\d+), (?<y>\d+)\r?\n  size: (?<w>\d+), (?<h>\d+)\r?\n  orig: (?<ow>\d+), (?<oh>\d+)\r?\n  offset: (?<ox>\d+), (?<oy>\d+)'
    $powerRegions = [regex]::Matches($powerAtlas,$powerPattern)
    $powerStream = $jar.GetEntry('powers/powers.png').Open()
    try {
        $powerPage = [Drawing.Bitmap]::new($powerStream)
        try {
            foreach ($power in @('curiosity','regen','lessdraw','modeShift','sharpHide','time')) {
                foreach ($size in @(48,128)) {
                    $match = $powerRegions | Where-Object { $_.Groups['name'].Value -eq "$size/$power" } | Select-Object -First 1
                    if ($null -eq $match -or $match.Groups['rot'].Value -ne 'false') { throw "Missing power icon: $size/$power" }
                    $width=[int]$match.Groups['w'].Value;$height=[int]$match.Groups['h'].Value
                    $rect=[Drawing.Rectangle]::new([int]$match.Groups['x'].Value,[int]$match.Groups['y'].Value,$width,$height)
                    $piece=$powerPage.Clone($rect,$powerPage.PixelFormat)
                    try {
                        $canvas=[Drawing.Bitmap]::new($size,$size)
                        try {
                            $draw=[Drawing.Graphics]::FromImage($canvas)
                            try {
                                $draw.Clear([Drawing.Color]::Transparent)
                                $draw.DrawImage($piece,[int]$match.Groups['ox'].Value,
                                    $size-[int]$match.Groups['oy'].Value-$height,$width,$height)
                            } finally { $draw.Dispose() }
                            $output=Join-Path $repo "artifacts/classicEncoreIcons/$power-power-$size.png"
                            $canvas.Save($output,[Drawing.Imaging.ImageFormat]::Png)
                        } finally { $canvas.Dispose() }
                    } finally { $piece.Dispose() }
                }
            }
        } finally { $powerPage.Dispose() }
    } finally { $powerStream.Dispose() }
} finally { $jar.Dispose() }

foreach ($sceneName in @('bottomScene','beyondScene')) {
    $stageName = if ($sceneName -eq 'bottomScene') { 'bottom' } else { 'beyond' }
    & java -Xmx4g -cp "$compiled;$Sts1Jar" ExportClassicStages (Join-Path $stage $sceneName) (Join-Path $repo 'artifacts/classicStages') $stageName
    if ($LASTEXITCODE -ne 0) { throw "Stage export failed: $sceneName" }
}

foreach ($model in $models) {
    $source = Join-Path $stage $model.Name
    $destination = Join-Path (Join-Path $repo 'artifacts') $model.Name
    if ($model.Name -eq 'slimeL') {
        # Its 13-second idle exceeds common GPU texture limits at 30 fps.
        & java -Xmx4g -cp "$compiled;$Sts1Jar" ExportChamp $source $destination $model.Texture compact
    } else {
        & java -Xmx4g -cp "$compiled;$Sts1Jar" ExportChamp $source $destination $model.Texture
    }
    if ($LASTEXITCODE -ne 0) { throw "Animation export failed: $($model.Name)" }
}
& python (Join-Path $PSScriptRoot 'FixDecaShadows.py')
if ($LASTEXITCODE -ne 0) { throw 'Deca shadow processing failed. Install Python and Pillow.' }
Write-Host 'Classic encore artwork exported to ignored artifacts folders.'
