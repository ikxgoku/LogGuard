(()=>{
  'use strict';
  const el=id=>document.getElementById(id);
  const hardening=createHardeningReview(el);
  const services=JSON.parse(el('catalog').textContent);
  const labels=['Pendiente','En orden','Revisar','Alerta crítica'];
  const response=[...document.querySelectorAll('#lgHub .answer')];
  const normalPrivacy=el('privacyLine').textContent;
  function empty(s){return {pos:0,values:s.checks.map(()=>0)}}
  let current=0,records=[],summary=false;
  const state=()=>records[current];
  const buttons=services.map((s,i)=>{
    const b=document.createElement('button');
    b.textContent=s.name;
    b.onclick=()=>{current=i;summary=false;draw()};
    el('services').append(b);
    return b;
  });
  function show(mode){
    el('pc').hidden=mode!=='pc';
    el('lgHub').hidden=mode==='pc';
    el('chooseMode').hidden=mode!=='menu';
    el('versionTag').hidden=mode!=='menu';
    el('auditMode').hidden=mode!=='account';
    el('toModes').hidden=mode!=='account' && mode!=='hardening';
    el('hardening').hidden=mode!=='hardening';
    if(mode==='hardening')hardening.open();
    else hardening.reset();
    el('privacyLine').textContent=mode==='account'?'No introduzcas contraseñas ni códigos. Al salir del modo se borran las respuestas de todos los servicios.':normalPrivacy;
    if(mode==='account'){
      current=0;summary=false;records=services.map(empty);draw();
    }else{
      records=[];current=0;summary=false;
      el('points').replaceChildren();el('reportList').replaceChildren();
      for(const id of ['hintText','hintTitle','auditStatus','auditCount','stepBadge','checkWhere','checkTitle','auditHint'])el(id).textContent='';
      el('filled').style.width='0%';
      el('nextStep').onclick=null;
      buttons.forEach(b=>b.removeAttribute('aria-pressed'));
      el('mobileStep').replaceChildren();response.forEach(b=>b.removeAttribute('aria-pressed'));
    }
    window.scrollTo(0,0);
  }
  el('pcMode').onclick=()=>show('pc');
  el('accountMode').onclick=()=>show('account');
  el('hardeningMode').onclick=()=>show('hardening');
  el('toModes').onclick=()=>show('menu');
  el('pcBack').onclick=()=>{clearData();show('menu')};
  function navigate(i,report=false){
    summary=report;state().pos=i;draw();
    el('checkTitle').focus({preventScroll:true});
    if(innerWidth<780)el('auditCard').scrollIntoView({block:'start'});
  }
  function mark(value){state().values[state().pos]=value;draw()}
  response.forEach((button,i)=>button.onclick=()=>mark(i+1));
  el('mobileStep').onchange=e=>navigate(Number(e.target.value));
  el('summaryBtn').onclick=()=>navigate(state().pos,true);
  el('undo').onclick=()=>mark(0);
  el('newReview').onclick=()=>{
    if(confirm('¿Borrar solo las respuestas de '+services[current].name+' y empezar otra revisión?')){
      records[current]=empty(services[current]);summary=false;draw();
    }
  };
  function draw(){
    const s=services[current],{values,pos}=state(),n=values.length,item=s.checks[pos];
    const levels=values.map((v,i)=>v===3&&s.checks[i].weak?2:v);
    const done=values.filter(Boolean).length;
    const score=levels.includes(3)?3:levels.includes(2)?2:done<n?0:1;
    const priority=[3,2,0].map(level=>levels.indexOf(level)).find(i=>i!==-1);
    const advice=i=>values[i]===3?s.checks[i].action:
      values[i]===2?'Confirma los datos en la app oficial o con el soporte del proveedor. Si faltan datos, deja esta comprobación en revisión.':
      values[i]===1?'Marcado según tu revisión. Si algo cambia, puedes corregir la respuesta.':
      'Elige la opción que corresponda tras revisar el servicio. Si no puedes comprobarlo, marca Tengo dudas.';
    buttons.forEach((b,i)=>b.setAttribute('aria-pressed',String(i===current)));
    el('auditHint').textContent=s.hint;
    el('auditStatus').className='tone'+score;
    el('auditStatus').textContent=[done?'Revisión incompleta':'Sin revisar','Sin alertas declaradas','Revisar','Alerta crítica'][score];
    el('auditCount').textContent=done+' de '+n+' comprobaciones';
    el('filled').style.width=100*done/n+'%';
    el('newReview').disabled=!done;
    el('points').replaceChildren();el('mobileStep').replaceChildren();
    s.checks.forEach((step,i)=>{
      const b=document.createElement('button'),icon=document.createElement('span');
      icon.textContent=[i+1,'✓','?','!'][levels[i]];
      icon.className='tone'+levels[i];
      b.setAttribute('aria-label',step.title+' · '+labels[levels[i]]);
      b.append(icon,step.title);
      b.onclick=()=>navigate(i);
      if(i===pos&&!summary)b.setAttribute('aria-current','step');
      el('points').append(b);
      el('mobileStep').add(new Option(step.title+' · '+labels[levels[i]],String(i),false,i===pos));
    });
    if(summary){
      const title=new Option('Resumen de tu revisión','',false,true);
      title.disabled=true;
      el('mobileStep').add(title,0);
    }
    el('summaryBtn').hidden=el('responseBox').hidden=el('hintBox').hidden=summary;
    el('undo').hidden=summary||!values[pos];
    el('nextStep').hidden=summary&&score===1;
    el('reportList').replaceChildren();
    el('nextStep').onclick=()=>summary?navigate(priority??0):navigate(pos===n-1?pos:pos+1,pos===n-1);
    if(summary){
      el('nextStep').textContent='Ver prioridad →';
      el('stepBadge').textContent=s.name;
      el('checkTitle').textContent='Resumen de tu revisión';
      el('checkWhere').textContent='Las alertas se basan en tus respuestas. LogGuard no ha leído la cuenta. Un resultado sin alertas no garantiza que esté protegida.';
      for(const level of [3,2,0,1]){
        levels.forEach((v,i)=>{
          if(v!==level)return;
          const box=document.createElement('div'),h=document.createElement('b'),p=document.createElement('p'),b=document.createElement('button');
          box.className='guide tone'+v;
          h.className='reason';h.textContent=labels[v]+' · '+s.checks[i].title;
          p.textContent=v===0?'Falta comprobar este punto.':advice(i);
          b.textContent='Volver a este paso';b.onclick=()=>navigate(i);
          box.append(h,p,b);el('reportList').append(box);
        });
      }
      return;
    }
    el('stepBadge').textContent='PASO '+(pos+1)+' / '+item.title.toUpperCase();
    el('checkTitle').textContent=item.question;
    el('checkWhere').textContent=item.where;
    response[2].textContent=item.weak?'Sin activar':'No lo reconozco';
    response[2].className='answer tone'+(item.weak?2:3);
    response.forEach((button,i)=>button.setAttribute('aria-pressed',String(values[pos]===i+1)));
    el('hintBox').className='guide tone'+levels[pos];
    el('hintTitle').textContent=labels[levels[pos]];
    el('hintText').textContent=advice(pos);
    el('nextStep').textContent=pos===n-1?'Ver resumen →':'Siguiente →';
  }
  window.addEventListener('pagehide',()=>{
    if(!el('pc').hidden){
      el('pick').close();
      el('reports').close();
      clearData();
    }
    show('menu');
  });
})();
