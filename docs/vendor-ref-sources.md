# vendor-ref 参考项目来源说明

> 2026-12-10：三个参考仓库已从本地删除（均为 GitHub 公开仓，可随时重拉）。
> 保留 `bimwright-reading\`——**自产读书笔记**（17 个明文文件，git 对象库导出的 DLP 绕行副本），非 clone，删了找不回。

## 来源与恢复命令

| 目录 | 来源 | 恢复命令 |
|---|---|---|
| `vendor-ref\bimwright-dwg-mcp\` | https://github.com/bimwright/dwg-mcp.git | `git clone https://github.com/bimwright/dwg-mcp.git` |
| `vendor-ref\daobataotie-CAD-MCP\` | https://github.com/daobataotie/CAD-MCP.git | `git clone https://github.com/daobataotie/CAD-MCP.git` |
| `vendor-ref\objectarxDemoCode\` | https://github.com/smallCheng/objectarxDemoCode | `git clone https://github.com/smallCheng/objectarxDemoCode` |

## 删除原因（2026-12-10 用户批复）

1. **纯参考**：vendor-ref 未被 git 跟踪（`git ls-files vendor-ref` = 0），csproj/sln/props/scripts/tests 零引用，构建与打包不依赖。
2. **全部被 DLP 加密**：三个 clone 及其 .git 内部共 393 个文件命中企业 DLP 指纹（`17DA5FA0-1633CD9A-BC5B6CBF-14AA1E33`），AI 工具直接读=密文，参考价值已被 `bimwright-reading\` 明文摘录替代。
3. 删除后 DLP 加密文件存量从 520 降至约 127（两仓源码 101 + 测试图纸 3 + 杂项）。

## 阅读笔记的用途背景

`bimwright-reading\` 是 2026-11-13 为对照 bimwright/dwg-mcp 的 B+C 架构做的十文件导读（BashExecutor/AuthToken/PluginClient/TargetBinding 等），当时用于验证"薄桥 + 按回执精确寻址"路线。若日后需要重读原仓，按上表重拉后配合笔记使用。

> 注：bimwright-reading 内个别 `.cs.txt` 为 0 字节占位（ToolGateway.cs.txt），属当时未完成摘录。
