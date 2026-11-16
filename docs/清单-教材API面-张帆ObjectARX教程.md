# 教材 API 面清单——《AutoCAD ObjectARX(VC)开发基础与实例教程》（ObjectARX 教程作者/朱文俊，2014）

> **定位**：§5/§6 工具清单的**第三来源素材**（查漏用"全集目录"）。前两个来源 = 业界参考实现 59 命令字典（工程实践样本）、业界参考实现 35 工具（MCP 实践样本）；本清单 = 教材系统性全集，用于对照两个实践切片找遗漏的核心操作面。
>
> **来源仓库**：smallCheng/objectarxDemoCode（39★，教程官方配套代码，AutoCAD 2007 + ObjectARX 2007 + VS2005，C++）。
> **代码不移植**：.NET API 是 ObjectARX 的托管封装，API 语义一一对应——取**API 面**不取代码。
> **盘点口径**：全书 `AddCommand(...)` 注册行 **99 条**（去重后 99 个命令，含 1 个课程设计案例 DSJ），分布在 13 章；另含反应器/双击/Jig 等非命令交互面与 Common 工具库。

---

## 一、13 章框架 → API 面映射

| 章 | 主题 | 实例项目 | 注册命令数 | 对 γ 的可参照面 |
|---|------|---------|-----------|----------------|
| 1 | 编程基础 | Hello1/Hello2 | 1 | （仅入门，无 API 面） |
| 2 | 基本图形对象 | 11 项目（CreateLine/Circle/Arc/Polyline/Spline/Ellipse/Hatch/Text/Dimension/Region/ModifyEnt/GetEntsOnLayer） | 13 | **核心实体族**：line/circle/arc/polyline/spline/ellipse/hatch/text/dimension/region 的创建 + 颜色修改 + 按层选实体 |
| 3 | 块和属性 | 5 项目（CreateBlockDefine/InsertBlockReference/带属性块定义/带属性块引用/块交点） | 4 | **块族**：块定义、块引用、属性块、块几何交点 |
| 4 | 符号表（层/文字样式/UCS/视图） | Layer/TextStyle/OperateUCS/Viewports/ChangeView | 16 | **符号表族**：新建/删层/层色/层导入导出、文字样式、UCS 新建/旋转/设当前、视口/缩放（3 种） |
| 5 | 用户交互 | SelectionSet/UserInteraction/BasicJig/MultipleEntJig/DoubleClick/EntInfoTip/PromptSelectEnts/Resbuf | 21 | **交互族**：选择集（点选/窗选/栏选/多边形框选/过滤 5 种）、关键字输入、Jig 拖动（基本/多实体/块）、双击编辑、信息提示条 |
| 6 | 扩展数据·扩展记录·组·字典 | XData/EntGroup/Dictionary | 9 | **数据挂载族**：XData 读写删、XRecord 读写、组（具名选择集）增删、命名字典 |
| 7 | 图形数据库与文档 | DwgDatabase/DwgDocument/ImportDwgBlkDef | 7 | **文档族**：后台读/建 DWG、跨图块定义导入、会话级命令（ACRX_CMD_SESSION）跨文档画实体 |
| 8 | 几何类典型应用 | BaseGeometryClass/DrawRectPipe/PointRelationToPolyline | 5 | **几何计算族**：曲线布尔、交点、距离、点在多段线内判断、矩形风管绘制 |
| 9 | 自定义对象与实体 | CustomObject/CustomObjectDB | 2 | （γ v1.0 不做：自定义实体需 DBX 加载链，属 β/γ 后期） |
| 10 | 三维对象 | Create3DSolid/BrepTest | 6 | （γ v1.0 不做：三维实体/布尔/BREP，属远期） |
| 11 | MFC 用户界面 | 7 项目（模态/非模态/表格/停靠栏/工具栏/预览） | 5 | （γ 不做：MFC UI 与 MCP 无界面形态冲突——薄桥是无头服务） |
| 12 | 外部文件与数据库 | AdoAccess/BinaryFile/UseExcel | 8 | （γ 不做：ADO/Excel 读写属宿主 LLM 侧能力，不进 CAD） |
| 13 | 其他类型应用（反应器等） | UseReactor/ModalDialog | 2 | **事件监听参照**：文档/编辑器反应器（γ 的写前快照/回执机制可借鉴其事件挂点） |
| — | 课程设计 | TriangleEntity（自定义三角形实体 + DBX + 应用端） | 1 | （γ 不做） |

## 二、99 命令全量清单（按章分组，γ 相关性三档标注）

**标注规则**：★ = γ v1.0 直接可用（C 只读 / B 编辑 / 批量边界内）；○ = γ 后续版本候选；✕ = γ 不做（UI/外部 IO/自定义实体/三维）。

> **★ 拍板更新（2026-11-16 17:33，用户批复）**：**○17 条全部进 v1.0**（用户原话："后续候选（17 条）都要进，这是C+B必须的"）——三档语义修正：★+○ = **v1.0 进（42 条）**，○ 仅表示"原为候选、经拍板转正"；✕57 接受不做。此后 §5/§6 工具子集从 **42 条池**中裁取，来源列四维口径不变。

### Chapter02 · 基本图形对象（13）
| 命令 | 功能 | γ 标注 | 对应 .NET API |
|------|------|--------|--------------|
| CREATELINE | 画直线 | ★ | Line |
| ADDCIRCLE | 画圆 | ★ | Circle |
| ADDARC | 画弧 | ★ | Arc |
| ADDPOLYLINE | 画多段线 | ★ | Polyline |
| ADDSPLINE | 画样条曲线 | ○ | Spline |
| ADDELLIPSE | 画椭圆 | ○ | Ellipse |
| ADDHATCH | 画填充 | ○ | Hatch |
| ADDTEXT | 画单行文字 | ★ | DBText |
| ADDDIMENSION | 画标注 | ○ | DimLinear 等 |
| ADDREGION | 画面域 | ✕ | Region（布尔场景少） |
| CHANGECOLOR / CHANGECOLOR2 | 改实体颜色（2 种选法） | ★ | Entity.ColorIndex |
| GETENTS | 按层取实体 | ★ | SelectionSet + LayerFilter |

### Chapter03 · 块和属性（4）
| 命令 | 功能 | γ 标注 |
|------|------|--------|
| ADDBLK | 创建块定义 | ★（B 用例核心） |
| INSERTBLK / INSERTBLK2 | 插入块引用（含属性块） | ★ |
| BLOCKINTERSECTWITH | 求块内实体交点 | ○ |

### Chapter04 · 符号表（16）
| 命令 | 功能 | γ 标注 |
|------|------|--------|
| NEWLAYER | 新建层 | ★ |
| DELETELAYER | 删除层 | ★ |
| LAYERCOLOR | 改层色 | ★ |
| EXPORTLAYER / IMPORTLAYER | 层状态导出/导入 | ○ |
| ADDTEXTSTYLE | 新建文字样式 | ○ |
| NEWUCS / SETCURUCS / ROTATEUCS / MOVEUCSORIGIN / ADDENTINUCS | UCS 五操作 | ✕（v1.0 只处理 WCS，UCS 属 β） |
| CREATE4VPORTS / CREATEVPORTINSPACE | 视口创建 | ✕ |
| ZOOMEXTENT / ZOOMWINDOW / ZOOMENTITY | 视图缩放（ChangeView 项目同组复注册，不另计） | ★（zoom 是"读后确认"体验件） |

### Chapter05 · 用户交互（21）
| 命令 | 功能 | γ 标注 |
|------|------|--------|
| SELECTENT / SELECTENTS | 点选/多选 | ★→改造为"程序化选择"（无 UI，LLM 传 handle 列表） |
| FILTER1–FILTER5 | 五种选择过滤器（层/颜色/类型/块名/组合） | ★（批量 B 用例的选择面） |
| SELECTINPOLY | 多边形框选 | ★（批量范围选择） |
| CREATESSET | 创建命名选择集 | ○ |
| GETPOINTKEYWORD | 关键字输入 | ✕（交互式输入与 MCP 一次一令模型冲突） |
| ADDCIRCLE1 / ADDCIRCLE2 / ADDPOLY / ADDPOLYBASIC / TEST / TEST2 | Jig 动态拖画（6 条） | ✕（Jig 是实时人机交互，LLM 无鼠标） |
| ARCBLOCKJIG | 块 Jig | ✕ |
| ENTTIPON / ENTTIPOFF / ENTINFO | 信息提示条（3 条） | ✕ |
| SELECTFILE | 文件对话框 | ✕ |

### Chapter06 · 数据挂载（9）
| 命令 | 功能 | γ 标注 |
|------|------|--------|
| ADDXDATA / VIEWXDATA / DELETEXDATA | XData 读写删 | ★（设备编号等业务数据挂载——图纸设备清单提取 C 用例的关键） |
| ADDXRECORD / VIEWXRECORD | XRecord 读写 | ★ |
| ADDNAMEDICT / VIEWNAMEDICT | 命名字典 | ○ |
| ADDGROUP / DELETEGROUP | 组增删 | ○ |

### Chapter07 · 图形数据库与文档（7）
| 命令 | 功能 | γ 标注 |
|------|------|--------|
| READDWG | 后台读 DWG | ★（不打开文档读图——批量场景） |
| CREATEDWG / CREATEDWG2 | 程序建新 DWG | ○ |
| INSERTBLKREFFROMOTHERDWG / INSERTDWGBLOCKREF | 跨图块导入 | ○ |
| NEWDOCDRAWENTS / SAVEDWGOPENDOC | 跨文档画实体（SESSION 命令） | ✕（多文档编排属 β） |

### Chapter08 · 几何计算（5）
| 命令 | 功能 | γ 标注 |
|------|------|--------|
| INTERSECTWITH | 曲线交点 | ★（管线/桥架碰撞检查的原子件） |
| LINEDISTANCE | 线距计算 | ★ |
| TESTPTINPOLY | 点在多段线内 | ★（设备落位判断） |
| CURVEBOOLEAN | 曲线布尔 | ○ |
| DRAWPIPE | 矩形风管绘制 | ✕（行业封装，非原子） |

### Chapter09–13 · γ v1.0 不做（16 条）
- **Ch09 自定义实体**（2：GETDWGSCALE/SETDWGSCALE）：DBX 依赖链，γ 后期。
- **Ch10 三维**（7：ADDBOX/ADDCYLINDER/ADDSPIRE/BOOLEAN/GETBOUNDAYCURVES/GETCYLINDERINFO/REVOLVEENT）：远期。
- **Ch11 MFC UI**（5：ARXMODAL/MFCMODAL/MODELESSDLG/SHOWGRIDDLG/SHOWTABDLG）：无头服务形态冲突，永不做。
- **Ch12 外部 IO**（8：ADDBOOK/DELETEBOOK/EDITBOOK/QUERYBOOK/EXPORTTOEXCEL/IMPORTFROMEXCEL/LOADFILE/SAVEFILE）：宿主 LLM 侧能力，不进 CAD。
- **Ch13 反应器**（ARX 反应器挂点在 UseReactor 项目，无独立命令）+ 课程设计（1：DSJ）。命令数 0+1。

### 汇总（精确计数）
| γ 标注 | 数量 | 命令明细 |
|--------|------|---------|
| **★ 直接可用** | **25** | Ch02：CREATELINE/ADDCIRCLE/ADDARC/ADDPOLYLINE/ADDTEXT/CHANGECOLOR/CHANGECOLOR2/GETENTS（8）；Ch03：ADDBLK/INSERTBLK/INSERTBLK2（3）；Ch04：NEWLAYER/DELETELAYER/LAYERCOLOR/ZOOMEXTENT/ZOOMWINDOW/ZOOMENTITY（6）；Ch05：SELECTENT/SELECTENTS/FILTER1–5/SELECTINPOLY（8，其中 FILTER5 条） |
| **○ 后续候选** | **17** | Ch02：ADDSPLINE/ADDELLIPSE/ADDHATCH/ADDDIMENSION（4）；Ch03：BLOCKINTERSECTWITH（1）；Ch04：EXPORTLAYER/IMPORTLAYER/ADDTEXTSTYLE（3）；Ch05：CREATESSET（1）；Ch06：ADDNAMEDICT/VIEWNAMEDICT/ADDGROUP/DELETEGROUP（4）；Ch07：CREATEDWG/CREATEDWG2/INSERTBLKREFFROMOTHERDWG/INSERTDWGBLOCKREF（4） |
| **✕ 不做** | **57** | Ch02：ADDREGION（1）；Ch04：UCS 五操作 + CREATE4VPORTS/CREATEVPORTINSPACE（7）；Ch05：GETPOINTKEYWORD/Jig 6 条/ARCBLOCKJIG/ENTTIPON/ENTTIPOFF/ENTINFO/SELECTFILE（12）；Ch07：NEWDOCDRAWENTS/SAVEDWGOPENDOC（2）；Ch08：DRAWPIPE（1）；Ch09：2；Ch10：7；Ch11：5；Ch12：8；课程设计 DSJ（1） |
| **合计** | **99** | 25 + 17 + 57 = 99 ✓ |

**计数口径**：CREATESSET 计 1（Ch05）；视图缩放 3 条（ChangeView 项目与 Ch04 主组复注册同一命令，不重复计）；CHANGEVIEW 非独立命令（是项目名）。

## 三、非命令交互面（教材独有、两个实践仓没有的维度）

1. **反应器**（Ch13 UseReactor）：文档反应器 + 编辑器反应器事件挂点——γ 的"写前快照/事务回执"可借鉴其事件时机（BeginDocumentClose/DocumentActivated 等）。
2. **双击编辑**（Ch05 DoubleClick）：实体双击回调——γ 不做（无鼠标交互）。
3. **Jig 拖动**（Ch05）：实时橡皮筋预览——γ 不做，但其"预览-确认两段式"思想对应 MCP 的"先 query 后 execute"纪律。
4. **Common 工具库**（11 个 Entity Util + 3 个 SymbolTable Util + 3 个 Geometry Util + 交互/IO 工具）：教材作者沉淀的原子工具分层——与 γ "薄桥 Handler 只做原子操作"的分层思想同构，可作 Handler 拆分粒度参照。

## 四、对 §5/§6 清单的三点查漏结论

1. **实践两仓覆盖稀疏、教材有完整章节、且 γ 需要的操作面**：
   - **块 + 属性族**（Ch03）：业界参考实现 只有少量块命令、业界参考实现 无属性块——图纸设备清单提取（C 用例）恰以"属性块遍历"为主入口。
   - **XData/XRecord 挂载族**（Ch06）：两仓均无——设备业务数据挂载的原子件。
   - **几何计算族**（Ch08）：两仓均无——碰撞/距离/落位判断，B 用例"批量改前校验"的原子件。
   - **后台读 DWG**（Ch07 READDWG）：不打开文档读图，批量提取场景的性能件。
2. **教材有、但 γ 形态天然排除的**：Jig/关键字输入/双击/MFC 全家（交互式 UI 面）——印证"薄桥无头服务"边界的正确性。
3. **来源列四维口径定案**（2026-11-13 用户确认）：
   **业界参考实现 59 命令 ∪ 业界参考实现 35 工具 ∪ ObjectARX 教程作者教材 99 命令（本文档）** → 三方并集 → 按 **γ 用例边界（C 只读族 + B 编辑族 + 批量）** 过滤 → 原子命令 20–30 个，每条带"来源列"标注出处。教材维度的贡献 = 查漏（块属性/XData/几何计算/后台读图四个遗漏带）+ 形态排除验证。

## 五、盘点口径附注

- 99 = `AddCommand("组","命令名","本地名",...)` 注册行去重数（同一命令多项目复用只计一次）；Ch13 反应器无独立命令，DSJ 为课程设计。
- 仓库内另有 ARX中文帮助文档.rar（ObjectARX 中文帮助，3.2MB）与 ARX开发学习步骤.xlsx，属学习资料非命令面。
- 盘点命令：`grep -rh 'AddCommand("' --include="*.cpp"` + 章目录结构；盘点日期 2026-11-13。
