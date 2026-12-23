
const API = '';
let token = localStorage.getItem('cib_token') || '';
let currentUser = null;
let currentEntity = 'employees';
let editingId = null;

const entities = {
  employees: {
    title: 'Сотрудники', endpoint: '/api/employees',
    columns: ['id','fullName','position','email','phone','hiredAt'],
    fields: [
      {name:'fullName', label:'ФИО', required:true},
      {name:'position', label:'Должность', required:true},
      {name:'email', label:'Email', required:true, type:'email'},
      {name:'phone', label:'Телефон'},
      {name:'hiredAt', label:'Дата приема', type:'date'}
    ]
  },
  assets: {
    title:'Активы', endpoint:'/api/assets',
    columns:['id','name','type','criticality','ipAddress','ownerEmployeeId'],
    fields:[
      {name:'name',label:'Название',required:true},
      {name:'type',label:'Тип',required:true, options:['Сервер','Рабочая станция','Сетевое устройство','Приложение','База данных','Другое']},
      {name:'criticality',label:'Критичность',required:true, options:['low','medium','high','critical']},
      {name:'ipAddress',label:'IP-адрес'},
      {name:'description',label:'Описание',type:'textarea'},
      {name:'ownerEmployeeId',label:'ID владельца (сотрудник)',type:'number'}
    ]
  },
  vulnerabilities: {
    title:'Уязвимости', endpoint:'/api/vulnerabilities',
    columns:['id','assetId','title','cveId','severity','status','discoveredAt'],
    fields:[
      {name:'assetId',label:'ID актива',required:true,type:'number'},
      {name:'title',label:'Название',required:true},
      {name:'cveId',label:'CVE'},
      {name:'description',label:'Описание',type:'textarea'},
      {name:'severity',label:'Критичность',required:true, options:['low','medium','high','critical']},
      {name:'status',label:'Статус',options:['open','in_progress','resolved','accepted']},
      {name:'discoveredAt',label:'Дата обнаружения',type:'date'},
      {name:'resolvedAt',label:'Дата устранения',type:'date'}
    ],
    statusEndpoint:id=>`/api/vulnerabilities/${id}/status`, statuses:['open','in_progress','resolved','accepted']
  },
  incidents: {
    title:'Инциденты', endpoint:'/api/incidents',
    columns:['id','assetId','responsibleEmployeeId','title','severity','status','createdAt'],
    fields:[
      {name:'assetId',label:'ID актива',required:true,type:'number'},
      {name:'responsibleEmployeeId',label:'ID ответственного',type:'number'},
      {name:'title',label:'Название',required:true},
      {name:'description',label:'Описание',type:'textarea'},
      {name:'severity',label:'Критичность',required:true, options:['low','medium','high','critical']},
      {name:'status',label:'Статус',options:['new','investigating','contained','resolved','closed']}
    ],
    statusEndpoint:id=>`/api/incidents/${id}/status`, statuses:['new','investigating','contained','resolved','closed']
  },
  measures: {
    title:'Меры', endpoint:'/api/measures',
    columns:['id','vulnerabilityId','responsibleEmployeeId','title','priority','status','dueDate'],
    fields:[
      {name:'vulnerabilityId',label:'ID уязвимости',required:true,type:'number'},
      {name:'responsibleEmployeeId',label:'ID исполнителя',type:'number'},
      {name:'title',label:'Название',required:true},
      {name:'description',label:'Описание',type:'textarea'},
      {name:'priority',label:'Приоритет',required:true, options:['low','medium','high']},
      {name:'status',label:'Статус',options:['planned','in_progress','done']},
      {name:'dueDate',label:'Срок',type:'date'},
      {name:'completedAt',label:'Дата выполнения',type:'date'}
    ],
    statusEndpoint:id=>`/api/measures/${id}/status`, statuses:['planned','in_progress','done']
  },
  'access-requests': {
    title:'Заявки на доступ', endpoint:'/api/access-requests',
    columns:['id','employeeId','assetId','accessLevel','status','createdAt'],
    fields:[
      {name:'employeeId',label:'ID сотрудника',required:true,type:'number'},
      {name:'assetId',label:'ID актива',required:true,type:'number'},
      {name:'approverEmployeeId',label:'ID согласующего',type:'number'},
      {name:'accessLevel',label:'Уровень доступа',required:true, options:['read','write','admin']},
      {name:'status',label:'Статус',options:['pending','approved','rejected','revoked']},
      {name:'reason',label:'Причина',type:'textarea'}
    ],
    statusEndpoint:id=>`/api/access-requests/${id}/status`, statuses:['pending','approved','rejected','revoked']
  },
  'security-audits': {
    title:'Аудиты', endpoint:'/api/security-audits',
    columns:['id','assetId','auditorEmployeeId','title','auditType','status','result'],
    fields:[
      {name:'assetId',label:'ID актива',required:true,type:'number'},
      {name:'auditorEmployeeId',label:'ID аудитора',type:'number'},
      {name:'title',label:'Название',required:true},
      {name:'auditType',label:'Тип',required:true, options:['planned','unscheduled','external']},
      {name:'status',label:'Статус',options:['planned','in_progress','completed','canceled']},
      {name:'plannedDate',label:'Плановая дата',type:'date',required:true},
      {name:'completedDate',label:'Дата завершения',type:'date'},
      {name:'result',label:'Результат',options:['','passed','violations_found']},
      {name:'notes',label:'Примечания',type:'textarea'}
    ],
    statusEndpoint:id=>`/api/security-audits/${id}/status`, statuses:['planned','in_progress','completed','canceled'], auditResult:true
  },
  users: {
    title:'Пользователи (администрирование)', endpoint:'/api/users', adminOnly:true,
    columns:['id','fullName','email','phone','role','createdAt'],
    fields:[] // special
  }
};

function el(id){ return document.getElementById(id); }
function show(id, on){ el(id).classList.toggle('hidden', !on); }
function setMsg(text, isErr){ el('message').textContent = isErr?'':text; el('error').textContent = isErr?text:''; el('message').style.display=text&&!isErr?'block':'none'; el('error').style.display=text&&isErr?'block':'none'; }
function authHeaders(){ return token ? { 'Authorization':'Bearer '+token, 'Content-Type':'application/json' } : {'Content-Type':'application/json'}; }
async function apiFetch(url, opts={}){
  opts.headers = Object.assign({}, authHeaders(), opts.headers||{});
  const res = await fetch(url, opts);
  const text = await res.text();
  let data = null; try{ data = text?JSON.parse(text):null; }catch{ data = text; }
  if(!res.ok){
    const msg = data && (data.detail||data.title) ? (data.title+': '+data.detail) : ('Ошибка '+res.status);
    throw new Error(msg);
  }
  return data;
}

function showLogin(){ show('auth-box',true); show('app-box',false); el('login-form').classList.remove('hidden'); el('register-form').classList.add('hidden'); el('tab-login').classList.add('active'); el('tab-register').classList.remove('active'); }
function showRegister(){ show('auth-box',true); show('app-box',false); el('login-form').classList.add('hidden'); el('register-form').classList.remove('hidden'); el('tab-login').classList.remove('active'); el('tab-register').classList.add('active'); }
function showApp(){ show('auth-box',false); show('app-box',true); el('user-title').textContent = currentUser.fullName + ' ('+currentUser.role+')'; el('user-meta').textContent = currentUser.email + (currentUser.phone? ' | '+currentUser.phone : ''); document.querySelectorAll('.admin-only').forEach(b=>b.style.display = currentUser.role==='admin' ? '' : 'none'); renderEntity(currentEntity); }

el('tab-login').onclick = showLogin;
el('tab-register').onclick = showRegister;
el('logout-btn').onclick = async ()=>{ try{ await apiFetch('/api/auth/logout',{method:'POST'});}catch{} token=''; currentUser=null; localStorage.removeItem('cib_token'); localStorage.removeItem('cib_user'); showLogin(); };

el('login-form').onsubmit = async (e)=>{
  e.preventDefault(); el('login-error').style.display='none';
  try{
    const data = await apiFetch('/api/auth/login',{method:'POST', body: JSON.stringify({email:el('login-email').value.trim(), password:el('login-password').value})});
    token = data.token; currentUser = data.user; localStorage.setItem('cib_token', token); localStorage.setItem('cib_user', JSON.stringify(currentUser));
    el('login-password').value=''; showApp();
  }catch(err){ el('login-error').textContent = err.message; el('login-error').style.display='block'; }
};

el('register-form').onsubmit = async (e)=>{
  e.preventDefault(); el('register-error').style.display='none';
  try{
    const data = await apiFetch('/api/auth/register',{method:'POST', body: JSON.stringify({
      email:el('reg-email').value.trim(), password:el('reg-password').value, confirmPassword:el('reg-confirm').value,
      fullName:el('reg-name').value.trim(), phone:el('reg-phone').value.trim(), role:el('reg-role').value
    })});
    token = data.token; currentUser = data.user; localStorage.setItem('cib_token', token); localStorage.setItem('cib_user', JSON.stringify(currentUser));
    showApp();
  }catch(err){ el('register-error').textContent = err.message; el('register-error').style.display='block'; }
};

document.querySelectorAll('#entity-tabs .tab').forEach(btn=>{
  btn.onclick = ()=>{ currentEntity = btn.dataset.entity; document.querySelectorAll('#entity-tabs .tab').forEach(b=>b.classList.toggle('active', b===btn)); renderEntity(currentEntity); };
});

function renderForm(entityKey, item=null){
  const cfg = entities[entityKey];
  const form = el('entity-form'); form.innerHTML=''; editingId = item?item.id:null;
  el('form-title').textContent = (editingId? 'Изменить #'+editingId : 'Создать') + ' — ' + cfg.title;
  if(entityKey==='users'){
    form.innerHTML = '<p class="muted">Администратор может менять роль и удалять пользователей в таблице.</p>';
    el('save-btn').style.display='none'; el('reset-btn').style.display='none';
    return;
  }
  el('save-btn').style.display=''; el('reset-btn').style.display='';
  cfg.fields.forEach(f=>{
    const wrap = document.createElement('div');
    const lab = document.createElement('label'); lab.textContent = f.label + (f.required?' *':''); wrap.appendChild(lab);
    let input;
    if(f.options){
      input = document.createElement('select');
      const empty = document.createElement('option'); empty.value=''; empty.textContent='—'; input.appendChild(empty);
      f.options.forEach(o=>{ const op=document.createElement('option'); op.value=o; op.textContent=o||'—'; input.appendChild(op); });
    } else if(f.type==='textarea') { input = document.createElement('textarea'); input.rows=3; }
    else { input = document.createElement('input'); input.type=f.type||'text'; }
    input.id = 'field-'+f.name; input.name=f.name;
    let val = item ? item[f.name] : '';
    if(val === null || val === undefined) val='';
    if(f.type==='date' && val) val = String(val).substring(0,10);
    input.value = val;
    wrap.appendChild(input); form.appendChild(wrap);
  });
  if(cfg.statusEndpoint && editingId){
    const wrap=document.createElement('div'); wrap.className='status-box';
    wrap.innerHTML='<label>Быстрая смена статуса</label>';
    const row=document.createElement('div'); row.className='row gap';
    const sel=document.createElement('select'); sel.id='status-select';
    cfg.statuses.forEach(s=>{ const o=document.createElement('option'); o.value=s; o.textContent=s; if(item && item.status===s) o.selected=true; sel.appendChild(o); });
    const btn=document.createElement('button'); btn.type='button'; btn.className='secondary-btn'; btn.textContent='Сменить статус';
    btn.onclick=async()=>{
      try{
        const payload={status:sel.value};
        if(cfg.auditResult){ const r = prompt('Результат аудита (passed/violations_found) или пусто:', item.result||''); if(r!==null && r!=='') payload.result=r; }
        await apiFetch(cfg.statusEndpoint(editingId), {method:'PATCH', body: JSON.stringify(payload)});
        setMsg('Статус обновлен'); await loadEntity(currentEntity);
      }catch(err){ setMsg(err.message,true); }
    };
    row.appendChild(sel); row.appendChild(btn); wrap.appendChild(row); form.appendChild(wrap);
  }
}

function collectForm(entityKey){
  const cfg = entities[entityKey]; const body={};
  cfg.fields.forEach(f=>{
    const elv = document.getElementById('field-'+f.name); if(!elv) return;
    let v = elv.value;
    if(v==='') { body[f.name]=null; return; }
    if(f.type==='number') body[f.name]=Number(v);
    else body[f.name]=v;
  });
  return body;
}

async function loadEntity(entityKey){
  const cfg = entities[entityKey];
  setMsg('',false);
  try{
    const items = await apiFetch(cfg.endpoint);
    renderTable(entityKey, Array.isArray(items)?items:[]);
  }catch(err){ setMsg(err.message,true); renderTable(entityKey, []); }
}

function renderTable(entityKey, items){
  const cfg = entities[entityKey];
  const head = el('table-head'); const body = el('table-body'); head.innerHTML=''; body.innerHTML='';
  cfg.columns.forEach(c=>{ const th=document.createElement('th'); th.textContent=c; head.appendChild(th); });
  const thA=document.createElement('th'); thA.textContent='Действия'; head.appendChild(thA);
  items.forEach(item=>{
    const tr=document.createElement('tr');
    cfg.columns.forEach(c=>{ const td=document.createElement('td'); let v=item[c]; if(v===null||v===undefined) v=''; td.textContent=String(v); tr.appendChild(td); });
    const td=document.createElement('td'); td.className='actions';
    if(entityKey==='users'){
      if(currentUser && currentUser.role==='admin'){
        const roleBtn=document.createElement('button'); roleBtn.className='small-btn'; roleBtn.textContent='Роль'; roleBtn.onclick=async()=>{
          const role = prompt('Новая роль (admin/manager):', item.role||'manager'); if(!role) return;
          try{ await apiFetch(`/api/users/${item.id}/role`,{method:'PATCH', body:JSON.stringify({role})}); setMsg('Роль обновлена'); loadEntity('users'); }catch(err){ setMsg(err.message,true);} };
        const delBtn=document.createElement('button'); delBtn.className='small-btn danger'; delBtn.textContent='Удалить'; delBtn.onclick=async()=>{
          if(!confirm('Удалить пользователя '+item.email+'?')) return;
          try{ await apiFetch(`/api/users/${item.id}`,{method:'DELETE'}); setMsg('Пользователь удален'); loadEntity('users'); }catch(err){ setMsg(err.message,true);} };
        td.appendChild(roleBtn); td.appendChild(delBtn);
      } else { td.textContent='—'; }
    } else {
      const editBtn=document.createElement('button'); editBtn.className='small-btn'; editBtn.textContent='Изменить'; editBtn.onclick=()=>{ renderForm(entityKey,item); window.scrollTo({top:0,behavior:'smooth'}); };
      const delBtn=document.createElement('button'); delBtn.className='small-btn danger'; delBtn.textContent='Удалить'; delBtn.onclick=async()=>{
        if(!confirm('Удалить запись #'+item.id+'?')) return;
        try{ await apiFetch(`${cfg.endpoint}/${item.id}`,{method:'DELETE'}); setMsg('Удалено'); loadEntity(entityKey); if(editingId===item.id) renderForm(entityKey,null);}catch(err){ setMsg(err.message,true);} };
      td.appendChild(editBtn); td.appendChild(delBtn);
    }
    tr.appendChild(td); body.appendChild(tr);
  });
  if(items.length===0){ const tr=document.createElement('tr'); const td=document.createElement('td'); td.colSpan=cfg.columns.length+1; td.textContent='Нет данных'; tr.appendChild(td); body.appendChild(tr); }
}

async function renderEntity(entityKey){
  currentEntity = entityKey;
  const cfg = entities[entityKey];
  if(cfg.adminOnly && (!currentUser || currentUser.role!=='admin')){ setMsg('Доступ только для администратора', true); return; }
  el('list-title').textContent = cfg.title;
  el('entity-hint').textContent = entityKey==='users' ? 'Админ-функции: просмотр пользователей, смена роли, удаление пользователей.' : 'Можно создавать, редактировать, удалять записи. Для сущностей со статусом доступна быстрая смена статуса.';
  renderForm(entityKey, null);
  await loadEntity(entityKey);
}

el('entity-form').onsubmit = async (e)=>{
  e.preventDefault(); const cfg = entities[currentEntity]; if(currentEntity==='users') return;
  try{
    const payload = collectForm(currentEntity);
    if(editingId){ await apiFetch(`${cfg.endpoint}/${editingId}`, {method:'PUT', body: JSON.stringify(payload)}); setMsg('Запись обновлена'); }
    else { await apiFetch(cfg.endpoint, {method:'POST', body: JSON.stringify(payload)}); setMsg('Запись создана'); }
    renderForm(currentEntity,null); await loadEntity(currentEntity);
  }catch(err){ setMsg(err.message,true); }
};

el('reset-btn').onclick = ()=>renderForm(currentEntity,null);
el('refresh-btn').onclick = ()=>loadEntity(currentEntity);

(async function init(){
  // restore session
  const savedUser = localStorage.getItem('cib_user');
  if(token && savedUser){
    try{ currentUser = JSON.parse(savedUser); /* verify token */ currentUser = await apiFetch('/api/auth/me'); localStorage.setItem('cib_user', JSON.stringify(currentUser)); showApp(); return; }catch{ token=''; currentUser=null; localStorage.removeItem('cib_token'); localStorage.removeItem('cib_user'); }
  }
  showLogin();
})();
