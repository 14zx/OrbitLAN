using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Windows.Forms;

partial class Orbit {
 public class WebRequestData{
  public string action="",id="",text="",room="",session="",nic="",cluster="";
  public int limit=8,route=0,theme=0,alpha=100,size=100;
  public bool pub=false,allow=false,rotate=false,resume=false,login=false,tray=false,service=false,confirmed=false;
 }
 void WebOptions(){
  var cards=Interfaces();var id=SelectedNic();
  if(!cards.Any(n=>n.id==id))cards.Add(new Nic{id=id,title="Адаптер недоступен"});
  WebSend(new{options=new{theme,alpha,size=desiredSize,cluster,clusters,nic=id,cards,service=UseService,tray=closeToTray,resume=ResumeEnabled(),login=LoginEnabled()}});
 }
 void ApplyWebOptions(WebRequestData d){
  if(!clusters.Contains(d.cluster)||!new[]{80,90,100,110,125,150}.Contains(d.size)||!new[]{80,90,100}.Contains(d.alpha)||d.theme<0||d.theme>2)return;
  var nic=Interfaces().Find(n=>n.id==d.nic);
  if(nic==null&&SelectedNic()!=d.nic)throw new Exception("Сетевой адаптер недоступен.");
  Directory.CreateDirectory(roomRoot);
  SaveOptions(d.resume,d.login,d.tray);
  if(nic!=null)SaveAdapter(nic);
  SaveService(d.service);
  theme=d.theme;desiredSize=d.size;cluster=d.cluster;alpha=d.alpha;
  File.WriteAllLines(LookPath,new[]{theme.ToString(),alpha.ToString(),desiredSize.ToString(),cluster});Opacity=alpha/100d;
  WebSend(new{notice="Настройки сохранены",done=true});
 }
 void SaveWebRoom(WebRequestData d,Room original){
  var account=Account();
  if(account==""||account=="0"||original!=null&&account!=original.Owner)throw new Exception("Сначала войдите в Steam.");
  bool own=original==null||!original.Guest;
  string name=d.text.Trim();
  if(name.Length==0||name.Length>44||d.limit<2||d.limit>250)throw new Exception("Введите название и лимит от 2 до 250.");
  if(rooms.Any(x=>x!=original&&x.Guest!=own&&String.Equals(x.Name,name,StringComparison.OrdinalIgnoreCase)))throw new Exception("Это название уже занято.");
  var r=original==null?new Room{Id=Guid.NewGuid().ToString("N"),Owner=account,Password=RandomSecret(),Used=DateTime.UtcNow.Ticks,Unvisited=true}:jsonView.Deserialize<Room>(jsonView.Serialize(original));
  r.Name=name;r.Route=d.route;r.Limit=d.limit;r.Public=own&&d.pub;r.AllowFriends=own&&d.allow;
  if(own&&d.rotate){r.Password=RandomSecret();r.Target=null;}
  SaveRoom(r);rooms.Remove(original);rooms.Insert(0,r);Populate(r);SelectRoom(r);
  WebSend(new{done=true});if(original==null)SwitchTo(r,null,-1,d.confirmed);
 }
 void WebAction(WebRequestData d){
  if(d==null||d.route<0||d.route>2)return;
  if(d.action=="ready"){webReady=true;WebState();return;}
  if(!webReady||!Enabled)return;
  if(d.action=="modal"){webModal=d.allow;webLog=false;if(!webModal){directoryRequest++;}else if(d.id!="log")manual=true;return;}
  if(d.action=="journal"){webLog=true;SendLog();return;}
  manual=true;
  if(d.action=="options"){WebOptions();return;}
  if(sampleMode||installing)return;
  if(d.action=="settings"){ApplyWebOptions(d);return;}
  if(d.action=="steam"){Process.Start("steam://open/main");return;}
  if(d.action=="update"){UpdateClicked();return;}
  if(d.action=="public"||d.action=="friends"){DirectoryView(d.action);return;}
  if(d.action=="inbox"){OpenInbox();return;}
  if(d.action=="select"){
   var item=rooms.Find(x=>x.Id==d.id);if(item!=null){Populate(item);SelectRoom(item);}return;
  }
  if(d.session!=WebSession||d.room!=(viewed==null?"":viewed.Id))throw new Exception("Комната изменилась. Откройте окно заново.");
  if(d.action=="star"||d.action=="sendInvite"){WebFriend(d);return;}
  if(d.action=="visit"){
   var network=Available(d.id);if(network==null){WebSend(new{needLink=true});return;}
   if(SwitchTo(network,null))WebSend(new{done=true});return;
  }
  if(d.action=="create"){SaveWebRoom(d,null);return;}
  if(d.action=="join"){
   var link=d.text.Trim().TrimEnd('/');
   if(!Regex.IsMatch(link,@"\Aorbitlan://lan/[a-zA-Z0-9]{3,24}/[a-f0-9]{32}\z",RegexOptions.IgnoreCase))throw new Exception("Проверьте ссылку Orbit LAN.");
   if(SwitchTo(null,Canonical(link),d.route,d.confirmed))WebSend(new{done=true});
   else WebSend(new{error=summary.Text});return;
  }
  if(d.action=="back"){Populate(current);SelectRoom(current);return;}
  if(d.action=="connect"){if(viewed==null)EnterViewed();else SwitchTo(viewed,null,-1,d.confirmed);return;}
  if(d.action=="watch"){ToggleWatch();return;}
  if(d.action=="report"){Clip(Report());return;}
  if(d.action=="ip"&&address!=""){Clip(address);return;}
  if(d.action=="reconnect"){if(d.confirmed&&live&&proc!=null)ApplyRoute(d.route);return;}
  if(!InSession){
   var r=viewed;
   if(r==null||r.Owner!=Account()||active&&r==current)return;
   if(d.action=="edit")SaveWebRoom(d,r);
   if(d.action=="forget"&&d.confirmed){File.Delete(RoomFile(r));rooms.Remove(r);if(current==r)current=null;Populate(current);SelectRoom(current);}
   return;
  }
  if(d.action=="stop"&&proc!=null&&start.Enabled&&(guest||!live||d.confirmed)){RequestStop();return;}
  if(!live)return;
  if(d.action=="allow"&&!guest&&current!=null&&Command("members-may-invite "+(d.allow?"on":"off"))){
   current.AllowFriends=d.allow;announce=true;SaveRoom(current);return;
  }
  if(d.action=="unban"&&!guest&&bans.ContainsKey(d.id)&&Regex.IsMatch(d.id,@"\A[0-9]{1,20}\z")&&Command("unban "+d.id)){bans.Remove(d.id);return;}
  if(d.action=="invite"&&CanInvite()){DirectoryView("invite");return;}
  if(d.action=="copy"&&CanInvite()){Clip(code.Text);return;}
  if(d.action=="chat"){message.Text=d.text.Replace('\n',' ').Replace('\r',' ');SendChat();if(message.Text=="")WebSend(new{sent=d.text});return;}
  Player p;if(!players.TryGetValue(d.id,out p)&&!departed.TryGetValue(d.id,out p))return;
  if(d.action=="profile"&&Regex.IsMatch(p.id,@"\A[0-9]{17}\z"))Process.Start("https://steamcommunity.com/profiles/"+p.id);
  if(p.offline)return;
  if(d.action=="peer"&&p.ip!=null)Clip(p.ip);
  if(d.action=="world"&&World(p)!=null)Clip(World(p));
  var kickCmd=KickCommand(p);
  if(kickCmd==null||!d.confirmed)return;
  if(d.action=="kick")Command(kickCmd);
  if(d.action=="ban"&&Command("ban "+p.id))bans[p.id]=NameOf(p.id);
 }
}

partial class Orbit {
 int directoryRequest;
 string StarsFile(){return Path.Combine(roomRoot,"stars-"+Account()+".txt");}
 async void DirectoryView(string kind){
  int token=++directoryRequest;string account=Account();
  try{
   if(kind=="public"){
    if(busy||preparing||!Online())throw new Exception("Для поиска нужен Steam и завершённый сеанс.");
    var items=await Browse();
    if(token==directoryRequest&&account==Account())WebSend(new{kind,items});return;
   }
   EnsureListen();
   if(listening==""||kind=="invite"&&listening!=self)throw new Exception("Проверьте подключение к Steam.");
   var stars=File.Exists(StarsFile())?File.ReadAllLines(StarsFile()):new string[0];
   var list=SteamFriends.Get();
   for(int pass=0;pass<2;pass++){
    if(pass==1)await System.Threading.Tasks.Task.Delay(1700);
    if(closing||token!=directoryRequest||Account()!=account)return;
    var items=list.Select(f=>new{id=f.Id.ToString(),name=f.Name,online=f.State!=0,status=f.Status,star=stars.Contains(f.Id.ToString()),count=f.State==0||kind=="invite"?"":SteamFriends.Count(f.Id,pass==0)}).ToArray();
    WebSend(new{kind,items});if(kind=="invite")return;
   }
  }catch(Exception e){if(token==directoryRequest)WebSend(new{error=e.Message});}
 }
 void WebFriend(WebRequestData d){
  var who=SteamFriends.Get().Find(f=>f.Id.ToString()==d.id);
  if(who==null)throw new Exception("Друг недоступен.");
  if(d.action=="star"){
   var path=StarsFile();
   var stars=(File.Exists(path)?File.ReadAllLines(path):new string[0]).ToList();
   if(!stars.Remove(d.id))stars.Add(d.id);
   Directory.CreateDirectory(roomRoot);File.WriteAllLines(path,stars);DirectoryView("friends");return;
  }
  if(!d.confirmed||!CanInvite()||!InSession||proc==null||players.ContainsKey(d.id)||listening!=self)throw new Exception("Приглашение недоступно.");
  if(!SteamFriends.Send(who.Id,code.Text))throw new Exception("Steam не принял приглашение.");
  Note("Приглашение передано Steam: "+who.Name);WebSend(new{done=true});
 }
 bool webLog;
 void SendLog(){
  if(!webLog||!webReady||closing)return;
  string t=log.Text;
  WebSend(new{journal=Regex.Replace(t,@"(?i)orbitlan://\S+|\b[a-f0-9]{32}\b","[скрыто]")});
 }
}
