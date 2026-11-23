@echo off
rem CAD-MCP server 启动（stdio——宿主拉起后走 stdin/stdout）
cd /d "%~dp0"
CadMcp.Server.exe
