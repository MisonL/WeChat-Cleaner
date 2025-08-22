@echo off
REM 微信聊天数据清理服务安装脚本

REM 检查是否以管理员权限运行
net session >nul 2>&1
if %errorLevel% neq 0 (
    echo 错误: 此脚本需要管理员权限运行。
    echo 请右键点击此脚本并选择"以管理员身份运行"。
    pause
    exit /b
)

REM 设置变量
set SERVICE_NAME=WeChatCleanerService
set DISPLAY_NAME=微信聊天数据清理服务
set DESCRIPTION=自动清理微信聊天数据以释放磁盘空间
set EXECUTABLE_PATH=%~dp0WeChatCleaner.ServiceHost.exe

REM 检查服务可执行文件是否存在
if not exist "%EXECUTABLE_PATH%" (
    echo 错误: 未找到服务可执行文件 "%EXECUTABLE_PATH%"
    echo 请确保在发布目录中运行此脚本。
    pause
    exit /b
)

REM 停止现有服务（如果存在）
echo 正在检查现有服务...
sc query %SERVICE_NAME% >nul 2>&1
if %errorLevel% equ 0 (
    echo 正在停止现有服务...
    net stop %SERVICE_NAME%
    echo 正在删除现有服务...
    sc delete %SERVICE_NAME%
    timeout /t 3 /nobreak >nul
)

REM 安装服务
echo 正在安装服务...
sc create %SERVICE_NAME% binPath="%EXECUTABLE_PATH%" DisplayName="%DISPLAY_NAME%" start=auto
if %errorLevel% neq 0 (
    echo 错误: 服务安装失败。
    pause
    exit /b
)

REM 配置服务
echo 正在配置服务...
sc description %SERVICE_NAME% "%DESCRIPTION%"
sc config %SERVICE_NAME% start=auto

REM 启动服务
echo 正在启动服务...
net start %SERVICE_NAME%
if %errorLevel% neq 0 (
    echo 警告: 服务启动失败。请手动启动服务。
)

echo.
echo 服务安装完成！
echo 服务名称: %SERVICE_NAME%
echo 显示名称: %DISPLAY_NAME%
echo 描述: %DESCRIPTION%
echo 可执行文件路径: %EXECUTABLE_PATH%
echo.
echo 您可以在Windows服务管理器中管理此服务。
pause