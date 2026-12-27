[CmdletBinding()]
param([switch] $AppOnly)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    foreach ($folder in '.deps','dist/Local','dist/云栈扩展','build') {
        New-Item -ItemType Directory -Force -Path $folder | Out-Null
    }
    function Expand-PinnedPackage([string] $Name, [string] $Url, [string] $SHA256) {
        $archive = ".deps/$Name.zip"
        if (!(Test-Path $archive)) {
            Invoke-WebRequest -UseBasicParsing -Uri $Url -OutFile $archive
        }
        if ((Get-FileHash $archive -Algorithm SHA256).Hash -ne $SHA256) {
            throw "SHA256 mismatch: $archive"
        }
        Expand-Archive -Path $archive -DestinationPath ".deps/$Name" -Force
    }
    Expand-PinnedPackage webview 'https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/1.0.2903.40/microsoft.web.webview2.1.0.2903.40.nupkg' 'EF128016DD1E51C59178C827ED5B8AA3322C57AFA8675D930F8109505542AD74'
    Expand-PinnedPackage openlist 'https://github.com/OpenListTeam/OpenList/releases/download/v4.2.10/openlist-windows-amd64.zip' 'E5317FB186A541558421FFEBD4B0B9579D0292F9E884025F0B85994BBF6C7C81'

    $wv = '.deps/webview'
    Copy-Item "$wv/lib/net462/Microsoft.Web.WebView2.Core.dll","$wv/lib/net462/Microsoft.Web.WebView2.Wpf.dll","$wv/runtimes/win-x64/native/WebView2Loader.dll" dist/Local
    Copy-Item "$wv/LICENSE.txt" dist/Local/WebView2-LICENSE.txt
    Copy-Item "$wv/NOTICE.txt" dist/Local/WebView2-NOTICE.txt
    Copy-Item .deps/openlist/openlist.exe,src/云栈.exe.config,installer/OpenList-LICENSE.txt dist/Local
    Copy-Item extension/* dist/云栈扩展
    Copy-Item installer/安装说明.txt,docs/分享下载说明.txt dist

    Copy-Item LICENSE dist/LICENSE.txt
    Copy-Item docs/用户协议与隐私说明.txt dist
    # Encode Chinese for Windows Installer's RichEdit control using signed UTF-16 units.
    $body = (Get-Content docs/用户协议与隐私说明.txt -Raw -Encoding UTF8) + [Environment]::NewLine + (Get-Content LICENSE -Raw -Encoding UTF8)
    $body = $body.Replace('\','\\').Replace('{','\{').Replace('}','\}').Replace([string][char]13,'').Replace([string][char]10,'\par ')
    $body = [regex]::Replace($body,'[^\x00-\x7f]',{param($m) $n=[int][char]$m.Value;if($n -gt 32767){$n-=65536};"\u${n}?"})
    $rtf = '{\rtf1\ansi\ansicpg936\uc1\deff0{\fonttbl{\f0\fnil\fcharset134 Microsoft YaHei UI;}}\f0\fs19\sa60 '+$body+'}'
    Set-Content build/terms.rtf $rtf -Encoding ASCII
    . ./scripts/refs.ps1
    $options = @(
        '/nologo','/target:winexe','/platform:x64','/out:dist/Local/云栈.exe',
        '/win32icon:assets/icon.ico','/resource:assets/icon.ico,icon.ico',
        '/resource:assets/baidu.ico,baidu.ico','/resource:assets/quark.png,quark.png',
        '/resource:src/main.xaml,main.xaml','/resource:src/choose.js,choose.js',
        '/resource:src/start.js,start.js','/r:System.Windows.Forms.dll',
        '/r:System.Drawing.dll','/r:System.Web.dll',
        '/r:dist/Local/Microsoft.Web.WebView2.Core.dll',
        '/r:dist/Local/Microsoft.Web.WebView2.Wpf.dll'
    )
    $sources = (Get-ChildItem src -Filter *.cs -File | Sort-Object Name).FullName
    & "$f/csc.exe" $refs $options $sources
    if ($LASTEXITCODE) { throw 'C# build failed' }
    if (!$AppOnly) {
        Expand-PinnedPackage wix 'https://api.nuget.org/v3-flatcontainer/wix/3.14.1/wix.3.14.1.nupkg' '15D50463C73DCE31FBEA5440AC33AF47E92D54D4188166D207E9E39577B8FE0F'
        $tools=(Resolve-Path '.deps/wix/tools').Path
        $dtf="$tools/sdk/Microsoft.Deployment.WindowsInstaller.dll"
        & "$f/csc.exe" /nologo /target:library /out:build\Upgrade.dll "/r:$dtf" installer\Upgrade.cs src\protocols.cs
        if ($LASTEXITCODE) { throw 'Upgrade action build failed' }
        '<configuration><startup useLegacyV2RuntimeActivationPolicy="true"><supportedRuntime version="v4.0"/></startup></configuration>' | Set-Content build/CustomAction.config -Encoding ASCII
        & "$tools/sdk/MakeSfxCA.exe" "$PSScriptRoot/build/Upgrade.CA.dll" "$tools/sdk/x64/sfxca.dll" "$PSScriptRoot/build/Upgrade.dll" $dtf "$PSScriptRoot/build/CustomAction.config"
        if ($LASTEXITCODE) { throw 'Upgrade packaging failed' }
        & ./.deps/wix/tools/candle.exe -nologo -arch x64 -out build/cloud.wixobj installer/cloud.wxs
        if ($LASTEXITCODE) { throw 'WiX compilation failed' }
        & ./.deps/wix/tools/light.exe -nologo -ext WixUIExtension -ext WixUtilExtension -cultures:zh-cn -pdbout build/cloud.wixpdb -out dist/YunZhan-1.2.2-x64.msi build/cloud.wixobj
        if ($LASTEXITCODE) { throw 'WiX linking failed' }
    }
} finally {
    Pop-Location
}
