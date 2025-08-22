# 导入版本信息
source ./version.sh

echo "开始构建微信聊天数据清理工具..."

# 清理之前的构建
echo "清理之前的构建..."
dotnet clean src/WeChatCleaner.App/WeChatCleaner.App.csproj -c Release
dotnet clean src/WeChatCleaner.GUI/WeChatCleaner.GUI.csproj -c Release

# 构建项目
echo "构建项目..."
dotnet build src/WeChatCleaner.App/WeChatCleaner.App.csproj -c Release
dotnet build src/WeChatCleaner.GUI/WeChatCleaner.GUI.csproj -c Release

# 创建输出目录
echo "创建输出目录..."
mkdir -p "output"

# 发布Windows CLI版本
echo "发布Windows CLI版本..."
dotnet publish src/WeChatCleaner.App/WeChatCleaner.App.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishReadyToRun=true -o output/windows-cli

# 发布Windows GUI版本
echo "发布Windows GUI版本..."
dotnet publish src/WeChatCleaner.GUI/WeChatCleaner.GUI.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishReadyToRun=true -o output/windows-gui

# 打包为 ZIP 文件
echo "打包为 ZIP 文件..."
cd output
zip -r "WeChatCleaner-v$VERSION-windows-cli.zip" "windows-cli"
zip -r "WeChatCleaner-v$VERSION-windows-gui.zip" "windows-gui"
cd ..

echo "构建完成!"
echo "Windows CLI版本位于: output/windows-cli"
echo "Windows GUI版本位于: output/windows-gui"
echo "ZIP 包位于: output/"

echo "请注意：Windows版本只能在Windows系统上运行。"