// New Project Status Report modal
const { useState: useStateM } = React;

function NewReportModal({ onClose, onCreate }) {
  const [form, setForm] = useStateM({
    project: PROJECT_OPTIONS[0],
    name: PROJECT_OPTIONS[0] + ' - 2026 W16',
    week: WEEK_OPTIONS[0],
    date: '04/19/2026',
    template: '',
  });
  const set = (k,v) => setForm(f => ({...f, [k]:v}));

  const handleProject = (v) => {
    setForm(f => ({...f, project: v, name: v + ' - 2026 W16'}));
  };

  return (
    <div className="modal-overlay" onClick={onClose}>
      <div className="modal" onClick={e=>e.stopPropagation()}>
        <div className="modal-head">
          <div className="modal-title">New Project Status Report</div>
          <button className="modal-close" onClick={onClose}><Icon.X/></button>
        </div>
        <div className="field">
          <label>Project</label>
          <div style={{position:'relative'}}>
            <select className="field-input focus" style={{height:38, paddingLeft:12, width:'100%'}} value={form.project} onChange={e=>handleProject(e.target.value)}>
              {PROJECT_OPTIONS.map(p=><option key={p}>{p}</option>)}
            </select>
          </div>
        </div>
        <div className="field">
          <label>Report Name</label>
          <input className="field-input" style={{height:38, padding:'0 12px', width:'100%'}} value={form.name} onChange={e=>set('name',e.target.value)}/>
        </div>
        <div className="field">
          <label>Report Week</label>
          <select className="field-input" style={{height:38, paddingLeft:12, width:'100%'}} value={form.week} onChange={e=>set('week',e.target.value)}>
            {WEEK_OPTIONS.map(w=><option key={w}>{w}</option>)}
          </select>
        </div>
        <div className="field">
          <label>Report Date</label>
          <div style={{position:'relative'}}>
            <input className="field-input" style={{height:38, padding:'0 12px 0 34px', width:'100%'}} value={form.date} onChange={e=>set('date',e.target.value)}/>
            <span style={{position:'absolute', left:10, top:11, color:'var(--ink-3)'}}><Icon.Calendar/></span>
          </div>
        </div>
        <div className="field">
          <label>Template (optional)</label>
          <select className="field-input" style={{height:38, paddingLeft:12, width:'100%'}} value={form.template} onChange={e=>set('template',e.target.value)}>
            <option value="">Select template</option>
            <option>Standard Weekly — PMO</option>
            <option>Sprint Review</option>
            <option>Engineering Weekly</option>
          </select>
        </div>
        <button className="btn btn-primary btn-lg btn-block" style={{marginTop:8}} onClick={()=>onCreate(form)}>Create</button>
      </div>
    </div>
  );
}

window.NewReportModal = NewReportModal;
