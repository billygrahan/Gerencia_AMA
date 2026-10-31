import {activeInMonth,dateKey,monthLabel,money,escapeHtml} from './ui.js';

export async function renderCalendar(target,state){
  const year=Number(state.month.slice(0,4)),admin=state.isTreasurer;
  const monthDebits=state.debits.filter(d=>monthKey(d)===state.month);
  const yearDebits=state.debits.filter(d=>String(d.mesReferencia||d.dataCriacao).slice(0,4)===String(year));
  const paid=yearDebits.filter(isPaid),pending=yearDebits.filter(d=>!isPaid(d)&&!isRejected(d));
  const monthPaid=monthDebits.filter(isPaid),monthPending=monthDebits.filter(d=>!isPaid(d)&&!isRejected(d));
  const confirmed=paid.reduce((sum,d)=>sum+Number(d.valor),0);
  const uniqueMembers=new Set(yearDebits.map(d=>d.usuarioId)).size;
  const stats=admin?[
    ['Tipos cadastrados',state.types.length,'Campanhas no sistema','▦'],
    [`Pagas em ${year}`,paid.length,`${money(confirmed)} confirmados`,'✓'],
    ['Pendentes',pending.length,'Aguardando comprovante ou conferência','◷'],
    ['Membros com lançamentos',uniqueMembers,`De ${state.users.length} cadastrados`,'♙']
  ]:[
    ['Tipos cadastrados',state.types.length,'Campanhas da igreja','▦'],
    [`Minhas doações`,yearDebits.length,`No ano ${year}`,'♧'],
    ['Em aberto',pending.length,'Aguardando análise','◷'],
    ['Valor confirmado',money(confirmed),'Doações aprovadas','✓']
  ];
  const selectedDate=new Date(year,Number(state.month.slice(5,7))-1,1,12);
  const monthOptions=Array.from({length:37},(_,i)=>{
    const optionDate=new Date(selectedDate.getFullYear(),selectedDate.getMonth()+i-18,1,12);
    const key=`${optionDate.getFullYear()}-${String(optionDate.getMonth()+1).padStart(2,'0')}`;
    return `<option value="${key}" ${key===state.month?'selected':''}>${monthLabel(key)}</option>`;
  }).join('');
  target.innerHTML=`<div class="grid stats">${stats.map(([title,value,hint,icon])=>`<article class="stat"><span class="stat-icon">${icon}</span><div class="stat-label">${title}</div><div class="stat-value">${value}</div><div class="stat-hint">${hint}</div></article>`).join('')}</div>${admin?`<section class="admin-shortcuts"><button data-go="donations"><span>♧</span><strong>Revisar doações</strong><small>Comprovantes e pendências</small><b>›</b></button><button data-go="types"><span>✳</span><strong>Campanhas</strong><small>Valores, período e membros</small><b>›</b></button><button data-go="users"><span>♙</span><strong>Membros</strong><small>Cadastros e perfis de acesso</small><b>›</b></button></section>`:''}<section class="panel current-month-panel"><div class="panel-head"><div><h2 class="panel-title">Competência selecionada</h2><div class="panel-note">Use o filtro para navegar entre os meses sem carregar um calendário anual.</div></div><div class="month-filter"><label for="calendarMonth">Mês</label><select class="select" id="calendarMonth">${monthOptions}</select></div></div><div class="current-month-summary"><div><strong>${monthLabel(state.month)}</strong><span>${monthDebits.length} lançamento(s)</span></div><div class="month-summary-values"><span><b>${monthPaid.length}</b> pagas</span><span><b>${monthPending.length}</b> pendentes</span><span><b>${money(monthPaid.reduce((sum,d)=>sum+Number(d.valor),0))}</b> confirmados</span></div></div><div class="calendar" id="calendarGrid"></div><div class="panel-actions"><button class="btn secondary" id="seeAll">${admin?'Ver doações':'Ver minhas doações'}</button></div></section>`;
  target.querySelectorAll('[data-go]').forEach(button=>button.onclick=()=>window.amaGo(button.dataset.go));
  const grid=target.querySelector('#calendarGrid');
  const month=state.month,records=monthDebits;
  const items=state.types.map(type=>{
      const donations=records.filter(d=>d.tipoDoacaoId===type.id),done=donations.filter(isPaid).length,wait=donations.filter(d=>!isPaid(d)&&!isRejected(d)).length;
      let label,cls,description;
      if(activeInMonth(type,month)){
        cls=donations.length?'pending':'open';
        if(admin){const recipients=type.todosUsuarios?state.users.length:(type.usuariosIds||[]).length;label=donations.length?`${done} pago · ${wait} pend.`:`${recipients} usuário(s)`;description=`Disponível para ${recipients} usuário(s); ${done} pago(s) e ${wait} pendente(s)`;}
        else{label=donations.length?`${done} pago · ${wait} pend.`:'aberta';description=donations.length?`${done} pagamento(s) aprovado(s), ${wait} pendente(s)`:'Aberta, ainda sem lançamento';}
      }
      else{cls='closed';label=month<dateKey(type.mesAbertura||type.dataCriacao)?'não abriu':'encerrada';description=label==='não abriu'?'Ainda não está aberta neste mês':'Campanha encerrada';}
      return `<div class="month-item" title="${escapeHtml(type.nome)}: ${description}"><i class="dot ${cls}"></i><span class="month-type-name">${escapeHtml(type.nome)}</span><span class="month-state ${cls}">${label}</span></div>`;
    });
  grid.innerHTML=`<div class="month-card current selected-month-card"><div class="month-top"><span class="month-name">${monthLabel(month)}</span><span class="month-count">${records.length} lanç.</span></div><div class="month-items">${items.join('')||'<div class="month-empty">Nenhum tipo cadastrado</div>'}</div></div>`;
  target.querySelector('#calendarMonth').onchange=event=>{state.month=event.target.value;document.querySelector('#monthPicker').value=state.month;window.amaGo('calendar')};
  target.querySelector('#seeAll').onclick=()=>window.amaGo('donations');
}

const isPaid=d=>String(d.status)==='2'||String(d.status).toLowerCase()==='pago';
const isRejected=d=>String(d.status)==='3'||String(d.status).toLowerCase()==='rejeitado';
const monthKey=d=>String(d.mesReferencia||d.dataCriacao).slice(0,7);
