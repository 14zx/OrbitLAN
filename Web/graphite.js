const $=s=>document.querySelector(s),root=$('main'),paths={plus:'M12 5v14M5 12h14',copy:'M8 8h12v13H8z M15 5V3H4v12h1',user:'M15 20v-1a5 5 0 0 0-5-5H7a5 5 0 0 0-5 5v1 M12 7a3.5 3.5 0 1 1-7 0 3.5 3.5 0 1 1 7 0 M19 8v6m-3-3h6',room:'M3 9l9-7 9 7v12h-6v-8H9v8H3z',link:'M9 15l6-6 M10 7l3-3a5 5 0 0 1 7 7l-3 3 M14 17l-3 3a5 5 0 0 1-7-7l3-3',exit:'M10 3H4v18h6M10 12h12l-5-5m5 5-5 5',world:'M22 12a10 10 0 1 1-20 0 10 10 0 1 1 20 0M2 12h20M12 2q-9 10 0 20 9-10 0-20',tune:'M3 6h6m4 0h8M3 18h11m4 0h3M9 4h4v4H9zM14 16h4v4h-4z',chat:'M4 3h16q2 0 2 2v10q0 2-2 2h-9l-7 5v-5q-2 0-2-2V5q0-2 2-2M7 9h10',bell:'M4 17h16l-2-4V9a6 6 0 0 0-12 0v4zM10 20q2 3 4 0',send:'M3 3l19 9-19 9 3-9zM6 12h15',signal:'M4 20v-3m5 3v-8m5 8V8m5 12V3',arrow:'M3 12h17m-7-7 7 7-7 7',more:'M5 12h.2M12 12h.2M19 12h.2',refresh:'M20 9a9 9 0 1 0 0 7M20 3v6h-6',log:'M3 5l7 7-7 7m10 0h8'};
function ico(k){return '<svg class="ico" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="'+(k=='more'?3.6:1.8)+'" stroke-linecap="round" stroke-linejoin="round"><path d="'+paths[k]+'"/></svg>'}
const logo='<div class="logo"><svg viewBox="0 0 40 40"><circle cx="20" cy="20" r="13" fill="currentColor"/><ellipse cx="20" cy="20" rx="20" ry="6" transform="rotate(-32 20 20)" fill="none" stroke="var(--back)" stroke-width="4"/><ellipse cx="20" cy="20" rx="20" ry="6" transform="rotate(-32 20 20)" fill="none" stroke="currentColor" stroke-width="1.7"/></svg>Orbit LAN</div>';
const cube='<svg class="block" viewBox="0 0 48 50"><path fill="#865435" d="M3 13l21 11v24L3 36z"/><path fill="#59382b" d="M24 24l21-11v23L24 48z"/><path fill="#b0ad4a" d="M3 13L24 2l21 11-21 12z"/><path fill="#7eb441" d="M3 13l21 12v9l-6-3v-4l-6-3v4l-5-3v-5l-4-2z"/><path fill="#4a8f3a" d="M24 25l21-12v10l-6 3v-4l-7 4v5l-8 5z"/><path fill="#cfef78" d="M3 13L24 2l10 5-6 3-6-3-7 4 6 3-8 4zM25 15l7-4 9 4-7 4z"/></svg>';
paths.map="M16 12a4 4 0 1 1-8 0 4 4 0 1 1 8 0M22 12a10 10 0 1 1-20 0 10 10 0 1 1 20 0M21 5a2 2 0 1 1-4 0 2 2 0 1 1 4 0";paths.close="M5 5l14 14M5 19L19 5";
const esc=s=>String(s).replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;').replaceAll('"','&quot;');
let s,selected,map=false,scope,draft='',worldId='',timer;
const grow='<div class="grow"></div>', r=()=>s.rooms.find(x=>x.id===s.room), peer=id=>s.peers.find(p=>p.id===id);
const post=(action,id='',data={})=>chrome.webview.postMessage(JSON.stringify({action,id,...(scope||{session:s?.session,room:s?.room}),...data}));
function btn(k,text,cls,act,id='',hint=''){
 return `<button type="button" class="btn ${cls} ${text?'':'sq'}" data-act="${act}" data-id="${esc(id)}" title="${esc(hint||text)}">${ico(k)}${esc(text)}</button>`
}
function avatar(p,cls=''){
 return `<span class="pic ${cls}" style="--av:#33516a">${p?.photo?`<img src="${esc(p.photo)}" alt="">`:esc((p?.name||'?').slice(0,1).toUpperCase())}</span>`
}
function side(){
 return `<aside>${logo}${btn('plus','Создать комнату','hot','create')}${btn('link','Войти по ссылке','','join')}
 <div class="cap">Комнаты &nbsp; ${s.rooms.length}</div><div class="roomlist">${s.rooms.map((x,i)=>`<button class="room ${x.id===s.room?'active':''}" data-act="select" data-id="${esc(x.id)}"><i class="orb o${i%4}"></i><div class="grow"><strong>${esc(x.name)}</strong><small>${esc(x.state)}</small></div><i class="dot ${x.online?'':'off'}"></i></button>`).join('')}</div>
 ${s.upgrade?btn('refresh',s.update,'hot','update'):''}${btn('user','Друзья Steam','plain','friends')}${btn('tune','Настройки','plain','options')}
 <div class="row account"><button data-act="steam" title="Открыть Steam">${avatar({photo:s.photo,name:s.account})}</button><div class="grow"><b>${esc(s.account)}</b><div class="tag" style="margin-top:3px"><i class="dot ${s.connected?'':'off'}"></i>${esc(s.steam)}</div></div>${btn('bell',s.pending||'','plain','inbox','','Приглашения')}</div></aside>`
}
function roster(){
 return `<div class="card people pad"><div class="row"><h2>Участники</h2><small>${s.peers.filter(p=>!p.offline).length}${!s.guest&&r()?' / '+r().limit:''}</small>${grow}${btn('more','','plain','manage','','Управление комнатой')}</div>
 ${s.peers.map(p=>`<button class="person ${p.id===selected?'active':''} ${p.offline?'away':''}" data-act="pick" data-id="${esc(p.id)}">${avatar(p)}<div class="grow"><b>${esc(p.name)}${p.host?' ♛':''}</b><small>${p.offline?'Не в сети':esc(p.ip||'Ожидание IP')}</small></div><div class="ping ${p.id===selected?'accent':''}">${p.offline?'':p.me?'Вы':esc(p.ping)}<small>${p.offline?'':esc(p.via||'—')}</small></div></button>`).join('')}
 ${s.peers.length<2?'<p style="margin:22px 8px" class="sub">Друзья появятся здесь после входа.</p>':''}</div>`
}
function messages(){
 const worlds=s.peers.filter(p=>p.world),w=worlds.find(x=>x.id===worldId)||worlds[0];
 return `<div><div class="card world pad">${cube}<div class="grow"><b>${w?'Мир':'Миры'} Minecraft</b><small>${w?esc(w.name+'  ·  '+w.world):'Откройте мир для сети, чтобы он появился здесь.'}</small></div>${worlds.length>1?btn('more','','plain','worlds','','Все миры'):''}${w?btn('copy','Адрес','','world',w.id):''}</div>
 <div class="card chat pad"><div class="row">${ico('chat')}<h2>Чат комнаты</h2>${grow}<small>Сеанс</small></div><div class="messages">${s.chat.map(c=>`<div class="bubble">${avatar(peer(c.id)||c,'s')}<div><b style="color:${c.id===s.self?'#ffc981':'var(--accent)'}">${c.id===s.self?'Вы':esc(c.name)}</b><time>${esc(c.time)}</time><p>${esc(c.text)}</p></div></div>`).join('')}</div>
 <div class="input"><input id="chat" autocomplete="off" maxlength="250" placeholder="Написать сообщение…" ${s.live?'':'disabled'}>${btn('send','','hot','chat','','Отправить')}</div></div></div>`
}
function stats(){
 const p=peer(selected);
 if(!p||p.me||p.offline)return `<div class="stats card pad"><h2>${esc(p?.offline?p.name:p?'Ваш компьютер':'Подключение…')}</h2><p class="num" style="margin:18px 0">${p?.offline?'Не в сети':esc(s.address||'—')}</p>${p?.offline?btn('user','Профиль','','card',p.id):s.address?btn('copy','Копировать IP','','ip'):''}<p class="sub" style="margin-top:16px">Выберите другого игрока для замера пинга.</p></div>`
 let max=Math.max(10,...p.points)*1.15,pts=p.points.map((n,i)=>i*294/(p.points.length-1||1)+','+(64-60*n/max)).join(' ');

let graph='<svg class="chart" viewBox="0 0 294 66" preserveAspectRatio="none"><defs><linearGradient id="grad" x2="0" y2="1"><stop stop-color="var(--accent)" stop-opacity=".4"/><stop offset="1" stop-color="var(--accent)" stop-opacity="0"/></linearGradient></defs><path stroke="var(--edge)" d="M0 10h294M0 33h294M0 56h294" stroke-dasharray="3 4"/><polygon fill="url(#grad)" points="0,66 '+pts+' 294,66"/><polyline points="'+pts+'" fill="none" stroke="var(--accent)" stroke-width="2.3" stroke-linejoin="round"/></svg>';

 return `<div class="stats card pad"><div class="row"><div class="grow"><div class="sub">${esc(p.name+' · '+(p.via||'LAN'))}</div><div class="num">${esc(p.ping)}</div></div>${btn('signal','Профиль','plain','card',p.id)}</div>${graph}<div class="measure">${['Джиттер','Потери','Входящий'].map((k,i)=>`<div><div class="sub">${k}</div><b>${esc([p.jitter,p.loss,p.rx][i])}</b></div>`).join('')}</div></div>`
}
function scene(){
 const host=s.peers.find(p=>p.host&&!p.offline);
 if(!host)return '<div class="sky card"><div class="cap">Ожидание хоста</div></div>';
 let others=s.peers.filter(p=>!p.host&&!p.offline).sort((a,b)=>Number(b.me)-Number(a.me));
 if(others.findIndex(p=>p.id===selected)>=6)others.splice(5,0,peer(selected));
 const nodes=[host,...others.slice(0,6)],pos=[[282,329],[117,141],[446,319],[412,85],[130,380],[474,181],[86,262]];
 const coords=i=>i?pos[i][0]+' '+(pos[i][1]-22):'282 223',me=nodes.findIndex(p=>p.me);
 let star=
Array.from({length:199},(_,i)=>`<circle cx="${(i*137.74)%565}" cy="${i*i*3.13%482}" r="${.35+i%5*.21}" fill="#b9ebff" opacity="${.14+i%7*.09}"/>`).join('');
return `<div class="sky card"><svg viewBox="0 0 566 488"><defs><radialGradient id="glow"><stop stop-color="#4fefbf" stop-opacity=".38"/><stop offset="1" stop-color="#16cbb8" stop-opacity="0"/></radialGradient><radialGradient id="shade" cx=".28" cy=".2" r=".79"><stop stop-color="#dffff0" stop-opacity=".55"/><stop offset=".46" stop-color="#58dfad" stop-opacity="0"/><stop offset=".85" stop-color="#042538" stop-opacity=".68"/><stop offset="1" stop-color="#081d32" stop-opacity=".95"/></radialGradient><clipPath id="clip"><circle r="77"/></clipPath></defs>${star}
<g transform="translate(282 223) rotate(-23)" stroke="#97eae7" fill="none" stroke-opacity=".22"><ellipse rx="293" ry="176"/><ellipse rx="233" ry="142"/><ellipse rx="175" ry="109"/><circle r="148" fill="url(#glow)" stroke="none"/></g>
${nodes.map((p,i)=>{
 if(me<0||i===me)return '';
 const direct=p.via==='Прямой P2P',relay=p.via?.startsWith('Relay'),via=p.via==='Через хоста';
 const line='M'+coords(me)+(via?' L282 223':'')+' L'+coords(i);
 return `<path d="${line}" fill="none" stroke="${direct?'#5de6bd':relay?'#c3adff':'#8ba4b5'}" stroke-width="1.7" stroke-dasharray="${direct?'none':relay?'6 5':'2 5'}"/>${direct||relay||via?`<path class="glint" fill="none" d="${line}" stroke="white" stroke-width="4" stroke-linecap="round" stroke-dasharray="1 158"/>`:''}`
}).join('')}
<g transform="translate(282 223) rotate(-19)"><ellipse rx="125" ry="23" stroke="#88efcf" stroke-width="6" fill="none" opacity=".66"/><g clip-path="url(#clip)"><circle r="77" fill="#25bb9f"/>${Array.from({length:19},(_,i)=>`<path d="M-89 ${i*9-98} q83 ${25+Math.sin(i)*10} 180 0" stroke="${['#b4fad1','#008d8b','#69e7be','#056676'][i%4]}" opacity=".56" stroke-width="${5+i%5}" fill="none"/>`).join('')}<circle r="77" fill="url(#shade)"/></g><path d="M-125 0a125 23 0 0 0 250 0" fill="none" stroke="#98efd6" stroke-width="6"/><path d="M-132 0a132 30 0 0 0 264 0" fill="none" stroke="#c1fff1" opacity=".6"/></g></svg>
<div class="cap">Орбита комнаты</div>${btn('more','','plain help','legend','','Как читать карту')}
${nodes.map((p,i)=>`<button class="node ${selected===p.id?'focus':''}" style="left:${pos[i][0]}px;top:${pos[i][1]}px" data-act="pick" data-id="${esc(p.id)}">${i?'<span class="moon '+(i%2?'':'violet')+'"></span>':'<span style="position:absolute;width:154px;height:146px;bottom:52px"></span>'}<span class="label">${avatar(p)}<span>${esc(p.name)}</span><small>${i?p.me?'Вы':esc(p.ping):'♛ Хост'+(p.me?'':' · '+esc(p.ping))}</small></span></button>`).join('')}
<div class="legend"><i></i>Прямой P2P<i></i>Steam Relay ${others.length>6?' · ещё '+(others.length-6):''}</div></div>`
}
function render(){
 const x=r(),on=s.on,playing=s.rooms.find(z=>z.id===s.playing);
 if(!peer(selected))selected=(s.peers.find(p=>!p.me&&!p.offline)||s.peers[0])?.id;
 const online=on?s.live:x?.online,guest=on?s.guest:x?.guest;
 const access=map?'Выбери игрока для диагностики':guest?'В гостях':x?.pub?'Публичная комната':'Только по приглашению';
 const screen=on?`<div class="tabs"><button class="${map?'':'on'}" data-act="room">${ico('chat')}Комната</button><button class="${map?'on':''}" data-act="map">${ico('map')}Карта соединений</button>${grow}<span class="tag">${access}</span></div><div class="layout">${map?scene():messages()}<div class="right">${roster()}${stats()}</div></div>`:
 `<div class="card waiting"><div class="orb o${Math.max(0,s.rooms.indexOf(x))%4}"></div><h1>${esc(s.caption)}</h1><p>${esc(s.intro)}</p>${btn(guest?'arrow':'signal',s.enter,'hot',!x&&s.enter==='Создать комнату'?'create':'connect')}${guest&&!online?btn('bell',x.watch?'Не уведомлять':'Сообщить об открытии','','watch'):''}${s.active?btn('arrow','Вернуться в активную комнату','plain','back'):''}</div>`;
 const title=x?(guest?'Хост — '+(x.host||'Steam'):'Вы хост'):'Виртуальная сеть';
 const html=side()+`<section class="main"><div class="bar row"><div class="grow"><h1>${esc(s.title)}</h1><div class="tag"><i class="dot ${online?'':'off'}"></i>${esc((x?x.state+'   ·   ':'')+title)}</div></div>${on&&s.canInvite?btn('user','Пригласить','hot','invite')+btn('link','Ссылка','','share'):''}${x||on?btn('tune','','','manage','','Настройки комнаты'):''}${on?btn('exit',guest?'Выйти':'Закрыть','exit','stop'):''}</div>${screen}</section>
 <div class="status"><i class="dot ${s.live&&s.address?'':'off'}"></i><span class="summary">${s.live&&s.active&&s.address?'LAN активна &nbsp; · &nbsp; '+esc(playing?.name||'Комната'):esc(s.status.replace(/^●\s*/,''))}</span>${s.live&&s.active&&s.address?'<span class="sep"></span>'+esc(s.address)+btn('copy','','plain','ip','','Копировать IP'):''}${grow}${s.active?'Сеанс &nbsp; '+esc(s.elapsed)+btn('refresh','Переподключиться','plain','reconnect'):'Сохранённые сети остаются в списке.'}<span class="sep"></span>${btn('log','Журнал','plain','journal')}</div>`;
 const tmp=document.createElement('template');tmp.innerHTML=html;
 const box=$('.messages'),end=!box||box.scrollHeight-box.scrollTop-box.clientHeight<30;
 [...tmp.content.children].forEach((el,i)=>root.children[i]?patch(root.children[i],el):root.append(el));
 root.dataset.theme=s.theme;
 if(scope)[...root.children].slice(0,3).forEach(z=>z.inert=true);
 if($('#chat')&&!box)$('#chat').value=draft;
 if(end&&$('.messages'))$('.messages').scrollTop=$('.messages').scrollHeight;
}
function patch(a,b){
 if(a.isEqualNode(b))return;
 if(a.nodeName!==b.nodeName){a.replaceWith(b.cloneNode(true));return}
 if(a.nodeType===3){a.data=b.data;return}
 for(const v of [...a.attributes])if(!b.hasAttribute(v.name))a.removeAttribute(v.name);
 for(const v of b.attributes)if(a.getAttribute(v.name)!==v.value)a.setAttribute(v.name,v.value);
 while(a.childNodes.length>b.childNodes.length)a.lastChild.remove();
 b.childNodes.forEach((v,i)=>a.childNodes[i]?patch(a.childNodes[i],v):a.append(v.cloneNode(true)));
}

function note(text){
 $('.notice')?.remove();clearTimeout(timer);
 const n=document.createElement('div');n.className='notice';n.textContent=text;root.append(n);timer=setTimeout(()=>n.remove(),3800)
}
function closeBox(){
 $('.shade')?.remove();scope=null;directoryKind='';post('modal','',{allow:false});
 for(const el of root.children)el.inert=false
}
function modal(title,body,action=''){
 directoryKind='';
 $('.shade')?.remove();
 scope??={session:s.session,room:s.room};post('modal',title==='Журнал сеанса'?'log':'',{allow:true});
 for(const el of root.children)el.inert=true;
 root.insertAdjacentHTML('beforeend',`<div class="shade"><section role="dialog" aria-modal="true" class="card modal"><div class="row"><h2 class="grow">${esc(title)}</h2>${btn('close','','plain','close','','Закрыть')}</div>${body}<div class="error"></div>${action?'<div class="row">'+btn('close','Отмена','plain','close')+action+'</div>':''}</section></div>`);
 ($('.modal input:not([type=checkbox])')||$('.modal button')).focus()
}
const check=(k,t,v)=>`<label><input id="${k}" type="checkbox" ${v?'checked':''}> ${t}</label>`;
const list=(k,t,items,v,values=items)=>`<label>${t}<select id="${k}">${items.map((a,i)=>`<option value="${esc(values[i])}" ${values[i]===v?'selected':''}>${esc(a)}</option>`).join('')}</select></label>`;
const routes=i=>list('route','Маршрут соединения',['Автоматически','Приоритет прямого P2P','Только Steam Relay'],i,[0,1,2]);
const warning='<p>Прямой P2P может раскрыть ваш внешний IP. Участники сети получат доступ к сетевым службам ПК.</p>';
function options(o){
 modal('Настройки Orbit',`<div class="row">${btn('refresh',s.update,'','update')}<small>Orbit LAN 4.2.2</small></div>
 ${check('resume','При запуске входить в последнюю комнату',o.resume)}
 ${check('login','Запускать вместе с Windows сразу в трей',o.login)}
 ${check('tray','При закрытии сворачивать в трей',o.tray)}
 ${list('nic','Сетевой адаптер Orbit',o.cards.map(x=>x.title),o.nic,o.cards.map(x=>x.id))}
 ${check('service','Использовать службу Virtual LAN',o.service)}
 <small>При первом входе или обновлении службы Windows попросит разрешение. Ручной выбор адаптера требует отдельного подтверждения при первом подключении после запуска Orbit. Отключение опции не удаляет службу.</small>
 <div class="row">${list('theme','Тема',['Графит','Ирис','Хвоя'],o.theme,[0,1,2])}${list('alpha','Прозрачность',[80,90,100],o.alpha)}${list('size','Масштаб',[80,90,100,110,125,150],o.size)}</div>
 ${list('cluster','Steam Relay',['Авто','Стокгольм','Франкфурт','Амстердам','Варшава','Вена','Лондон','Париж','Сингапур','Ашберн','Сиэтл'],o.cluster,o.clusters)}
 <small>Сеть изменится со следующего сеанса, масштаб — после перезапуска.</small>`,btn('tune','Применить','hot','settings'))
}
function editor(x){
 modal(x?'Настройки комнаты':'Новая комната',`<label>Название на этом компьютере<input id="name" maxlength="44" value="${esc(x?.name||'Моя комната '+(s.rooms.length+1))}"></label>
 ${x?.guest?'':`<label>Лимит игроков, включая вас<input id="limit" type="number" min="2" max="250" value="${x?.limit||8}"></label>${check('pub','Показывать в публичном поиске Steam',x?.pub)}${check('allow','Разрешить участникам приглашать друзей',x?.allow)}${x?check('rotate','Сменить ссылку и отключить старую',false):''}`}
 ${routes(x?.route||0)}${warning}${x?btn('exit',x.guest?'Забыть':'Удалить','exit','forget'):''}`,btn(x?'tune':'plus',x?'Сохранить':'Создать и открыть','hot',x?'edit':'save'))
 $('#name').select()
}
function card(p){
 if(!p)return;
 modal('Карточка игрока',`<div class="row">${avatar(p)}<b>${esc(p.name)}</b></div><p>${esc(p.id)} · Orbit ${esc(p.version)}<br>${esc(p.info).replaceAll('\n','<br>')}</p>
 <div class="row">${btn('user','Steam','','profile',p.id)}${p.ip?btn('copy','IP','','peer',p.id):''}${p.world?btn('copy','Мир','','world',p.id):''}</div>${p.kick?'<div class="row">'+btn('exit','Исключить','exit','kick',p.id)+btn('close','Заблокировать','exit','ban',p.id)+'</div>':''}`)
}
const val=k=>$('#'+k)?.value,checked=k=>!!$('#'+k)?.checked;
function act(a,id='',confirmed=false){
 const x=r(),p=peer(id);
 if(!confirmed&&s.active&&['connect','save','enter'].includes(a)){
  if(scope)return confirmInline(a,s.guest?'Вы выйдете из текущей комнаты.':'Текущая комната закроется для всех участников.');
  return modal('Переключить сеть?',`<p>${s.guest?'Вы выйдете из текущей комнаты.':'Текущая комната закроется для всех участников.'}</p>`,btn('arrow','Продолжить','hot','confirm',a))
 }
 switch(a){
 case 'close':return closeBox();
 case 'map':case 'room':map=a==='map';return render();
 case 'pick':if(selected===id)return card(p);selected=id;return render();
 case 'card':return card(p);
 case 'create':return editor();
 case 'join':return modal('Войти по ссылке','<p>Вставьте приглашение Orbit LAN от друга.</p><input type="password" id="invite" autocomplete="off" maxlength="160" placeholder="orbitlan://lan/…">'+routes(0)+warning,btn('arrow','Подключиться','hot','enter'));
 case 'manage':
  if(!s.on)return editor(x);
  return modal('Настройки комнаты',`<p>${s.guest?s.canInvite?'Вы можете приглашать друзей.':'Приглашения доступны владельцу.':'Название, лимит и ссылку можно изменить после закрытия комнаты.'}</p>${!s.guest?check('allow','Разрешить участникам приглашать друзей',x?.allow)+s.bans.map(b=>btn('user','Разблокировать '+b.name,'','unban',b.id)).join(''):''}<div class="row">${btn('copy','Отчёт','','report')}${btn('refresh','Маршрут','','reconnect')}</div>`,!s.guest?btn('tune','Сохранить','hot','allow'):'');
 case 'share':return modal('Приглашение','<p>Ссылка сохраняется между сеансами. Передавайте её только знакомым.</p>',btn('copy','Копировать ссылку','hot','copy'));
 case 'legend':return modal('Как читать карту','<p>Планета — владелец, спутники — игроки. Линии показывают ваши соединения. Пунктир серого цвета означает путь через хоста или ожидание данных. На карте до шести спутников. Выберите игрока в списке, чтобы увидеть его на карте.</p>'+btn('copy','Копировать отчёт','','report'));
 case 'worlds':return modal('Миры Minecraft',s.peers.filter(z=>z.world).map(z=>btn('copy',z.name+' · '+z.world,'','world',z.id)).join(''));
 case 'friends':case 'invite':case 'public':return directory(a);
 case 'sendInvite':{
  const fr=directoryData.find(f=>f.id===id);if(!fr)return;
  if(!confirmed)return modal('Пригласить в комнату?', '<p>Отправить игровое приглашение через Steam?<br>'+esc(fr.name)+' · '+esc(id)+'</p>',btn('send','Отправить','hot','confirm',a+':'+id));
  return post(a,id,{confirmed})
 }
 case 'star':case 'visit':return post(a,id);
 case 'journal':modal('Журнал сеанса','<pre id="log"></pre>');return post(a);
 case 'reconnect':return modal('Переподключение',routes(s.route)+'<p>Игра может прерваться. Прямой P2P может раскрыть ваш внешний IP. Регион Relay и адаптер меняются при новом входе.</p>',btn('refresh','Переподключиться','hot','applyRoute'));
 case 'applyRoute':post('reconnect','',{route:+val('route'),confirmed:true});return closeBox();
 case 'inbox':if(!s.pending)return note('Новых приглашений нет');break;
 case 'chat':if(val('chat')?.trim())post('chat','',{text:val('chat')});return;
 case 'settings':return post(a,'',{resume:checked('resume'),login:checked('login'),tray:checked('tray'),service:checked('service'),nic:val('nic'),theme:+val('theme'),size:+val('size'),alpha:+val('alpha'),cluster:val('cluster')});


 case 'save':case 'edit':
  if(checked('rotate')&&!confirmed)return confirmInline(a,'Старая ссылка перестанет работать. Сменить её?');
  return post(a==='save'?'create':'edit','',{text:val('name'),limit:+val('limit')||(x?.guest?x.limit:0),route:+val('route'),pub:checked('pub'),allow:checked('allow'),rotate:checked('rotate'),confirmed});
 case 'enter':return post('join','',{text:val('invite'),route:+val('route'),confirmed});
 case 'stop':if(!s.guest&&s.live&&!confirmed)return modal('Закрыть комнату?','<p>Все участники отключатся. При следующем открытии ссылка продолжит работать.</p>',btn('exit','Закрыть','exit','confirm',a));break;
 case 'forget':if(!confirmed)return modal('Убрать из списка?','<p>Сохранённая комната и её ссылка будут удалены с этого компьютера.</p>',btn('exit','Удалить','exit','confirm',a));break;
 case 'kick':case 'ban':
  if(!confirmed&&p)return modal(a==='kick'?'Исключить игрока?':'Заблокировать до конца сеанса?',`<p>${esc(p.name)} · ${esc(p.id)}</p>`,btn('exit','Подтвердить','exit','confirm',a+':'+id));break;
 case 'confirm':{const [key,target]=id.split(':');return act(key,target,true)}
 case 'world':worldId=id;break;
 }
 post(a==='list'?'friends':a,id,{confirmed,allow:checked('allow')});
 if(scope)closeBox()
}
function confirmInline(a,text){
 $('.error').innerHTML=`<p>${text}</p>${btn('arrow','Продолжить','hot','confirm',a)}`
}
let profileTimer;
root.onclick=e=>{
 if(e.target.classList.contains('shade'))return closeBox();
 const b=e.target.closest('[data-act]');if(b){
  if(b.matches('.person')&&e.detail===2){clearTimeout(profileTimer);return}
  if(b.matches('.person')&&selected===b.dataset.id&&e.detail===1){
   clearTimeout(profileTimer);const id=b.dataset.id;
   profileTimer=setTimeout(()=>{if(!scope&&id===selected)card(peer(id))},400);return
  }
  act(b.dataset.act,b.dataset.id)
 }
};
root.oninput=e=>{if(e.target.id==='chat')draft=e.target.value};
root.oncontextmenu=e=>{const b=e.target.closest('.person');if(b&&peer(b.dataset.id)?.world)post('world',b.dataset.id)};
root.ondblclick=e=>{const b=e.target.closest('.person');if(b){clearTimeout(profileTimer);closeBox();post('peer',b.dataset.id)}};
document.onkeydown=e=>{
 if(e.isComposing)return;
 if(e.key==='Escape'&&scope)closeBox();
 if(e.key==='Enter'&&e.target.id==='chat')act('chat');
 if(e.key==='Enter'&&['name','limit','invite'].includes(e.target.id))$('.modal .hot')?.click()
};
chrome.webview.addEventListener('message',({data:d})=>{
 if(d.state){
  if(s?.session!==d.state.session){draft='';selected=null;map=false;worldId='';if($('#chat'))$('#chat').value=''}
  s=d.state;render()
 }
 if(d.needLink)act('join');
 if(d.items&&directoryKind===d.kind){directoryData=d.items;fillDirectory()}
 if(d.journal!=null&&$('#log')){
  const l=$('#log'),end=l.scrollTop+l.clientHeight>=l.scrollHeight-20;
  if(l.textContent!==d.journal)l.textContent=d.journal;
  if(end)l.scrollTop=l.scrollHeight
 }
 if(d.options)options(d.options);
 if(d.sent&&draft===d.sent){draft='';if($('#chat'))$('#chat').value=''}
 if(d.done)closeBox();
 if(d.notice)note(d.notice);
 if(d.error){if($('.error'))$('.error').textContent=d.error;else note(d.error)}
});
function fit(){root.style.transform='scale('+Math.min(innerWidth/1200,innerHeight/720)+')'}
onresize=fit;fit();post('ready')

let directoryData=[],directoryKind='';
function directory(kind){
 const open=kind==='public',inv=kind==='invite';
 modal(open?'Публичные комнаты':inv?'Пригласить через Steam':'Друзья Steam',
 `<input id="find" placeholder="Ник или Steam ID">${inv?'':`<div class="row">${check('only',open?'Есть места':'В Orbit',false)}${open?'':check('stars','Избранное',false)}${btn('world',open?'Друзья':'Публичные','plain',open?'friends':'public')}</div>`}<div id="results">Загружаю список…</div>`);
 directoryKind=kind;directoryData=[];
 $('.modal').oninput=fillDirectory;
 post(kind)
}
function fillDirectory(){
 const query=val('find')?.toLowerCase().trim(),inv=directoryKind==='invite',open=directoryKind==='public';
 const items=directoryData.filter(z=>{
  if(checked('stars')&&!z.star)return false;
  if(checked('only')&&(!z.count||open&&z.count.split('/')[0]===z.count.split('/')[1]))return false;
  return (z.name+' '+z.id).toLowerCase().includes(query)
 }).sort((a,b)=>Number(b.star)-Number(a.star)||Number(!!b.count)-Number(!!a.count)||Number(b.online)-Number(a.online));
 $('#results').innerHTML=items.map(z=>`<div class="row">${open||inv?'':`<button data-act="star" data-id="${esc(z.id)}" class="accent" title="Избранное">${z.star?'★':'☆'}</button>`}
 <div class="grow"><b>${esc(z.name)}</b><br><small>${esc(z.id)}<br>${esc(z.count?'Orbit · '+z.count:z.status||'')}</small></div>
 ${inv?(peer(z.id)&&!peer(z.id).offline?'<small>В комнате</small>':btn('user','Пригласить','','sendInvite',z.id)):z.count?btn('arrow','Войти','','visit',z.id):''}</div>`).join('')||'<p>Ничего не найдено</p>'
}
