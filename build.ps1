# 读取版本信息
$versionContent = Get-Content -Path "version.sh"
$versionLine = $versionContent | Where-Object { $_ -match '^VERSION="(.*)"' }
if ($versionLine -match '^VERSION="(.*)"$') {
    $VERSION = $matches[1]
} else {
    $VERSION = "1.0.0"
}

Write-Host "开始构建微信聊天数据清理工具..."

# 清理之前的构建
Write-Host "清理之前的构建..."
dotnet clean src/WeChatCleaner.App/WeChatCleaner.App.csproj -c Release
dotnet clean src/WeChatCleaner.GUI/WeChatCleaner.GUI.csproj -c Release

# 构建项目
Write-Host "构建项目..."
dotnet build src/WeChatCleaner.App/WeChatCleaner.App.csproj -c Release
dotnet build src/WeChatCleaner.GUI/WeChatCleaner.GUI.csproj -c Release

# 创建输出目录
Write-Host "创建输出目录..."
New-Item -ItemType Directory -Path "output" -Force | Out-Null

# 发布Windows CLI版本
Write-Host "发布Windows CLI版本..."
dotnet publish src/WeChatCleaner.App/WeChatCleaner.App.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishReadyToRun=true -o output/windows-cli

# 发布Windows GUI版本
Write-Host "发布Windows GUI版本..."
dotnet publish src/WeChatCleaner.GUI/WeChatCleaner.GUI.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishReadyToRun=true -o output/windows-gui

# 打包为 ZIP 文件
Write-Host "打包为 ZIP 文件..."
Compress-Archive -Path "output/windows-cli" -DestinationPath "output/WeChatCleaner-v$VERSION-windows-cli.zip" -Force
Compress-Archive -Path "output/windows-gui" -DestinationPath "output/WeChatCleaner-v$VERSION-windows-gui.zip" -Force

Write-Host "构建完成!" -ForegroundColor Green
Write-Host "Windows CLI版本位于: output/windows-cli"
Write-Host "Windows GUI版本位于: output/windows-gui"
Write-Host "ZIP 包位于: output/"

Write-Host "请注意：Windows版本只能在Windows系统上运行。"