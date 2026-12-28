using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Linq;

partial class Orbit {
 float zoom=1;
 int theme,alpha=100,desiredSize=100;
 string cluster="";
 readonly string[] clusters={"","sto","fra","ams","waw","vie","lhr","par","sgp","iad","sea"};
 string LookPath {get{return Path.Combine(roomRoot,"appearance4.txt");}}
 int U(int n){return (int)Math.Round(n*zoom);}
 Size Canvas(int height){return new Size(U(1200),U(height));}
 Rectangle R(int x,int y,int dy,int w,int h){return new Rectangle(U(x),y+U(dy),U(w),U(h));}
 void ReadLook(){
  try{
   var a=File.ReadAllLines(LookPath);
   theme=Array.IndexOf(new[]{"0","1","2"},a[0]);if(theme<0)theme=0;
   if(new[]{"80","90","100"}.Contains(a[1]))alpha=int.Parse(a[1]);
   if(new[]{"80","90","100","110","125","150"}.Contains(a[2]))desiredSize=int.Parse(a[2]);zoom=desiredSize/100f;
   if(clusters.Contains(a[3]))cluster=a[3];
  }catch{}
  if(theme==1){bg=Color.FromArgb(16,12,29);panel=Color.FromArgb(33,26,52);field=Color.FromArgb(54,44,79);blue=Color.FromArgb(119,78,221);}
  if(theme==2){bg=Color.FromArgb(6,19,21);panel=Color.FromArgb(15,35,39);field=Color.FromArgb(27,56,60);blue=Color.FromArgb(0,125,116);}
  Opacity=alpha/100d;
  if(Environment.GetCommandLineArgs().Contains("--compact-test"))zoom=0.8f;var screen=Screen.PrimaryScreen.WorkingArea;
  zoom=Math.Min(zoom,Math.Min((screen.Width-20)/1200f,(screen.Height-48)/720f));
 }
 void ApplyZoom(){
  if(zoom==1)return;
  SuspendLayout();
  foreach(Control c in Controls){
   var r=c.Bounds;c.Font=new Font(c.Font.FontFamily,c.Font.Size*zoom,c.Font.Style);
   c.Bounds=R(r.X,0,r.Y,r.Width,r.Height);
   if(c is Button)Round(c,U(9));
   if(c is ListBox)((ListBox)c).ItemHeight=U(((ListBox)c).ItemHeight);
  }
  Font=new Font(Font.FontFamily,Font.Size*zoom);ClientSize=Canvas(720);ResumeLayout();
 }
 Action Look(Form f){
  Func<int,int,string,string[],int,ComboBox> box=(x,w,t,values,i)=>{
   var b=new ComboBox{Left=x,Top=337,Width=w,BackColor=field,FlatStyle=FlatStyle.Flat,DropDownStyle=ComboBoxStyle.DropDownList};
   b.Items.AddRange(values);b.SelectedIndex=Math.Max(i,0);StyleList(b);
   f.Controls.Add(new Label{Left=x,Top=308,Width=w,Text=t,ForeColor=muted});f.Controls.Add(b);return b;
  };
  var a=box(22,120,"Тема",new[]{"Ночь","Ирис","Хвоя"},theme);
  var b1=box(150,117,"Прозрачность",new[]{"80%","90%","100%"},(alpha-80)/10);
  var sizes=new[]{"80","90","100","110","125","150"};
  var c=box(276,93,"Масштаб",sizes,Array.IndexOf(sizes,desiredSize.ToString()));
  var d=box(378,125,"Steam Relay",new[]{"Авто","Стокгольм","Франкфурт","Амстердам","Варшава","Вена","Лондон","Париж","Сингапур","Ашберн","Сиэтл"},Array.IndexOf(clusters,cluster));
  f.Controls.Add(new Label{Left=22,Top=379,Width=480,Height=42,ForeColor=muted,Font=new Font("Segoe UI",9),Text="Тема и масштаб применятся после перезапуска. Регион для ретрансляции Steam — со следующего сеанса."});
  return delegate{
   Directory.CreateDirectory(roomRoot);theme=a.SelectedIndex;desiredSize=int.Parse(c.Text);cluster=clusters[d.SelectedIndex];alpha=80+10*b1.SelectedIndex;
   File.WriteAllLines(LookPath,new[]{a.SelectedIndex.ToString(),alpha.ToString(),c.Text,cluster});Opacity=alpha/100d;
  };
 }
 bool active,sampleMode;
 Button profile,worldCopy;
 Label routeInfo,netInfo;
 ListBox worlds;
 ListBox history;TextBox message;
 PictureBox graph;
 DateTime since;
 static string Short(string text,int limit){text=Regex.Replace(text??"","[\\p{C}]"," ").Trim();return text.Length>limit?text.Substring(0,limit-1)+"…":text;}
 void Clip(string text){if(string.IsNullOrEmpty(text))return;try{Clipboard.SetText(text);Note("Скопировано в буфер обмена.");}catch{Note("Буфер обмена занят.");}}
 bool Command(string s){
  try{if(proc!=null&&live&&s.IndexOfAny(new[]{'\n','\r','\0'})<0){var raw=System.Text.Encoding.UTF8.GetBytes(s+"\n");proc.StandardInput.Flush();proc.StandardInput.BaseStream.Write(raw,0,raw.Length);proc.StandardInput.BaseStream.Flush();return true;}}catch{}
  Note("Нет соединения с комнатой.");return false;
 }
 string NameOf(string id){Player p;return (players.TryGetValue(id,out p)||departed.TryGetValue(id,out p))&&!String.IsNullOrWhiteSpace(p.name)?Short(p.name,38):id;}
 bool IsOwner(Player p){return p.id==(guest?meshHost:self);}
 string World(Player p){if(p.offline)return null;int port;return p.ip!=null&&remoteWorlds.TryGetValue(p.id,out port)?p.ip+":"+port:p.id==self&&Regex.IsMatch(advertised,@"^\d+(,\d+)*$")&&address!=""?address+":"+advertised.Split(',')[0]:null;}
 void RefreshWorlds(){
  var items=new List<string>();
  foreach(var p in players.Values){var v=World(p);if(v!=null)items.Add(NameOf(p.id)+"   ·   "+v);}
  worldCopy.Enabled=items.Count>0;
  if(items.Count==0)items.Add("Откройте мир для сети в Minecraft");
  if(items.SequenceEqual(worlds.Items.Cast<string>()))return;
  worlds.Items.Clear();worlds.Items.AddRange(items.ToArray());worlds.SelectedIndex=0;
 }
 void CopyWorld(){if(worldCopy.Enabled&&worlds.SelectedIndex>=0)Clip(worlds.Text.Split(' ').Last());}
 void Pulse(){
  if(!active)return;
  foreach(var peer in players.Values)Observe(peer);
  memberAccess=guest&&players.ContainsKey(meshHost)&&players[meshHost].stats.access;
  RefreshWorlds();RenderStats();UpdateKick();Broadcast();RefreshPage();
 }
 void Reconnect(){
  if(!live||proc==null)return;var session=proc;
  using(var f=Dialog4("Переподключение",220)){
   var box=new ComboBox{Left=22,Top=22,Width=456,FlatStyle=FlatStyle.Flat,DropDownStyle=ComboBoxStyle.DropDownList};
   box.Items.AddRange(route.Items.Cast<object>().ToArray());box.SelectedIndex=route.SelectedIndex;StyleList(box);
   f.Controls.Add(box);f.Controls.Add(new Label{Left=22,Top=75,Width=452,Height=78,Text="При смене маршрута игра может прерваться. Прямой P2P может раскрыть ваш внешний IP. Регион Relay и адаптер меняются при новом входе."});
   Action4(f,"Отмена",22,161,155,()=>f.Close());
   Action4(f,"Переподключиться",189,161,289,delegate{
    int i=box.SelectedIndex;if(session!=proc||!live)return;
    ApplyRoute(i);f.Close();
   }).BackColor=blue;
   f.ShowDialog(this);
  }
 }
 void ApplyRoute(int i){
    if(i!=route.SelectedIndex){
     if(!Command("relay "+new[]{"default","prefer-direct","force-relay"}[i]))return;
     route.SelectedIndex=i;
     if(current!=null){current.Route=i;try{SaveRoom(current);}catch{Note("Маршрут выбран до выхода.");}}
    }
    Command("reconnect");
 }
 class Sample{
  public DateTime time=DateTime.UtcNow;public int value;
  public Sample(int v){value=v;}
 }
 class Metrics {
  public bool access;public string version="—";public double jitter=-1,quality=-1,rx=-1,tx=-1;
  public Queue<Sample> points=new Queue<Sample>(),probes=new Queue<Sample>();
  public string channel;
  public void Trim(){
   var start=DateTime.UtcNow.AddMinutes(-2);
   while(points.Count>0&&points.Peek().time<start)points.Dequeue();
   while(probes.Count>0&&probes.Peek().time<start)probes.Dequeue();
  }
  public DateTime changed;
 }
 static double Number(Dictionary<string,object> d,string key){object v;return d.TryGetValue(key,out v)&&v!=null?Convert.ToDouble(v):-1;}
 void Track(Player p,Dictionary<string,object> d){
  var m=p.stats;if(p.ping<0)return;
  m.rx=Number(d,"in_bps");m.tx=Number(d,"out_bps");m.jitter=Number(d,"jitter_ms");m.quality=Number(d,"quality");
  m.points.Enqueue(new Sample(p.ping));Observe(p);
 }
 void Observe(Player p){
  var m=p.stats;m.Trim();string channel=PlayerRoute(p);
  if(channel!=null&&channel!="Подключение"&&channel!="Канал игрока"&&channel!=m.channel){m.channel=channel;m.changed=DateTime.Now;}
 }
 string Loss(Player p){
  var q=p.stats.probes;
  return "ICMP без ответа   "+(q.Count==0?"—":(100d*q.Count(x=>x.value<0)/q.Count).ToString("0.#")+" %");
 }
 string Change(Player p){
  return "Канал с "+(p.stats.changed==DateTime.MinValue?"—":p.stats.changed.ToString("HH:mm:ss"));
 }
 static bool Fresh(Player p){return p.ping>=0&&(DateTime.UtcNow-p.seen).TotalSeconds<15;}
 static string Rate(Player p){return !Fresh(p)||p.stats.rx<0||p.stats.tx<0?"":"↓"+(p.stats.rx/1024).ToString("0.#")+" ↑"+(p.stats.tx/1024).ToString("0.#");}
 string Details(Player p){
  var m=p.stats;
  var lan=p.lan>=0&&(DateTime.UtcNow-p.measured).TotalSeconds<12?p.lan+" мс":p.failed>=2?"нет ответа":"—";
  if(!Fresh(p))return "LAN   "+lan+"    ·    Steam   —\r\nОжидание данных канала";
  return "Steam   "+p.ping+" мс     ·     LAN   "+lan+"\r\nДжиттер   "+(m.jitter<0?"—":m.jitter.ToString("0.#")+" мс")+"     ·     Потери ≈ "+(m.quality<0||m.quality>1?"—":((1-m.quality)*100).ToString("0.#")+" %")+"\r\n"+(Rate(p)==""?"—":Rate(p)+" КиБ/с")+"   ·   "+Change(p);
 }
 Player FocusPeer(){return rows.SelectedItem as Player??players.Values.FirstOrDefault(x=>x.id!=self);}
 void RenderStats(){
  var p=FocusPeer();profile.Enabled=p!=null;
  if(p!=null&&p.offline){routeInfo.Text=Short(NameOf(p.id),16);netInfo.Text="Не в сети · вышел в "+p.left.ToString("HH:mm");graph.Invalidate();return;}
  routeInfo.Text=p==null?"Соединение":Short(NameOf(p.id),14)+"   ·   "+(PlayerRoute(p)??(p.id==self?"Ваш компьютер":"Ожидание"));
  netInfo.Text=p==null?"Выберите участника для диагностики":p.id==self?"Ваш адрес в сети    "+address:Details(p)+"\r\n"+Loss(p);
  graph.Invalidate();
 }
 string Report(){
  var lines=new List<string>{"Orbit LAN 4.2.2 · "+route.Text+" · "+players.Count};
  foreach(var p in players.Values)if(p.id!=self){
   var r=PlayerRoute(p)??"—";if(r.StartsWith("Relay"))r="Steam Relay";
   lines.Add("Канал "+lines.Count+" · "+r+"\r\n"+Details(p)+"\r\n"+Loss(p));
  }return string.Join("\r\n",lines);
 }
 void Chart(object sender,PaintEventArgs e){
  var g=e.Graphics;int h=graph.Height-3,w=graph.Width-2;
  using(var pen=new Pen(field))for(int i=0;i<4;i++)g.DrawLine(pen,0,1+h*i/3,w,1+h*i/3);
  var p=FocusPeer();if(p==null||!Fresh(p)||p.stats.points.Count<2)return;
  var a=p.stats.points.ToArray();float max=Math.Max(10,a.Max(v=>v.value)*1.15f);
  var pts=a.Select((v,i)=>new PointF(i*w/(float)(a.Length-1),h-h*v.value/max)).ToArray();
  g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var brush=new LinearGradientBrush(graph.ClientRectangle,Color.FromArgb(115,blue),Color.Transparent,90f))
   g.FillPolygon(brush,pts.Concat(new[]{new PointF(w,h),new PointF(0,h)}).ToArray());
  using(var pen=new Pen(Color.Turquoise,2))g.DrawLines(pen,pts);
 }
}
