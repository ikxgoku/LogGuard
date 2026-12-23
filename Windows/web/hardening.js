// Only the bundled sample is accepted. This UI has no agent or network input.
function createHardeningReview(el) {
  'use strict';
  const english = document.documentElement.lang === 'en';
  const tr = (en, es) => english ? en : es;
  const sample = JSON.parse(el('hardeningData').textContent);
  const rows = english ? sample.findings : sample.hallazgos.map(item => ({
    id: item.id,
    category: {puertos:'ports', red:'network', persistencia:'persistence', secretos:'secrets'}[item.categoria],
    severity: {critica:'critical', revisar:'review', seguro:'safe'}[item.nivel],
    title: item.titulo, detail: item.detalle, recommendations: item.recomendaciones
  }));
  const levels = {
    critical: [tr('Critical alert','Alerta crítica'), 'tone3'],
    review: [tr('Review','Revisar'), 'tone2'],
    safe: [tr('Safe','Seguro'), 'tone1']
  };
  const categories = {
    ports: [tr('Listening ports and services','Puertos y servicios en escucha'), 'M3 4h18v6H3zM3 14h18v6H3zM6 7h1M6 17h1'],
    network: [tr('Network and DNS hygiene','Higiene de red y DNS'), 'M9 2h6v6H9zM3 16h6v6H3zM15 16h6v6h-6zM12 8v4M6 16v-4h12v4'],
    persistence: [tr('Basic persistence','Persistencia básica'), 'M3 11a9 9 0 1 1 2 7M3 5v6h6M12 7v5l3 2'],
    secrets: [tr('Locally exposed secrets','Secretos expuestos en local'), 'M5 10h14v11H5zM8 10V7a4 4 0 1 1 8 0v3M12 14v3']
  };
  const ordered = Object.keys(levels).flatMap(key => rows.filter(row => row.severity === key));
  const category = el('categoryFilter');
  let severity = 'all';
  const node = (tag, cls, text) => {
    const n = document.createElement(tag);
    if (cls) n.className = cls;
    if (text !== undefined) n.textContent = text;
    return n;
  };
  function icon(path) {
    const ns = 'http://www.w3.org/2000/svg';
    const svg = document.createElementNS(ns, 'svg');
    const line = document.createElementNS(ns, 'path');
    svg.setAttribute('viewBox', '0 0 24 24');
    svg.setAttribute('aria-hidden', 'true');
    line.setAttribute('d', path);
    svg.append(line);
    return svg;
  }
  function download(name, type, content) {
    const link = node('a');
    const url = URL.createObjectURL(new Blob([content], {type: type + ';charset=utf-8'}));
    link.href = url;
    link.download = name;
    document.body.append(link);
    link.click();
    link.remove();
    setTimeout(() => URL.revokeObjectURL(url), 1500);
  }
  function card(item, plan) {
    const [label, tone] = levels[item.severity];
    const [group, path] = categories[item.category];
    const box = node('article', 'finding ' + tone);
    box.dataset.id = item.id;
    const meta = node('div', 'findingMeta');
    const badge = node('span', 'category');
    badge.append(icon(path), group);
    meta.append(badge, node('span', 'risk', label));
    box.append(meta, node('h3', '', item.title));
    if (plan) {
      for (const step of item.recommendations) {
        const line = node('label', 'task');
        const check = node('input');
        check.type = 'checkbox';
        check.autocomplete = 'off';
        line.append(check, node('span', '', step));
        box.append(line);
      }
    } else {
      const more = node('details');
      const list = node('ol');
      for (const step of item.recommendations) list.append(node('li', '', step));
      more.append(node('summary', '', tr('Recommended steps', 'Pasos recomendados')), list);
      box.append(node('p', '', item.detail), more);
    }
    return box;
  }
  function filter() {
    for (const button of el('levelFilters').children) {
      button.setAttribute('aria-pressed', String(button.dataset.level === severity));
    }
    let count = 0;
    for (const [i, box] of Array.from(el('findingList').children).entries()) {
      const row = ordered[i];
      box.hidden = (severity !== 'all' && row.severity !== severity) ||
        (category.value !== 'all' && category.value !== row.category);
      if (!box.hidden) count++;
    }
    el('findingCount').textContent = tr(
      'Showing ' + count + ' of ' + rows.length + ' checks',
      'Se muestran ' + count + ' de ' + rows.length + ' comprobaciones'
    );
    el('noResults').hidden = count !== 0;
  }
  function clearFilters() {
    severity = 'all';
    category.value = 'all';
    filter();
  }
  function updateProgress() {
    const list = el('planList');
    const total = list.querySelectorAll('input').length;
    const done = list.querySelectorAll('input:checked').length;
    el('planMeter').max = total;
    el('planMeter').value = done;
    el('checkedTotal').textContent = done + ' / ' + total + tr(' steps checked',' pasos marcados');
  }
  function switchView(plan) {
    if (plan && !el('planList').childElementCount) {
      el('planList').replaceChildren(...ordered.map(item => card(item, true)));
      updateProgress();
    }
    el('remediationPlan').hidden = !plan;
    el('auditFindings').hidden = plan;
    el(plan ? 'planTitle' : 'findingsTitle').focus({preventScroll:true});
    window.scrollTo(0,0);
  }
  function open() {
    const groups = Object.keys(categories);
    el('coverageLabel').textContent = tr(
      groups.length + ' categories · The plan includes all checks.',
      groups.length + ' categorías · El plan incluye todas las comprobaciones.'
    );
    category.replaceChildren(new Option(tr('All categories','Todas las categorías'), 'all'));
    for (const key of groups) category.add(new Option(categories[key][0], key));
    el('levelFilters').replaceChildren();
    for (const [key, [label, tone]] of Object.entries({all:[tr('All checks','Todas'),'tone0'], ...levels})) {
      const b = node('button', tone);
      const count = key === 'all' ? rows.length : rows.filter(row => row.severity === key).length;
      b.dataset.level = key;
      b.append(node('b', '', count), node('span', '', label));
      b.onclick = () => { severity = key; filter(); };
      el('levelFilters').append(b);
    }
    el('findingList').replaceChildren(...ordered.map(item => card(item, false)));
    clearFilters();
    el('hardeningTitle').focus({preventScroll:true});
  }
  function reset() {
    el('remediationPlan').hidden = true;
    el('auditFindings').hidden = false;
    for (const id of ['planList','findingList','levelFilters','checkedTotal','findingCount','categoryFilter']) {
      el(id).replaceChildren();
    }
    el('planMeter').value = 0;
  }
  category.onchange = filter;
  el('resetFindings').onclick = clearFilters;
  el('generatePlan').onclick = () => switchView(true);
  el('backToFindings').onclick = () => switchView(false);
  el('planList').onchange = updateProgress;
  el('downloadAudit').onclick = () => download(
    tr('audit-example.json','auditoria-ejemplo.json'), 'application/json',
    JSON.stringify(sample, null, 2) + '\n'
  );
  el('savePlan').onclick = () => {
    const lines = ['LogGuard · ' + tr('Sample remediation plan','Plan de remediación de ejemplo'),
      tr('SIMULATION — No device was scanned or changed.', 'SIMULACIÓN — No se analizó ni modificó ningún equipo.')];
    const boxes = el('planList').querySelectorAll('input');
    let i = 0;
    for (const item of ordered) {
      lines.push('', levels[item.severity][0] + ' · ' + item.title);
      for (const step of item.recommendations) lines.push((boxes[i++].checked ? '[x] ' : '[ ] ') + step);
    }
    download(tr('LogGuard-sample-plan.txt','LogGuard-plan-ejemplo.txt'), 'text/plain', lines.join('\r\n'));
  };
  return {open, reset};
}
