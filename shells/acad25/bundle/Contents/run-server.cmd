@echo off
rem CAD-MCP server stdio stdin/stdout
rem M5-#21：薄桥自检在 server 启动时执行（BundleBootstrap）——本 cmd 仅负责拉起 server
rem 发布版：相对路径引用（连接器包内 server/ 子目录——与 bundle 同级）
set DWGMCP_READONLY=false
if exist "%~dp0..\..\server\CadMcp.Server.exe" (
  "%~dp0..\..\server\CadMcp.Server.exe"
) else (
  rem 开发环境回退（本机调试用——发布包不含此路径）
  if exist "<local-path>" (
    "<local-path>"
  ) else (
    echo [run-server] CadMcp.Server.exe not found 1>&2
    exit /b 1
  )
)
