@echo off
rem CAD-MCP server 启动（stdio——宿主拉起后走 stdin/stdout）
rem M5-#25：B 用例（画线/批量写入）需要写模式——v1.0 用户场景默认放开只读闸
set DWGMCP_READONLY=false
"<local-path>"
