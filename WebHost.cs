using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Runtime.CompilerServices;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

partial class Orbit {
 async Task CaptureWeb(string name){
  await Task.Delay(250);
  using(var f=File.Create("web-"+name+".png"))await web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,f);
 }
 void WebPreview(){
  StartPosition=FormStartPosition.Manual;Location=new Point(-2000,-1000);
  Shown+=async delegate{
   try{
  sampleMode=true;SteamStatus();roomRoot=Path.Combine(Environment.CurrentDirectory,Guid.NewGuid().ToString("N"));Mode(false);
  var r=MakeRoom("Выживание");r.Target="ABC123";r.Unvisited=false;rooms.Add(r);
  var r2=MakeRoom("Вечер пятницы");r2.Target="XYZ123";r2.Unvisited=false;r2.Guest=true;r2.HostName="Alex";rooms.Add(r2);
  onlineRooms[r2.Id]="2/6";persona.Text="Mira";Populate(r);SelectRoom(r);Lock(true);
  Receive("{'event':'steam_id','steam_id':'1'}");Receive("{'event':'static_code','code':'ABC123'}");Receive("{'event':'lobby_ready'}");
  players[self].name="Mira";players[self].ip=address="10.99.18.11";
  string id="76561190000000001";
  var p=FindPlayer(id);p.name="Alex";p.ip="10.99.18.32";p.lan=7;p.measured=DateTime.UtcNow;
  var q=FindPlayer("3");q.name="Nova";q.ip="10.99.18.56";
  remoteWorlds[id]=51234;Chat(id,"OrbitLAN/VER1 4.0.0 0");Chat(id,"Мир открыт, заходите!");Chat(self,"Уже в игре");
  foreach(int n in new[]{9,11,8,7,10,9,13,10,8,9,7,8,7,10,9,8,7})Receive("{'event':'link','steam_id':'"+id+"','ping_ms':"+n+",'jitter_ms':2,'quality':0.999,'in_bps':28400,'out_bps':12000,'relayed':false}");
  Receive("{'event':'link','steam_id':'3','ping_ms':33,'relayed':true,'relay':'fra'}");
  rows.SelectedItem=p;status.Text="●   LAN активен    /    Ваш IP   "+address;Pulse();Note("Minecraft  ·  Получен мир от Alex");
    StartWeb();
    for(int i=0;i<100&&!webReady;i++)await Task.Delay(100);
    if(!webReady)throw new Exception(log.Text+(web==null?"null":" "+await web.CoreWebView2.ExecuteScriptAsync("JSON.stringify([document.title,document.body.innerText.slice(0,200),typeof post,document.scripts.length])")));
    var c=web.CoreWebView2;
    await CaptureWeb("room");
    await c.ExecuteScriptAsync("$('#chat').value='draft';$('#chat').dispatchEvent(new Event('input',{bubbles:true}));$('[data-act=map]').click()");
    await CaptureWeb("map");
    if(await c.ExecuteScriptAsync("document.querySelectorAll('.node').length===3&&!!$('.glint')")!="true")throw new Exception("map");
    Receive("{'event':'member','steam_id':'3','name':'Nova','present':false}");
    WebState();await Task.Delay(150);
    await c.ExecuteScriptAsync("act('room');$('#chat').value=''");
    await CaptureWeb("offline");
    await c.ExecuteScriptAsync("$('#chat').value='draft';act('map')");
    Chat(id,"<button id=unsafe>hello</button>");WebState();
    await Task.Delay(200);
    string result=await c.ExecuteScriptAsync("act('room');!!(!$('#unsafe')&&$('.away')&&$('#chat').value==='draft'&&$('.messages').textContent.includes('<button'))");
    if(result!="true")throw new Exception("web: "+result+" "+await c.ExecuteScriptAsync("document.body.innerText.slice(0,600)"));
    await c.ExecuteScriptAsync("act('options')");
    await CaptureWeb("options");
    if(await c.ExecuteScriptAsync("!!$('#service')")!="true")throw new Exception("settings");
    await c.ExecuteScriptAsync("closeBox();act('join')");
    await CaptureWeb("join");
    await c.ExecuteScriptAsync("closeBox();act('invite');directoryData=[{name:'Alex',id:'76561190000000002',status:'В сети'}];fillDirectory()");
    await CaptureWeb("friends");
    await c.ExecuteScriptAsync("closeBox()");
    Lock(false);status.Text="Нет подключения";SelectRoom(r);WebState();await CaptureWeb("home");
    await c.ExecuteScriptAsync("act('manage')");await CaptureWeb("editor");
    if(await c.ExecuteScriptAsync("!!($('#name')&&$('#rotate')&&$('.waiting'))")!="true")throw new Exception("editor");
    File.WriteAllText("web-test.txt","OK");
   }catch(Exception e){File.WriteAllText("web-test.txt",e.ToString());Environment.ExitCode=1;}
   Close();
  };
  Application.Run(this);
 }
 WebView2 web;
 bool webDirty,webReady,webModal;
 Timer webTimer=new Timer{Interval=250};
 DateTime webNext;
 JavaScriptSerializer jsonView=new JavaScriptSerializer{MaxJsonLength=16777216};
 ConditionalWeakTable<Image,string> portraits=new ConditionalWeakTable<Image,string>();
 string Portrait(Image im){
  if(im==null)return "";
  try{return portraits.GetValue(im,delegate(Image a){
   using(var stream=new MemoryStream()){
    using(var scaled=new Bitmap(a,64,64))scaled.Save(stream,System.Drawing.Imaging.ImageFormat.Png);
    return "data:image/png;base64,"+Convert.ToBase64String(stream.ToArray());
   }
  });}catch{return "";}
 }
 string Resource(string name){
  using(var sr=new StreamReader(typeof(Orbit).Assembly.GetManifestResourceStream(name)))return sr.ReadToEnd();
 }
 readonly System.Collections.Generic.List<Control> nativeTabs=new System.Collections.Generic.List<Control>();
 void NativeMode(string reason){
  foreach(var ctrl in nativeTabs)ctrl.TabStop=true;
  nativeTabs.Clear();
  webReady=webModal=false;webTimer.Stop();
  if(web!=null){web.Dispose();web=null;}
  Note("Резервный интерфейс · "+reason);
 }
 async void StartWeb(){
  if(web!=null||closing)return;
  try{
   web=new WebView2{Dock=DockStyle.Fill,DefaultBackgroundColor=bg,AllowExternalDrop=false};
   Controls.Add(web);web.BringToFront();
   foreach(Control ctrl in Controls)if(ctrl!=web&&ctrl.TabStop){nativeTabs.Add(ctrl);ctrl.TabStop=false;}
   web.Focus();
   FormClosed+=delegate{webTimer.Dispose();};
   var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(Path.GetDirectoryName(roomRoot),sampleMode?"TestWebView":"WebView"));
   if(closing)return;
   await web.EnsureCoreWebView2Async(env);
   if(closing)return;
   var c=web.CoreWebView2;var cfg=c.Settings;
   cfg.AreDefaultContextMenusEnabled=cfg.AreDevToolsEnabled=cfg.AreHostObjectsAllowed=cfg.IsZoomControlEnabled=cfg.AreBrowserAcceleratorKeysEnabled=cfg.IsStatusBarEnabled=false;
   cfg.IsGeneralAutofillEnabled=cfg.IsPasswordAutosaveEnabled=cfg.IsPinchZoomEnabled=false;
   bool first=true;
   c.NavigationStarting+=(o,e)=>{e.Cancel=!first||(!e.Uri.StartsWith("data:text/html;charset=utf-8;base64,")&&e.Uri!="about:blank");first=false;};
   c.NewWindowRequested+=(o,e)=>e.Handled=true;
   c.PermissionRequested+=(o,e)=>e.State=CoreWebView2PermissionState.Deny;
   c.DownloadStarting+=(o,e)=>e.Cancel=true;
   c.ProcessFailed+=(o,e)=>{if(!closing&&(e.ProcessFailedKind==CoreWebView2ProcessFailedKind.BrowserProcessExited||e.ProcessFailedKind==CoreWebView2ProcessFailedKind.RenderProcessExited))BeginInvoke((Action)(()=>NativeMode("WebView2 остановлен")));};
   c.WebMessageReceived+=(o,e)=>{
    if(closing||e.Source!="about:blank")return;
    string raw=e.TryGetWebMessageAsString();if(raw==null||raw.Length>4096)return;
    BeginInvoke((Action)delegate{
     if(closing||web==null)return;
     try{WebAction(jsonView.Deserialize<WebRequestData>(raw));}
     catch(Exception ex){WebSend(new{error=ex.Message});}
     webDirty=true;
    });
   };
   var nonce=Guid.NewGuid().ToString("N");
   c.NavigateToString("<!doctype html><meta charset=utf-8><meta http-equiv=\"Content-Security-Policy\" content=\"default-src 'none'; script-src 'nonce-"+nonce+"'; style-src 'unsafe-inline'; img-src data:; base-uri 'none'; form-action 'none'\"><style>"+Resource("graphite.css")+"</style><main class=a></main><script nonce="+nonce+">"+Resource("graphite.js")+"</script>");
   webTimer.Tick+=delegate{
    if(!webReady||!Visible||closing||(!webDirty&&webNext>DateTime.UtcNow))return;
    try{WebState();}catch(Exception ex){NativeMode(ex.Message);}
   };
   webTimer.Start();
   await Task.Delay(12000);
   if(!closing&&!webReady&&web!=null)NativeMode("WebView2 не ответил");
  }catch(Exception e){if(!closing)NativeMode(e.Message);}
 }
 void WebSend(object data){if(!webReady||closing||web==null)return;
  try{web.CoreWebView2.PostWebMessageAsJson(jsonView.Serialize(data));}
  catch(InvalidOperationException){NativeMode("WebView2 недоступен");}}
 void WebNotice(string s){
  webDirty=true;
  if(webReady&&!closing&&(s.Contains("скопир")||s.Contains("не удалось")||s.Contains("Ошибка")||s.Contains("Подтвердите")||s.Contains("Сначала")||s.Contains("передано")||s.Contains("отмен")||s.Contains("завершён")))WebSend(new{notice=s});
 }
 string WebSession{get{return active?since.Ticks.ToString():"";}}
 object WebPlayer(Player p){
  var m=p.stats;bool fresh=!p.offline&&Fresh(p);
  return new{p.id,name=NameOf(p.id),photo=Portrait(p.avatar),p.offline,host=IsOwner(p),me=self==p.id,
   ip=p.offline?null:p.ip,world=World(p),via=p.id==self?(guest?"Игрок":"Хост"):PlayerRoute(p),ping=Latency(p),
   version=p.id==self?"4.2.2":m.version,kick=KickCommand(p)!=null&&!p.offline,
   info=p.offline?"Не в сети":p.id==self?"Ваш компьютер":Details(p)+"\r\n"+Loss(p),
   jitter=fresh&&m.jitter>=0?m.jitter.ToString("0.#")+" мс":"—",
   loss=fresh&&m.quality>=0&&m.quality<=1?((1-m.quality)*100).ToString("0.#")+" %":"—",
   rx=fresh&&m.rx>=0?(m.rx/1024).ToString("0.#")+" КиБ/с":"—",
   points=fresh?m.points.Select(x=>x.value).ToArray():new int[0]};
 }
 void WebState(){
  SendLog();webDirty=false;webNext=DateTime.UtcNow.AddSeconds(1);
  WebSend(new{state=new{
   theme,account=persona.Text,photo=Portrait(accountPic.Image),steam=steamState.Text.TrimStart('●',' '),connected=sampleMode||listening!="",pending=pending.Count,
   update=updates.Text,upgrade=available!=null,installing,preparing,active,live,guest,address,self,session=WebSession,
   room=viewed==null?"":viewed.Id,playing=current==null?"":current.Id,on=InSession,title=roomTitle.Text,caption=caption.Text,intro=intro.Text,enter=connect.Text,
   status=status.Text,route=route.SelectedIndex,canInvite=CanInvite(),elapsed=(DateTime.Now-since).ToString(@"hh\:mm\:ss"),
   rooms=rooms.Select(r=>new{id=r.Id,name=r.Name,guest=r.Guest,host=r.HostName,limit=r.Limit,pub=r.Public,allow=r.AllowFriends,route=r.Route,state=StateOf(r),online=onlineRooms.ContainsKey(r.Id)||active&&live&&r==current,watch=r.Notify}).ToArray(),
   peers=players.Values.OrderByDescending(IsOwner).ThenByDescending(p=>p.id==self).Concat(departed.Values).Select(WebPlayer).ToArray(),
   chat=history.Items.Cast<ChatLine>().Select(x=>new{x.id,x.name,x.time,x.text}).ToArray(),bans=bans.Select(x=>new{id=x.Key,name=x.Value}).ToArray()
  }});
 }
}
