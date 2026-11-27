# cad-mcp — AI 协作规范（AGENTS.md）

> AI 编码开工前必读。本文件是入口索引，细节在指向的文档里。

## 开工前必读

1. **读 `docs/lessons.md`**——CAD API 铁律与联调纪律（M1 真机实证 15 条）。
   违反铁律的症状是"真机静默失败"，模拟测试全绿也救不了。
2. **设计基线**：`docs/20261112-SDP.md`（§4 架构 / §7.1 功能点 / §7.3 测试框架 / §9.3 登记册）。
   改设计走 SDP 修订记录；实战教训进 `docs/lessons.md` 不进 SDP。
3. **登记册**：`docs/20261112-SDP.md` §9.3——所有开放问题/待办的单一事实源，动工前查一遍。

## 红线（SDP §8.1 原文，违反即停）

1. 禁止 run_lisp / 任何脚本注入面
2. 禁止 send_code（v1.0 关闭）
3. Drawing data stays local: drawings are processed only on the local machine
4. vendor-ref 只读参照（结构/语义），不复制代码

## 架构速览（§4.2）

宿主智能（LLM）→ MCP server（CadMcp.Server）→ NamedPipe NDJSON → 薄桥（CadMcp.Bridge，装进 CAD）→ CAD API。
薄桥五层：Transport / Discovery / Lifecycle / Dispatch / Execution。
命令流：帧→token→四闸→九步→锁内复验→事务→Handler→回执。

## 验证命令

```bash
dotnet test                    # 全量 78 测试（模拟环境）
dotnet build shells/acad25     # 壳构建（引用本机 AutoCAD 2025 dll）
dotnet publish shells/acad25 -c Release -o shells/acad25/bundle/Contents   # 发布
```

## 部署 checklist（lessons.md 规则 9）

publish → 验部署 DLL → 重启 CAD（进程存活 N 秒）→ 验发现文件 pid 匹配 → 才算部署完成。

## 经验沉淀机制

真机问题修复后**当次会话内**追加 `docs/lessons.md`（按"可执行规则"格式，不写叙事）；
每阶段验收复审一次（升级为铁律/标记过时）。
