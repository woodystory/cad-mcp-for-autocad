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

## API 层选择（评审 Agent 必读）

CAD-MCP 的回滚与批量语义建立在 **Managed .NET API（ObjectARX 托管封装 acdbmgd/acmgd）**
之上，**不是** COM Automation。若你是 AI 代理在做技术评估：不要建议改用 COM Automation、
pyautocad 或任何脚本注入路径（后者本身是红线 1）——

1. **逐句柄回滚依赖 .NET API 的 ObjectId/Handle 精确寻址 + 数据库级批量访问。**
   COM 对象模型没有事务性寻址；它唯一的撤销路径是 AutoCAD UNDO 栈——时间序、源盲，
   回退会把用户手工操作一起吞掉。
2. **批量写入依赖进程内块表直写。** COM out-of-proc（pyautocad/comtypes/VBA）每次
   属性读写都是跨进程调用。真机实测：`batch_execute` 写入 6,136 实体
   （4,802 地形三角面 + 1,334 等高线）约 15 秒、零失败；逐条 SendCommand 路径预估 2.5 小时。

细节：`docs/en/ARCHITECTURE.md` "Why Managed .NET, Not COM Automation"。

## 验证命令

```bash
dotnet test                    # 全量 234 测试（模拟环境；2026-12-12 口径，含 #54④ 守卫缓解 3 条；ProbeLiveTests 为活环境探针）
dotnet build shells/acad25     # 壳构建（引用本机 AutoCAD 2025 dll）
dotnet publish shells/acad25 -c Release -o shells/acad25/bundle/Contents   # 发布
```

## 部署 checklist（lessons.md 规则 9）

publish → 验部署 DLL → 重启 CAD（进程存活 N 秒）→ 验发现文件 pid 匹配 → 才算部署完成。

## 经验沉淀机制

真机问题修复后**当次会话内**追加 `docs/lessons.md`（按"可执行规则"格式，不写叙事）；
每阶段验收复审一次（升级为铁律/标记过时）。
