# 更新日志（CHANGELOG）

> CAD-MCP 全部显著变更记录于此。格式遵循
> [Keep a Changelog](https://keepachangelog.com/) 与
> [Semantic Versioning](https://semver.org/)。英文版：[en/CHANGELOG.md](en/CHANGELOG.md)

## [1.0.0] - 2026-11-27

**首次公开发布。**

多版本 AutoCAD MCP server：42 个工具从任意 MCP 宿主驱动 AutoCAD
2025/2026/2027，批量编辑支持精确逐句柄回滚。

### 新增

- **56 工具目录**，四族：查询/读取（C 族，只读）、创建/修改（实体操作）、
  批量编排（`batch_execute`，暂停-决策语义：回退/停止/跳过）、文档与文件操作。
  含发布前增量 3D 图元 `create_3dface` / `create_line3d`（真 x/y/z 坐标——
  地形 TIN、线框）。
- **三壳多版本**——`acad25` / `acad26` / `acad27`，各自编译对应 Autodesk SDK
  小版本（acmgd 25.0 / 25.1 / 26.0）；一个 bundle 打包三壳，PackageContents.xml
  按年份声明组件入口。
- **注册表自加载**——server 启动时在匹配的 `R25.0` / `R25.1` / `R26.0` 分支写
  `Applications\CadMcpBridge.*` 键（`LOADCTRLS=2`）；与手动 `NETLOAD` 同路径。
- **首次运行引导**——连接器注册自动部署 bridge bundle 到
  `%APPDATA%\Autodesk\ApplicationPlugins\cad-mcp-autocad.bundle`、注册自加载、
  写信任路径（幂等，每次启动复验；AutoCAD 运行中则延后，下次启动重试）。
- **结构化错误回执**——20 项机器可读错误码，三段式消息（机器码/人话/LLM 处置
  建议）；`TARGET_NOT_FOUND` 携带部署与信任状态，宿主 AI 可引导首次安装。
- **批量回滚**——删除式精确回滚（逐已完成操作的实体句柄擦除）；用户手改永不
  触碰。已验证：151 op 批量、150 擦除、零残留；100/500/1000 op 线性耗时
  （0.7/2.6/4.8 秒）。
- **测试套件**——187 个 xUnit 测试：envelope 契约、分发闸门、批量语义、超时、
  端到端流水线（无需 AutoCAD）。
- **文档**——架构总览、四宿主安装指引（WorkBuddy / 豆包工作 / TraeWork /
  千问办公）、测试指南、商标声明。

### 说明

- 本版本之前的内部开发构建（0.1.0–0.1.3）从未公开发布；1.0.0 是全部后续
  版本的基线。
- 仅限 Windows（AutoCAD .NET API 要求）。server 与测试套件无需 AutoCAD 即可
  运行；插件壳需要本地授权的 AutoCAD。

[1.0.0]: https://github.com/<you>/cad-mcp-for-autocad/releases/tag/v1.0.0
