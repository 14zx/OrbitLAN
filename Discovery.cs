using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Web.Script.Serialization;

partial class Orbit {
 class Entry {
  public string id,name,count;public bool online,star;
  public override string ToString(){return (star?"★   ":"")+(online?"●   ":"○   ")+Short(name,25)+"    "+(count!=""?"Orbit   "+count:online?"В сети":"Не в сети");}
 }
 async Task<List<Entry>> Browse(){
  await Install();PrepareMesh();
  using(var child=new Process()){
   var info=new ProcessStartInfo(meshExe,"--json browse"){CreateNoWindow=true,UseShellExecute=false,WorkingDirectory=dir,RedirectStandardOutput=true,StandardOutputEncoding=Encoding.UTF8};
   SetSpacewar(info);child.StartInfo=info;child.Start();
   var output=child.StandardOutput.ReadToEndAsync();
   if(!await Task.Run(()=>child.WaitForExit(20000))){child.Kill();throw new Exception("Steam не ответил вовремя.");}
   foreach(var line in (await output).Split('\n')){
    if(!line.StartsWith("{"))continue;
    var d=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(line);
    if(!d.ContainsKey("lobbies"))continue;
    var found=new List<Entry>();
    foreach(Dictionary<string,object> lobby in (System.Collections.IEnumerable)d["lobbies"]){
     var id=Convert.ToString(lobby["owner_id"]);
     if(!Regex.IsMatch(id,@"^\d{17}$")||Convert.ToString(lobby["description"])!="Orbit LAN 4")continue;
     found.Add(new Entry{id=id,name=Convert.ToString(lobby["owner_name"]),online=true,count=(lobby["players"]??"?")+"/"+(lobby["max_players"]??"?")});
    }return found;
   }throw new Exception("Список комнат Steam недоступен.");
  }
 }
 void Discover(bool open){
  if((open&&busy)||!Online()){Note("Для поиска нужен Steam и завершённый сеанс.");return;}
  using(var f=Dialog4(open?"Публичные комнаты Orbit":"Друзья Steam",506)){
   var search=new TextBox{MaxLength=60};var only=new CheckBox{Text=open?"Со свободными местами":"Только в Orbit",Left=22,Top=69,Width=245};
   var stars=new CheckBox{Text="Избранное",Left=285,Top=69,Width=185,Visible=!open};
   var list=new ListBox{Left=22,Top=108,Width=456,Height=245,BackColor=panel,ForeColor=Color.White,BorderStyle=BorderStyle.None};
   var info=new Label{Left=22,Top=357,Width=456,Height=77,ForeColor=muted,Text="Запрашиваю список Steam…"};
   f.Controls.AddRange(new Control[]{InputFrame(search,22,20,456),only,stars,list,info});
   var data=new List<Entry>();var account=Account();string path=Path.Combine(roomRoot,"stars-"+account+".txt");
   Button enter=Action4(f,"Войти",267,445,211,delegate{
    var who=list.SelectedItem as Entry;if(who==null||account!=Account())return;
    var r=Available(who.id);
    f.Close();if(r!=null)SwitchTo(r,null);else JoinDialog();
   });enter.Enabled=false;
   Action filter=delegate{
    list.Items.Clear();
    foreach(var item in data.OrderByDescending(x=>x.star).ThenByDescending(x=>x.count!="")){
     if(stars.Checked&&!item.star)continue;
     if(only.Checked&&(item.count==""||open&&item.count.Split('/')[0]==item.count.Split('/')[1]))continue;
     if((item.name+" "+item.id).IndexOf(search.Text.Trim(),StringComparison.CurrentCultureIgnoreCase)>=0)list.Items.Add(item);
    }
    enter.Enabled=false;info.Text="Найдено: "+list.Items.Count+". Поиск по нику или Steam ID.\r\nДля входа нужна сохранённая ссылка или приглашение.";
   };
   list.SelectedIndexChanged+=delegate{var who=list.SelectedItem as Entry;enter.Enabled=who!=null&&who.count!="";if(who!=null){info.Text="Steam ID   "+who.id+"\r\n"+(who.count==""?"Нет данных об открытой комнате.":"Orbit LAN   "+who.count);enter.Text=Available(who.id)!=null?"Войти":"Ввести ссылку";}};
   search.TextChanged+=delegate{filter();};only.CheckedChanged+=delegate{filter();};stars.CheckedChanged+=delegate{filter();};
   Action4(f,"★   В избранное / убрать",22,445,232,delegate{
    var who=list.SelectedItem as Entry;if(who==null)return;
    who.star=!who.star;try{Directory.CreateDirectory(roomRoot);File.WriteAllLines(path,data.Where(x=>x.star).Select(x=>x.id));filter();}catch{info.Text="Не удалось сохранить избранное.";}
   }).Visible=!open;
   f.Shown+=async delegate{
    try{
     if(open)data=await Browse();
     else{
      EnsureListen();if(listening=="")throw new Exception("Сначала подключитесь к Steam.");
      var fav=new HashSet<string>(File.Exists(path)?File.ReadAllLines(path):new string[0]);
      foreach(var fr in SteamFriends.Get()){
       var id=fr.Id.ToString();data.Add(new Entry{id=id,name=fr.Name,online=fr.State!=0,star=fav.Contains(id),count=fr.State==0?"":SteamFriends.Count(fr.Id,true)});
      }
      filter();await Task.Delay(1700);if(f.IsDisposed||!f.Visible||Account()!=account)return;
      foreach(var e in data)if(e.online)e.count=SteamFriends.Count(ulong.Parse(e.id),false);
     }
     if(!f.IsDisposed&&f.Visible)filter();
    }catch(Exception ex){if(!f.IsDisposed)info.Text=ex.Message;}
   };
   f.ShowDialog(this);
  }
 }
 void Shot(string name){
  Application.DoEvents();using(var b=new Bitmap(Width,Height)){DrawToBitmap(b,new Rectangle(0,0,Width,Height));b.Save(name+".png");}
 }
 void Demo4(){
  sampleMode=true;SteamStatus();roomRoot=Path.Combine(Environment.CurrentDirectory,Guid.NewGuid().ToString("N"));Mode(false);Show();
  var r=MakeRoom("Выживание");r.Target="ABC123";r.Unvisited=false;rooms.Add(r);
  var r2=MakeRoom("Вечер пятницы");r2.Target="XYZ123";r2.Unvisited=false;r2.Guest=true;r2.HostName="Alex";rooms.Add(r2);
  onlineRooms[r2.Id]="2/6";persona.Text="Mira";Populate(r);SelectRoom(r);Shot("home4");Lock(true);
  Receive("{'event':'steam_id','steam_id':'1'}");Receive("{'event':'static_code','code':'ABC123'}");Receive("{'event':'lobby_ready'}");
  players[self].name="Mira";players[self].ip=address="10.99.18.11";
  string id="76561190000000001";
  var p=FindPlayer(id);p.name="Alex";p.ip="10.99.18.32";p.lan=7;p.measured=DateTime.UtcNow;
  var q=FindPlayer("3");q.name="Nova";q.ip="10.99.18.56";
  Chat(id,"OrbitLAN/MC1 51234");Chat(id,"OrbitLAN/VER1 4.0.0 0");Chat(id,"Мир открыт, заходите!");Chat(self,"Уже в игре");
  foreach(int n in new[]{9,11,8,7,10,9,13,10,8,9,7,8,7,10,9,8,7})Receive("{'event':'link','steam_id':'"+id+"','ping_ms':"+n+",'jitter_ms':2,'quality':0.999,'in_bps':28400,'out_bps':12000,'relayed':false}");
  Receive("{'event':'link','steam_id':'3','ping_ms':33,'relayed':true,'relay':'fra'}");
  rows.SelectedItem=p;status.Text="●   LAN активен    /    Ваш IP   "+address;Pulse();Note("Minecraft  ·  Получен мир от Alex");Shot("room4");SetMap(true);Shot("map4");SetMap(false);
  Receive("{'event':'member','steam_id':'3','name':'Nova','present':false}");Pulse();Shot("offline4");
  bool leaveOk=players.Count==2&&rows.Items.Count==3&&departed.ContainsKey("3")&&departed["3"].offline;
  Receive("{'event':'member','steam_id':'3','name':'Nova','present':true}");
  leaveOk&=rows.Items.Count==3&&departed.Count==0&&players.Count==3;
  p.stats.points.Enqueue(new Sample(4));p.stats.points.Peek().time=DateTime.UtcNow.AddMinutes(-3);p.stats.Trim();
  p.stats.probes.Enqueue(new Sample(-1));p.stats.probes.Enqueue(new Sample(5));
  bool ok=leaveOk&&Loss(p).Contains("50 %")&&p.stats.channel=="Прямой P2P"&&p.stats.points.Count==17&&p.stats.version=="4.0.0"&&history.Items.Count==2&&((ChatLine)history.Items[0]).text.Contains("Мир открыт")&&worlds.Text.Contains("51234")&&!Report().Contains(id)&&!Report().Contains("Alex")&&!Report().Contains("10.99")&&inviteSteam.Visible&&copy.Visible&&history.Visible&&!space.Visible;
  picker.SelectedItem=r2;ok&=active&&current==r&&!guest&&preview==r2&&!history.Visible&&back.Visible;
  picker.SelectedItem=r;ok&=InSession&&history.Visible;
  Stop();Mode(true);Note("Вставьте приглашение от друга.");Shot("join4");JoinDialog();
  ok&=picker.Visible&&!history.Visible&&!inviteSteam.Visible;
  code.Text=Invite(r);Lock(true);self="1";live=true;meshHost=id;FindPlayer(id);FindPlayer("3");
  Chat("3","OrbitLAN/VER1 4.0.0 1");Pulse();ok&=!CanInvite()&&!copy.Visible;
  Chat(id,"OrbitLAN/VER1 4.0.0 1");Pulse();ok&=CanInvite()&&copy.Visible&&inviteSteam.Visible;
  Chat(id,"OrbitLAN/VER1 4.0.0 0");Pulse();ok&=!CanInvite()&&!copy.Visible;
  Stop();Environment.ExitCode=ok?0:1;Close();
 }
}
