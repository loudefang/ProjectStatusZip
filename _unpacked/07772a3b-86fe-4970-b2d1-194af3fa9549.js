// Browse Weekly Status Reports — list view
const { useState, useMemo } = React;

function Browse({ reports, onOpen, onNew }) {
  const [sel, setSel] = useState(new Set());
  const [filters, setFilters] = useState({});
  const [adv, setAdv] = useState({ area: '', resource: '', week: '2026 W16 (04/12/2026 - 04/18/2026)', status: '', reviewer: '' });

  const rows = useMemo(() => reports.filter(r =>
    Object.entries(filters).every(([k, v]) => !v || String(r[k] || '').toLowerCase().includes(v.toLowerCase()))
  ), [reports, filters]);

  const toggleAll = () => {
    if (sel.size === rows.length) setSel(new Set());
    else setSel(new Set(rows.map(r => r.id)));
  };
  const toggle = (id) => {
    const n = new Set(sel); n.has(id) ? n.delete(id) : n.add(id); setSel(n);
  };

  const statusPill = (s) => {
    const c = s.includes('Approved') ? 'ok'
      : s.includes('Review') ? 'review'
      : s.includes('Draft') ? 'draft' : '';
    return <span className={'status-pill ' + c}>{s}</span>;
  };

  return (
    <div>
      <div className="page-head">
        <div className="page-title">Browse Weekly Status Reports</div>
        <div className="page-designer">
          <Icon.Sparkle /> Page Designer
        </div>
      </div>

      {/* Advanced Search */}
      <div className="search-panel">
        <div className="search-title">Advanced Search</div>
        <div className="search-grid">
          <div className="field">
            <label>Area</label>
            <select className="field-input" value={adv.area} onChange={e=>setAdv({...adv, area:e.target.value})}>
              <option value="">All areas</option>
              <option>R&D</option><option>PMO</option><option>Operations</option><option>Infrastructure</option>
            </select>
          </div>
          <div className="field">
            <label>Project Manager</label>
            <select className="field-input" value={adv.resource} onChange={e=>setAdv({...adv, resource:e.target.value})}>
              <option value="">All managers</option>
              <option>Louis Lou</option><option>Aaron Methratta</option><option>Michelle Abernethy</option>
            </select>
          </div>
          <div className="field">
            <label>Week</label>
            <select className="field-input" value={adv.week} onChange={e=>setAdv({...adv, week:e.target.value})}>
              {WEEK_OPTIONS.map(w => <option key={w}>{w}</option>)}
            </select>
          </div>
          <div className="field">
            <label>Status</label>
            <select className="field-input" value={adv.status} onChange={e=>setAdv({...adv, status:e.target.value})}>
              <option value="">All statuses</option>
              <option>Draft</option>
              <option>Pending Team Member Submission</option>
              <option>Pending Project Manager Review</option>
              <option>Approved</option>
            </select>
          </div>
          <div className="field">
            <label>Reviewer</label>
            <select className="field-input" value={adv.reviewer} onChange={e=>setAdv({...adv, reviewer:e.target.value})}>
              <option value="">All reviewers</option>
              <option>Kenneth Price</option><option>Marc Moran</option><option>Michelle Abernethy</option>
            </select>
          </div>
        </div>
        <div className="search-actions">
          <button className="btn btn-primary"><Icon.Search/> Search</button>
          <button className="btn btn-ghost" onClick={()=>{setAdv({area:'',resource:'',week:'',status:'',reviewer:''}); setFilters({});}}><Icon.Refresh/> Reset</button>
        </div>
      </div>

      {/* Toolbar */}
      <div className="toolbar">
        <span className="tool-link primary" onClick={onNew}><Icon.Plus/> New Report</span>
        <span className="tool-link"><Icon.Trash/> Delete</span>
        <span className="tool-link"><Icon.Copy/> Batch Review</span>
        <span className="tool-link"><Icon.Eye/> Export</span>
        <span className="toolbar-right">Total: {reports.length}</span>
      </div>

      {/* Table */}
      <div className="table-wrap">
        <table className="data">
          <thead>
            <tr>
              <th style={{width: 36}}><input type="checkbox" className="checkbox" checked={sel.size === rows.length && rows.length>0} onChange={toggleAll}/></th>
              <th style={{width: 72}}>Action</th>
              <th style={{width: 110}}><div className="th-inner">Report ID <Icon.Filter className="filter-ic"/></div></th>
              <th><div className="th-inner">Project <Icon.Filter className="filter-ic"/></div></th>
              <th><div className="th-inner">Report Name <Icon.Filter className="filter-ic"/></div></th>
              <th style={{width: 230}}><div className="th-inner">Week <Icon.Filter className="filter-ic"/></div></th>
              <th style={{width: 150}}><div className="th-inner">Project Manager <Icon.Filter className="filter-ic"/></div></th>
              <th style={{width: 230}}><div className="th-inner">Status <Icon.Filter className="filter-ic"/></div></th>
              <th style={{width: 150}}><div className="th-inner">Created On <Icon.Filter className="filter-ic"/></div></th>
            </tr>
            <tr className="filter-row">
              <td></td><td></td>
              <td><input placeholder="" value={filters.id||''} onChange={e=>setFilters({...filters, id:e.target.value})}/></td>
              <td><input placeholder="" value={filters.project||''} onChange={e=>setFilters({...filters, project:e.target.value})}/></td>
              <td><input placeholder="" value={filters.name||''} onChange={e=>setFilters({...filters, name:e.target.value})}/></td>
              <td><input placeholder="" value={filters.week||''} onChange={e=>setFilters({...filters, week:e.target.value})}/></td>
              <td><input placeholder="" value={filters.manager||''} onChange={e=>setFilters({...filters, manager:e.target.value})}/></td>
              <td><input placeholder="" value={filters.status||''} onChange={e=>setFilters({...filters, status:e.target.value})}/></td>
              <td><input placeholder="" value={filters.created||''} onChange={e=>setFilters({...filters, created:e.target.value})}/></td>
            </tr>
          </thead>
          <tbody>
            {rows.map(r => (
              <tr key={r.id}>
                <td><input type="checkbox" className="checkbox" checked={sel.has(r.id)} onChange={()=>toggle(r.id)}/></td>
                <td><span className="row-action"><Icon.Edit onClick={()=>onOpen(r)}/><Icon.Copy/></span></td>
                <td><span className="link-cell" onClick={()=>onOpen(r)}>{r.id}</span></td>
                <td>{r.project}</td>
                <td>{r.name}</td>
                <td>{r.week}</td>
                <td>{r.manager}</td>
                <td>{statusPill(r.status)}</td>
                <td>{r.created}</td>
              </tr>
            ))}
          </tbody>
        </table>
        <div className="pagi">
          <span>1–{rows.length} of {reports.length}</span>
          <button className="pagi-btn">‹</button>
          <button className="pagi-btn active">1</button>
          <button className="pagi-btn">2</button>
          <button className="pagi-btn">3</button>
          <button className="pagi-btn">›</button>
        </div>
      </div>
    </div>
  );
}

window.Browse = Browse;
