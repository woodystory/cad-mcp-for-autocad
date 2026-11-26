# TRADEMARK-NOTES 维护规约（#46 配套）

> **目的**：定一份规则，让 `TRADEMARK-NOTES.md` 始终留在 `cad-mcp-for-autocad/` 发布包里，且每次发版自动保持最新——不再出现"整理包时把它当自用文件移出去"的情况（2026-11-25 发生过一次）。

## 一、定位定性

`TRADEMARK-NOTES.md` **不是过程文档，是随包交付物**。

| 误区（已纠正） | 正确定位 |
|---|---|
| 自用备忘，放包外 | **合规承诺证明**——向用户/审核方/第三方声明"我们做过商标与分发合规调研，结论如下" |
| 只有我们自己看 | GitHub 公开后是第三方评估"这个项目能不能用、有没有侵权风险"的直接输入 |
| 发布时可以移出 | 移出 = 用户拿到包后无法验证合规声明 → 与 SKILL.md 尾部声明脱钩 |

## 二、固定位置（唯一存放点）

```
cad-mcp-for-autocad/
├── connector-meta.json
├── mcp.json
├── icon.png
├── TRADEMARK-NOTES.md        ← 固定在这里（包根）
├── server/
└── skills/
```

**禁止**移到包外目录（`docs/`、`submission-notes/` 等）；文档类工作产物放 `docs/`，但 `TRADEMARK-NOTES.md` 的**包内这份是唯一真源**。

## 三、同步机制（三层防丢失）

### 1. 每次打包脚本强制检查

`pack.ps1`（或任何打 zip 的脚本）在打包前加一行断言——文件不存在则**中止打包**：

```powershell
if (-not (Test-Path "$pkgRoot\TRADEMARK-NOTES.md")) {
    throw "TRADEMARK-NOTES.md missing from package root - aborting"
}
```

### 2. 内容更新触发点（何时改它）

| 事件 | 必须更新的部分 |
|---|---|
| 改连接器 name/description | 「命名规则」节的引用短语对照 |
| 换 icon | 「结论」节的原创性声明（重新声明无 Autodesk 素材） |
| 新增分发渠道（GitHub/目录站/商店） | 「第二维度」的行为对照表加一行 |
| Autodesk 条款更新（每年检一次） | 对应依据链条目 + 日期 |

### 3. GitHub 场景的内容补强（#46 待办，发布前做）

现有内容是"提交审核"视角，开源分发要补：

- [ ] 顶部加一段 **LICENSE 衔接**：本项目代码 Apache-2.0；`TRADEMARK-NOTES.md` 声明的是商标边界，两者不冲突（Apache-2.0 §6 明确不授予商标权）
- [ ] `NOTICE` 惯例：说明第三方使用本项目时**不得**将 "CAD-MCP" 用作自家产品名、不得暗示 Autodesk 背书
- [ ] 「市场同类做法」节补开源同类项目先例（增强"这是行业惯例"的论证）

## 四、版本纪律

- `TRADEMARK-NOTES.md` 无版本号（它是声明性文档，不是代码）——以**文首"调研结论日期"**为准，内容更新时更新该日期
- git 追踪即可，不需要在 connector-meta 的 version 里体现

## 五、一句话记忆

> **改包名、换图标、加渠道 → 必看 TRADEMARK-NOTES.md；打包脚本见不到它 → 拒绝打包。**
