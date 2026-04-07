@echo off
chcp 65001 >nul
echo ======================================
echo    Database Manager 启动脚本
echo ======================================
echo.

set PROJECT_PATH=E:\工作文件_沈川超\test\DatabaseManager\DatabaseManager

echo 正在启动 Database Manager...
cd /d "%PROJECT_PATH%"
dotnet run

if errorlevel 1 (
    echo.
    echo 启动失败，请检查错误信息
    pause
) else (
    echo.
    echo 程序已退出
)