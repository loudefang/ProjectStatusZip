// Sample data for the planner prototype
const SAMPLE_REPORTS = [
  { id: 'RPT-2087', project: 'PMO - R&D Project Management Policy and Process Update', name: 'PMO - R&D PMO Process Update - 2026 W16', week: '2026 16 (2026-04-12 - 2026-04-18)', manager: 'Louis Lou', status: 'Pending Team Member Submission', created: '04/19/2026 08:00' },
  { id: 'RPT-2086', project: 'Skill Inventory — Quarterly Refresh', name: 'Skill Inventory Refresh - 2026 W16', week: '2026 16 (2026-04-12 - 2026-04-18)', manager: 'Michelle Abernethy', status: 'Pending Project Manager Review', created: '04/19/2026 07:48' },
  { id: 'RPT-2085', project: 'Network Change Plan - North Region', name: 'NCP North - Weekly Status W16', week: '2026 16 (2026-04-12 - 2026-04-18)', manager: 'Aaron Methratta', status: 'Approved', created: '04/19/2026 07:12' },
  { id: 'RPT-2084', project: 'Timesheet Review Workflow Enhancement', name: 'Timesheet Review Enhancement - W16', week: '2026 16 (2026-04-12 - 2026-04-18)', manager: 'Qieng Liu', status: 'Draft', created: '04/19/2026 06:40' },
  { id: 'RPT-2083', project: 'Performance Evaluation App — S5', name: 'Perf Evaluation S5 - W16', week: '2026 16 (2026-04-12 - 2026-04-18)', manager: 'Antonio Mendoza', status: 'Pending Team Member Submission', created: '04/19/2026 06:28' },
  { id: 'RPT-2082', project: 'Implementation Dashboard Rollout', name: 'Implementation Rollout - W16', week: '2026 16 (2026-04-12 - 2026-04-18)', manager: 'Kevin Romero', status: 'Pending Project Manager Review', created: '04/19/2026 06:20' },
  { id: 'RPT-2081', project: 'Budget Approval Workflow', name: 'Budget Approval - W16', week: '2026 16 (2026-04-12 - 2026-04-18)', manager: 'Jared Quintana', status: 'Approved', created: '04/19/2026 06:15' },
  { id: 'RPT-2080', project: 'Resource Capacity Planning Tool', name: 'Capacity Tool - W16', week: '2026 16 (2026-04-12 - 2026-04-18)', manager: 'Reynaldo Rodriguez', status: 'Draft', created: '04/19/2026 06:10' },
  { id: 'RPT-2079', project: 'Change Request Workflow — Stage 2', name: 'Change Request Workflow - W16', week: '2026 16 (2026-04-12 - 2026-04-18)', manager: 'Hanna Chen', status: 'Pending Team Member Submission', created: '04/19/2026 06:05' },
  { id: 'RPT-2078', project: 'Utilities Module - S3 Hardening', name: 'Utilities S3 Hardening - W16', week: '2026 16 (2026-04-12 - 2026-04-18)', manager: 'Derek Sheih', status: 'Pending Project Manager Review', created: '04/19/2026 05:58' },
  { id: 'RPT-2077', project: 'Data Integration (Claude / Outlook / Teams)', name: 'Data Integration - W16', week: '2026 16 (2026-04-12 - 2026-04-18)', manager: 'Jason Liu', status: 'Approved', created: '04/19/2026 05:50' },
  { id: 'RPT-2076', project: 'Azure Timesheet Sync Issue Resolution', name: 'Azure Sync Fix - W16', week: '2026 16 (2026-04-12 - 2026-04-18)', manager: 'Brandon Sheih', status: 'Draft', created: '04/19/2026 05:42' },
];

const PROJECT_OPTIONS = [
  'PMO - R&D Project Management Policy and Process Update',
  'Skill Inventory — Quarterly Refresh',
  'Network Change Plan - North Region',
  'Timesheet Review Workflow Enhancement',
  'Performance Evaluation App — S5',
  'Implementation Dashboard Rollout',
  'Change Request Workflow — Stage 2',
];

const WEEK_OPTIONS = [
  '2026 W16 (04/12/2026 - 04/18/2026)',
  '2026 W15 (04/05/2026 - 04/11/2026)',
  '2026 W14 (03/29/2026 - 04/04/2026)',
  '2026 W13 (03/22/2026 - 03/28/2026)',
];

// Default editor data when opening a report
const DEFAULT_REPORT_DATA = {
  general: {
    projectName: '2025_P_TM_004 - 2026',
    projectManager: 'Louis Lou',
    projectStart: '01/01/2026',
    projectEnd: '12/31/2026',
    reportYear: '2026',
    reportWeek: '16',
    weekStart: '2026-04-12',
    weekEnd: '2026-04-18',
    clientName: 'Internal — PMO',
    summary: `<p>Sprint 5 closed on schedule with <strong>Change Request workflow</strong> in stage & go-live testing. Team addressed the Azure timesheet sync regression (resolved Wed).</p><p>Focus next week: start Sprint 6 — finalize budget approval integration and complete data integration QA across Outlook / Teams.</p>`,
  },
  overview: {
    status: 'Active',
    approvedBudget: '640.00',
    currentBudget: '312.75',
    totalHours: '311.77',
    overrun: '0.00',
    progress: '48',
  },
  sprint: {
    status: 'In Progress',
    progress: '82%',
    capacity: '260',
    estimate: '245',
    actual: '210.50',
    start: '2026-04-06',
    end: '2026-04-17',
  },
  epics: [
    { id: 'EPIC-014', title: 'Change Request Workflow Enhancement', status: 'In Progress', effort: 120, actual: 95.5, remaining: 24.5 },
    { id: 'EPIC-017', title: 'Project Status Report App — Lovable Integration', status: 'In Progress', effort: 80, actual: 45, remaining: 35 },
    { id: 'EPIC-022', title: 'Budget Approval Integration', status: 'Not Started', effort: 60, actual: 0, remaining: 60 },
  ],
  pbis: [
    { id: 'PBI-1031', name: 'Change request items — tree display in associated view', status: 'Done', est: 2, actual: 2, remaining: 0 },
    { id: 'PBI-1032', name: 'Compare budget schedule tasks with baseline', status: 'In Progress', est: 12, actual: 8, remaining: 4 },
    { id: 'PBI-1033', name: 'Regression test — Change request workflow', status: 'Done', est: 4, actual: 4, remaining: 0 },
    { id: 'PBI-1041', name: 'Lovable sync — project status app', status: 'In Progress', est: 18, actual: 11, remaining: 7 },
  ],
  sprintTimesheet: [
    { task: 'Dev Test: Change request workflow enhancement', resource: 'Louis Lou', hours: 8.0, desc: 'Functional + regression on staging' },
    { task: 'Dev: change request bug fix', resource: 'Hanna Chen', hours: 4.0, desc: 'Edge case on approval step' },
    { task: 'Daily Stand-up Meeting', resource: 'Team', hours: 4.0, desc: 'Mon-Fri 9:30am' },
    { task: 'Azure timesheet sync — hotfix', resource: 'Jason Liu', hours: 6.5, desc: 'Resolved duplicate entries' },
  ],
  weeklyPBI: [
    {
      title: 'Change request workflow enhancement - S5 -- Go live', total: 39.0, open: true,
      items: [
        ['Dev Test: Change request workflow enhancement', 8.0],
        ['Dev: change request bug fix', 4.0],
        ['Dev: set change request items display with tree structure in associated view', 2.0],
        ['Dev: compare budget schedule tasks with baseline tasks and create change request items', 12.0],
        ['Go live preparation and follow up — Change Request', 3.0],
        ['Regression Test: Change request workflow enhancement', 4.0],
        ['Stage & Go Live Test: Change Request enhancement', 6.0],
      ],
    },
    {
      title: 'Daily Stand-up Meeting and Discussions', total: 37.5, open: true,
      items: [
        ['Communication about Lovable sync data', 2.0],
        ['Daily project progress review and stand-up meeting with team members', 12.0],
        ['Daily Stand-up Meeting', 4.0],
        ['Daily Stand-up Meeting and Discussions', 8.0],
        ['Daily sync-up meeting with antipas-s5', 7.5],
        ['Dev: Deploy sprint 5 to dc stage or production', 4.0],
      ],
    },
    { title: 'Database Maintenance - S5', total: 8.0, open: true, items: [['Database migration, script execution, data modification - S5', 8.0]] },
    { title: 'Enhance project initiation / budget approval / change request progress', total: 36.0, open: false, items: [['Budget approval workflow — setup', 16.0], ['Project initiation flow refinement', 12.0], ['Change request progress dashboard', 8.0]] },
    { title: 'Inquiry and Q&A related issues - S5', total: 1.0, open: false, items: [['Q&A — approval flow questions', 1.0]] },
    { title: 'Issue Check — data integration between Claude and Outlook & Teams', total: 1.0, open: false, items: [['Integration issue triage', 1.0]] },
    { title: 'Issue: Azure timesheet not sync to ops', total: 11.0, open: false, items: [['Investigation + log review', 3.0], ['Hotfix implementation', 6.5], ['Post-mortem', 1.5]] },
    { title: 'Project Status Report App — Optimism and Data Integration (Lovable)', total: 45.0, open: false, items: [['Schema definition', 10.0], ['Lovable form integration', 20.0], ['Data export endpoints', 15.0]] },
  ],
};

window.SAMPLE_REPORTS = SAMPLE_REPORTS;
window.PROJECT_OPTIONS = PROJECT_OPTIONS;
window.WEEK_OPTIONS = WEEK_OPTIONS;
window.DEFAULT_REPORT_DATA = DEFAULT_REPORT_DATA;
