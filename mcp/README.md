# Project Status MCP Server

Python / FastMCP server that lets any MCP client (Claude Desktop, Claude Code,
custom agents) query, create, and update Project Status Reports.
**Delete is intentionally not exposed.**

## Tools

| Tool | 读/写 | 说明 |
|---|---|---|
| `project_status_get_options` | 读 | 获取所有有效的项目名、周次、状态标签 |
| `project_status_list_reports` | 读 | 按项目/周次/状态/关键字分页查询报告列表 |
| `project_status_get_report` | 读 | 按编码获取单个报告的完整内容（含所有章节） |
| `project_status_create_report` | 写 | 新建报告（Draft 状态） |
| `project_status_update_report` | 写 | 全量替换报告内容（PUT 语义） |
| `project_status_change_status` | 写 | 推进审批工作流状态 |

### 状态机

```
Draft → Pending Team Member Submission
      → Pending Project Manager Review
      → Approved
任意状态 → Draft（重开）
```

## 前置条件

- Python 3.10+
- `pip install mcp httpx pydantic`
- Project Status API 运行在 `http://localhost:5000`
  （运行：`dotnet run --project src/ProjectStatus.Web`）

## 运行方式

### Claude Desktop（stdio）

在 `~/Library/Application Support/Claude/claude_desktop_config.json` 中加入：

```json
{
  "mcpServers": {
    "project_status": {
      "command": "python3",
      "args": ["/Users/louislou/AIDev/ProjectStatusZip/mcp/server.py"],
      "env": {
        "API_BASE_URL": "http://localhost:5000"
      }
    }
  }
}
```

### Claude Code（当前项目）

在项目根目录 `.claude/settings.json` 中加入（已自动生成，见下文）：

```json
{
  "mcpServers": {
    "project_status": {
      "command": "python3",
      "args": ["mcp/server.py"],
      "env": { "API_BASE_URL": "http://localhost:5000" }
    }
  }
}
```

### HTTP 模式（远程访问）

```bash
API_BASE_URL=http://localhost:5000 python3 mcp/server.py --http
# 服务监听 :8000，streamable-http transport
```

## 环境变量

| 变量 | 默认值 | 说明 |
|---|---|---|
| `API_BASE_URL` | `http://localhost:5000` | Project Status API 地址 |

## 典型对话示例

```
"列出所有 Draft 状态的报告"
→ project_status_list_reports(status="Draft")

"获取 RPT-2087 的完整内容"
→ project_status_get_report(code="RPT-2087")

"帮我新建一份 PMO 项目第16周的报告"
→ project_status_get_options()  [先获取有效值]
→ project_status_create_report(project="...", name="...", week="...")

"把 RPT-2090 的摘要改为'项目进展顺利'"
→ project_status_get_report(code="RPT-2090", response_format="json")  [先读取]
→ project_status_update_report(code="RPT-2090", report_body={...修改后的对象...})

"提交 RPT-2090 进入审批流程"
→ project_status_change_status(code="RPT-2090", status="Pending Team Member Submission")
```
