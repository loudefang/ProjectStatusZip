// Main app — top nav, routing between Browse / Editor
const { useState: useStateA, useEffect: useEffectA } = React;

function TopNav({ current }) {
  const items = ['Skill Inventory','Performance Evaluation','Implementation','Network Change Plan','Resource','Projects','Utilities'];
  return (
    <div className="topnav">
      <div className="brand"><div className="brand-mark">P</div>PLANNER</div>
      <div className="navitems">
        {items.map(n => <div key={n} className={'navitem ' + (n===current?'active':'')}>{n}</div>)}
      </div>
      <div className="nav-right">
        <Icon.Help/>
        <div className="divider-v"/>
        <div style={{position:'relative'}}>
          <Icon.Bell/>
          <span style={{position:'absolute', top:-4, right:-5, width:7, height:7, background:'#ff5656', borderRadius:'50%', border:'1.5px solid #2a5da9'}}/>
        </div>
        <div className="avatar">LL</div>
      </div>
    </div>
  );
}

function Tweaks({ tweaks, onChange, visible }) {
  if (!visible) return null;
  return (
    <div style={{position:'fixed', right:18, bottom:18, width:260, background:'#fff', border:'1px solid var(--line)', borderRadius:8, boxShadow:'0 10px 30px rgba(30,36,48,0.14)', padding:14, zIndex:40, fontSize:12}}>
      <div style={{fontWeight:700, fontSize:13, marginBottom:10}}>Tweaks</div>
      <label style={{display:'block', color:'var(--ink-3)', marginBottom:4}}>Accent color</label>
      <div style={{display:'flex', gap:6, marginBottom:12}}>
        {['#1f6feb','#2b5fb0','#0b7a6c','#7c3aed','#d97706','#c0392b'].map(c => (
          <button key={c} onClick={()=>{ onChange({accent:c}); document.documentElement.style.setProperty('--brand', c); }} style={{width:22, height:22, borderRadius:4, border: tweaks.accent===c ? '2px solid #111' : '1px solid #ddd', background:c, cursor:'pointer'}}/>
        ))}
      </div>
      <label style={{display:'flex', alignItems:'center', gap:6, marginBottom:8}}>
        <input type="checkbox" checked={tweaks.showKpis !== false} onChange={e=>{onChange({showKpis: e.target.checked});}}/>
        Show KPI strip in editor
      </label>
      <label style={{display:'block', color:'var(--ink-3)', marginTop:8, marginBottom:4}}>Density</label>
      <select value={tweaks.density} onChange={e=>onChange({density:e.target.value})} style={{width:'100%', padding:4}}>
        <option value="comfortable">Comfortable</option>
        <option value="compact">Compact</option>
      </select>
    </div>
  );
}

function App() {
  const [view, setView] = useStateA('browse'); // 'browse' | 'editor'
  const [openReport, setOpenReport] = useStateA(null);
  const [showNew, setShowNew] = useStateA(false);
  const [reports, setReports] = useStateA(SAMPLE_REPORTS);
  const [tweaks, setTweaks] = useStateA(window.__TWEAKS__);
  const [tweakVisible, setTweakVisible] = useStateA(false);

  useEffectA(() => {
    document.documentElement.style.setProperty('--brand', tweaks.accent);
  }, []);

  // Restore persisted view
  useEffectA(() => {
    const s = localStorage.getItem('psr_view');
    if (s) {
      try {
        const o = JSON.parse(s);
        if (o.view === 'editor' && o.id) {
          const rep = SAMPLE_REPORTS.find(r=>r.id===o.id);
          if (rep) { setOpenReport(rep); setView('editor'); }
        }
      } catch(e){}
    }
  }, []);
  useEffectA(() => {
    localStorage.setItem('psr_view', JSON.stringify({view, id: openReport?.id}));
  }, [view, openReport]);

  // Tweaks protocol
  useEffectA(() => {
    const onMsg = (e) => {
      const m = e.data || {};
      if (m.type === '__activate_edit_mode') setTweakVisible(true);
      if (m.type === '__deactivate_edit_mode') setTweakVisible(false);
    };
    window.addEventListener('message', onMsg);
    window.parent.postMessage({type:'__edit_mode_available'}, '*');
    return () => window.removeEventListener('message', onMsg);
  }, []);

  const updateTweaks = (patch) => {
    const next = {...tweaks, ...patch};
    setTweaks(next);
    window.parent.postMessage({type:'__edit_mode_set_keys', edits: patch}, '*');
    window.__TWEAKS__ = next;
  };

  const openReportFn = (r) => { setOpenReport(r); setView('editor'); };
  const createReport = (form) => {
    const id = 'RPT-' + (2088 + reports.length - 12);
    const newRep = {
      id, project: form.project, name: form.name, week: form.week,
      manager: 'Louis Lou', status: 'Draft', created: new Date().toLocaleString('en-US', {month:'2-digit',day:'2-digit',year:'numeric',hour:'2-digit',minute:'2-digit',hour12:false}),
    };
    setReports([newRep, ...reports]);
    setShowNew(false);
    setTimeout(()=>openReportFn(newRep), 80);
  };

  return (
    <>
      <TopNav current="Projects"/>
      <div className="page" data-screen-label={view === 'browse' ? '01 Browse' : '02 Editor'}>
        {view === 'browse' && <Browse reports={reports} onOpen={openReportFn} onNew={()=>setShowNew(true)}/>}
        {view === 'editor' && openReport && <Editor report={openReport} onBack={()=>setView('browse')}/>}
      </div>
      {showNew && <NewReportModal onClose={()=>setShowNew(false)} onCreate={createReport}/>}
      <Tweaks tweaks={tweaks} onChange={updateTweaks} visible={tweakVisible}/>
    </>
  );
}

ReactDOM.createRoot(document.getElementById('root')).render(<App/>);
