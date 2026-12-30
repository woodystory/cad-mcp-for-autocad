# -*- coding: utf-8 -*-
# G1.2：server.json 程序化导出（源=SchemaValidator 源码解析——与代码同源）
# ⚠ 已弃用（2026-12-30）：现行 server.json 为手维护（含 MCP Registry 需要的 websiteUrl 等字段）；
#   本脚本按旧 schema 全量覆盖 server.json（缺 websiteUrl）——运行会破坏 Registry 元数据，勿运行。
import re
import json

c = open('src/CadMcp.Shared/Envelope/SchemaValidator.cs', encoding='utf-8', errors='ignore').read()

# 提取全部命令名+Required 字段（与代码同源——不手抄）
pattern = r'\["(\w+)"\] = new\(\) \{ Required = new\(\) \{ ([^}]*) \}'
entries = re.findall(pattern, c)
# 简单命令（无 Required）
simple = re.findall(r'\["(\w+)"\] = new\(\) \{ \}', c)

TOOL_DESC = {
    "health": "Health check — verify bridge connectivity, active document, and queue state",
    "get_doc_info": "Get active document metadata (name, path, entity count)",
    "list_layers": "List all layers with color/frozen state",
    "list_blocks": "List block table definitions",
    "list_layouts": "List layouts (paper space tabs)",
    "list_text_styles": "List text styles",
    "query_entities": "Query entities by filters (layer/type/bounds/text) — returns handles+attributes",
    "get_entity": "Get single entity detail by handle",
    "read_xdata": "Read extended entity data (XData) by app name",
    "read_xrecord": "Read XRecord dictionary entries",
    "search_text": "Search text/mtext entities by content substring",
    "extract_device_list": "Extract device list from layout (EPLAN-style device tags)",
    "read_dwg_offline": "Read DWG file offline (no active session) — layer/entity summary",
    "measure_distance": "Measure distance between two entity centers",
    "intersect_with": "Find intersections between two entities",
    "point_in_poly": "Point-in-polygon test against a polyline",
    "highlight_entities": "Highlight entities (implied selection)",
    "zoom_extents": "Zoom to drawing extents",
    "zoom_window": "Zoom to window (two corners)",
    "zoom_to_entity": "Zoom to single entity",
    "select_by_filter": "Select entities by filter criteria",
    "create_line": "Create a Line (p1→p2)",
    "create_circle": "Create a Circle (center+radius)",
    "create_arc": "Create an Arc (center+radius+angles)",
    "create_polyline": "Create a Polyline (vertex list)",
    "create_spline": "Create a Spline (fit points, degree 3)",
    "create_ellipse": "Create an Ellipse (center+major axis+ratio)",
    "create_hatch": "Create a Hatch (predefined pattern, single closed boundary)",
    "create_text": "Create single-line text (DBText)",
    "create_dimension": "Create aligned dimension (p1→p2)",
    "create_block": "Create block definition (empty container)",
    "insert_block": "Insert block reference at position",
    "block_intersect": "Find intersections between two entities by handles",
    "set_layer_props": "Modify layer properties (color/frozen)",
    "modify_entity": "Modify entity properties (layer/color)",
    "write_xdata": "Write extended entity data (XData)",
    "add_group": "Create a group with entity handles",
    "delete_group": "Delete a named group",
    "create_dwg": "Create new empty DWG file at path",
    "create_dwg2": "Create new DWG from template",
    "set_entity_visibility": "Set entity visibility on/off",
    "batch_execute": "Batch orchestration: run ops in shared transaction; hard-fail pauses with rollback/stop/skip options",
    "resume_batch": "Resume paused batch: decision = rollback | stop | skip",
}

tools = []
for name, req_str in entries:
    tool = {"name": name, "description": TOOL_DESC.get(name, "")}
    if req_str.strip():
        reqs = re.findall(r'\["(\w+)"\]', req_str)
        tool["required_params"] = reqs
    tools.append(tool)
for name in simple:
    tools.append({"name": name, "description": TOOL_DESC.get(name, "")})

# 按 SDP 顺序整理（health 开始——与 SchemaValidator 顺序一致）
server = {
    "$schema": "https://cdn.jsdelivr.net/npm/@modelcontextprotocol/sdk@latest/schema.json",
    "name": "cad-mcp",
    "displayName": "CAD-MCP — AutoCAD via Model Context Protocol",
    "version": "1.1.0",
    "description": "Let any MCP host drive desktop AutoCAD through the standard MCP interface: query, create, modify, batch-edit with rollback, and extract device lists.",
    "transports": {
        "stdio": "Host spawns the bridge process and communicates over stdin/stdout (zero-config, zero-port).",
        "http": "Long-running process listens on 127.0.0.1:8000/mcp (multiple clients share one CAD instance)."
    },
    "license": "Apache-2.0",
    "tools": sorted(tools, key=lambda t: t["name"]),
}
with open('server.json', 'w', encoding='utf-8') as f:
    json.dump(server, f, ensure_ascii=False, indent=2)
print(f'server.json ✓ {len(tools)} tools')
