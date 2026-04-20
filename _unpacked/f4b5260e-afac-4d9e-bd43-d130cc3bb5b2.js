// Report editor — all collapsible sections
const { useState: useStateE } = React;

// Collapsible section wrapper
function Section({ title, children, right, defaultOpen=true }) {
  const [open, setOpen] = useStateE(defaultOpen);
  return (
    <div className="card">
      <div className="card-head" onClick={()=>setOpen(!open)}>
        <div className="card-head-left">
          <Icon.Chevron className={'chev ' + (open ? '' : 'collapsed')} />
          {title}
        </div>
        {right && <div onClick={e=>e.stopPropagation()}>{right}</div>}
      </div>
      {open && <div className="card-body">{children}</div>}
    </div>
  );
}

function Field({ label, children }) {
  return <div><label className="f-label">{label}</label>{children}</div>;
}

function RichText({ value, onChange }) {
  const ref = React.useRef(null);
  const [active, setActive] = useStateE({});
  const exec = (cmd, val) => {
    document.execCommand(cmd, false, val);
    ref.current && ref.current.focus();
  };
  React.useEffect(() => {
    if (ref.current && ref.current.innerHTML !== value) ref.current.innerHTML = value || '';
  }, []);
  const btns = [
    {c:'bold', label:<b>B</b>},
    {c:'italic', label:<i>I</i>},
    {c:'underline', label:<u>U</u>},
    {c:'strikeThrough', label:<s>S</s>},
  ];
  return (
    <div className="rte">
      <div className="rte-toolbar">
        {btns.map(b => <button key={b.c} className="rte-btn" onMouseDown={e=>{e.preventDefault(); exec(b.c);}}>{b.label}</button>)}
        <span className="rte-sep"/>
        <button className="rte-btn" onMouseDown={e=>{e.preventDefault(); exec('formatBlock','H1');}}>H1</button>
        <button className="rte-btn" onMouseDown={e=>{e.preventDefault(); exec('formatBlock','H2');}}>H2</button>
        <button className="rte-btn" onMouseDown={e=>{e.preventDefault(); exec('formatBlock','H3');}}>H3</button>
        <span className="rte-sep"/>
        <button className="rte-btn" onMouseDown={e=>{e.preventDefault(); exec('insertUnorderedList');}}>•</button>
        <button className="rte-btn" onMouseDown={e=>{e.preventDefault(); exec('insertOrderedList');}}>1.</button>
        <button className="rte-btn" onMouseDown={e=>{e.preventDefault(); exec('formatBlock','BLOCKQUOTE');}}>❝</button>
        <span className="rte-sep"/>
        <button className="rte-btn" onMouseDown={e=>{e.preventDefault(); exec('justifyLeft');}}>⟸</button>
        <button className="rte-btn" onMouseDown={e=>{e.preventDefault(); exec('justifyCenter');}}>≡</button>
        <button className="rte-btn" onMouseDown={e=>{e.preventDefault(); exec('justifyRight');}}>⟹</button>
        <span className="rte-sep"/>
        <button className="rte-btn" onMouseDown={e=>{e.preventDefault(); exec('undo');}}>↶</button>
        <button className="rte-btn" onMouseDown={e=>{e.preventDefault(); exec('redo');}}>↷</button>
      </div>
      <div ref={ref} className="rte-body" contentEditable suppressContentEditableWarning
        data-placeholder="Write a summary of this week…"
        onInput={e=>onChange && onChange(e.currentTarget.innerHTML)} />
    </div>
  );
}

// Editable table
function EditableTable({ columns, rows, setRows, emptyText }) {
  const updateCell = (i, key, val) => {
    const next = rows.slice();
    next[i] = {...next[i], [key]: val};
    setRows(next);
  };
  const removeRow = (i) => {
    const n = rows.slice(); n.splice(i,1); setRows(n);
  };
  return (
    <table className="inner">
      <thead>
        <tr>
          {columns.map(c => <th key={c.key} style={c.width?{width:c.width}:null}>{c.label}</th>)}
          <th style={{width: 36}}></th>
        </tr>
      </thead>
      <tbody>
        {rows.length === 0 && (
          <tr><td colSpan={columns.length+1} className="empty-row">{emptyText}</td></tr>
        )}
        {rows.map((r,i) => (
          <tr key={i}>
            {columns.map(c => (
              <td key={c.key}>
                <input className="cell-input" value={r[c.key] ?? ''} onChange={e=>updateCell(i,c.key,e.target.value)}/>
              </td>
            ))}
            <td><span className="row-delete" onClick={()=>removeRow(i)}><Icon.Trash/></span></td>
          </tr>
        ))}
      </tbody>
    </table>
  );
}

// Reports grouped table (WeeklyPBI)
function WeeklyPBIReport({ groups, onToggle }) {
  const total = groups.reduce((s,g)=>s+g.total, 0);
  return (
    <table className="report">
      <thead>
        <tr>
          <th>Tasks</th>
          <th className="num">Effort</th>
          <th className="num">Working Hours</th>
        </tr>
      </thead>
      <tbody>
        {groups.map((g,gi) => (
          <React.Fragment key={gi}>
            <tr className="grp-row">
              <td>
                <span className="toggle" onClick={()=>onToggle(gi)}>{g.open ? '−' : '+'}</span>
                {g.title}
              </td>
              <td className="num">{g.total.toFixed(2)}</td>
              <td className="num">{g.total.toFixed(2)}</td>
            </tr>
            {g.open && g.items.map(([name,hrs],ii) => (
              <tr key={ii} className="item-row">
                <td>{name}</td>
                <td className="num">{hrs.toFixed(2)}</td>
                <td className="num">{hrs.toFixed(2)}</td>
              </tr>
            ))}
          </React.Fragment>
        ))}
        <tr className="total-row">
          <td>Total</td>
          <td className="num">{total.toFixed(2)}</td>
          <td className="num">{total.toFixed(2)}</td>
        </tr>
      </tbody>
    </table>
  );
}

function Editor({ report, onBack }) {
  const [data, setData] = useStateE(DEFAULT_REPORT_DATA);
  const set = (sec, obj) => setData(d => ({...d, [sec]: {...d[sec], ...obj}}));
  const setList = (key, val) => setData(d => ({...d, [key]: val}));

  const addEpic = () => setList('epics', [...data.epics, {id:'', title:'', status:'Not Started', effort:0, actual:0, remaining:0}]);
  const addPbi = () => setList('pbis', [...data.pbis, {id:'', name:'', status:'Not Started', est:0, actual:0, remaining:0}]);
  const addTs = () => setList('sprintTimesheet', [...data.sprintTimesheet, {task:'', resource:'', hours:0, desc:''}]);

  const toggleGrp = (gi) => {
    const next = data.weeklyPBI.slice();
    next[gi] = {...next[gi], open: !next[gi].open};
    setList('weeklyPBI', next);
  };

  const progressNum = parseFloat(data.overview.progress) || 0;

  return (
    <div>
      <div className="crumb-bar">
        <span className="crumb-link" onClick={onBack}>Browse Weekly Status Reports</span>
        <span className="crumb-sep">›</span>
        <span className="crumb-cur">{report.id} — {report.name}</span>
      </div>
      <div className="page-head">
        <div>
          <div className="page-title">{report.name}</div>
          <div style={{color:'var(--ink-3)', fontSize:12, marginTop:2}}>
            {report.project} · {report.week} · <span className="status-pill" style={{fontSize:11}}>{report.status}</span>
          </div>
        </div>
        <div style={{display:'flex', gap:8}}>
          <button className="btn btn-ghost">Preview</button>
          <button className="btn btn-ghost">Save Draft</button>
          <button className="btn btn-primary">Submit for Review</button>
        </div>
      </div>

      {window.__TWEAKS__?.showKpis !== false && (
        <div className="kpi-row">
          <div className="kpi">
            <div className="kpi-label">Sprint Progress</div>
            <div className="kpi-val">{data.sprint.progress}</div>
            <div className="kpi-sub">Sprint 5 · ends {data.sprint.end}</div>
            <div className="progress"><div style={{width: data.sprint.progress}}/></div>
          </div>
          <div className="kpi">
            <div className="kpi-label">Hours Used</div>
            <div className="kpi-val">{data.overview.totalHours}</div>
            <div className="kpi-sub">of {data.overview.approvedBudget} approved</div>
            <div className="progress"><div style={{width: (parseFloat(data.overview.totalHours)/parseFloat(data.overview.approvedBudget)*100)+'%'}}/></div>
          </div>
          <div className="kpi">
            <div className="kpi-label">Project Progress</div>
            <div className="kpi-val">{progressNum}%</div>
            <div className="kpi-sub">On track</div>
            <div className="progress"><div style={{width: progressNum+'%'}}/></div>
          </div>
          <div className="kpi">
            <div className="kpi-label">Status</div>
            <div className="kpi-val" style={{fontSize:18}}>{data.overview.status}</div>
            <div className="kpi-sub">Overrun: {data.overview.overrun} hrs</div>
            <div className="progress"><div style={{width: '10%', background:'var(--ok)'}}/></div>
          </div>
        </div>
      )}

      {/* General */}
      <Section title="General" right={<button className="refresh-btn"><Icon.Refresh/> Refresh</button>}>
        <div className="form-grid" style={{marginBottom:14}}>
          <Field label="Project Name"><input className="f-input filled" value={data.general.projectName} onChange={e=>set('general',{projectName:e.target.value})}/></Field>
          <Field label="Project Manager"><input className="f-input filled" value={data.general.projectManager} onChange={e=>set('general',{projectManager:e.target.value})}/></Field>
          <Field label="Project Start Date"><input className="f-input filled" value={data.general.projectStart} onChange={e=>set('general',{projectStart:e.target.value})}/></Field>
          <Field label="Project End Date"><input className="f-input filled" value={data.general.projectEnd} onChange={e=>set('general',{projectEnd:e.target.value})}/></Field>
          <Field label="Report Year"><input className="f-input filled" value={data.general.reportYear} onChange={e=>set('general',{reportYear:e.target.value})}/></Field>
          <Field label="Report Week"><input className="f-input filled" value={data.general.reportWeek} onChange={e=>set('general',{reportWeek:e.target.value})}/></Field>
          <Field label="Report Week Start Date"><input className="f-input filled" value={data.general.weekStart} onChange={e=>set('general',{weekStart:e.target.value})}/></Field>
          <Field label="Report Week End Date"><input className="f-input filled" value={data.general.weekEnd} onChange={e=>set('general',{weekEnd:e.target.value})}/></Field>
        </div>
        <div style={{marginBottom:14, width:'25%', paddingRight:9}}>
          <Field label="Client Name"><input className="f-input filled" value={data.general.clientName} onChange={e=>set('general',{clientName:e.target.value})}/></Field>
        </div>
        <div>
          <label className="f-label">Summary</label>
          <RichText value={data.general.summary} onChange={v=>set('general',{summary:v})}/>
        </div>
      </Section>

      {/* Project Overview */}
      <Section title="Project Overview" right={<button className="refresh-btn"><Icon.Refresh/> Refresh</button>}>
        <div className="form-grid-2">
          <Field label="Status">
            <select className="f-select filled" value={data.overview.status} onChange={e=>set('overview',{status:e.target.value})}>
              <option>Active</option><option>On Hold</option><option>At Risk</option><option>Closed</option>
            </select>
          </Field>
          <Field label="Approved Budget"><input className="f-input" placeholder="Approved Budget" value={data.overview.approvedBudget} onChange={e=>set('overview',{approvedBudget:e.target.value})}/></Field>
          <Field label="Current Budget"><input className="f-input filled" value={data.overview.currentBudget} onChange={e=>set('overview',{currentBudget:e.target.value})}/></Field>
          <Field label="Total Working Hours"><input className="f-input filled" value={data.overview.totalHours} onChange={e=>set('overview',{totalHours:e.target.value})}/></Field>
          <Field label="Overrun Budget Hours"><input className="f-input" placeholder="Overrun Budget Hours" value={data.overview.overrun} onChange={e=>set('overview',{overrun:e.target.value})}/></Field>
          <Field label="Project Progress Indicator (%)"><input className="f-input filled" value={data.overview.progress} onChange={e=>set('overview',{progress:e.target.value})}/></Field>
        </div>
      </Section>

      {/* Current Sprint */}
      <Section title="Current Sprint">
        <div className="form-grid-2">
          <Field label="Sprint Status">
            <select className="f-select filled" value={data.sprint.status} onChange={e=>set('sprint',{status:e.target.value})}>
              <option>Not Started</option><option>In Progress</option><option>In Review</option><option>Completed</option>
            </select>
          </Field>
          <Field label="Current Sprint Progress"><input className="f-input filled" value={data.sprint.progress} onChange={e=>set('sprint',{progress:e.target.value})}/></Field>
          <Field label="Sprint Capacity"><input className="f-input filled" value={data.sprint.capacity} onChange={e=>set('sprint',{capacity:e.target.value})}/></Field>
          <Field label="Sprint Estimate Effort"><input className="f-input filled" value={data.sprint.estimate} onChange={e=>set('sprint',{estimate:e.target.value})}/></Field>
          <Field label="Sprint Actual Hours"><input className="f-input filled" value={data.sprint.actual} onChange={e=>set('sprint',{actual:e.target.value})}/></Field>
          <Field label="Sprint Start Date"><input className="f-input filled" value={data.sprint.start} onChange={e=>set('sprint',{start:e.target.value})}/></Field>
          <Field label="Sprint End Date"><input className="f-input filled" value={data.sprint.end} onChange={e=>set('sprint',{end:e.target.value})}/></Field>
        </div>
      </Section>

      {/* Project Progress */}
      <Section title="Project Progress">
        <div className="inner-table-head">
          <div className="inner-table-title">Epic View</div>
          <button className="add-row-btn" onClick={addEpic}><Icon.Plus/> Add Row</button>
        </div>
        <EditableTable
          columns={[
            {key:'id', label:'ID', width:110},
            {key:'title', label:'Epic Title'},
            {key:'status', label:'Status', width:130},
            {key:'effort', label:'Total Effort', width:110},
            {key:'actual', label:'Actual Hours', width:120},
            {key:'remaining', label:'Remaining Hours', width:140},
          ]}
          rows={data.epics}
          setRows={v=>setList('epics', v)}
          emptyText={`No data yet. Click "Add Row" to start.`}
        />

        <div className="inner-table-head">
          <div className="inner-table-title">PBI View</div>
          <button className="add-row-btn" onClick={addPbi}><Icon.Plus/> Add Row</button>
        </div>
        <EditableTable
          columns={[
            {key:'id', label:'ID', width:110},
            {key:'name', label:'PBI Name'},
            {key:'status', label:'Status', width:130},
            {key:'est', label:'Estimated Hours', width:140},
            {key:'actual', label:'Actual Hours', width:120},
            {key:'remaining', label:'Remaining Hours', width:140},
          ]}
          rows={data.pbis}
          setRows={v=>setList('pbis', v)}
          emptyText={`No data yet. Click "Add Row" to start.`}
        />

        <div className="inner-table-head">
          <div className="inner-table-title">Sprint Timesheet Data</div>
          <button className="add-row-btn" onClick={addTs}><Icon.Plus/> Add Row</button>
        </div>
        <EditableTable
          columns={[
            {key:'task', label:'Task'},
            {key:'resource', label:'Resource', width:150},
            {key:'hours', label:'Working Hours', width:130},
            {key:'desc', label:'Work Description'},
          ]}
          rows={data.sprintTimesheet}
          setRows={v=>setList('sprintTimesheet', v)}
          emptyText={`No data yet. Click "Add Row" to start.`}
        />
      </Section>

      {/* Timesheet */}
      <Section title="Timesheet" right={<button className="refresh-btn"><Icon.Refresh/> Refresh</button>}>
        <div style={{fontSize:13, fontWeight:600, marginBottom:8}}>Timesheet</div>
        <table className="inner">
          <thead>
            <tr>
              <th>Task</th>
              <th style={{width:160}}>Resource</th>
              <th style={{width:160}}>Working Hours</th>
            </tr>
          </thead>
          <tbody>
            {data.sprintTimesheet.map((r,i) => (
              <tr key={i}>
                <td style={{padding:'8px 10px'}}>{r.task}</td>
                <td style={{padding:'8px 10px'}}>{r.resource}</td>
                <td style={{padding:'8px 10px', fontVariantNumeric:'tabular-nums'}}>{parseFloat(r.hours).toFixed(2)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </Section>

      {/* Reports */}
      <Section title="Reports">
        <div style={{fontSize:13, fontWeight:600, marginBottom:8}}>WeeklyPBI</div>
        <WeeklyPBIReport groups={data.weeklyPBI} onToggle={toggleGrp}/>
      </Section>

      <div className="save-bar">
        <button className="btn btn-ghost" onClick={onBack}>Cancel</button>
        <button className="btn btn-ghost">Save Draft</button>
        <button className="btn btn-primary">Submit for Review</button>
      </div>
    </div>
  );
}

window.Editor = Editor;
