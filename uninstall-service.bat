@echo off
REM 微信聊天数据清理服务卸载脚本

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

REM 检查服务是否存在
echo 正在检查服务...
sc query %SERVICE_NAME% >nul 2>&1
if %errorLevel% neq 0 (
    echo 服务 %SERVICE_NAME% 不存在或已被删除。
    pause
    exit /b
)

REM 停止服务
echo 正在停止服务...
net stop %SERVICE_NAME%
if %errorLevel% neq 0 (
    echo 警告: 服务停止失败或服务未运行。
)

REM 删除服务
echo 正在删除服务...
sc delete %SERVICE_NAME%
if %errorLevel% neq 0 (
    echo 错误: 服务删除失败。
    pause
    exit /b
)

echo.
echo 服务 %SERVICE_NAME% 已成功卸载。
echo.
echo 请注意：服务可执行文件未被删除，如需完全删除请手动删除相关文件。
pause