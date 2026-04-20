using ProjectStatus.Data.Entities;

namespace ProjectStatus.Data.Seed;

public static class SeedData
{
    public static void EnsureSeeded(AppDbContext db)
    {
        if (db.Reports.Any()) return;

        // Base timestamp = 2026-04-19 08:00 local; each later row is one minute earlier
        // so CreatedAt DESC in the list matches the prototype's ordering.
        var baseTime = new DateTime(2026, 4, 19, 8, 0, 0, DateTimeKind.Local).ToUniversalTime();

        var rows = new[]
        {
            ("RPT-2087","PMO - R&D Project Management Policy and Process Update","PMO - R&D PMO Process Update - 2026 W16","Louis Lou",            ReportStatus.PendingTeamMember),
            ("RPT-2086","Skill Inventory — Quarterly Refresh",                   "Skill Inventory Refresh - 2026 W16",           "Michelle Abernethy",ReportStatus.PendingPmReview),
            ("RPT-2085","Network Change Plan - North Region",                    "NCP North - Weekly Status W16",                "Aaron Methratta",  ReportStatus.Approved),
            ("RPT-2084","Timesheet Review Workflow Enhancement",                 "Timesheet Review Enhancement - W16",           "Qieng Liu",        ReportStatus.Draft),
            ("RPT-2083","Performance Evaluation App — S5",                       "Perf Evaluation S5 - W16",                     "Antonio Mendoza",  ReportStatus.PendingTeamMember),
            ("RPT-2082","Implementation Dashboard Rollout",                      "Implementation Rollout - W16",                 "Kevin Romero",     ReportStatus.PendingPmReview),
            ("RPT-2081","Budget Approval Workflow",                              "Budget Approval - W16",                        "Jared Quintana",   ReportStatus.Approved),
            ("RPT-2080","Resource Capacity Planning Tool",                       "Capacity Tool - W16",                          "Reynaldo Rodriguez",ReportStatus.Draft),
            ("RPT-2079","Change Request Workflow — Stage 2",                     "Change Request Workflow - W16",                "Hanna Chen",       ReportStatus.PendingTeamMember),
            ("RPT-2078","Utilities Module - S3 Hardening",                       "Utilities S3 Hardening - W16",                 "Derek Sheih",      ReportStatus.PendingPmReview),
            ("RPT-2077","Data Integration (Claude / Outlook / Teams)",           "Data Integration - W16",                       "Jason Liu",        ReportStatus.Approved),
            ("RPT-2076","Azure Timesheet Sync Issue Resolution",                 "Azure Sync Fix - W16",                         "Brandon Sheih",    ReportStatus.Draft),
        };

        const string week = "2026 16 (2026-04-12 - 2026-04-18)";

        for (int i = 0; i < rows.Length; i++)
        {
            var (code, project, name, manager, status) = rows[i];
            db.Reports.Add(new Report
            {
                Code = code, Project = project, Name = name, Week = week,
                Manager = manager, Status = status,
                CreatedAt = baseTime.AddMinutes(-i),
                UpdatedAt = baseTime.AddMinutes(-i),
                ProjectName = project,
                ProjectManager = manager,
                ReportYear = "2026", ReportWeek = "16",
                WeekStart = "2026-04-12", WeekEnd = "2026-04-18",
                ClientName = "Internal — PMO",
            });
        }

        // Attach full DEFAULT_REPORT_DATA payload to the first (newest) row so
        // opening it in the editor shows a realistic populated state.
        var first = db.Reports.Local.First(r => r.Code == "RPT-2087");
        first.ProjectName   = "2025_P_TM_004 - 2026";
        first.ProjectManager = "Louis Lou";
        first.ProjectStart  = "01/01/2026";
        first.ProjectEnd    = "12/31/2026";
        first.Summary       = "<p>Sprint 5 closed on schedule with <strong>Change Request workflow</strong> in stage & go-live testing. Team addressed the Azure timesheet sync regression (resolved Wed).</p><p>Focus next week: start Sprint 6 — finalize budget approval integration and complete data integration QA across Outlook / Teams.</p>";
        first.OverviewStatus = "Active";
        first.ApprovedBudget = 640.00;
        first.CurrentBudget  = 312.75;
        first.OverrunHours   = 0;
        first.ProgressPercent = 48;
        first.SprintStatus   = "In Progress";
        first.SprintProgress = "82%";
        first.SprintCapacity = 260;
        first.SprintEstimate = 245;
        first.SprintActual   = 210.50;
        first.SprintStart    = "2026-04-06";
        first.SprintEnd      = "2026-04-17";

        first.Epics.AddRange(new[]
        {
            new Epic { SortOrder=0, EpicId="EPIC-014", Title="Change Request Workflow Enhancement",             Status="In Progress",  Effort=120, Actual=95.5, Remaining=24.5 },
            new Epic { SortOrder=1, EpicId="EPIC-017", Title="Project Status Report App — Lovable Integration", Status="In Progress",  Effort=80,  Actual=45,   Remaining=35 },
            new Epic { SortOrder=2, EpicId="EPIC-022", Title="Budget Approval Integration",                     Status="Not Started",  Effort=60,  Actual=0,    Remaining=60 },
        });

        first.Pbis.AddRange(new[]
        {
            new Pbi { SortOrder=0, PbiId="PBI-1031", Name="Change request items — tree display in associated view",  Status="Done",        Est=2,  Actual=2, Remaining=0 },
            new Pbi { SortOrder=1, PbiId="PBI-1032", Name="Compare budget schedule tasks with baseline",             Status="In Progress", Est=12, Actual=8, Remaining=4 },
            new Pbi { SortOrder=2, PbiId="PBI-1033", Name="Regression test — Change request workflow",               Status="Done",        Est=4,  Actual=4, Remaining=0 },
            new Pbi { SortOrder=3, PbiId="PBI-1041", Name="Lovable sync — project status app",                       Status="In Progress", Est=18, Actual=11,Remaining=7 },
        });

        first.TimesheetEntries.AddRange(new[]
        {
            new TimesheetEntry { SortOrder=0, Task="Dev Test: Change request workflow enhancement", Resource="Louis Lou",  Hours=8.0, Description="Functional + regression on staging" },
            new TimesheetEntry { SortOrder=1, Task="Dev: change request bug fix",                   Resource="Hanna Chen", Hours=4.0, Description="Edge case on approval step" },
            new TimesheetEntry { SortOrder=2, Task="Daily Stand-up Meeting",                        Resource="Team",       Hours=4.0, Description="Mon-Fri 9:30am" },
            new TimesheetEntry { SortOrder=3, Task="Azure timesheet sync — hotfix",                 Resource="Jason Liu",  Hours=6.5, Description="Resolved duplicate entries" },
        });
        first.TotalHours = first.TimesheetEntries.Sum(t => t.Hours);

        var weeklySeeds = new (string Title, bool Open, (string Name, double Hours)[] Items)[]
        {
            ("Change request workflow enhancement - S5 -- Go live", true, new[] {
                ("Dev Test: Change request workflow enhancement", 8.0),
                ("Dev: change request bug fix", 4.0),
                ("Dev: set change request items display with tree structure in associated view", 2.0),
                ("Dev: compare budget schedule tasks with baseline tasks and create change request items", 12.0),
                ("Go live preparation and follow up — Change Request", 3.0),
                ("Regression Test: Change request workflow enhancement", 4.0),
                ("Stage & Go Live Test: Change Request enhancement", 6.0),
            }),
            ("Daily Stand-up Meeting and Discussions", true, new[] {
                ("Communication about Lovable sync data", 2.0),
                ("Daily project progress review and stand-up meeting with team members", 12.0),
                ("Daily Stand-up Meeting", 4.0),
                ("Daily Stand-up Meeting and Discussions", 8.0),
                ("Daily sync-up meeting with antipas-s5", 7.5),
                ("Dev: Deploy sprint 5 to dc stage or production", 4.0),
            }),
            ("Database Maintenance - S5", true, new[] { ("Database migration, script execution, data modification - S5", 8.0) }),
            ("Enhance project initiation / budget approval / change request progress", false, new[] {
                ("Budget approval workflow — setup", 16.0),
                ("Project initiation flow refinement", 12.0),
                ("Change request progress dashboard", 8.0),
            }),
            ("Inquiry and Q&A related issues - S5", false, new[] { ("Q&A — approval flow questions", 1.0) }),
            ("Issue Check — data integration between Claude and Outlook & Teams", false, new[] { ("Integration issue triage", 1.0) }),
            ("Issue: Azure timesheet not sync to ops", false, new[] {
                ("Investigation + log review", 3.0),
                ("Hotfix implementation", 6.5),
                ("Post-mortem", 1.5),
            }),
            ("Project Status Report App — Optimism and Data Integration (Lovable)", false, new[] {
                ("Schema definition", 10.0),
                ("Lovable form integration", 20.0),
                ("Data export endpoints", 15.0),
            }),
        };

        for (var gi = 0; gi < weeklySeeds.Length; gi++)
        {
            var s = weeklySeeds[gi];
            var g = new WeeklyGroup
            {
                SortOrder = gi, Title = s.Title, IsOpen = s.Open,
                Total = s.Items.Sum(x => x.Hours),
                Items = s.Items.Select((it, ii) => new WeeklyItem
                {
                    SortOrder = ii, Name = it.Name, Hours = it.Hours,
                }).ToList(),
            };
            first.WeeklyGroups.Add(g);
        }

        db.SaveChanges();
    }
}
