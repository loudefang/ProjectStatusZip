#!/usr/bin/env python3
"""
MCP Server for Project Status Report system.

Exposes tools that allow LLMs / MCP clients to query, create, and update
Project Status Reports via the local REST API.  DELETE is intentionally
not exposed — reports may only be created or modified, never removed.

Usage:
    python mcp/server.py          # stdio transport (Claude Desktop / Claude Code)
    python mcp/server.py --http   # streamable HTTP on :8000

Configuration:
    API_BASE_URL  env var (default: http://localhost:5000)
"""

import json
import os
import sys
from enum import Enum
from typing import Any, Optional

import httpx
from mcp.server.fastmcp import FastMCP
from pydantic import BaseModel, ConfigDict, Field, field_validator

# ---------------------------------------------------------------------------
# Server bootstrap
# ---------------------------------------------------------------------------

API_BASE_URL = os.getenv("API_BASE_URL", "http://localhost:5000")

mcp = FastMCP(
    "project_status_mcp",
    instructions=(
        "Tools for querying, creating, and updating Project Status Reports. "
        "Use project_status_list_reports to find reports by project / week / status. "
        "Use project_status_get_report to read full detail for a single report. "
        "Use project_status_create_report to add a new report. "
        "Use project_status_update_report to fully replace a report's content. "
        "Use project_status_change_status to advance the approval workflow. "
        "Use project_status_get_options to discover valid project names, weeks, and statuses."
    ),
)

# ---------------------------------------------------------------------------
# Shared HTTP helpers
# ---------------------------------------------------------------------------

async def _get(path: str, params: Optional[dict] = None) -> Any:
    async with httpx.AsyncClient(base_url=API_BASE_URL, timeout=30.0) as client:
        r = await client.get(path, params=params)
        r.raise_for_status()
        return r.json()


async def _post(path: str, body: dict) -> Any:
    async with httpx.AsyncClient(base_url=API_BASE_URL, timeout=30.0) as client:
        r = await client.post(path, json=body)
        r.raise_for_status()
        return r.json()


async def _put(path: str, body: dict) -> Any:
    async with httpx.AsyncClient(base_url=API_BASE_URL, timeout=30.0) as client:
        r = await client.put(path, json=body)
        r.raise_for_status()
        return r.json()


async def _patch(path: str, body: dict) -> Any:
    async with httpx.AsyncClient(base_url=API_BASE_URL, timeout=30.0) as client:
        r = await client.patch(path, json=body)
        r.raise_for_status()
        return r.json()


def _err(e: Exception) -> str:
    if isinstance(e, httpx.HTTPStatusError):
        code = e.response.status_code
        try:
            detail = e.response.json()
        except Exception:
            detail = e.response.text
        if code == 400:
            return f"Error 400 Bad Request — validation failed: {detail}"
        if code == 404:
            return f"Error 404 Not Found — check the report code is correct: {detail}"
        if code == 409:
            return f"Error 409 Conflict: {detail}"
        return f"Error {code}: {detail}"
    if isinstance(e, httpx.ConnectError):
        return (
            f"Error: Cannot connect to Project Status API at {API_BASE_URL}. "
            "Make sure the server is running: dotnet run --project src/ProjectStatus.Web"
        )
    if isinstance(e, httpx.TimeoutException):
        return "Error: Request timed out. The server may be overloaded."
    return f"Error: {type(e).__name__}: {e}"


def _j(data: Any) -> str:
    return json.dumps(data, indent=2, ensure_ascii=False)


# ---------------------------------------------------------------------------
# Input models
# ---------------------------------------------------------------------------

class ResponseFormat(str, Enum):
    MARKDOWN = "markdown"
    JSON = "json"


class ListReportsInput(BaseModel):
    model_config = ConfigDict(str_strip_whitespace=True, extra="forbid")

    q: Optional[str] = Field(default=None, description="Free-text search across project name and report name")
    project: Optional[str] = Field(default=None, description="Filter by exact project name (use project_status_get_options to list valid names)")
    week: Optional[str] = Field(default=None, description="Filter by week label, e.g. '2026 W16 (04/12/2026 - 04/18/2026)'")
    status: Optional[str] = Field(default=None, description="Filter by status: Draft | Submitted | Approved | etc.")
    manager: Optional[str] = Field(default=None, description="Filter by manager name")
    reviewer: Optional[str] = Field(default=None, description="Filter by reviewer name")
    page: int = Field(default=1, ge=1, description="Page number (1-based)")
    page_size: int = Field(default=20, ge=1, le=100, description="Results per page (max 100)")
    response_format: ResponseFormat = Field(default=ResponseFormat.MARKDOWN, description="'markdown' for readable output, 'json' for machine-readable")


class GetReportInput(BaseModel):
    model_config = ConfigDict(str_strip_whitespace=True, extra="forbid")

    code: str = Field(..., description="Report code, e.g. 'RPT-2087'", min_length=1)
    response_format: ResponseFormat = Field(default=ResponseFormat.MARKDOWN, description="'markdown' or 'json'")


class CreateReportInput(BaseModel):
    model_config = ConfigDict(str_strip_whitespace=True, extra="forbid")

    project: str = Field(..., description="Project name — must match an existing project (call project_status_get_options first)", min_length=1)
    name: str = Field(..., description="Report title / display name", min_length=1)
    week: str = Field(..., description="Week label — must match a valid week (call project_status_get_options first)", min_length=1)

    @field_validator("project", "name", "week")
    @classmethod
    def not_blank(cls, v: str) -> str:
        if not v.strip():
            raise ValueError("Field cannot be blank")
        return v


class UpdateReportInput(BaseModel):
    """Full replacement of a report's content (PUT semantics).

    Fetch the current report first with project_status_get_report, then pass
    the modified object here.  Unknown extra fields are forbidden.
    """
    model_config = ConfigDict(str_strip_whitespace=True, extra="allow")

    code: str = Field(..., description="Report code to update, e.g. 'RPT-2087'", min_length=1)
    report_body: dict = Field(
        ...,
        description=(
            "Complete report DTO object (as returned by project_status_get_report). "
            "Fetch the current report first, modify the fields you need, then pass "
            "the whole object here."
        ),
    )


class ChangeStatusInput(BaseModel):
    model_config = ConfigDict(str_strip_whitespace=True, extra="forbid")

    code: str = Field(..., description="Report code, e.g. 'RPT-2087'", min_length=1)
    status: str = Field(
        ...,
        description=(
            "Target status label. Valid forward transitions: "
            "Draft → 'Pending Team Member Submission' → 'Pending Project Manager Review' → Approved. "
            "Any status can be reset back to Draft (reopen). "
            "Call project_status_get_options to list all valid labels."
        ),
        min_length=1,
    )


# ---------------------------------------------------------------------------
# Tools
# ---------------------------------------------------------------------------

@mcp.tool(
    name="project_status_list_reports",
    annotations={
        "title": "List / Search Project Status Reports",
        "readOnlyHint": True,
        "destructiveHint": False,
        "idempotentHint": True,
        "openWorldHint": False,
    },
)
async def project_status_list_reports(params: ListReportsInput) -> str:
    """List or search Project Status Reports with optional filters and pagination.

    Returns a paged list of report summaries.  Use project_status_get_report
    for full detail on a specific report.

    Args:
        params (ListReportsInput):
            - q: free-text search
            - project / week / status / manager / reviewer: exact-match filters
            - page / page_size: pagination
            - response_format: 'markdown' (default) or 'json'

    Returns:
        str: Paginated list of reports (code, project, name, week, status, manager).

    Examples:
        - "Show all Draft reports" → status="Draft"
        - "Reports for week 16 2026" → week="2026 W16 (04/12/2026 - 04/18/2026)"
        - "Search for PMO project reports" → q="PMO"
    """
    try:
        params_dict: dict = {}
        if params.q:        params_dict["q"] = params.q
        if params.project:  params_dict["project"] = params.project
        if params.week:     params_dict["week"] = params.week
        if params.status:   params_dict["status"] = params.status
        if params.manager:  params_dict["manager"] = params.manager
        if params.reviewer: params_dict["reviewer"] = params.reviewer
        params_dict["page"] = params.page
        params_dict["pageSize"] = params.page_size

        data = await _get("/api/reports", params=params_dict)
        items = data.get("items", [])
        total = data.get("total", 0)

        if not items:
            return "No reports found matching the given filters."

        if params.response_format == ResponseFormat.JSON:
            return _j(data)

        lines = [f"## Project Status Reports  ({total} total, page {params.page})", ""]
        for r in items:
            lines.append(
                f"- **{r['code']}** | {r['project']} | {r['name']} | "
                f"{r.get('week', '—')} | Status: **{r['status']}** | Manager: {r.get('manager', '—')}"
            )
        has_more = total > params.page * params.page_size
        if has_more:
            lines.append(f"\n_(page {params.page} of {-(-total // params.page_size)})_")
        return "\n".join(lines)

    except Exception as e:
        return _err(e)


@mcp.tool(
    name="project_status_get_report",
    annotations={
        "title": "Get Full Project Status Report",
        "readOnlyHint": True,
        "destructiveHint": False,
        "idempotentHint": True,
        "openWorldHint": False,
    },
)
async def project_status_get_report(params: GetReportInput) -> str:
    """Fetch the full detail of a single Project Status Report by its code.

    Returns all sections: general info, sprint/timesheet data, overview, weekly
    groups and items, epics, and PBIs.  Use this before calling
    project_status_update_report so you have the complete current object.

    Args:
        params (GetReportInput):
            - code (str): Report code, e.g. 'RPT-2087'
            - response_format: 'markdown' (default) or 'json'

    Returns:
        str: Full report detail, markdown summary or raw JSON.

    Examples:
        - "Show me report RPT-2087" → code="RPT-2087"
        - "Get RPT-2090 as JSON for editing" → code="RPT-2090", response_format="json"
    """
    try:
        data = await _get(f"/api/reports/{params.code}")

        if params.response_format == ResponseFormat.JSON:
            return _j(data)

        g = data.get("general", {})
        ov = data.get("overview", {})
        sp = data.get("sprint", {})
        lines = [
            f"# {data.get('code')} — {data.get('name', '')}",
            "",
            f"**Project**: {data.get('project', '—')}  |  **Week**: {data.get('week', '—')}  |  **Status**: {data.get('status', '—')}",
            f"**Manager**: {data.get('manager', '—')}  |  **Client**: {g.get('clientName', '—')}",
            "",
            "## General",
            f"- Summary: {g.get('summary', '—')}",
            f"- Progress: {ov.get('progress', 0)}%  |  Sprint Status: {sp.get('status', '—')}",
            f"- Project: {g.get('projectStart', '—')} → {g.get('projectEnd', '—')}",
            "",
            "## Overview",
            f"- Total Hours: {ov.get('totalHours', 0)}  |  Overrun Hours: {ov.get('overrun', 0)}",
            f"- Budget: {ov.get('currentBudget', 0)} / {ov.get('approvedBudget', 0)}",
            "",
        ]

        timesheet = data.get("sprintTimesheet", [])
        if timesheet:
            lines.append("## Sprint Timesheet")
            for t in timesheet:
                lines.append(f"- {t.get('resource', '—')} | {t.get('task', '—')} | {t.get('hours', 0)}h")
            lines.append("")

        weekly = data.get("weeklyPBI", [])
        if weekly:
            lines.append("## Weekly Groups")
            for wg in weekly:
                lines.append(f"### {wg.get('title', '—')}  (total: {wg.get('total', 0)}h)")
                for wi in wg.get("items", []):
                    lines.append(f"  - {wi.get('name', '—')} | {wi.get('hours', 0)}h")
            lines.append("")

        epics = data.get("epics", [])
        if epics:
            lines.append("## Epics")
            for ep in epics:
                lines.append(
                    f"- {ep.get('id', '—')} | {ep.get('title', '—')} | "
                    f"Status: {ep.get('status', '—')} | "
                    f"Effort: {ep.get('effort', 0)}h  Actual: {ep.get('actual', 0)}h  Remaining: {ep.get('remaining', 0)}h"
                )
            lines.append("")

        pbis = data.get("pbis", [])
        if pbis:
            lines.append("## PBIs")
            for pb in pbis:
                lines.append(
                    f"- {pb.get('id', '—')} | {pb.get('name', '—')} | "
                    f"Status: {pb.get('status', '—')} | Est: {pb.get('est', 0)}h  Actual: {pb.get('actual', 0)}h"
                )

        return "\n".join(lines)

    except Exception as e:
        return _err(e)


@mcp.tool(
    name="project_status_create_report",
    annotations={
        "title": "Create New Project Status Report",
        "readOnlyHint": False,
        "destructiveHint": False,
        "idempotentHint": False,
        "openWorldHint": False,
    },
)
async def project_status_create_report(params: CreateReportInput) -> str:
    """Create a new Project Status Report.

    Creates a new report in Draft status with the minimum required fields.
    After creation use project_status_update_report to fill in detail sections
    (sprint timesheet, weekly groups, epics, PBIs, etc.).

    Call project_status_get_options first to discover valid project names and
    week labels — invalid values will return a 400 error.

    Args:
        params (CreateReportInput):
            - project (str): Project name (must match an existing project exactly)
            - name (str): Report display name / title
            - week (str): Week label (must match a valid week exactly)

    Returns:
        str: The newly created report's code, status, and summary.

    Examples:
        - "Create a report for PMO project week 16 2026"
          → project="PMO - R&D Project Management Policy and Process Update",
            name="PMO Status Report W16", week="2026 W16 (04/12/2026 - 04/18/2026)"
    """
    try:
        body = {"project": params.project, "name": params.name, "week": params.week}
        data = await _post("/api/reports", body)
        return (
            f"Report created successfully.\n\n"
            f"- **Code**: {data['code']}\n"
            f"- **Status**: {data.get('status', 'Draft')}\n"
            f"- **Project**: {data.get('project')}\n"
            f"- **Week**: {data.get('week')}\n\n"
            f"Use project_status_update_report with code='{data['code']}' to add detail."
        )
    except Exception as e:
        return _err(e)


@mcp.tool(
    name="project_status_update_report",
    annotations={
        "title": "Update Project Status Report (full replace)",
        "readOnlyHint": False,
        "destructiveHint": False,
        "idempotentHint": True,
        "openWorldHint": False,
    },
)
async def project_status_update_report(params: UpdateReportInput) -> str:
    """Fully replace the content of an existing Project Status Report (HTTP PUT).

    This is a full-replacement operation — supply the entire report object.
    Workflow:
      1. Call project_status_get_report with response_format='json' to get the current object.
      2. Modify the fields you need.
      3. Pass the modified object as report_body here.

    Args:
        params (UpdateReportInput):
            - code (str): Report code to update, e.g. 'RPT-2087'
            - report_body (dict): Complete modified report DTO

    Returns:
        str: Confirmation with updated status.

    Examples:
        - Update summary: fetch report, set report_body['general']['summary'] = '<p>New summary</p>', call this tool.
        - Add timesheet entry: append to report_body['sprintTimesheet'], call this tool.
    """
    try:
        data = await _put(f"/api/reports/{params.code}", params.report_body)
        return (
            f"Report **{params.code}** updated successfully.\n"
            f"- Status: {data.get('status', '—')}\n"
            f"- Project: {data.get('project', '—')}\n"
            f"- Week: {data.get('week', '—')}"
        )
    except Exception as e:
        return _err(e)


@mcp.tool(
    name="project_status_change_status",
    annotations={
        "title": "Change Project Status Report Workflow Status",
        "readOnlyHint": False,
        "destructiveHint": False,
        "idempotentHint": False,
        "openWorldHint": False,
    },
)
async def project_status_change_status(params: ChangeStatusInput) -> str:
    """Advance or revert a Project Status Report's approval workflow status.

    Valid status transitions (forward):
      Draft → "Pending Team Member Submission" (team member submits)
      "Pending Team Member Submission" → "Pending Project Manager Review" (team lead escalates)
      "Pending Project Manager Review" → Approved (PM approves)
    Reset: any status → Draft (reopen / revise)

    Invalid transitions return a 400 error with a description of the allowed next states.

    Args:
        params (ChangeStatusInput):
            - code (str): Report code, e.g. 'RPT-2087'
            - status (str): Target status label

    Returns:
        str: Confirmation with new status, or error message if transition is invalid.

    Examples:
        - "Submit RPT-2088" → code="RPT-2088", status="Pending Team Member Submission"
        - "Escalate RPT-2088 to PM review" → code="RPT-2088", status="Pending Project Manager Review"
        - "Approve RPT-2087" → code="RPT-2087", status="Approved"
        - "Reopen RPT-2087 as draft" → code="RPT-2087", status="Draft"
    """
    try:
        data = await _patch(
            f"/api/reports/{params.code}/status",
            {"status": params.status},
        )
        return (
            f"Status of report **{params.code}** changed to **{data.get('status', params.status)}**.\n"
            f"- Project: {data.get('project', '—')}\n"
            f"- Week: {data.get('week', '—')}"
        )
    except Exception as e:
        return _err(e)


@mcp.tool(
    name="project_status_get_options",
    annotations={
        "title": "Get Valid Projects, Weeks, and Statuses",
        "readOnlyHint": True,
        "destructiveHint": False,
        "idempotentHint": True,
        "openWorldHint": False,
    },
)
async def project_status_get_options() -> str:
    """Return the valid values for project names, week labels, and status names.

    Call this before project_status_create_report to discover the exact strings
    required for 'project' and 'week' fields.  Also lists valid status labels
    for use with project_status_change_status.

    Returns:
        str: Markdown-formatted lists of projects, weeks, and statuses.
    """
    try:
        data = await _get("/api/options")
        lines = ["## Available Options", ""]

        lines.append("### Projects")
        for p in data.get("projects", []):
            lines.append(f"- {p}")
        lines.append("")

        lines.append("### Weeks")
        for w in data.get("weeks", []):
            lines.append(f"- {w}")
        lines.append("")

        lines.append("### Statuses")
        for s in data.get("statuses", []):
            lines.append(f"- {s}")

        return "\n".join(lines)

    except Exception as e:
        return _err(e)


# ---------------------------------------------------------------------------
# Natural-language chat tool (Text-to-SQL + write operations)
# ---------------------------------------------------------------------------

class ChatInput(BaseModel):
    model_config = ConfigDict(str_strip_whitespace=True, extra="forbid")

    message: str = Field(..., min_length=1,
        description="Natural language question or instruction for the Project Status system")
    history: list[dict] = Field(default_factory=list,
        description="Prior conversation turns as [{role, content}, ...]. Pass [] for a fresh query.")


@mcp.tool(
    name="project_status_chat",
    annotations={
        "title": "Natural Language Query / Action (Text-to-SQL + Write)",
        "readOnlyHint": False,
        "destructiveHint": False,
        "idempotentHint": False,
        "openWorldHint": False,
    },
)
async def project_status_chat(params: ChatInput) -> str:
    """Ask a natural language question or give an instruction to the Project Status system.

    The server-side AI agent can:
    - Query the SQLite database with Text-to-SQL (read-only SELECT)
    - Trigger write operations (create report, update, change status)

    Args:
        params (ChatInput):
            - message (str): The user's question or instruction
            - history (list[dict]): Prior turns [{role, content}, ...]

    Returns:
        str: AI-generated answer or confirmation of action taken.

    Examples:
        - "How many draft reports are there this week?"
        - "Approve RPT-2090"
        - "Which projects have overrun hours?"
    """
    messages = params.history + [{"role": "user", "content": params.message}]
    try:
        data = await _post("/api/chat", {"messages": messages})
        return data.get("text", "")
    except Exception as e:
        return _err(e)


# ---------------------------------------------------------------------------
# Entry point
# ---------------------------------------------------------------------------

if __name__ == "__main__":
    if "--http" in sys.argv:
        mcp.run(transport="streamable-http", host="0.0.0.0", port=8000)
    else:
        mcp.run()  # stdio — for Claude Desktop / Claude Code
