<#
编译门（不依赖 Unity 进程，只依赖本机 dotnet + Unity 6000.3.24f1 安装目录里的 DLL）。

为什么需要它：
  *.csproj 只由 Unity 在编辑器里重新生成。改代码时一旦新增 / 删除 / 改名文件，
  仓库里那份 csproj 的 <Compile Include> 清单就是过期的 ——
  直接 build 它会漏编译新文件（于是"门是绿的，编辑器里却一片红"），
  或因为清单里的旧文件不存在而报错。
  本脚本因此**现场按 asmdef 重扫**出临时工程（落在 Temp/compile-gate/，不进 Unity、不进构建产物）。

它验四件事：
  ① 编译：0 error；警告按 Tools/compile-gate.json 的基线判定，**新增任何警告都算不合规**。
  ② 边界（真判据是编译器）：每个 asmdef 单独编成一个工程，程序集引用按 asmdef 的 references 连。
     所以 Foundation 里 `using Unfinished.Logic` 现在**编译不过**，不再靠文本自觉。
  ③ 边界（文本补刀）：asmdef 的 references 自己写错（比如 Logic 里加上 Unfinished.Presentation）
     编译器是认的——那才是越层，这里专门查这一条。顺带查没被任何 asmdef 覆盖的 .cs
     （会掉进 Assembly-CSharp，等于绕开分层）。
  ④ 驱动入口：全工程只许白名单里的文件有 Update / FixedUpdate（见下方 $driverAllow）。
  ①②③④ 的存量偏差登记在 compile-gate.json 的 guardAllow 里，只减不增：
  修好一处就跑一次 -Seal，让表跟着变干净。

为什么要现场重算工程而不是直接 build 仓库里的 csproj：
  仓库的 csproj 是 Unity 的产物（改了也是白改，切分支会被整份重写）。
  本脚本读它只当**模板**：保留全部 <Reference>/<HintPath>/<DefineConstants>，
  把 <Compile> 清单换成现场扫出来的文件表，并重写 <ProjectReference>（只留下 asmdef 声明的那几条），
  输出到 Temp/compile-gate/<asmdef 名>.csproj。模板里的相对 HintPath（Library\ScriptAssemblies\…）
  会一并改成绝对路径，否则工程搬到 Temp/ 下就解析不到 DLL。
  每个程序集取自己的 <asmdef 名>.csproj 当模板（Unity 生成后才存在）；
  还没生成时退回 Assembly-CSharp.csproj / Assembly-CSharp-Editor.csproj。

诊断计数口径：**去重后的逐条诊断**（路径(行,列) + 级别 + 编号）。
  坑：一个工程被别的工程 ProjectReference 时会重复编译，同一条诊断打印多遍；
  "匹配到几行" ≠ "有几条警告"。另外中文诊断在本机控制台会按 GBK 解成乱码，
  所以脚本对子进程设 DOTNET_CLI_UI_LANGUAGE=en —— 解析不依赖措辞，输出也不会花。
  构建失败却没解析出任何 error 行时（工程级 MSB 错），一律按失败处理，不许因为"error 计数为 0"就放绿。

用法：
  pwsh Tools/compile-gate.ps1              # 守卫 + 生成 + 编译
  pwsh Tools/compile-gate.ps1 -NoBuild     # 只跑守卫 + 生成工程
  pwsh Tools/compile-gate.ps1 -Seal        # 把当前警告口径与守卫放行项封印进 json（只在"确实修好了"后跑）

退出码：0 = 0 error 且没有新增警告 / 新增守卫违规；1 = 否则。
#>
[CmdletBinding()]
param(
    [switch]$NoBuild,
    [switch]$Seal
)

$ErrorActionPreference = 'Stop'

# 子进程输出固定英文：既避开控制台 GBK 乱码，也让诊断正则不依赖中文措辞
$env:DOTNET_CLI_UI_LANGUAGE = 'en'
$env:DOTNET_NOLOGO = '1'

$root   = Split-Path -Parent $PSScriptRoot
$outDir = Join-Path $root 'Temp/compile-gate'
$cfgPath = Join-Path $PSScriptRoot 'compile-gate.json'
$utf8   = [System.Text.UTF8Encoding]::new($false)

if (-not (Test-Path -LiteralPath $outDir)) { New-Item -ItemType Directory -Path $outDir -Force | Out-Null }

$issues = New-Object System.Collections.ArrayList

# ======================================================================
# 1 · 守卫（编译门兜不住的那几条）
# ======================================================================

# 层次只能单向：Presentation → Logic → Data → Foundation；Generated 是叶子，谁都能引它
$layerOf = {
    param([string]$rel)
    if ($rel -match '^Assets/Scripts/Foundation/') { return 'Foundation' }
    if ($rel -match '^Assets/Scripts/Data/') { return 'Data' }
    if ($rel -match '^Assets/Scripts/Logic/') { return 'Logic' }
    if ($rel -match '^Assets/Scripts/Presentation/') { return 'Presentation' }
    if ($rel -match '^Assets/Scripts/(Generated|Genereted)/') { return 'Generated' }
    return $null
}

# 层序：数字大的可以引数字小的
$rankOfLayer = @{ 'Foundation' = 0; 'Generated' = 0; 'Data' = 1; 'Logic' = 2; 'Presentation' = 3 }

$forbiddenTargets = @{
    'Foundation' = @('Unfinished.Data', 'Unfinished.Logic', 'Unfinished.Presentation')
    'Data'       = @('Unfinished.Logic', 'Unfinished.Presentation')
    'Logic'      = @('Unfinished.Presentation')
    'Generated'  = @('Unfinished.Logic', 'Unfinished.Presentation', 'Unfinished.Data', 'Unfinished.Foundation')
}

# 驱动入口白名单：全工程只许 GameRoot 一处驱动点，保持这个状态。
# 理由：帧序统一收在商业根上，场景根只实现 Attach / FixedTick / RenderTick，由它按 Order 分发。
# 新增驱动点必须改这里并写明理由，不许在业务组件里私开 Update / FixedUpdate。
$driverAllow = @('Presentation/Root/GameRoot\.cs$')

$csFiles = @(Get-ChildItem (Join-Path $root 'Assets') -Recurse -File -Filter *.cs | Sort-Object FullName)

foreach ($f in $csFiles) {
    $rel = ([System.IO.Path]::GetRelativePath($root, $f.FullName) -replace '\\', '/')
    $layer = & $layerOf $rel
    if (-not $layer) { continue }

    $lines = [System.IO.File]::ReadAllLines($f.FullName)
    for ($i = 0; $i -lt $lines.Count; $i++) {
        $ln = $lines[$i]
        $trim = $ln.TrimStart()
        # 只看真正的 using 指令：注释里的 "using …" 是说明文字，不算引用
        if ($trim.StartsWith('//') -or $trim.StartsWith('*') -or $trim.StartsWith('/*')) { continue }
        if ($trim -notmatch '^using\s+(static\s+)?([A-Za-z_][\w.]*)') { continue }

        $target = $Matches[2]
        foreach ($bad in $forbiddenTargets[$layer]) {
            if ($target -eq $bad -or $target.StartsWith($bad + '.')) {
                [void]$issues.Add([pscustomobject]@{
                        Key = "layer:$rel"
                        Msg = "$rel`: 越层引用 $layer → $target（第 $($i + 1) 行）"
                    })
                break
            }
        }
    }

    # 驱动入口：只许白名单里的文件
    $allowed = $false
    foreach ($pat in $driverAllow) { if ($rel -match $pat) { $allowed = $true; break } }
    if (-not $allowed) {
        for ($i = 0; $i -lt $lines.Count; $i++) {
            if ($lines[$i] -match '^\s*(private|public|protected|internal)?\s*void\s+(Update|FixedUpdate)\s*\(\s*\)') {
                [void]$issues.Add([pscustomobject]@{
                        Key = "driver:$rel"
                        Msg = "$rel`: 私自声明 $($Matches[2])（第 $($i + 1) 行）—— 驱动只许走白名单入口"
                    })
            }
        }
    }
}

# ---- asmdef：真正的分层边界（文件归属 + 程序集引用方向）----

$asmdefFiles = @(Get-ChildItem (Join-Path $root 'Assets') -Recurse -File -Filter *.asmdef | Sort-Object FullName)
if ($asmdefFiles.Count -eq 0) {
    throw '一个 .asmdef 都没找到 —— 本门按 asmdef 划分程序集，没有 asmdef 就没法验边界'
}

# GUID → 程序集名：references 允许写成 "GUID:xxxx"，那样只能靠 .meta 反查
$guidToName = @{}
foreach ($af in $asmdefFiles) {
    $meta = $af.FullName + '.meta'
    if (-not (Test-Path -LiteralPath $meta)) { continue }
    $m = [regex]::Match([System.IO.File]::ReadAllText($meta), '(?m)^guid:\s*([0-9a-fA-F]{32})')
    if (-not $m.Success) { continue }
    try { $n = [string](Get-Content -Raw -LiteralPath $af.FullName | ConvertFrom-Json).name } catch { continue }
    if ($n) { $guidToName[$m.Groups[1].Value] = $n }
}

$asms = @(foreach ($af in $asmdefFiles) {
        $json = Get-Content -Raw -LiteralPath $af.FullName | ConvertFrom-Json
        $dir = Split-Path -Parent $af.FullName
        [pscustomobject]@{
            Name       = [string]$json.name
            RelDir     = (([System.IO.Path]::GetRelativePath($root, $dir)) -replace '\\', '/')
            EditorOnly = (@($json.includePlatforms) -contains 'Editor')
            RawRefs    = @($json.references | Where-Object { $_ })
            RefNames   = @()
            Files      = New-Object System.Collections.ArrayList
        }
    })

$asmNames = @($asms | ForEach-Object { $_.Name })
if (@($asmNames | Sort-Object -Unique).Count -ne $asmNames.Count) {
    [void]$issues.Add([pscustomobject]@{ Key = 'asmdef:dup'; Msg = '有两个 asmdef 取了同一个名字，Unity 会只认一个' })
}

# references 里的 GUID 写法先翻译成名字，后续一律按名字查
foreach ($a in $asms) {
    $resolved = New-Object System.Collections.ArrayList
    foreach ($r in $a.RawRefs) {
        if ($r -match '^GUID:([0-9a-fA-F]{32})$') {
            $g = $Matches[1]
            if ($guidToName.ContainsKey($g)) { [void]$resolved.Add($guidToName[$g]) }
            else {
                [void]$issues.Add([pscustomobject]@{
                        Key = "asmref:$($a.RelDir)"
                        Msg = "$($a.Name).asmdef: references 里有个 GUID:$g 查不到对应 asmdef（缺 .meta？）"
                    })
            }
        }
        else { [void]$resolved.Add($r) }
    }
    $a.RefNames = @($resolved)
}

# 文件归属：按 asmdef 所在目录的**最长前缀**定，嵌套 asmdef 天然覆盖外层
$ordered = @($asms | Sort-Object { $_.RelDir.Length } -Descending)
foreach ($f in $csFiles) {
    $rel = ([System.IO.Path]::GetRelativePath($root, $f.FullName) -replace '\\', '/')
    $owner = $null
    foreach ($a in $ordered) {
        if ($rel.StartsWith($a.RelDir + '/')) { $owner = $a; break }
    }
    if ($owner) { [void]$owner.Files.Add($f) }
    else {
        [void]$issues.Add([pscustomobject]@{
                Key = "orphan:$rel"
                Msg = "$rel`: 不在任何 asmdef 目录下 —— 会掉进 Assembly-CSharp，等于绕开分层"
            })
    }
}

# 程序集名 → 层序（判越层要拿"被引程序集"自己的层，不是它的名字当层名）
$rankOfAsm = @{}
foreach ($a in $asms) {
    $l = & $layerOf ($a.RelDir + '/')
    if ($l -and $rankOfLayer.ContainsKey($l)) { $rankOfAsm[$a.Name] = $rankOfLayer[$l] }
}

# 程序集引用方向：asmdef 里写错，编译器是认的，只有这里能拦
foreach ($a in $asms) {
    $layer = & $layerOf ($a.RelDir + '/')
    if (-not $layer) { continue }   # Editor 工具不属四层
    $myRank = $rankOfLayer[$layer]
    foreach ($r in $a.RefNames) {
        if ($r.StartsWith('Unfinished.') -and $asmNames -notcontains $r) {
            [void]$issues.Add([pscustomobject]@{
                    Key = "asmref:$($a.RelDir)"
                    Msg = "$($a.Name).asmdef: 引用了不存在的程序集 $r"
                })
            continue
        }
        if (-not $rankOfAsm.ContainsKey($r)) { continue }   # Unity.* / 包里的程序集
        if ($rankOfAsm[$r] -gt $myRank) {
            [void]$issues.Add([pscustomobject]@{
                    Key = "asmref:$($a.RelDir)"
                    Msg = "$($a.Name).asmdef: 越层引用 $layer → $r（asmdef 的 references 写反了）"
                })
        }
    }
}

# ======================================================================
# 2 · 逐程序集生成临时工程
# ======================================================================

$templateCache = @{}
function Get-TemplateText {
    param([string]$Path)
    if ($templateCache.ContainsKey($Path)) { return $templateCache[$Path] }

    $text = Get-Content -Raw -LiteralPath $Path

    # 模板里的相对 HintPath 改成绝对：工程要落在 Temp/ 下，相对路径会指错地方
    $text = [regex]::Replace($text, '<HintPath>([^<]+)</HintPath>', {
            param($m)
            $p = $m.Groups[1].Value
            if ([System.IO.Path]::IsPathRooted($p)) { return $m.Value }
            return '<HintPath>' + (Join-Path $root $p) + '</HintPath>'
        })

    # 模板自带的程序集间引用一律丢掉：改由 asmdef 的 references 决定
    $text = [regex]::Replace($text, '(?s)<ProjectReference[^>]*>.*?</ProjectReference>\s*', '')
    $text = [regex]::Replace($text, '(?s)<ProjectReference[^>]*/>\s*', '')
    # 自带的 <Compile> 清单同样作废：文件表现场扫
    $text = [regex]::Replace($text, '(?m)^\s*<Compile Include="[^"]+"\s*/>\r?\n', '')

    $templateCache[$Path] = $text
    return $text
}

function Resolve-Template {
    param([string]$AsmName, [bool]$EditorOnly)
    $own = Join-Path $root ($AsmName + '.csproj')
    if (Test-Path -LiteralPath $own) { return $own }
    if ($EditorOnly) {
        $p = Join-Path $root 'Assembly-CSharp-Editor.csproj'
        if (Test-Path -LiteralPath $p) { return $p }
    }
    $p = Join-Path $root 'Assembly-CSharp.csproj'
    if (Test-Path -LiteralPath $p) { return $p }
    throw "找不到 $AsmName.csproj / Assembly-CSharp.csproj —— 先让 Unity 编辑器重新生成工程文件"
}

# 每个程序集一个稳定 GUID：同一份模板派生多个工程时不能共用模板里的 ProjectGuid
function New-StableGuid {
    param([string]$Seed)
    $md5 = [System.Security.Cryptography.MD5]::Create()
    $bytes = $md5.ComputeHash([System.Text.Encoding]::UTF8.GetBytes('UnfinishedGate/' + $Seed))
    return ([guid]::new($bytes)).ToString('B').ToUpper()
}

function New-GateProject {
    param(
        [string]$OutPath,
        [System.IO.FileInfo[]]$Files,
        [object[]]$Deps,
        [string]$AssemblyName,
        [string]$TemplatePath,
        [string]$ExtraReferences
    )

    if ($Files.Count -eq 0) { return $null }

    $text = Get-TemplateText -Path $TemplatePath
    $text = [regex]::Replace($text, '<AssemblyName>[^<]*</AssemblyName>', "<AssemblyName>$AssemblyName</AssemblyName>")
    $text = [regex]::Replace($text, '<ProjectGuid>[^<]*</ProjectGuid>', "<ProjectGuid>$(New-StableGuid -Seed $AssemblyName)</ProjectGuid>")

    $bin = Join-Path $outDir ('bin/' + $AssemblyName)
    $obj = Join-Path $outDir ('obj/' + $AssemblyName)
    $props = "  <PropertyGroup>`n    <BaseIntermediateOutputPath>$obj\</BaseIntermediateOutputPath>`n" +
    "    <IntermediateOutputPath>$obj\</IntermediateOutputPath>`n    <OutputPath>$bin\</OutputPath>`n  </PropertyGroup>`n"

    $compileXml = ($Files | ForEach-Object { '    <Compile Include="' + $_.FullName + '" />' }) -join "`n"
    $block = "  <ItemGroup>`n$compileXml`n  </ItemGroup>`n"
    if ($Deps.Count -gt 0) {
        $refXml = ($Deps | ForEach-Object {
                '    <ProjectReference Include="' + $_.Path + '">' + "`n" +
                '      <Project>' + $_.Guid + '</Project>' + "`n" +
                '      <Name>' + $_.Name + '</Name>' + "`n" +
                '    </ProjectReference>'
            }) -join "`n"
        $block += "  <ItemGroup>`n$refXml`n  </ItemGroup>`n"
    }
    if ($ExtraReferences) { $block += "  <ItemGroup>`n$ExtraReferences  </ItemGroup>`n" }

    $anchor = '<Import Project="$(MSBuildToolsPath)\Microsoft.CSharp.targets" />'
    if ($text -notmatch [regex]::Escape($anchor)) { throw "工程模板结构变了（找不到 Microsoft.CSharp.targets 导入）：$TemplatePath" }
    $text = $text.Replace($anchor, $props + $block + $anchor)

    [System.IO.File]::WriteAllText($OutPath, $text, $utf8)
    return $OutPath
}

# 测试程序集要额外的 nunit / TestRunner 引用：模板 csproj 里没有，Unity 生成时才注入。
# 包缓存目录名带版本号，按前缀找；找不到就不加，交给编译直接报错（别静默跳过整块测试）
$testReferences = ''
$nunitPkg = Get-ChildItem (Join-Path $root 'Library/PackageCache') -Directory -Filter 'com.unity.ext.nunit*' -ErrorAction SilentlyContinue |
    Select-Object -First 1
if ($nunitPkg) {
    $nunitDll = Get-ChildItem $nunitPkg.FullName -Recurse -File -Filter 'nunit.framework.dll' -ErrorAction SilentlyContinue |
        Select-Object -First 1
    if ($nunitDll) {
        $testReferences += '    <Reference Include="nunit.framework"><HintPath>' + $nunitDll.FullName + '</HintPath></Reference>' + "`n"
    }
}
foreach ($asm in @('UnityEngine.TestRunner', 'UnityEditor.TestRunner')) {
    $dll = Join-Path $root "Library/ScriptAssemblies/$asm.dll"
    if (Test-Path -LiteralPath $dll) {
        $testReferences += '    <Reference Include="' + $asm + '"><HintPath>' + $dll + '</HintPath></Reference>' + "`n"
    }
}

$gateOf = @{}   # 程序集名 → 生成的临时工程路径
$gateMeta = @{} # 程序集名 → @{ Path; Guid; Name }
foreach ($a in $asms) {
    $out = Join-Path $outDir ($a.Name + '.csproj')
    $gateOf[$a.Name] = $out
    $gateMeta[$a.Name] = [pscustomobject]@{
        Path = $out
        Guid = (New-StableGuid -Seed $a.Name)
        Name = $a.Name
    }
}

$projects = @()
foreach ($a in $asms) {
    $deps = @()
    foreach ($r in $a.RefNames) {
        if ($gateMeta.ContainsKey($r)) { $deps += $gateMeta[$r] }
    }
    $extra = ''
    if ($a.RefNames -contains 'UnityEngine.TestRunner' -or $a.Name -match '\.Tests$') { $extra = $testReferences }
    $p = New-GateProject -OutPath $gateOf[$a.Name] -Files @($a.Files) -Deps $deps -AssemblyName $a.Name `
        -TemplatePath (Resolve-Template -AsmName $a.Name -EditorOnly $a.EditorOnly) -ExtraReferences $extra
    if ($p) { $projects += $p }
}

# 只编"没人引用"的那些：ProjectReference 会带着依赖一起编，编全部等于把同一份代码编四遍
$referenced = @{}
foreach ($a in $asms) {
    foreach ($r in $a.RefNames) { if ($gateOf.ContainsKey($r)) { $referenced[$gateOf[$r]] = $true } }
}
$roots = @($projects | Where-Object { -not $referenced.ContainsKey($_) })

Write-Host ''
Write-Host ("程序集：{0} 个（{1}）" -f $asms.Count, (($asms | ForEach-Object { "$($_.Name)=$($_.Files.Count)" }) -join '  ')) -ForegroundColor DarkGray
Write-Host ("编译入口：{0} 个（其余靠 ProjectReference 带出来）" -f $roots.Count) -ForegroundColor DarkGray

# ======================================================================
# 3 · 编译 + 诊断计数
# ======================================================================

$log = @()
$buildFailed = $false
if (-not $NoBuild) {
    Write-Host ''
    Write-Host '编译：' -ForegroundColor Cyan
    foreach ($p in $roots) {
        $log += & dotnet build $p -v minimal -nologo 2>&1
        if ($LASTEXITCODE -ne 0) { $buildFailed = $true }
    }
    # 只打有信息量的行：MSB3277（引擎 shim 噪音）与 restore 寒暄一律不刷屏；
    # 同一条诊断 dotnet 会打印两遍（编译阶段 + 末尾汇总），这里去重。
    $printed = @{}
    foreach ($l in $log) {
        $s = [string]$l
        if ($s -match 'warning MSB3277') { continue }
        if ($s -match '^\s*(Determining projects to restore|Nothing to do\.|All projects are up-to-date|Restored )') { continue }
        if ($s -match '^\s*Time Elapsed') { continue }
        if ([string]::IsNullOrWhiteSpace($s)) { continue }
        if ($printed.ContainsKey($s)) { continue }
        $printed[$s] = $true
        Write-Host $s
    }
}

function Get-Diagnostics {
    param([object[]]$Log)

    $seen = @{}
    foreach ($line in $Log) {
        $m = [regex]::Match([string]$line, '^(.*?)\((\d+),(\d+)\):\s+(error|warning)\s+([A-Z]+\d+)\s*:')
        if (-not $m.Success) { continue }
        $key = $m.Groups[1].Value + '|' + $m.Groups[2].Value + '|' + $m.Groups[5].Value
        if (-not $seen.ContainsKey($key)) {
            $seen[$key] = [pscustomobject]@{
                File  = $m.Groups[1].Value
                Line  = [int]$m.Groups[2].Value
                Level = $m.Groups[4].Value
                Code  = $m.Groups[5].Value
            }
        }
    }
    return @($seen.Values)
}

$diags = Get-Diagnostics -Log $log
$errors = @($diags | Where-Object { $_.Level -eq 'error' })
$warns  = @($diags | Where-Object { $_.Level -eq 'warning' })

# ======================================================================
# 4 · 基线（Tools/compile-gate.json）
# ======================================================================

$cfg = $null
if (Test-Path -LiteralPath $cfgPath) { $cfg = Get-Content -Raw -LiteralPath $cfgPath | ConvertFrom-Json }

# 引擎自带的 netstandard shim 版本冲突：与代码无关
$ignoredCodes = @('MSB3277')

$warnCount = @{}
foreach ($w in $warns) { if ($ignoredCodes -contains $w.Code) { continue }; $warnCount[$w.Code] = 1 + [int]$warnCount[$w.Code] }

$guardAllow = @()
$warnBaseline = @{}
if ($cfg) {
    if ($cfg.guardAllow) { $guardAllow = @($cfg.guardAllow) }
    if ($cfg.warningBaseline) { foreach ($p in $cfg.warningBaseline.PSObject.Properties) { $warnBaseline[$p.Name] = [int]$p.Value } }
    if ($cfg.ignoredCodes) { $ignoredCodes = @($cfg.ignoredCodes) }
}

# 同一个 Key 可能攒出好几条消息，只报一次
$guards = @($issues | Group-Object Key | ForEach-Object { $_.Group[0] })

$newGuard = @($guards | Where-Object { $guardAllow -notcontains $_.Key })

$warnFailures = @()
foreach ($code in $warnCount.Keys) {
    $allowed = 0
    if ($warnBaseline.ContainsKey($code)) { $allowed = $warnBaseline[$code] }
    if ($warnCount[$code] -gt $allowed) {
        $warnFailures += "$code：$($warnCount[$code]) 条 > 基线 $allowed 条"
    }
}

if ($Seal) {
    $head = & git -C $root rev-parse --short HEAD 2>$null
    if (-not $head) { $head = 'nogit' }
    $obj = [ordered]@{
        note            = '编译门基线：warningBaseline 是逐警告编号的存量条数（只降不升）；guardAllow 是边界/驱动守卫的存量放行项（Key 形如 layer:路径、driver:路径、asmref:目录、orphan:路径）；ignoredCodes 是与代码无关的构建噪音。修好一处就跑 -Seal 让它从表里消失。口径与用法见 Tools/compile-gate.ps1 文件头。'
        sealedAt        = [string]$head
        sealedOn        = (Get-Date -Format 'yyyy-MM-dd')
        warningBaseline = $warnCount
        ignoredCodes    = $ignoredCodes
        guardAllow      = @($guards | ForEach-Object { $_.Key } | Sort-Object -Unique)
    }
    $obj | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $cfgPath -Encoding utf8
    Write-Host ''
    Write-Host ("封印完成：警告 {0} 类（{1} 条），守卫放行 {2} 项  (sealedAt={3})" -f `
            $warnCount.Count, (($warnCount.Values | Measure-Object -Sum).Sum), @($obj.guardAllow).Count, $head) -ForegroundColor Green
    exit 0
}

# ======================================================================
# 5 · 报告
# ======================================================================

Write-Host ''
Write-Host ("错误 {0} 条 / 警告 {1} 条（已按编号去重，忽略 {2}）" -f `
        $errors.Count, (($warnCount.Values | Measure-Object -Sum).Sum), ($ignoredCodes -join ',')) `
    -ForegroundColor $(if ($errors.Count -eq 0 -and -not $buildFailed) { 'Green' } else { 'Red' })

if ($errors.Count -gt 0) {
    $errors | Select-Object -First 20 | ForEach-Object {
        Write-Host ("  {0}({1}): {2}" -f $_.File, $_.Line, $_.Code) -ForegroundColor Red
    }
}

if ($buildFailed -and $errors.Count -eq 0) {
    Write-Host '  构建退出码非 0，但没有解析出 error 行（多半是工程级 MSB 错）—— 按失败处理。' -ForegroundColor Red
}

if ($warnFailures.Count -gt 0) {
    Write-Host "`n新增警告（基线外的编号，或条数超基线）：" -ForegroundColor Red
    $warnFailures | ForEach-Object { Write-Host "  $_" -ForegroundColor Red }
    Write-Host '  新警告不许用 #pragma warning disable 掩盖。' -ForegroundColor Red
}

if ($newGuard.Count -gt 0) {
    Write-Host "`n新增守卫违规（编译门兜不住的那几条）：" -ForegroundColor Red
    $newGuard | ForEach-Object { Write-Host "  $($_.Msg)" -ForegroundColor Red }
}

if (-not $cfg) {
    Write-Host "`n没有基线文件（$cfgPath）：本次只做体检，不做拦截。确认无误后跑 pwsh Tools/compile-gate.ps1 -Seal。" -ForegroundColor Yellow
    exit 0
}

if ($errors.Count -gt 0 -or $warnFailures.Count -gt 0 -or $newGuard.Count -gt 0 -or ($buildFailed -and $errors.Count -eq 0)) {
    Write-Host "`nGATE FAIL" -ForegroundColor Red
    exit 1
}

Write-Host 'GATE OK：各程序集 0 error，警告与基线一致，没有新增越层 / 游离文件 / 驱动违规。' -ForegroundColor Green
exit 0
