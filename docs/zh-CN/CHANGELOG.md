# 更新日志（CHANGELOG）

> CAD-MCP 全部显著变更记录于此。格式遵循
> [Keep a Changelog](https://keepachangelog.com/) 与
> [Semantic Versioning](https://semver.org/)。英文版：[en/CHANGELOG.md](en/CHANGELOG.md)

## [1.1.0] - 2026-12-30

### 新增

- **预置技能清单 +3**：`cadx-tag-renumber`（编号重编，v0.1.0）+ `cadx-drawing-audit`（发图前体检：全块引用双计数+空图层+自定义规则校审）+ `cadx-skill-smith`（元 skill：把你的规矩沉淀成新 skill 文件，五步起草-确认-落盘流程）——随安装包整目录分发（SKILL.md+scripts/），安装即用，`skill_list` 直接可见，配套教程见系列文章《CAD × AI 工作流》。自定义规则放 `~/cad-mcp-skills/`（升级永不覆盖，同名字以用户区为准）。

## [1.0.2] - 2026-12-12

发布资产改固定名（对齐 gcad 仓纪律），并回收 gcad v1.0.0 期间验证过的修复件。

### 修复

- **发布资产固定名**——zip/sha256 改为 `cad-mcp-for-autocad-win-x64.zip`（去掉
  版本戳；本地 dist 留带戳追溯件），与浩辰仓资产命名纪律对齐。
- `read_dwg_offline` 守卫停用——`TOOL_DISABLED` 秒拒 + `open_doc` 改道引导
  （SDP #54iv 缓解）。
- bootstrap 增加 `OperatingSystem.IsWindows` 守卫（g20，自浩辰仓 58f3e19 回灌）
  ——非 Windows 容器内省不再误触发注册表写。
- discovery `ListAvailable` 读失败改跳过不删除（#50 回灌）。
- 配置发现回退到 exe 同目录（E-05 回灌）。
- trust Deferred 折返复核——补写窗口缺陷修复（SDP #54i）。
- 工具描述欠账清偿——`Descriptions` 6→56 条全量 rich 描述（SDP #53）。
- 文档管理命令不进事务——状态机倒置清偿（SDP #54ii）；health 折返路径同样
  解绑（SDP #54iii）。
- 性能瓶颈三联回灌——#g18/#g19/块引用增密 A/B1/B2a 五件落地（query_entities
  块引用带 `block_name`，可选 `with_attributes`）。

### 变更

- `vendor-ref-sources.md` 移出公开树（红线自查发现）。
- AGENTS.md 测试数口径同步。

## [1.0.1] - 2026-12-06

registry 合规重发——工具数与 schema 措辞统一（54→56 对齐 ToolCommandRegistry
与 server.json），server.json 对齐官方 2025-12-11 schema，README 声明 Gitee
官方镜像，新增 glama.json 供目录站认领。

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

[1.1.0]: https://github.com/woodystory/cad-mcp-for-autocad/releases/tag/v1.1.0
[1.0.2]: https://github.com/woodystory/cad-mcp-for-autocad/releases/tag/v1.0.2
[1.0.1]: https://github.com/woodystory/cad-mcp-for-autocad/releases/tag/v1.0.1
[1.0.0]: https://github.com/woodystory/cad-mcp-for-autocad/releases/tag/v1.0.0
