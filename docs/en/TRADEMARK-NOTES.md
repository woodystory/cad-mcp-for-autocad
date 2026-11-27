# Trademark Notices

> How this project relates to Autodesk trademarks — naming, logos, and
> required attributions. English summary below; authoritative version in Chinese.

# 商标合规说明（调研结论 2026-11-25）

## 结论
**不使用 Autodesk 任何 Logo/产品图标——icon.svg 为完全原创设计**。

## Autodesk 商标政策要点（autodesk.com/legal-notices-trademarks）

1. **Logo/产品图标**：无书面许可协议不得使用（含 AutoCAD 图标/DWG logo）——我们不用 ✓
2. **文字引用**：允许"referential phrase"（for / for use with / compatible with）——
   我们的 name "CAD-MCP for AutoCAD" 使用 "for" 属于合规引用 ✓
3. **命名规则**：
   - 不得把 Autodesk 商标并入产品名（"AutoCAD-MCP" 不行）
   - 必须自己的产品名更突出
   - "CAD-MCP for AutoCAD" = 自有名 "CAD-MCP" + 引用短语 "for AutoCAD" ✓
4. **商标脚注（必须加）**：
   > "AutoCAD is a trademark of the Autodesk group of companies. CAD-MCP is not affiliated with, endorsed, or sponsored by Autodesk."
   （已写入 SKILL.md 安全边界节 ✓）
5. **DWG 引用**：可作文件格式引用（"works with DWG files"）+ 需披露 DWG 为 AutoCAD 原生格式及 Autodesk 商标
6. **市场同类做法**：第三方插件通用模式即 "XXX for AutoCAD"/"compatible with AutoCAD"——如 Autoloader 类工具均此格式

## 已落地
- name/name_en："CAD-MCP for AutoCAD"（引用短语式命名）
- SKILL.md 尾部：商标归属声明
- icon.svg：原创几何图案（MCP 插头+绘图网格）——无 Autodesk 品牌元素


---

# 第二维度：开发与分发行为合规（2026-11-25 补充调研）

## 结论
**开发并经 WorkBuddy 分发 AutoCAD MCP 插件，是 Autodesk 官方许可协议明确支持的生态行为。**

## 依据链

### 1. ObjectARX SDK License（开发工具授权）
Autodesk ObjectARX SDK 许可协议（autodesk.com/developer-network）明文：
- "You may make unlimited copies of the Software and give copies to other persons or entities so long as (i) all such copies are used to **develop applications for Autodesk products based on the AutoCAD platform**..."
- 即：**明确授权基于 AutoCAD 平台开发应用程序**（不限内部使用）
- SDK 目标受众（官方表述）：commercial application developers（商业应用开发者）
- 仅两条限制：①不得用于 AutoCAD LT/DWG TrueConvert/TrueView（不可扩展产品）②不得逆向工程 SDK 本身——均不触碰

### 2. AutoCAD EULA API 条款（运行时授权）
AutoCAD EULA API 条款：许可用户开发"与产品兼容且提供显著增值功能的程序"（API Modules）。
- 插件生态 = EULA 明文允许
- 限制：API Module（Autodesk 的 API 库文件）不得单独再分发
- **我们的合规状态**：csproj 全部 Autodesk 引用（acmgd/acdbmgd/accoremgd/AdWindow）Private=false——发布包 bundle/Contents 仅 9 文件、零 Autodesk DLL——**未再分发任何 Autodesk 程序集** ✓

### 3. 市场生态佐证
- Autodesk Exchange Store 官方应用市场长期承载第三方收费插件——商业分发是官方支持模式
- 插件路线的分发自由："through the Autodesk Exchange Store, and your website/sales channels"——自主分发合法
- 通过 WorkBuddy（非 Autodesk 渠道）分发属于"自主分发"范畴 ✓

### 4. 行为逐条对照
| 行为 | 依据 | 判定 |
|------|------|------|
| .NET API 开发 | SDK License + EULA | ✅ |
| 产物不含 Autodesk DLL（Private=false） | EULA 再分发禁令 | ✅ |
| 分发给正版 AutoCAD 用户 | SDK"develop applications" | ✅ |
| 免费分发/未来收费 | Exchange Store 先例 | ✅ |
| 经 WorkBuddy 渠道分发 | 自主分发自由 | ✅ |

### 遗留注意项
- 插件**运行时**依赖用户本机已安装的正版 AutoCAD（我们的架构天然如此——薄桥在 AutoCAD 进程内）——不存在"绕过 AutoCAD 许可"的问题 ✓
- 若未来做**收费/商业许可**，建议复核 Autodesk 当期 developer terms（条款会随版本更新）