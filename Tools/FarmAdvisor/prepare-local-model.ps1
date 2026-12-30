param(
    [string]$UnityEditor = 'C:/Program Files/Unity/Hub/Editor/6000.0.26f1/Editor',
    [switch]$IncludeWindowsEditor
)
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$android = Join-Path $UnityEditor 'Data/PlaybackEngines/AndroidPlayer'
$cmakeFolder = Get-ChildItem -LiteralPath (Join-Path $android 'SDK/cmake') -Directory |
    Sort-Object Name -Descending | Select-Object -First 1
$cmake = Join-Path $cmakeFolder.FullName 'bin/cmake.exe'
$ninja = Join-Path $cmakeFolder.FullName 'bin/ninja.exe'
$ndk = Join-Path $android 'NDK/build/cmake/android.toolchain.cmake'
$cache = Join-Path $repo 'Temp/FarmAdvisorLocal'
$llamaCommit = 'a7a98e0fffed794396b3fbad4dcdbbc184963645'
$source = Join-Path $cache "llama.cpp-$llamaCommit"
$modelRevision = '9217f5db79a29953eb74d5343926648285ec7e67'
$modelName = 'qwen2.5-0.5b-instruct-q4_k_m.gguf'
$modelHash = '74a4da8c9fdbcd15bd1f6d01d621410d31c6fc00986f5eb687824e7b93d7a9db'
$model = Join-Path $repo "Assets/StreamingAssets/FarmAdvisor/$modelName"
$modelDownload = Join-Path $cache "$modelName.part"
$tools = Join-Path $PSScriptRoot 'Native'

function RequireSuccess([string]$TaskName) {
    if ($LASTEXITCODE -ne 0) { throw "$TaskName failed (exit $LASTEXITCODE)" }
}

New-Item -ItemType Directory -Force -Path $cache, (Split-Path $model) | Out-Null
if (!(Test-Path -LiteralPath (Join-Path $source 'include/llama.h'))) {
    $sourceArchive = Join-Path $cache 'llama.zip'
    curl.exe --fail --location --retry 2 "https://codeload.github.com/ggml-org/llama.cpp/zip/$llamaCommit" -o $sourceArchive
    RequireSuccess 'Downloading llama.cpp'
    Expand-Archive -LiteralPath $sourceArchive -DestinationPath $cache -Force
}

$androidBuild = Join-Path $cache 'android23'
$configure = @(
    '-S', $tools, '-B', $androidBuild, '-G', 'Ninja', "-DCMAKE_MAKE_PROGRAM=$ninja",
    "-DCMAKE_TOOLCHAIN_FILE=$ndk", '-DANDROID_ABI=arm64-v8a', '-DANDROID_PLATFORM=android-23',
    '-DANDROID_STL=c++_static', '-DCMAKE_BUILD_TYPE=Release', "-DLLAMA_SOURCE_DIR=$source"
)
& $cmake @configure
RequireSuccess 'Configuring Android'
& $cmake --build $androidBuild --parallel 6 --target sunvale_advisor
RequireSuccess 'Building Android'
$androidPlugin = Join-Path $repo 'Assets/Plugins/Android/arm64-v8a'
New-Item -ItemType Directory -Force -Path $androidPlugin | Out-Null
Copy-Item -LiteralPath (Join-Path $androidBuild 'libsunvale_advisor.so') -Destination $androidPlugin

if ($IncludeWindowsEditor) {
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
    $vs = & $vswhere -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
    if (!$vs) { throw 'Visual Studio C++ x64 tools were not found.' }
    Import-Module (Join-Path $vs 'Common7/Tools/Microsoft.VisualStudio.DevShell.dll')
    Enter-VsDevShell -VsInstallPath $vs -SkipAutomaticLocation -DevCmdArguments '-arch=x64 -host_arch=x64'
    $windowsBuild = Join-Path $cache 'windows-ninja-release'
    $windowsConfigure = @(
        '-S', $tools, '-B', $windowsBuild, '-G', 'Ninja', "-DCMAKE_MAKE_PROGRAM=$ninja",
        '-DCMAKE_BUILD_TYPE=Release', '-DCMAKE_TRY_COMPILE_CONFIGURATION=Release',
        '-DCMAKE_C_FLAGS_DEBUG=/Z7 /Od', '-DCMAKE_CXX_FLAGS_DEBUG=/Z7 /Od', "-DLLAMA_SOURCE_DIR=$source"
    )
    & $cmake @windowsConfigure
    RequireSuccess 'Configuring Windows Editor'
    & $cmake --build $windowsBuild --parallel 6 --target sunvale_advisor
    RequireSuccess 'Building Windows Editor'
    $editorPlugin = Join-Path $repo 'Assets/Plugins/FarmAdvisor/Editor/x86_64'
    New-Item -ItemType Directory -Force -Path $editorPlugin | Out-Null
    Copy-Item -LiteralPath (Join-Path $windowsBuild 'sunvale_advisor.dll') -Destination $editorPlugin
}

if (!(Test-Path -LiteralPath $model) -or (Get-FileHash -LiteralPath $model -Algorithm SHA256).Hash -ne $modelHash) {
    $url = "https://huggingface.co/Qwen/Qwen2.5-0.5B-Instruct-GGUF/resolve/$modelRevision/$modelName"
    curl.exe --fail --location --retry 2 --continue-at - $url -o $modelDownload
    RequireSuccess 'Downloading Qwen'
    if ((Get-FileHash -LiteralPath $modelDownload -Algorithm SHA256).Hash -ne $modelHash) {
        throw "The model failed SHA-256 verification. Check the partial download: $modelDownload"
    }
    Move-Item -LiteralPath $modelDownload -Destination $model -Force
}
Write-Host 'Farm Advisor Android assets are ready. Refresh Unity before building.'
