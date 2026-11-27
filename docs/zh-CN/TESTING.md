# 测试说明（TESTING）

> CAD-MCP 附带 **187 个 xUnit 自动化测试**，覆盖完整流水线：envelope 契约、
> 四道分发闸门、批量编排与回滚、超时语义、端到端流程（对模拟薄桥）。
> 英文版：[en/TESTING.md](en/TESTING.md)

## 跑测试套件

```bash
git clone https://github.com/<you>/cad-mcp-for-autocad.git
cd cad-mcp-for-autocad
dotnet test tests/CadMcp.Tests
```

全套测试**无需安装 AutoCAD**——流水线行为对模拟薄桥验证。需要真实 AutoCAD
宿主的测试已标注，宿主缺失时自动跳过。

## 测试工程

| 工程 | 覆盖内容 |
|---|---|
| `tests/CadMcp.Tests` | 契约（Envelope/Schema）、分发闸门、批量执行器与回滚、超时、端到端流水线（模拟薄桥） |
| `tests/D4Harness` | 真机验收 harness——驱动**运行中的 AutoCAD** 跑验收命令序列（需本地 AutoCAD + 自备 .dwg，见 [fixtures 说明](tests/fixtures/README.md)） |
| `tests/DemoRunner` | 最小 stdio 示例：经命名管道发送一帧批量请求并写出回执（可作集成示例） |
| `tests/MemoryProbe` | 帧层内存剖析（单进程 GC 采样） |

## 测试图纸（fixtures）

测试图纸**不随仓库分发**（见 [tests/fixtures/README.md](tests/fixtures/README.md)）。
引用 fixture 文件的单元测试在文件缺失时自动跳过。真机 harness 需自行准备
一张小 .dwg（空白图+几条线即可）。

## 套件不覆盖的内容

- 真实 AutoCAD 渲染行为（fixtures 是数据层；视觉验证在发布验收的
  干净环境测试中进行）
- Autodesk SDK 二进制仅运行时引用；套件永不分发它们
