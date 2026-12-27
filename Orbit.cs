using Microsoft.Win32;
using System.Drawing.Drawing2D;
using System;
using System.Windows.Forms;
using System.Drawing;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Collections.Generic;
partial class Orbit:Form {
 Color bg=ColorTranslator.FromHtml("#10151F"),panel=ColorTranslator.FromHtml("#1A2130"),blue=ColorTranslator.FromHtml("#4C86F0"),field=Color.FromArgb(42,53,73),muted=ColorTranslator.FromHtml("#B3BAC4");
 Button host,join,start,copy,paste,steam;
 TextBox code,log;

 Label status,hint,steamState;
 Process proc;
 bool guest,live;
 string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OrbitLAN","4.0.0-roster");
 string exe {get{return Path.Combine(dir,"porthole.exe");}}
 void Round(Control c,int r){var p=new GraphicsPath();int w=c.Width-2*r-1,h=c.Height-2*r-1;for(int i=0;i<4;i++)p.AddArc(i==1||i==2?w:0,i>1?h:0,r*2,r*2,180+90*i,90);p.CloseFigure();c.Region=new Region(p);p.Dispose();}
 T Put<T>(T c,int x,int y,int w,int h,string t,int size=11) where T:Control {
 c.Font=new Font("Segoe UI",size);c.SetBounds(x,y,w,h);c.Text=t;c.ForeColor=Color.White;c.BackColor=field;Controls.Add(c);c.BringToFront();return c;}
 Label L(int x,int y,int w,string s,int size=10,int h=26){var l=Put(new Label(),x,y,w,h,s,size);l.BackColor=panel;l.ForeColor=muted;return l;}
 Button B(int x,int y,int w,string s,Action act,int h=42){var b=Put(new Button(),x,y,w,h,s);b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;b.Cursor=Cursors.Hand;b.Click+=delegate{act();};Round(b,9);return b;}
 TextBox Box(int x,int y,int w){var b=Put(new TextBox{BorderStyle=BorderStyle.FixedSingle},x,y,w,32,"",13);return b;}
 bool Online(){try{return Process.GetProcessesByName("steam").Length>0&&Convert.ToInt64(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam\ActiveProcess","ActiveUser",0))!=0;}catch{return false;}}
 void SteamStatus(){bool ok=Online();steamState.Text=ok?"●   Steam  ·  Выполнен вход":"●   Войдите в Steam";steamState.ForeColor=ok?Color.LightGreen:Color.SandyBrown;}
 Button routeMenu; Label inviteInfo; ComboBox route; Button kick; CheckBox wider;
 static Bitmap FetchAvatar(string id){
 using(var client=new WebClient()){
 client.Headers["User-Agent"]="OrbitLAN/3.14.0";
 string xml=client.DownloadString("https://steamcommunity.com/profiles/"+id+"/?xml=1");
 var match=Regex.Match(xml,@"<avatarMedium>\s*(?:<!\[CDATA\[)?(https://avatars(?:\.[a-z0-9-]+)?\.steamstatic\.com/[a-fA-F0-9]{40}_medium\.jpg)");
 if(!match.Success)return null;
 using(var stream=new MemoryStream(client.DownloadData(match.Groups[1].Value)))
 using(var img=Image.FromStream(stream))return new Bitmap(img,64,64);
 }}
 async void LoadAvatar(Player p){
 if(!Regex.IsMatch(p.id,@"\A[0-9]{17}\z"))return;
 try{var pic=await Task.Run(()=>FetchAvatar(p.id));if(pic==null)return;
 Player now;if(IsDisposed||!players.TryGetValue(p.id,out now)||now!=p){pic.Dispose();return;}
 p.avatar=pic;rows.Invalidate();}catch(Exception){/* Keep the initial when Steam is unavailable. */}
 }
 string KickCommand(Player p){
 Player current;
 if(guest||!live||self==""||p==null||p.id==self||!Regex.IsMatch(p.id,@"\A[0-9]{1,20}\z")||!players.TryGetValue(p.id,out current)||current!=p)return null;
 return "kick "+p.id;
 }
 void UpdateKick(){inviteSteam.Visible=!guest&&live&&self!=""&&key!="";kick.Visible=!guest&&live&&self!="";kick.Enabled=KickCommand(rows.SelectedItem as Player)!=null;}
 void KickSelected(){
 var p=rows.SelectedItem as Player;var command=KickCommand(p);var session=proc;
 if(command==null||session==null)return;
 string title=String.IsNullOrWhiteSpace(p.name)?p.id:p.name;
 if(MessageBox.Show(this,"Исключить игрока «"+title+"» из комнаты?\nSteam ID: "+p.id+"\n\nИгрок сможет снова войти по ссылке.","Исключить игрока",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 if(proc!=session||KickCommand(p)!=command)return;
 try{session.StandardInput.WriteLine(command);Note("Отправлен запрос на исключение игрока "+title+".");}
 catch(Exception){Note("Комната уже закрыта или соединение прервано.");}
 }
 void PaintAvatar(Graphics g,Player p,string name,int y){
 var rect=new Rectangle(3,y+6,33,33);var save=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
 using(var circle=new GraphicsPath()){circle.AddEllipse(rect);g.SetClip(circle,CombineMode.Intersect);
 if(p.avatar!=null){g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(p.avatar,rect);}
 else{using(var b=new SolidBrush(Color.FromArgb(53,85,134)))g.FillRectangle(b,rect);
 TextRenderer.DrawText(g,System.Globalization.StringInfo.GetNextTextElement(name),rows.Font,rect,Color.White,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);}}
 g.Restore(save);
 }
 class Player{public int lan=-1,failed;public bool probing,reported;public DateTime measured,nextProbe;public Bitmap avatar;public string id,name,ip,via;public int ping=-1;public DateTime seen;}
 Dictionary<string,Player> players=new Dictionary<string,Player>();
 string self="";
 Label count,empty;
 ListBox rows;
 Player FindPlayer(string id){
 Player p;if(!players.TryGetValue(id,out p)){p=new Player{id=id};players[id]=p;rows.Items.Add(p);LoadAvatar(p);}return p;}
 void RemovePlayer(string id){CloseWorld(id);Player p;if(players.TryGetValue(id,out p)){rows.Items.Remove(p);players.Remove(id);if(p.avatar!=null)p.avatar.Dispose();}}
 void UpdateRows(){
 count.Text="Участники   ·   "+players.Count;empty.Visible=players.Count==0;rows.Invalidate();UpdateKick();
 }
 void SetupRoster(){
 Paint+=delegate(object sender,PaintEventArgs e){using(var b=new SolidBrush(panel))using(var p=new GraphicsPath()){p.AddArc(776,82,32,32,180,90);p.AddArc(1142,82,32,32,270,90);p.AddArc(1142,574,32,32,0,90);p.AddArc(776,574,32,32,90,90);p.CloseFigure();e.Graphics.FillPath(b,p);}};
 count=L(796,100,352,"Участники   ·   0",16,36);count.ForeColor=Color.White;
 L(835,159,115,"Ник Steam");L(958,159,118,"IP в LAN");L(1090,159,67,"Пинг");
 rows=Put(new ListBox{DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=46,BorderStyle=BorderStyle.None,IntegralHeight=false},793,190,369,276,"");
 inviteSteam=B(797,485,222,"Пригласить из Steam",()=>FriendsDialog(false));inviteSteam.BackColor=blue;inviteSteam.Visible=false;kick=B(1029,485,123,"Исключить",KickSelected);kick.BackColor=Color.FromArgb(153,54,67);kick.Visible=false;rows.SelectedIndexChanged+=delegate{UpdateKick();};rows.BackColor=panel;rows.DrawItem+=DrawPlayer;
 empty=L(799,245,342,"После входа в комнату здесь появятся участники сети.",11,75);empty.TextAlign=ContentAlignment.MiddleCenter;
 L(797,548,355,"Двойной щелчок по игроку копирует его IP.\nПКМ копирует адрес мира Minecraft.",9,48);
 rows.MouseUp+=delegate(object o,MouseEventArgs ev){if(ev.Button!=MouseButtons.Right)return;int ix=rows.IndexFromPoint(ev.Location);if(ix<0)return;var pl=(Player)rows.Items[ix];WorldBridge b;if(bridges.TryGetValue(pl.id,out b)){try{Clipboard.SetText(b.ip+":"+b.port);Note("Адрес мира скопирован. Вставьте в «Прямое подключение».");}catch{Note("Буфер обмена занят.");}}else Note("Объявление мира ещё не получено.");};rows.DoubleClick+=delegate{var p=rows.SelectedItem as Player;if(p!=null&&!String.IsNullOrEmpty(p.ip))try{Clipboard.SetText(p.ip);Note("IP скопирован.");}catch{Note("Буфер обмена занят.");}};
 }
 void DrawPlayer(object sender,DrawItemEventArgs e){
 if(e.Index<0||e.Index>=rows.Items.Count)return;var p=(Player)rows.Items[e.Index];int y=e.Bounds.Y;
 using(var b=new SolidBrush((e.State&DrawItemState.Selected)!=0?field:panel))e.Graphics.FillRectangle(b,e.Bounds);
 var f=TextFormatFlags.NoPrefix|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine;
 string name=String.IsNullOrWhiteSpace(p.name)||p.name==p.id?(p.id==self?"Вы":p.id):p.name+(p.id==self?" (вы)":"");
 PaintAvatar(e.Graphics,p,name,y);TextRenderer.DrawText(e.Graphics,name,rows.Font,new Rectangle(42,y,118,45),p.id==self?Color.LightSkyBlue:Color.White,f);
 var via=PlayerRoute(p);TextRenderer.DrawText(e.Graphics,p.ip??"—",hint.Font,new Rectangle(162,y,130,via==null?45:24),muted,f);
 if(via!=null)TextRenderer.DrawText(e.Graphics,via,Font,new Rectangle(162,y+23,128,20),Color.LightSkyBlue,f);bool valid=p.id!=self&&p.ping>=0&&(DateTime.UtcNow-p.seen).TotalSeconds<15;
 bool lan=p.id!=self&&p.lan>=0&&(DateTime.UtcNow-p.measured).TotalSeconds<12;
 int value=lan?p.lan:valid?p.ping:-1;
 TextRenderer.DrawText(e.Graphics,value<0?"—":value+" мс",hint.Font,new Rectangle(289,y,71,value<0?45:24),value<0?muted:value<100?Color.LightGreen:Color.SandyBrown,f);
 if(value>=0)TextRenderer.DrawText(e.Graphics,lan?"LAN":"Steam",hint.Font,new Rectangle(289,y+22,71,21),muted,f);
 using(var pen=new Pen(field))e.Graphics.DrawLine(pen,0,y+45,360,y+45);
 }
 void RefreshPlayers(){
 if(proc==null||!live)return;
 try{proc.StandardInput.WriteLine("members");}catch(IOException){}catch(InvalidOperationException){}
 UpdateRows();}
 void RosterEvent(Dictionary<string,object> d,string ev){
 string id=d.ContainsKey("steam_id")?d["steam_id"].ToString():"";
 if(ev=="steam_id"){self=id;FindPlayer(id);}
 if(ev=="members"){
 foreach(var item in (System.Collections.IEnumerable)d["members"]){var m=(Dictionary<string,object>)item;FindPlayer(m["steam_id"].ToString()).name=Convert.ToString(m["name"]);}}
 if(ev=="member"){syncAfter=DateTime.MinValue;if((bool)d["present"])FindPlayer(id).name=Convert.ToString(d["name"]);else RemovePlayer(id);}
 if(ev=="link"&&players.ContainsKey(id)&&d["ping_ms"]!=null){var p=players[id];if(d.ContainsKey("connecting")&&Convert.ToBoolean(d["connecting"])){p.ping=-1;p.via="Подключение";}else{p.ping=Convert.ToInt32(d["ping_ms"]);p.seen=DateTime.UtcNow;if(d.ContainsKey("relayed")&&d["relayed"]!=null)p.via=Convert.ToBoolean(d["relayed"])?"Relay "+(d.ContainsKey("relay")?Convert.ToString(d["relay"]):""):"Прямой P2P";}}
 if(ev=="peer_connected"&&id!="")FindPlayer(id);
 if(ev=="peer_disconnected"&&players.ContainsKey(id))players[id].ping=-1;
 UpdateRows();}
 void PrepareRoster(){
 var file=Path.Combine(dir,@"addons\bundled\virtual-lan\main.luau");
 string lua=File.ReadAllText(file);if(lua.Contains("ORBIT_ROW "))return;
 const string mark="porthole.ui.set_member_field({";
 if(!lua.Contains(mark))throw new Exception("Несовместимая версия Virtual LAN.");
 string extra=@"-- Orbit LAN: relay the same virtual address to the local player list.
        porthole.log(""ORBIT_ROW "" .. m.steam_id .. "" "" .. (on and octet and (subnet() .. ""."" .. octet) or ""-""))
        ";
 File.WriteAllText(file,lua.Replace(mark,extra+mark),new UTF8Encoding(false));
 }


 public sealed class Room{
 public string Id,Name,Password,Target,Owner;
 public bool Guest,Public;
 public int Route,Limit=8;
 public long Used;
 public override string ToString(){return Name+(Guest?"":"    ·    "+Limit+" мест");}
 }
 string roomRoot=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OrbitLAN","rooms-v1");
 List<Room> rooms=new List<Room>();
 Room current;
 ListBox picker;
 Button editRoom;
 bool populating;
 string Account(){return Convert.ToString(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam\ActiveProcess","ActiveUser",0));}
 string RoomFile(Room r){return Path.Combine(roomRoot,r.Id+".room");}
 static string RandomSecret(){
 var bytes=new byte[16];using(var rng=RandomNumberGenerator.Create())rng.GetBytes(bytes);
 return BitConverter.ToString(bytes).Replace("-","").ToLowerInvariant();}
 static string Invite(Room r){return String.IsNullOrEmpty(r.Target)?"":"orbitlan://lan/"+r.Target+"/"+r.Password;}
 void SaveRoom(Room r){
 Directory.CreateDirectory(roomRoot);
 string file=RoomFile(r),tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
 byte[] raw=Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(r));
 var data=ProtectedData.Protect(raw,null,DataProtectionScope.CurrentUser);
 try{File.WriteAllBytes(tmp,data);if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);}
 finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 void LoadRooms(){
 rooms.Clear();if(!Directory.Exists(roomRoot))return;
 foreach(var file in Directory.GetFiles(roomRoot,"*.room"))try{
 var plain=ProtectedData.Unprotect(File.ReadAllBytes(file),null,DataProtectionScope.CurrentUser);
 var r=new JavaScriptSerializer().Deserialize<Room>(Encoding.UTF8.GetString(plain));
 if(!Regex.IsMatch(r.Id,@"\A[a-f0-9]{32}\z")||Path.GetFileNameWithoutExtension(file)!=r.Id||r.Limit<2||r.Limit>250||r.Route<0||r.Route>2||!Regex.IsMatch(r.Password,@"\A[a-f0-9]{32}\z")||(!String.IsNullOrEmpty(r.Target)&&!Regex.IsMatch(r.Target,@"\A[a-zA-Z0-9]{3,24}\z")))throw new InvalidDataException();
 if(r.Owner==Account())rooms.Add(r);
 }catch{Note("Не удалось прочитать одну из сохранённых комнат.");}
 rooms.Sort((x,y)=>y.Used.CompareTo(x.Used));
 }
 void StyleList(ComboBox c){
 c.DrawMode=DrawMode.OwnerDrawFixed;c.ItemHeight=26;
 c.DrawItem+=delegate(object sender,DrawItemEventArgs e){
 int i=e.Index<0?c.SelectedIndex:e.Index;
 using(var br=new SolidBrush((e.State&DrawItemState.Selected)!=0&&c.DroppedDown?blue:field))e.Graphics.FillRectangle(br,e.Bounds);
 if(i>=0&&i<c.Items.Count)TextRenderer.DrawText(e.Graphics,c.Items[i].ToString(),c.Font,e.Bounds,Color.White,TextFormatFlags.NoPrefix|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine);
 };
 }
 Label roomTitle,summary,sideHelp;
 Button journal;
 void Surface(Graphics g,int x,int y,int w,int h){
 using(var b=new SolidBrush(panel))using(var p=new GraphicsPath()){
 p.AddArc(x,y,28,28,180,90);p.AddArc(x+w-28,y,28,28,270,90);p.AddArc(x+w-28,y+h-28,28,28,0,90);p.AddArc(x,y+h-28,28,28,90,90);p.CloseFigure();g.FillPath(b,p);}
 }
 void DrawRoom(object sender,DrawItemEventArgs e){
 if(e.Index<0||e.Index>=picker.Items.Count)return;
 int y=e.Bounds.Y;var room=picker.Items[e.Index] as Room;bool chosen=(e.State&DrawItemState.Selected)!=0;
 using(var b=new SolidBrush(chosen?Color.FromArgb(42,61,97):panel))e.Graphics.FillRectangle(b,e.Bounds);
 var flags=TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter;
 using(var font=new Font("Segoe UI Semibold",11))TextRenderer.DrawText(e.Graphics,room==null?(guest?"＋  По новой ссылке":"＋  Новая комната"):room.Name,font,new Rectangle(10,y+5,e.Bounds.Width-19,25),room==null?Color.FromArgb(145,191,255):Color.White,flags);
 string line=room==null?(guest?"Вставьте приглашение":"Сохранить и открыть"):room.Guest?"Приглашение друга":(room.Public?"Публичная":"Для друзей")+"   ·   до "+room.Limit;
 TextRenderer.DrawText(e.Graphics,line,Font,new Rectangle(11,y+30,e.Bounds.Width-22,20),muted,flags);
 }
 void SetupRooms(){
 L(40,102,210,"Комнаты",16,36).ForeColor=Color.White;
 host=B(38,151,94,"Мои",()=>{if(guest)Mode(false);},36);join=B(139,151,114,"Друзья",()=>{if(!guest)Mode(true);},36);
 picker=Put(new ListBox{BorderStyle=BorderStyle.None,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=58,IntegralHeight=false},36,202,220,292,"");
 picker.BackColor=panel;picker.DrawItem+=DrawRoom;
 sideHelp=L(42,516,205,"",10,72);
 picker.SelectedIndexChanged+=delegate{if(!populating)SelectRoom(picker.SelectedItem as Room);};
 roomTitle=L(306,101,428,"",16,38);roomTitle.ForeColor=Color.White;roomTitle.AutoEllipsis=true;
 editRoom=B(306,154,428,"Настроить",EditRoom,38);
 }
 void WindowPaint(object sender,PaintEventArgs e){
 var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
 using(var b=new SolidBrush(panel)){g.FillRectangle(b,0,0,1196,65);g.FillRectangle(b,0,621,1196,Height);}
 Surface(g,22,82,248,524);Surface(g,284,82,476,524);
 using(var b=new SolidBrush(blue))g.FillEllipse(b,30,17,31,31);
 var save=g.Save();g.TranslateTransform(45,33);g.RotateTransform(-26);
 using(var pen=new Pen(Color.FromArgb(163,221,255),2))g.DrawEllipse(pen,-23,-6,46,12);g.Restore(save);
 using(var pen=new Pen(field))g.DrawLine(pen,305,316,734,316);
 }
 void Populate(Room selected){
 populating=true;picker.Items.Clear();picker.Items.Add(guest?"＋  Войти по новой ссылке":"＋  Новая комната");
 foreach(var r in rooms)if(r.Guest==guest)picker.Items.Add(r);
 picker.SelectedIndex=selected!=null&&picker.Items.Contains(selected)?picker.Items.IndexOf(selected):0;
 populating=false;
 }
 void ShowInvitation(){
 bool canEdit=guest&&!code.ReadOnly;
 code.Visible=canEdit;inviteInfo.Visible=!canEdit;
 inviteInfo.Text=code.Text.Length>0?"Ссылка сохранена для этой комнаты":guest?"Подключение по приглашению":"Ссылка появится после открытия комнаты";
 }
 void SelectRoom(Room r){
 current=r;wider.Checked=r!=null&&r.Public;route.SelectedIndex=r==null?0:r.Route;
 code.Text=r==null?"":Invite(r);code.ReadOnly=!guest||r!=null;
 paste.Visible=guest&&r==null;copy.Visible=r!=null&&code.Text.Length>0;code.Width=428;code.UseSystemPasswordChar=true;roomTitle.Text=r!=null?r.Name:guest?"Войти по ссылке":"Новая комната";sideHelp.Visible=!guest;sideHelp.Text=picker.Items.Count>1?"Выберите комнату в списке. Одновременно активна одна сеть.":guest?"После входа приглашение сохранится здесь.":"Сохранённые комнаты появятся здесь.";
 ShowInvitation();editRoom.Text=r==null?(guest?"Сохранить приглашение":"Название и лимит игроков"):"Настройки комнаты";
 start.Text=guest?"Подключиться к сети":r==null?"Создать и открыть комнату":"Открыть комнату";
 hint.Text=r==null?"Откройте ссылку от друга или вставьте её ниже.":"Сохранённое приглашение";
 }
 Room MakeRoom(string name){
 var r=new Room{Id=Guid.NewGuid().ToString("N"),Owner=Account(),Guest=guest,Name=name,Route=route.SelectedIndex,Public=!guest&&wider.Checked,Used=DateTime.UtcNow.Ticks};
 if(guest){r.Target=ParseLink();if(r.Target==null)throw new Exception("Сначала вставьте приглашение.");r.Password=secret;}
 else r.Password=RandomSecret();
 return r;
 }
 bool demoRoom; void EditRoom(){
 try{
 if(!demoRoom&&current==null&&(Account()==""||Account()=="0")){Note("Для сохранения войдите в Steam.");return;}if(current==null&&guest&&ParseLink()==null){Note("Вставьте ссылку, затем сохраните комнату.");return;}
 using(var f=new Form{Text="Orbit LAN  •  Комната",BackColor=bg,ForeColor=Color.White,Font=new Font("Segoe UI",11),ClientSize=new Size(500,312),FormBorderStyle=FormBorderStyle.FixedDialog,StartPosition=FormStartPosition.CenterParent,MaximizeBox=false,MinimizeBox=false}){
 Dark(f);var title=new Label{Text="Название на этом компьютере",Left=22,Top=20,Width=450,Height=26};
 var name=new TextBox{Left=22,Top=50,Width=456,MaxLength=44,Text=current==null?(guest?"У друзей ":"Моя комната ")+(picker.Items.Count):current.Name,BackColor=field,ForeColor=Color.White};
 var frame=InputFrame(name,22,47,456);
 var cap=new TextBox{Text=(current==null?8:current.Limit).ToString(),MaxLength=3,TextAlign=HorizontalAlignment.Center};
 var num=InputFrame(cap,367,96,70);var minus=DialogButton("−",325,96,36,36,field);var plus=DialogButton("+",443,96,36,36,field);
 minus.Visible=plus.Visible=num.Visible=!guest;
 Action<int> adjust=delegate(int step){int n;if(!int.TryParse(cap.Text,out n))n=8;cap.Text=Math.Max(2,Math.Min(250,n+step)).ToString();};
 minus.Click+=delegate{adjust(-1);};plus.Click+=delegate{adjust(1);};
 var label=new Label{Text=guest?"Для входа будет использоваться сохранённая ссылка.":"Максимум игроков, включая вас",Left=22,Top=104,Width=guest?456:296,Height=44};
 var reset=new CheckBox{Left=22,Top=144,Width=450,Height=32,Text="Сменить ссылку и отключить старую",Visible=current!=null&&!guest};
 var info=new Label{Left=22,Top=184,Width=455,Height=52,ForeColor=muted,Text=guest?"Подключение доступно, пока хозяин держит комнату открытой.":"Ссылка сохраняется между сеансами. Новую ссылку можно будет скопировать после запуска."};
 var del=new Button{Left=22,Top=250,Width=132,Height=40,Text="Удалить",Visible=current!=null,BackColor=Color.FromArgb(141,53,67),FlatStyle=FlatStyle.Flat};
 var cancel=new Button{Left=181,Top=250,Width=137,Height=40,Text="Отмена",DialogResult=DialogResult.Cancel,BackColor=field,FlatStyle=FlatStyle.Flat};
 var save=new Button{Left=332,Top=250,Width=146,Height=40,Text="Сохранить",BackColor=blue,FlatStyle=FlatStyle.Flat};
 foreach(var b in new[]{del,cancel,save}){b.FlatAppearance.BorderSize=0;Round(b,7);}reset.FlatStyle=FlatStyle.Flat;f.Controls.AddRange(new Control[]{title,frame,num,minus,plus,label,reset,info,del,cancel,save});f.AcceptButton=save;f.CancelButton=cancel;
 del.Click+=delegate{if(MessageBox.Show(f,"Удалить «"+current.Name+"» из сохранённых комнат?","Orbit LAN",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 try{File.Delete(RoomFile(current));rooms.Remove(current);Populate(null);SelectRoom(null);f.Close();}catch(Exception e){MessageBox.Show(f,e.Message);}};
 save.Click+=delegate{try{
 string text=name.Text.Trim();if(text=="")throw new Exception("Введите название.");
 if(rooms.Exists(x=>x!=current&&x.Guest==guest&&String.Equals(x.Name,text,StringComparison.OrdinalIgnoreCase)))throw new Exception("Такое название уже есть.");
 var js=new JavaScriptSerializer();var r=current==null?MakeRoom(text):js.Deserialize<Room>(js.Serialize(current));
 r.Name=text;int limit;if(!int.TryParse(cap.Text,out limit)||limit<2||limit>250)throw new Exception("Укажите от 2 до 250 игроков.");r.Limit=limit;r.Public=!guest&&wider.Checked;r.Route=route.SelectedIndex;
 if(reset.Checked){r.Password=RandomSecret();r.Target=null;}
 SaveRoom(r);rooms.Remove(current);rooms.Insert(0,r);Populate(r);SelectRoom(r);f.Close();
 }catch(Exception e){MessageBox.Show(f,e.Message);}};
 if(demoRoom)Snapshot(f,"editor.png"); f.ShowDialog(this);}
 }catch(Exception e){Note(e.Message);}
 }
 void Remember(){
 if(proc==null||!live)return;
 try{
 if(guest&&current==null){
 current=rooms.Find(x=>x.Guest&&Invite(x)==code.Text.Trim());
 if(current==null){current=MakeRoom("У друзей · "+DateTime.Now.ToString("dd.MM HH:mm:ss"));rooms.Add(current);}
 }
 if(current==null)return;
 if(!guest)current.Target=key;
 current.Route=route.SelectedIndex;current.Public=!guest&&wider.Checked;current.Used=DateTime.UtcNow.Ticks;
 roomTitle.Text=current.Name;SaveRoom(current);MarkRoom(current);rooms.Remove(current);rooms.Insert(0,current);Populate(current);
 }catch(Exception e){Note("Не удалось сохранить комнату: "+e.Message);}
 }
 Button inviteSteam;
 class Friend{
 public ulong Id;public string Name;public int State;
 public string Status{get{return new[]{"Не в сети","В сети","Занят","Отошёл","Нет на месте","Хочет обменяться","Хочет играть","Невидимый"}[Math.Max(0,Math.Min(7,State))];}}
 }
 static class SteamFriends {
 const string lib="steam_api64.dll";
 const System.Runtime.InteropServices.CallingConvention cc=System.Runtime.InteropServices.CallingConvention.Cdecl;
 [System.Runtime.InteropServices.DllImport("kernel32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]static extern IntPtr LoadLibraryW(string file);
 [System.Runtime.InteropServices.DllImport(lib,CallingConvention=cc)]static extern IntPtr SteamAPI_SteamUtils_v010(); [System.Runtime.InteropServices.DllImport(lib,CallingConvention=cc)]static extern uint SteamAPI_ISteamUtils_GetAppID(IntPtr utils); [System.Runtime.InteropServices.DllImport(lib,CallingConvention=cc)]static extern int SteamAPI_InitFlat(IntPtr error);
 [System.Runtime.InteropServices.DllImport(lib,CallingConvention=cc)]static extern void SteamAPI_Shutdown();
 [System.Runtime.InteropServices.DllImport(lib,CallingConvention=cc)]static extern void SteamAPI_RunCallbacks();
 [System.Runtime.InteropServices.DllImport(lib,CallingConvention=cc)]static extern IntPtr SteamAPI_SteamFriends_v018();
 [System.Runtime.InteropServices.DllImport(lib,CallingConvention=cc)]static extern IntPtr SteamAPI_SteamUser_v023();
 [System.Runtime.InteropServices.DllImport(lib,CallingConvention=cc)]static extern ulong SteamAPI_ISteamUser_GetSteamID(IntPtr user);
 [System.Runtime.InteropServices.DllImport(lib,CallingConvention=cc)]static extern int SteamAPI_ISteamFriends_GetFriendCount(IntPtr api,int flags);
 [System.Runtime.InteropServices.DllImport(lib,CallingConvention=cc)]static extern ulong SteamAPI_ISteamFriends_GetFriendByIndex(IntPtr api,int index,int flags);
 [System.Runtime.InteropServices.DllImport(lib,CallingConvention=cc)]static extern IntPtr SteamAPI_ISteamFriends_GetFriendPersonaName(IntPtr api,ulong id);
 [System.Runtime.InteropServices.DllImport(lib,CallingConvention=cc)]static extern int SteamAPI_ISteamFriends_GetFriendPersonaState(IntPtr api,ulong id);
 [System.Runtime.InteropServices.DllImport(lib,CallingConvention=cc)]static extern byte SteamAPI_ISteamFriends_InviteUserToGame(IntPtr api,ulong id,byte[] message);
 static IntPtr api;
 static bool started;
 public static void Open(string root,string account){
 var path=Path.Combine(root,lib);
 using(var sha=SHA256.Create())if(BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","")!="EB17909A76668CF9AE0B92A618A34A50F6C73D3A6787CB4DD8CE36A8B10BFB75")throw new Exception("Версия Steam API не совпадает с версией Orbit.");
 if(LoadLibraryW(path)==IntPtr.Zero)throw new Exception("Не удалось загрузить Steam API.");


 if(SteamAPI_InitFlat(IntPtr.Zero)!=0)throw new Exception("Не удалось подключиться к Steam. Проверьте вход и AppID в настройках.");started=true;var utils=SteamAPI_SteamUtils_v010();if(utils==IntPtr.Zero||SteamAPI_ISteamUtils_GetAppID(utils)!=appId)throw new Exception("Steam не принял AppID. В настройках можно вернуть Spacewar.");

 api=SteamAPI_SteamFriends_v018();
 var user=SteamAPI_SteamUser_v023();
 if(api==IntPtr.Zero||user==IntPtr.Zero||SteamAPI_ISteamUser_GetSteamID(user).ToString()!=account)throw new Exception("Проверьте аккаунт хозяина комнаты в Steam.");
 }
 public static void Close(){if(started){SteamAPI_Shutdown();started=false;api=IntPtr.Zero;}}
 static string Utf8(IntPtr ptr){
 if(ptr==IntPtr.Zero)return "";
 int n=0;while(n<512&&System.Runtime.InteropServices.Marshal.ReadByte(ptr,n)!=0)n++;
 var b=new byte[n];System.Runtime.InteropServices.Marshal.Copy(ptr,b,0,n);return Encoding.UTF8.GetString(b);
 }
 public static List<Friend> Get(){
 int n=SteamAPI_ISteamFriends_GetFriendCount(api,4);
 if(n<0)throw new Exception("Список друзей недоступен. Проверьте подключение Steam.");
 var list=new List<Friend>();
 for(int i=0;i<n;i++){
 ulong id=SteamAPI_ISteamFriends_GetFriendByIndex(api,i,4);if(id==0)continue;
 string name=Utf8(SteamAPI_ISteamFriends_GetFriendPersonaName(api,id));
 list.Add(new Friend{Id=id,Name=String.IsNullOrWhiteSpace(name)?id.ToString():Regex.Replace(name,@"[\p{C}]",""),State=SteamAPI_ISteamFriends_GetFriendPersonaState(api,id)});
 }
 list.Sort((a,b)=>{int r=(a.State==0).CompareTo(b.State==0);return r==0?String.Compare(a.Name,b.Name,StringComparison.CurrentCultureIgnoreCase):r;});return list;
 }
 [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
 struct Callback{public int user,number;public IntPtr data;public int size;}
 [System.Runtime.InteropServices.DllImport(lib,CallingConvention=cc)]static extern void SteamAPI_ManualDispatch_Init();
 [System.Runtime.InteropServices.DllImport(lib,CallingConvention=cc)]static extern int SteamAPI_GetHSteamPipe();
 [System.Runtime.InteropServices.DllImport(lib,CallingConvention=cc)]static extern void SteamAPI_ManualDispatch_RunFrame(int pipe);
 [System.Runtime.InteropServices.DllImport(lib,CallingConvention=cc)]static extern byte SteamAPI_ManualDispatch_GetNextCallback(int pipe,out Callback item);
 [System.Runtime.InteropServices.DllImport(lib,CallingConvention=cc)]static extern void SteamAPI_ManualDispatch_FreeLastCallback(int pipe);
 static int pipe;
 public static void BeginListen(){
 SteamAPI_ManualDispatch_Init();pipe=SteamAPI_GetHSteamPipe();if(pipe==0)throw new Exception("Нет подключения к Steam.");
 }
 public static string Poll(){
 SteamAPI_ManualDispatch_RunFrame(pipe);Callback item;
 while(SteamAPI_ManualDispatch_GetNextCallback(pipe,out item)!=0){
 try{
 if(item.number!=337||item.data==IntPtr.Zero||item.size<10)continue;
 var buf=new byte[Math.Min(item.size-8,256)];
 System.Runtime.InteropServices.Marshal.Copy(IntPtr.Add(item.data,8),buf,0,buf.Length);
 string invite=Decode(Encoding.ASCII.GetString(buf).Split('\0')[0]);
 if(invite!=null)return invite;
 }finally{SteamAPI_ManualDispatch_FreeLastCallback(pipe);}
 }
 return null;
 }
 public static string Decode(string data){
 var m=Regex.Match(data,@"\AORBIT38_([a-zA-Z0-9]{3,24})_([a-f0-9]{32})\z");
 return m.Success?"orbitlan://lan/"+m.Groups[1].Value+"/"+m.Groups[2].Value:null;
 }
 public static bool Send(ulong id,string link){
 string value=link.Replace("orbitlan://lan/","ORBIT38_").Replace('/','_');
 if(Decode(value)!=link)return false;
 return SteamAPI_ISteamFriends_InviteUserToGame(api,id,Encoding.ASCII.GetBytes(value+"\0"))!=0;
 }
 }
 Button inbox;
 Timer pump=new Timer{Interval=300};
 string listening="";
 bool preparing,closing;
 DateTime retryAfter,checkSteam;
 List<string> pending=new List<string>();
 void InboxStatus(){
 inbox.BackColor=pending.Count>0?blue:field;
 inbox.Text=pending.Count>0?"Входящие приглашения  ·  "+pending.Count:listening!=""?"●  Приём приглашений включён":preparing?"Подготовка Steam…":"Приём приглашений недоступен";
 }
 void EndListen(){
 SteamFriends.Close();listening="";pending.Clear();InboxStatus();
 }
 void EnsureListen(){
 if(!Online()){if(listening!="")EndListen();retryAfter=DateTime.UtcNow.AddSeconds(3);InboxStatus();return;}
 string id=(76561197960265728UL+UInt64.Parse(Account())).ToString();
 if(listening==id)return;
 if(listening!="")EndListen();
 try{SteamFriends.Open(dir,id);SteamFriends.BeginListen();listening=id;InboxStatus();Note("Приглашения Steam · AppID "+appId);}
 catch{EndListen();throw;}
 }
 Action joinSteam;
 string lastAccepted="";
 DateTime acceptedAt;
 void SteamAccepted(string link){
 if(String.IsNullOrEmpty(link)||pending.Contains(link)||closing)return;
 if(link==lastAccepted&&(DateTime.UtcNow-acceptedAt).TotalSeconds<4)return;
 lastAccepted=link;acceptedAt=DateTime.UtcNow;
 if(proc!=null||busy||!Enabled||preparing){QueueInvite(link);return;}
 LoadSteamInvite(link);
 if(ParseLink()==null){Note("Steam передал неполное приглашение. Попросите друга повторить его.");return;}
 Note("Приглашение принято в Steam. Подключаюсь к комнате…");
 joinSteam();
 }
 void QueueInvite(string link){
 if(link==null||pending.Contains(link))return;
 if(pending.Count>=16)pending.RemoveAt(0);pending.Add(link);InboxStatus();
 Note("Приглашение Steam сохранено во входящих. Текущий сеанс продолжается.");
 }
 void LoadSteamInvite(string link){
 int preferred=route.SelectedIndex;
 Mode(true);code.Text=link;
 var found=rooms.Find(x=>x.Guest&&Invite(x)==link);
 if(found!=null){Populate(found);SelectRoom(found);}else route.SelectedIndex=preferred;
 hint.Text="Приглашение из Steam";status.Text="●   Приглашение принято";
 RestoreWindow();
 Activate();start.Focus();
 }
 void OpenInbox(){
 if(pending.Count==0){Note(listening!=""?"Нажмите «Играть» в приглашении Steam. Orbit начнёт подключение.":"Проверяю подключение Steam…");retryAfter=DateTime.MinValue;return;}
 if(proc!=null||busy){MessageBox.Show(this,"Приглашение сохранено до закрытия Orbit. Завершите текущий сеанс и откройте входящие.","Orbit LAN");return;}
 var link=pending[0];pending.RemoveAt(0);InboxStatus();LoadSteamInvite(link);
 Note("Приглашение из очереди. Нажмите «Подключиться к сети».");
 }
 async void AutoListen(){
 if(preparing||closing||DateTime.UtcNow<retryAfter)return;
 try{
 if(!File.Exists(exe)){
 if(busy||!Online())return;
 preparing=true;InboxStatus();start.Enabled=false;
 try{await Install();}finally{preparing=false;if(!closing){start.Enabled=true;status.Text="●   Ожидание";}}
 if(closing)return;
 }
 if(listening==""||DateTime.UtcNow>=checkSteam){checkSteam=DateTime.UtcNow.AddSeconds(3);EnsureListen();}
 if(listening!="")SteamAccepted(SteamFriends.Poll());
 }catch(Exception e){if(!closing){EndListen();retryAfter=DateTime.UtcNow.AddSeconds(15);Note("Steam: "+e.Message+" Повтор через 15 секунд.");}}
 }
 void BeginAuto(){
 pump.Tick+=delegate{AutoListen();};pump.Start();AutoListen();
 }

 static void Dark(Form f){f.Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 f.HandleCreated+=delegate{try{int enable=1;DwmSetWindowAttribute(f.Handle,20,ref enable,4);}catch{}};
 }
 [System.Runtime.InteropServices.DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
 Button DialogButton(string text,int x,int y,int w,int h,Color color){
 var b=new Button{Text=text,Left=x,Top=y,Width=w,Height=h,FlatStyle=FlatStyle.Flat,ForeColor=Color.White,BackColor=color,Cursor=Cursors.Hand};
 b.FlatAppearance.BorderSize=0;Round(b,7);return b;
 }
 Panel InputFrame(TextBox t,int x,int y,int w){
 var frame=new Panel{Left=x,Top=y,Width=w,Height=36,BackColor=field};
 t.BorderStyle=BorderStyle.None;t.SetBounds(10,7,w-20,23);t.BackColor=field;t.ForeColor=Color.White;
 frame.Controls.Add(t);Round(frame,7);frame.Click+=delegate{t.Focus();};return frame;
 }
 void FriendsDialog(bool demo){
 var session=proc;string link=code.Text;
 if(!demo&&(session==null||guest||!live||self==""||key==""||link!="orbitlan://lan/"+key+"/"+secret))return;
 try{
 if(!demo){EnsureListen();if(listening==""||listening!=self)throw new Exception("Проверьте аккаунт Steam.");}
 using(var f=new Form{Text="Orbit LAN  •  Друзья Steam",ClientSize=new Size(500,528),BackColor=bg,ForeColor=Color.White,Font=new Font("Segoe UI",11),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
 Dark(f);var title=new Label{Left=22,Top=16,Width=455,Height=35,Text="Пригласить в комнату",Font=new Font("Segoe UI Semibold",16)};
 var search=new TextBox{MaxLength=80};var input=InputFrame(search,22,82,456);
 var label=new Label{Text="Поиск по нику или Steam ID",Left=22,Top=55,Width=445,Height=23,ForeColor=muted};
 var list=new ListBox{Left=22,Top=132,Width=456,Height=228,IntegralHeight=false,ItemHeight=45,DrawMode=DrawMode.OwnerDrawFixed,BorderStyle=BorderStyle.None,ForeColor=Color.White,BackColor=panel};
 var counts=new Label{Left=22,Top=369,Width=456,Height=23,ForeColor=muted};
 var extra=new Label{Left=22,Top=397,Width=456,Height=28,Text="Друг нажимает «Играть» в Steam при открытом Orbit."};
 var note=new Label{Left=22,Top=427,Width=458,Height=28,ForeColor=muted,Font=new Font("Segoe UI",9),Text="Данные входа передаются внутри игрового приглашения."};
 var cancel=DialogButton("Закрыть",22,468,133,40,field);cancel.DialogResult=DialogResult.Cancel;
 var send=DialogButton("Пригласить через Steam",167,468,311,40,blue);
 f.Controls.AddRange(new Control[]{title,label,input,list,counts,extra,note,cancel,send});f.CancelButton=cancel;
 var friends=demo?new List<Friend>{new Friend{Name="Игрок",Id=1,State=1},new Friend{Name="Alex",Id=2}}:SteamFriends.Get();
 list.DrawItem+=delegate(object sender,DrawItemEventArgs e){
 if(e.Index<0||e.Index>=list.Items.Count)return;var fr=(Friend)list.Items[e.Index];int y=e.Bounds.Top;
 using(var br=new SolidBrush((e.State&DrawItemState.Selected)!=0?Color.FromArgb(42,61,97):panel))e.Graphics.FillRectangle(br,e.Bounds);
 using(var br=new SolidBrush(fr.State==0?muted:Color.LightGreen))e.Graphics.FillEllipse(br,12,y+18,9,9);
 var flags=TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter;
 TextRenderer.DrawText(e.Graphics,fr.Name,list.Font,new Rectangle(31,y,238,44),Color.White,flags);
 TextRenderer.DrawText(e.Graphics,players.ContainsKey(fr.Id.ToString())?"В комнате":fr.Status,list.Font,new Rectangle(270,y,155,44),muted,flags|TextFormatFlags.Right);
 };
 Action filter=delegate{
 list.BeginUpdate();list.Items.Clear();string q=search.Text.Trim();
 foreach(var fr in friends)if(fr.Name.IndexOf(q,StringComparison.CurrentCultureIgnoreCase)>=0||fr.Id.ToString().Contains(q))list.Items.Add(fr);
 list.EndUpdate();list.SelectedIndex=-1;send.Enabled=false;counts.Text="Найдено друзей: "+list.Items.Count;
 };
 list.SelectedIndexChanged+=delegate{var who=list.SelectedItem as Friend;send.Enabled=who!=null&&!players.ContainsKey(who.Id.ToString());if(who!=null)counts.Text="Steam ID   "+who.Id;};
 search.TextChanged+=delegate{filter();};filter();
 send.Click+=delegate{
 var who=list.SelectedItem as Friend;if(demo||who==null||guest||!live||session!=proc||players.ContainsKey(who.Id.ToString()))return;
 if(MessageBox.Show(f,"Отправить игровое приглашение с данными входа через Steam?\n\n"+who.Name+"\nSteam ID: "+who.Id,"Приглашение",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 if(!live||session!=proc||link!=code.Text||players.ContainsKey(who.Id.ToString()))return;
 try{
 if(!SteamFriends.Get().Exists(x=>x.Id==who.Id)){filter();return;}
 if(!SteamFriends.Send(who.Id,link)){MessageBox.Show(f,"Steam не принял приглашение. Проверьте подключение.");return;}
 Note("Приглашение передано Steam: "+who.Name);send.Enabled=false;f.Close();

 }catch(Exception e){Note(e.Message);}
 };
 if(demo)Snapshot(f,"friends.png");f.ShowDialog(this);
 }
 }catch(Exception e){Note(e.Message);MessageBox.Show(this,e.Message+" Можно скопировать ссылку вручную.","Друзья Steam");}

 }
 static void Snapshot(Form f,string file){f.Shown+=delegate{f.BeginInvoke((Action)delegate{using(var b=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(b,new Rectangle(0,0,b.Width,b.Height));b.Save(file);}f.Close();});};}
 static uint appId=480;
 Button settings;
 static string PrefPath(){return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OrbitLAN","steam-appid.txt");}
 static uint ValidApp(string value){uint n;return UInt32.TryParse(value.Trim(),System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out n)&&n>0&&n<UInt32.MaxValue?n:0;}
 static uint LoadId(string path){try{uint n=ValidApp(File.ReadAllText(path));if(n!=0)return n;}catch{}return 480;}
 static void StoreId(string path,uint id){
 Directory.CreateDirectory(Path.GetDirectoryName(path));var tmp=path+"."+Guid.NewGuid().ToString("N");
 File.WriteAllText(tmp,id.ToString(),new UTF8Encoding(false));
 if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
 }
 class Game{public uint Id;public string Title;public override string ToString(){return Title+"   ·   "+Id;}}
 static List<Game> Games(){
 var list=new List<Game>();var roots=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 var steam=Convert.ToString(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",""));
 if(!String.IsNullOrEmpty(steam))roots.Add(steam);
 try{foreach(Match m in Regex.Matches(File.ReadAllText(Path.Combine(steam,"steamapps","libraryfolders.vdf")),@"""path""\s+""([^""]+)""")){
 string root=m.Groups[1].Value.Replace(@"\\",@"\");if(Regex.IsMatch(root,@"^[A-Za-z]:[\\/]"))roots.Add(root);
 }}catch{}
 foreach(var root in roots)try{
 foreach(var file in Directory.GetFiles(Path.Combine(root,"steamapps"),"appmanifest_*.acf"))try{
 string acf=File.ReadAllText(file);uint id=ValidApp(Regex.Match(acf,@"""appid""\s+""(\d+)""").Groups[1].Value);
 string title=Regex.Match(acf,@"""name""\s+""([^""]+)""").Groups[1].Value;
 if(id!=0&&id!=480&&title!=""&&!list.Exists(x=>x.Id==id))list.Add(new Game{Id=id,Title=title});
 }catch{}
 }catch{}
 list.Sort((a,b)=>String.Compare(a.Title,b.Title,StringComparison.CurrentCultureIgnoreCase));
 list.Insert(0,new Game{Id=480,Title="Spacewar"});return list;
 }
 bool previewSettings;
 void AppSettings(){
 using(var f=new Form{Text="Orbit LAN  •  Настройки",ClientSize=new Size(525,735),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=bg,ForeColor=Color.White,Font=new Font("Segoe UI",11)}){
 Dark(f);f.AutoScroll=true;f.ClientSize=new Size(525,Math.Min(735,Screen.FromControl(this).WorkingArea.Height-50));var adapter=AdapterBox(f);
 var heading=new Label{Text="Игра в Steam",Left=22,Top=15,Width=480,Height=36,Font=new Font("Segoe UI Semibold",16)};
 var label=new Label{Text="Поиск по названию или ручной ввод AppID",Left=22,Top=63,Width=480,Height=27,ForeColor=muted};
 var search=new TextBox{MaxLength=100};var frame=InputFrame(search,22,93,481);
 var list=new ListBox{Left=22,Top=144,Width=481,Height=177,IntegralHeight=false,BorderStyle=BorderStyle.None,ForeColor=Color.White,BackColor=panel,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=34};
 var selected=new Label{Left=22,Top=333,Width=480,Height=26,AutoEllipsis=true,ForeColor=Color.LightSkyBlue};
 var info=new Label{Left=22,Top=367,Width=482,Height=94,ForeColor=muted,Text="Одинаковый AppID нужен всем игрокам. Используйте игру, доступную каждому. Steam может учитывать игровое время. Приглашения и сеть поддерживаются не всеми играми."};
 var resume=new CheckBox{Left=22,Top=462,Width=490,Height=32,Checked=ResumeEnabled(),Text="При запуске открывать последнюю комнату или входить в неё"};var login=new CheckBox{Left=22,Top=496,Width=490,Height=32,Checked=LoginEnabled(),Text="Запускать вместе с Windows сразу в трей"};
 var toTray=new CheckBox{Left=22,Top=530,Width=490,Height=32,Checked=closeToTray,Text="При закрытии окна сворачивать в трей"};
 f.Controls.AddRange(new Control[]{resume,login,toTray});var reset=DialogButton("Вернуть Spacewar",22,680,181,42,field);
 var cancel=DialogButton("Отмена",213,680,110,42,field);cancel.DialogResult=DialogResult.Cancel;
 var save=DialogButton("Применить",333,680,170,42,blue);
 f.Controls.AddRange(new Control[]{heading,label,frame,list,selected,info,reset,cancel,save});f.CancelButton=cancel;
 var games=Games();uint choice=appId;
 Action show=delegate{var game=games.Find(x=>x.Id==choice);selected.Text=choice==0?"Выберите игру или укажите числовой AppID":"Выбрано: "+(game==null?"AppID "+choice:game.ToString());save.Enabled=choice!=0&&(choice==appId||(proc==null&&!busy&&!preparing));};
 list.DrawItem+=delegate(object sender,DrawItemEventArgs e){if(e.Index<0||e.Index>=list.Items.Count)return;using(var b=new SolidBrush((e.State&DrawItemState.Selected)!=0?blue:panel))e.Graphics.FillRectangle(b,e.Bounds);TextRenderer.DrawText(e.Graphics,"  "+list.Items[e.Index],f.Font,e.Bounds,Color.White,TextFormatFlags.NoPrefix|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);};
 list.SelectedIndexChanged+=delegate{if(list.SelectedItem!=null){choice=((Game)list.SelectedItem).Id;show();}};
 Action filter=delegate{list.BeginUpdate();list.Items.Clear();string q=search.Text.Trim();choice=ValidApp(q);
 foreach(var g in games)if(g.ToString().IndexOf(q,StringComparison.CurrentCultureIgnoreCase)>=0){list.Items.Add(g);if(g.Id==choice)list.SelectedItem=g;}
 list.EndUpdate();show();};
 search.TextChanged+=delegate{filter();};filter();choice=appId;list.SelectedItem=games.Find(x=>x.Id==choice);show();
 reset.Click+=delegate{search.Clear();list.SelectedIndex=0;choice=480;show();};
 save.Click+=delegate{
 if(choice==0||(choice!=appId&&(busy||proc!=null||preparing)))return;
 if(choice==appId){try{SaveOptions(resume.Checked,login.Checked,toTray.Checked);SaveNic(adapter);f.Close();}catch(Exception ex){MessageBox.Show(f,ex.Message);}return;}
 if(MessageBox.Show(f,"Сохранить AppID "+choice+" и перезапустить Orbit? Приглашения в очереди будут сброшены.","Настройки Steam",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
 try{Directory.CreateDirectory(roomRoot);using(var guard=new FileStream(Path.Combine(roomRoot,"active.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){StoreId(PrefPath(),choice);SaveOptions(resume.Checked,login.Checked,toTray.Checked);SaveNic(adapter);}pump.Stop();EndListen();restartAfterExit=true;f.Close();BeginInvoke((Action)ExitOrbit);}
 catch(Exception ex){pump.Start();MessageBox.Show(f,ex.Message);}
 };
 if(proc!=null||busy||preparing){search.Enabled=list.Enabled=reset.Enabled=false;info.Text="Для смены игры в Steam завершите сеанс. Настройки запуска и трея можно изменить сейчас.";}
 if(previewSettings)Snapshot(f,"settings.png");f.ShowDialog(this);}
 }
 NotifyIcon tray;
 void SetupTray(){closeToTray=!File.Exists(CloseFlag());
 var menu=new ContextMenuStrip();
 menu.Items.Add("Открыть Orbit LAN",null,delegate{RestoreWindow();});
 menu.Items.Add(new ToolStripSeparator());
 menu.Items.Add("Выйти",null,delegate{if(Enabled)ExitOrbit();});
 tray=new NotifyIcon{Icon=Icon,Text="Orbit LAN",ContextMenuStrip=menu};
 tray.MouseDoubleClick+=delegate(object sender,MouseEventArgs e){
 if(e.Button==MouseButtons.Left)RestoreWindow();
 };
 Resize+=delegate{
 if(closing||WindowState!=FormWindowState.Minimized)return;
 HideToTray();
 };
 FormClosed+=delegate{tray.Visible=false;tray.Dispose();menu.Dispose();tray=null;};
 }
 void RestoreWindow(){
 if(closing||IsDisposed)return;
 if(!Visible)Show();
 if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
 if(tray!=null)tray.Visible=false;
 Activate();
 }
 static bool TrayTest(Orbit a){
 a.SetupTray();a.Show();a.Lock(true);
 var p=Process.Start(new ProcessStartInfo(Application.ExecutablePath,"--mock"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true});
 a.proc=p;a.live=true;a.pump.Start();
 bool ok=true;
 for(int i=0;i<2;i++){
 a.WindowState=FormWindowState.Minimized;Application.DoEvents();
 ok&=!a.Visible&&a.tray.Visible&&a.pump.Enabled&&a.live&&!p.HasExited;
 if(i==0)a.tray.ContextMenuStrip.Items[0].PerformClick();else a.RestoreWindow();
 ok&=a.Visible&&!a.tray.Visible&&a.WindowState==FormWindowState.Normal&&a.proc==p&&!p.HasExited;
 }
 a.closeToTray=true;a.Close();ok&=!a.Visible&&a.tray.Visible&&!p.HasExited&&a.live;a.tray.ContextMenuStrip.Items[2].PerformClick();
 return ok&&a.tray==null&&a.proc==null&&a.closing;
 }
 public Orbit(){appId=LoadId(PrefPath());SetSteamId(appId,null);joinSteam=Run;Dark(this);
 Text="Orbit LAN   /   3.14.0";BackColor=bg;ClientSize=new Size(1196,678);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
 DoubleBuffered=true;Paint+=WindowPaint; L(82,12,240,"Orbit LAN",17,39).ForeColor=Color.White; settings=B(260,12,228,"Настройки  ·  "+(appId==480?"Spacewar":("ID "+appId)),AppSettings,38);steamState=L(827,21,202,"");steam=B(1028,12,145,"Открыть Steam",delegate{try{Process.Start("steam://open/main");}catch{Note("Запустите клиент Steam вручную.");}},38);
 SteamStatus();var timer=new Timer{Interval=4000};timer.Tick+=delegate{SteamStatus();};timer.Start();


 SetupRooms();
 hint=L(306,209,424,"",10,35);
 route=Put(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat},306,263,428,36,"",11);
 route.Visible=false;route.Items.AddRange(new[]{"Маршрут: автоматически","Приоритет прямого P2P между игроками","Только ретрансляторы Steam"});route.SelectedIndex=0;
 var choices=new ContextMenuStrip{ShowImageMargin=false,Font=new Font("Segoe UI",11)};
 foreach(string value in route.Items){var item=choices.Items.Add(value);item.Click+=delegate{route.SelectedItem=value;};}
 routeMenu=B(306,258,428,"  "+route.Text+"    ▾",delegate{choices.Show(routeMenu,0,routeMenu.Height);},39);
 routeMenu.TextAlign=ContentAlignment.MiddleLeft;
 route.SelectedIndexChanged+=delegate{routeMenu.Text="  "+route.Text+"    ▾";if(route.SelectedIndex==1)Note("Прямое соединение может раскрыть ваш IP участникам сети.");};
 wider=Put(new CheckBox(),306,202,428,39,"Публичная комната с паролем в ссылке",10);wider.BackColor=panel;
 L(306,336,412,"Приглашение",12,29).ForeColor=Color.White;
 code=Box(306,372,428);code.BorderStyle=BorderStyle.None;code.Font=new Font("Segoe UI",10);code.UseSystemPasswordChar=true;inviteInfo=L(306,371,428,"",10,35);inviteInfo.ForeColor=Color.LightSteelBlue;code.TextChanged+=delegate{ShowInvitation();};
 paste=B(306,410,428,"Вставить ссылку",delegate{try{code.Text=Clipboard.GetText().Trim();}catch{Note("Буфер обмена занят");}},36);
 copy=B(306,410,428,"Скопировать ссылку",delegate{try{Clipboard.SetText(code.Text);Note("Ссылка скопирована. Отправьте её друзьям.");}catch{Note("Буфер обмена занят");}},36);
 L(306,466,428,"Участники сети могут обращаться к сетевым службам ПК. Отправляйте ссылку только знакомым.",10,59);
 start=B(306,535,428,"",Run,49);start.BackColor=blue;
 status=L(24,640,431,"●   Ожидание",10);status.ForeColor=Color.FromArgb(107,222,184);
 summary=L(466,640,556,"",10);summary.AutoEllipsis=true;
 log=Put(new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,BorderStyle=BorderStyle.None},24,679,1148,99,"",10);log.ForeColor=Color.LightSteelBlue;log.BackColor=panel;log.Visible=false;
 journal=B(1034,632,140,"Журнал  ˅",delegate{
 if(log.Visible){log.Visible=false;ClientSize=new Size(1196,678);journal.Text="Журнал  ˅";}
 else{int h=Math.Min(Screen.FromControl(this).WorkingArea.Height-45,797);
 if(h<735){var detail=new Form{Text="Журнал Orbit LAN",ClientSize=new Size(740,400),StartPosition=FormStartPosition.CenterParent};detail.Controls.Add(new TextBox{Text=log.Text,ReadOnly=true,Multiline=true,Dock=DockStyle.Fill,BackColor=panel,ForeColor=muted,ScrollBars=ScrollBars.Vertical});detail.Show(this);return;}
 ClientSize=new Size(1196,h);Top=Math.Min(Top,Screen.FromControl(this).WorkingArea.Bottom-Height);log.Height=h-691;log.Visible=true;log.SelectionStart=log.TextLength;log.ScrollToCaret();journal.Text="Свернуть  ˄";}Invalidate();},36);
 inbox=B(505,12,298,"Приём приглашений Steam",OpenInbox,38);SetupRoster();Mode(false);Note("Minecraft Java • откройте мир для сети, Orbit объявит его автоматически.");
 timer.Interval=2000;timer.Tick+=delegate{CheckLan();NetworkTick();RefreshPlayers();LocalWorlds();WorldTick();};
 FormClosing+=delegate(object sender,FormClosingEventArgs e){if(tray!=null&&closeToTray&&!exitRequested&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;HideToTray();return;}closing=true;pump.Stop();timer.Stop();EndListen();Stop();};
 }
 string secret="",key="",address="";
 bool busy; FileStream lease;
 void Mode(bool g){guest=g;wider.Visible=!g;wider.Checked=false;hint.Visible=g;host.BackColor=g?field:blue;join.BackColor=g?blue:field;
 code.Clear();Lock(false);LoadRooms();Populate(null);SelectRoom(null);
 hint.Text=g?"Откройте ссылку от друга или вставьте её ниже.":"Создайте общую сеть для игр с друзьями через Steam.";}
 void Lock(bool on){routeMenu.Enabled=picker.Enabled=editRoom.Enabled=!on;route.Enabled=wider.Enabled=!on;host.Enabled=join.Enabled=!on;code.ReadOnly=on||!guest;start.Text=on?"Завершить сеанс":guest?"Подключиться к сети":"Создать сеть и получить ссылку";paste.Visible=guest&&!on;copy.Visible=false;code.Width=428;code.UseSystemPasswordChar=true;ShowInvitation();start.BackColor=on?Color.FromArgb(166,65,84):blue;if(!on){ResetWorlds();advertised="";nextScan=DateTime.MinValue;foreach(var pl in players.Values)if(pl.avatar!=null)pl.avatar.Dispose();players.Clear();rows.Items.Clear();self="";live=false;UpdateRows();address=key=secret="";}}
 class WorldBridge {
 public string ip;public int port;public System.Net.Sockets.TcpListener listener;
 HashSet<System.Net.Sockets.TcpClient> clients=new HashSet<System.Net.Sockets.TcpClient>();
 public WorldBridge(string host,int remote){
 ip=host;port=remote;listener=new System.Net.Sockets.TcpListener(IPAddress.Loopback,0);
 listener.Start();Accept();}
 public int LocalPort {get{return ((IPEndPoint)listener.LocalEndpoint).Port;}}
 async void Accept(){
 try{while(listener!=null){var c=await listener.AcceptTcpClientAsync();if(listener==null||clients.Count>=12)c.Close();else Serve(c);}}
 catch(Exception){}}
 async void Serve(System.Net.Sockets.TcpClient c){
 clients.Add(c);
 try{using(c)using(var remote=new System.Net.Sockets.TcpClient()){
 var connect=remote.ConnectAsync(ip,port);
 if(await Task.WhenAny(connect,Task.Delay(5000))!=connect)return;
 await connect;c.NoDelay=remote.NoDelay=true;
 var a=c.GetStream();var b=remote.GetStream();
 await Task.WhenAny(a.CopyToAsync(b),b.CopyToAsync(a));
 }}catch(Exception){}finally{clients.Remove(c);}
 }
 public void Close(){var l=listener;listener=null;if(l!=null)l.Stop();foreach(var c in new List<System.Net.Sockets.TcpClient>(clients))c.Close();}
 }
 Dictionary<string,WorldBridge> bridges=new Dictionary<string,WorldBridge>();
 Dictionary<string,int> remoteWorlds=new Dictionary<string,int>();
 string lastWorld="";
 DateTime syncAfter;
 void CloseWorld(string id){
 WorldBridge b;if(bridges.TryGetValue(id,out b)){bridges.Remove(id);b.Close();}
 remoteWorlds.Remove(id);
 }
 void ResetWorlds(){
 foreach(var id in new List<string>(bridges.Keys))CloseWorld(id);
 remoteWorlds.Clear();lastWorld="";syncAfter=DateTime.MinValue;
 }
 void ReceiveWorld(string id,string msg){
 if(id==self||!Regex.IsMatch(id,@"\A\d{17}\z"))return;
 var m=Regex.Match(msg,@"\AOrbitLAN/MC1 (\d{1,5})\z");if(!m.Success)return;
 int n=int.Parse(m.Groups[1].Value);if(n>65535)return;
 if(n==0){CloseWorld(id);return;}
 remoteWorlds[id]=n;
 }
 void LocalWorlds(){
 if(proc==null||!live||address=="")return;
 foreach(var id in new List<string>(remoteWorlds.Keys)){
 Player p;if(!players.TryGetValue(id,out p)||!SameLan(address,p.ip))continue;
 int port=remoteWorlds[id];WorldBridge b;
 try{
 if(!bridges.TryGetValue(id,out b)||b.ip!=p.ip||b.port!=port){
 if(b!=null)b.Close();
 b=new WorldBridge(p.ip,port);bridges[id]=b;
 Note("Minecraft • мир получен от "+p.name+". Откройте «Сетевая игра». ПКМ по игроку копирует адрес мира.");
 }
 using(var udp=new System.Net.Sockets.UdpClient(new IPEndPoint(IPAddress.Loopback,0))){
 Announce(udp,new IPEndPoint(IPAddress.Loopback,4445),b.LocalPort,"Orbit LAN · "+Regex.Replace(p.name??"Minecraft",@"[\[\]\p{C}]",""));
 }
 }catch(Exception e){Note("Minecraft • локальное объявление: "+e.Message);}
 }
 }
 void SyncWorld(List<int> ports){
 if(ports.Count==0&&lastWorld=="")return;
 string value=ports.Count==0?"0":ports[0].ToString();
 if(lastWorld==value&&DateTime.UtcNow<syncAfter)return;
 proc.StandardInput.WriteLine("chat OrbitLAN/MC1 "+value);
 lastWorld=value=="0"?"":value;syncAfter=DateTime.MaxValue;
 }
 static bool BridgeTest(){
 var server=new System.Net.Sockets.TcpListener(IPAddress.Loopback,0);server.Start();
 var bridge=new WorldBridge("127.0.0.1",((IPEndPoint)server.LocalEndpoint).Port);
 try{using(var c=new System.Net.Sockets.TcpClient("127.0.0.1",bridge.LocalPort)){
 var task=server.AcceptTcpClientAsync();var until=DateTime.UtcNow.AddSeconds(4);
 while(!task.IsCompleted&&DateTime.UtcNow<until){Application.DoEvents();System.Threading.Thread.Sleep(10);}
 if(!task.IsCompleted)return false;
 using(var r=task.Result){
 c.GetStream().WriteByte(32);r.GetStream().WriteByte(64);
 while((r.Available==0||c.Available==0)&&DateTime.UtcNow<until){Application.DoEvents();System.Threading.Thread.Sleep(10);}
 return r.Available>0&&c.Available>0&&r.GetStream().ReadByte()==32&&c.GetStream().ReadByte()==64;
 }}
 }finally{bridge.Close();server.Stop();}
 }

 bool checkingWorld;
 string advertised="";
 DateTime nextScan;
 List<string> gameLogs=new List<string>();
 static List<string> MinecraftLogs(){
 var paths=new List<string>();
 using(var q=new System.Management.ManagementObjectSearcher("SELECT CommandLine FROM Win32_Process WHERE Name='javaw.exe' OR Name='java.exe'"))
 using(var results=q.Get()){
 foreach(System.Management.ManagementObject app in results)using(app){
 var cmd=Convert.ToString(app["CommandLine"]);
 if(!Regex.IsMatch(cmd,@"(?i)minecraft|knotclient|modlauncher|launchwrapper"))continue;
 var match=Regex.Match(cmd,@"(?:^|\s)--gameDir(?:=|\s+)(?:""([^""]+)""|(\S+))");
 var folder=match.Success?(match.Groups[1].Success?match.Groups[1].Value:match.Groups[2].Value):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),".minecraft");
 if(!Regex.IsMatch(folder,@"^[a-zA-Z]:[\\/]"))continue;
 var path=Path.Combine(folder,"logs","latest.log");
 if(!paths.Contains(path)&&File.Exists(path))paths.Add(path);
 }}
 return paths;
 }
 static int PublishedPort(string tail){
 int port=0;
 foreach(string line in tail.Split('\n')){
 if(line.Contains("[CHAT]"))continue;
 if(line.Contains("Unpublishing integrated server")||line.Contains("Stopping server")||line.Contains("Starting integrated minecraft server"))port=0;
 if(!line.Contains("Published LAN")&&!line.Contains("Local game hosted")&&!line.Contains("Started serving"))continue;var m=Regex.Match(line,@"(?:Published LAN server on port|Local game hosted on port|Started serving on)\s+(\d{1,5})\b",RegexOptions.IgnoreCase);
 if(m.Success)port=int.Parse(m.Groups[1].Value);
 }
 return port<=65535?port:0;
 }
 static List<int> PublishedWorlds(List<string> paths,string ip){
 var result=new List<int>();if(paths.Count==0)return result;
 var listeners=System.Net.NetworkInformation.IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners();
 foreach(var path in paths)try{
 using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
 f.Position=Math.Max(0,f.Length-1048576);
 using(var reader=new StreamReader(f)){
 int port=PublishedPort(reader.ReadToEnd());if(port==0)continue;
 foreach(var ep in listeners)if(ep.Port==port&&(ep.Address.Equals(IPAddress.Any)||ep.Address.Equals(IPAddress.IPv6Any)||ep.Address.ToString()==ip)&&!result.Contains(port))result.Add(port);
 }}
 }catch(IOException){}catch(UnauthorizedAccessException){}
 return result;
 }
 static bool SameLan(string local,string remote){
 IPAddress a,b;if(!IPAddress.TryParse(local,out a)||!IPAddress.TryParse(remote,out b))return false;
 var x=a.GetAddressBytes();var y=b.GetAddressBytes();
 return x.Length==4&&y.Length==4&&x[0]==10&&x[1]==99&&y[0]==10&&y[1]==99&&x[2]==y[2]&&x[3]!=y[3]&&y[3]>0&&y[3]<255;
 }
 static void Announce(System.Net.Sockets.UdpClient udp,IPEndPoint target,int port,string title){
 byte[] msg=Encoding.UTF8.GetBytes("[MOTD]"+title+"[/MOTD][AD]"+port+"[/AD]");
 udp.Send(msg,msg.Length,target);
 }
 async void WorldTick(){
 if(checkingWorld||proc==null||!live||address=="")return;
 var session=proc;string local=address;checkingWorld=true;
 try{
 if(DateTime.UtcNow>=nextScan){nextScan=DateTime.UtcNow.AddSeconds(12);gameLogs=await Task.Run(()=>MinecraftLogs());}
 var ports=await Task.Run(()=>PublishedWorlds(gameLogs,local));
 if(IsDisposed||session!=proc||!live||address!=local)return;
 string signature=string.Join(",",ports);
 if(advertised!=signature){advertised=signature;Note(signature==""?"Minecraft • мир закрыт":"Minecraft • мир обнаружен, отправляю объявления в комнату.");}
 SyncWorld(ports);if(ports.Count==0)return;
 var title="Orbit LAN";
 if(players.ContainsKey(self)&&!String.IsNullOrWhiteSpace(players[self].name))title+=" · "+Regex.Replace(players[self].name,@"[\[\]\p{C}]","");
 using(var udp=new System.Net.Sockets.UdpClient(new IPEndPoint(IPAddress.Parse(local),0))){
 foreach(var pl in players.Values)if(pl.id!=self&&SameLan(local,pl.ip)){
 foreach(var port in ports)Announce(udp,new IPEndPoint(IPAddress.Parse(pl.ip),4445),port,title);
 }}
 }catch(Exception){if(!IsDisposed&&session==proc&&advertised!="error"){Note("Minecraft • не удалось отправить объявление. Повторю автоматически.");advertised="error";}}finally{checkingWorld=false;}
 }
 static bool WorldTest(){
 if(!SameLan("10.99.18.56","10.99.18.32")||SameLan("10.99.18.56","10.99.17.32")||SameLan("10.99.18.56","10.99.18.56"))return false;
 var listener=new System.Net.Sockets.TcpListener(IPAddress.Loopback,0);
 string path=Path.GetTempFileName();
 try{
 listener.Start();int port=((IPEndPoint)listener.LocalEndpoint).Port;
 string line="[Server thread/INFO]: Published LAN server on port "+port;
 File.WriteAllText(path,line);
 var ports=PublishedWorlds(new List<string>{path},"127.0.0.1");
 if(ports.Count!=1||ports[0]!=port||PublishedPort(line+"\nUnpublishing integrated server")!=0)return false;
 listener.Stop();if(PublishedWorlds(new List<string>{path},"127.0.0.1").Count!=0)return false;
 using(var rx=new System.Net.Sockets.UdpClient(new IPEndPoint(IPAddress.Loopback,0)))
 using(var tx=new System.Net.Sockets.UdpClient(new IPEndPoint(IPAddress.Loopback,0))){
 rx.Client.ReceiveTimeout=1000;var from=new IPEndPoint(IPAddress.Any,0);
 Announce(tx,(IPEndPoint)rx.Client.LocalEndPoint,port,"Мир");
 return Encoding.UTF8.GetString(rx.Receive(ref from))=="[MOTD]Мир[/MOTD][AD]"+port+"[/AD]";
 }
 }finally{listener.Stop();File.Delete(path);}
 }

 void CheckLan(){
 if(proc==null||!live)return;
 string ip="";
 try{foreach(var nic in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()){
 if(nic.OperationalStatus!=System.Net.NetworkInformation.OperationalStatus.Up)continue;
 if(!Regex.IsMatch(nic.Name+" "+nic.Description,"porthole|TAP-Windows",RegexOptions.IgnoreCase))continue;
 foreach(var a in nic.GetIPProperties().UnicastAddresses)if(a.Address.ToString().StartsWith("10.99."))ip=a.Address.ToString();
 }}catch{return;}
 if(self!=""&&players.ContainsKey(self))players[self].ip=ip==""?null:ip;if(ip!=address){address=ip;if(ip!="")Note("Откройте в игре сетевой режим LAN.");}
 status.Text=ip==""?"●   Комната открыта  ·  Ожидание адаптера LAN":"●   Адаптер LAN активен    /    Ваш IP   "+ip;
 }
 void Publish(){if(!guest&&live&&key.Length>0){code.Width=428;code.Text="orbitlan://lan/"+key+"/"+secret;copy.Visible=true;UpdateKick();Remember();}}
 string ParseLink(){
 var m=Regex.Match(code.Text.Trim(),@"\Aorbitlan://lan/([A-Za-z0-9]{3,24})/([a-fA-F0-9]{32})/?\z",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
 if(!m.Success)return null;secret=m.Groups[2].Value.ToLowerInvariant();return m.Groups[1].Value;
 }
 string Args(){
 string common="--json --config orbit-lan.toml --addons virtual-lan --allow-elevation ";
 if(guest){var target=ParseLink();if(target==null)throw new Exception("Вставьте полную ссылку Orbit LAN 3.");return common+"connect "+target+" --password "+secret;}
 var bytes=new byte[16];using(var r=RandomNumberGenerator.Create())r.GetBytes(bytes);
 secret=current==null?BitConverter.ToString(bytes).Replace("-","").ToLowerInvariant():current.Password;
 return common+"expose tcp/127.0.0.1:0 --max-peers "+(current==null?8:current.Limit)+" --visibility "+(wider.Checked?"public":"friends")+" --password "+secret;
 }
 void Configure(){
 if(!File.Exists(Path.Combine(dir,@"addons\bundled\virtual-lan\bin\windows-x86_64\porthole_lan.dll")))throw new Exception("Не найден модуль Virtual LAN.");
 File.WriteAllText(Path.Combine(dir,"orbit-lan.toml"),"standalone_app_id = "+appId+Environment.NewLine+"relay_mode = "+(char)34+new[]{"default","prefer_direct","force_relay"}[route.SelectedIndex]+(char)34+Environment.NewLine+@"[addon_settings.virtual-lan]
lan = 'on'
auto_join = 'on'
admin = 'ask'
lan_discovery = 'on'
firewall = 'on'
turn_off_filters = 'off'
private_network = 'off'
",new UTF8Encoding(false));
 }
 void Register(){
 using(var k=Registry.CurrentUser.CreateSubKey(@"Software\Classes\orbitlan")){
 k.SetValue("","URL:Orbit LAN");k.SetValue("URL Protocol","");
 using(var sub=k.CreateSubKey(@"shell\open\command"))sub.SetValue("",(char)34+Application.ExecutablePath+(char)34+" "+(char)34+"%1"+(char)34);}
 }

 void Note(string s){summary.Text=s;log.AppendText(DateTime.Now.ToString("HH:mm:ss")+"   "+s+Environment.NewLine);}
 void Stop(){meshHost="";linkedMembers.Clear();var p=proc;proc=null;if(p!=null){try{if(!p.HasExited){p.StandardInput.WriteLine("quit");if(!p.WaitForExit(5500))p.Kill();}}catch{try{p.Kill();}catch{}}p.Dispose();}ReleaseFilter();if(lease!=null){lease.Dispose();lease=null;}Lock(false);status.Text="●   Остановлено";if(current!=null)SelectRoom(current);else if(!guest)code.Clear();}
 async Task Install(){
 if(File.Exists(exe))return;
 status.Text="Загрузка Porthole…";Note("Загрузка с GitHub, около 46 МБ.");
 string zip=Path.GetTempFileName(),tmp=dir+"-"+Guid.NewGuid();
 try{using(var wc=new WebClient()){wc.Headers["User-Agent"]="OrbitLAN";await wc.DownloadFileTaskAsync(new Uri("https://github.com/SeStudio/porthole/releases/download/v4.0.0/porthole-4.0.0-windows-x86_64.zip"),zip);}
 await Task.Run(()=>{using(var f=File.OpenRead(zip))using(var sha=SHA256.Create())if(BitConverter.ToString(sha.ComputeHash(f)).Replace("-","").ToLowerInvariant()!="fa50eed325f46ebbc5df94a96609153a6ef94a29ce2e1e2fe1d48f033f4c49da")throw new Exception("Ошибка проверки SHA-256");
 ZipFile.ExtractToDirectory(zip,tmp);Directory.Move(tmp,dir);});}finally{File.Delete(zip);}
 }
 async void RequestStop(){
 var p=proc;if(p==null)return;
 inviteSteam.Visible=kick.Visible=false;start.Enabled=false;start.Text="Завершение…";status.Text="●   Отключение…";live=false;
 try{p.StandardInput.WriteLine("quit");p.StandardInput.Flush();}catch{Note("Канал управления закрыт.");}
 await Task.Delay(5500);
 if(!IsDisposed&&proc==p){try{if(!p.HasExited)p.Kill();}catch(Exception e){Note(e.Message);start.Enabled=true;start.Text="Повторить отключение";}}
 }
 async void Run(){manual=true;updateDeferred=true;
 if(proc!=null){RequestStop();return;}if(busy)return;if(!Online()){Note("Сначала войдите в Steam.");return;}if(!guest&&current==null){EditRoom();if(current==null)return;}if(current!=null&&current.Owner!=Account()){Note("Сменился аккаунт Steam. Выберите комнату заново.");return;}if(!guest&&wider.Checked&&MessageBox.Show(this,"Комната будет видна в публичном списке Steam. Для подключения к виртуальной сети потребуется пароль из ссылки. Продолжить?","Публичная комната",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;busy=true;
 try{if(!Online())throw new Exception("Откройте Steam и войдите в аккаунт.");string args=Args(); Directory.CreateDirectory(roomRoot);try{lease=new FileStream(Path.Combine(roomRoot,"active.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);}catch(IOException){throw new Exception("Завершите активный сеанс в другом окне Orbit.");}Lock(true);start.Enabled=false;await Install();if(IsDisposed)return;
 PrepareMesh();await RestrictAdapter();if(closing||IsDisposed)return;Configure();PrepareRoster();Note("Маршрут: "+route.Text);status.Text="●   Подключение…";Note("Запуск Virtual LAN…");
 var p=new Process();p.StartInfo=new ProcessStartInfo(meshExe,args){WorkingDirectory=dir,CreateNoWindow=true,UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
 SetSteamId(appId,p.StartInfo);DataReceivedEventHandler read=(s,e)=>{if(e.Data!=null&&!IsDisposed)try{BeginInvoke((Action)(()=>{if(proc==p)Receive(e.Data);}));}catch{}};
 p.OutputDataReceived+=read;p.ErrorDataReceived+=read;p.Start();proc=p;start.Enabled=true;p.BeginOutputReadLine();p.BeginErrorReadLine();if(!guest)p.StandardInput.WriteLine("remove tcp/0");
 await Task.Run(()=>{while(!p.WaitForExit(500)){}p.WaitForExit(300);});if(proc==p){Note("Сеанс завершён.");Stop();}
 }catch(Exception e){if(!IsDisposed&&proc==null){Stop();Note(e.Message);}else if(!IsDisposed){Note(e.Message);Stop();}}finally{busy=false;if(!IsDisposed)start.Enabled=true;}
 }
 void Receive(string line){
 if(String.IsNullOrWhiteSpace(line))return;
  var row=Regex.Match(line,@"^addon virtual-lan: ORBIT_ROW ([0-9]+) (10\.99\.[0-9]+\.[0-9]+|-)$");
 if(row.Success){string id=row.Groups[1].Value,ip=row.Groups[2].Value;var peer=FindPlayer(id);if(peer.ip!=ip){peer.lan=-1;peer.reported=false;peer.failed=0;peer.nextProbe=DateTime.MinValue;}peer.ip=ip=="-"?null:ip;UpdateRows();return;}
 if(line.Contains("runs a helper with administrator rights")){Note("Подтвердите запуск сетевого модуля в окне Windows.");return;}
 if(secret.Length>0)line=line.Replace(secret,"***");
 if(line.Contains("invite only")||line.Contains("code: 1044")){Note("1044. Хосту нужно обновить Orbit до 3.3, создать новую комнату и прислать новую ссылку.");return;}if(line.Contains("friends only")||line.Contains("code: 1045")){Note("Добавьте хоста в друзья Steam или попросите его создать публичную комнату с паролем.");return;}if(!line.StartsWith("{")){if(line.Contains("--sidecar")||line.Contains("--rendezvous"))return;Note(line);return;}
 try{var d=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(line);string ev=d["event"].ToString();
 if(ev=="members"||ev=="member"||ev=="link"||ev=="steam_id"||ev=="peer_connected"||ev=="peer_disconnected")RosterEvent(d,ev);switch(ev){
 case "orbit_mesh":ReceiveMesh(d);break;case "chat":ReceiveWorld(Convert.ToString(d["steam_id"]),Convert.ToString(d["text"]));break;case "static_code":if(!guest){key=d["code"].ToString();Publish();}break;
 case "lobby_ready":live=true;UpdateKick();Publish();Note("Комната открыта. Скопируйте ссылку для друзей.");break;
 case "ready":case "peer_connected":syncAfter=DateTime.MinValue;if(guest){live=true;if(ev=="ready"){Remember();ShowInvitation();}}Note("Соединение с игроком установлено.");break;
 case "peer_disconnected":CloseWorld(Convert.ToString(d["steam_id"]));if(guest)ResetWorlds();Note("Игрок отключился.");if(guest){live=false;UpdateKick();status.Text="Связь прервана";}break;
 case "info":case "error":Note(d["message"].ToString());break;
 case "version_mismatch":Note("Версии Porthole различаются.");break;
 }}catch{Note("Не удалось прочитать событие Porthole.");}
 }
 [STAThread] static void Main(string[] args){ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;if(args.Length==1&&args[0]=="--mock"){Environment.ExitCode=Console.ReadLine()=="quit"?0:2;return;}Application.EnableVisualStyles();
 if(args.Length==2&&args[0]=="--restarted"){
  int parent;
  if(Int32.TryParse(args[1],out parent)&&parent>0)try{using(var old=Process.GetProcessById(parent)){if(old.ProcessName==Process.GetCurrentProcess().ProcessName)old.WaitForExit(5000);}}catch(ArgumentException){}catch(InvalidOperationException){}
  args=new string[0];
 }
 if(args.Length==1&&args[0]=="--instance-test"){Environment.ExitCode=InstanceTest()?0:1;return;}
 if(args.Length!=1||!args[0].StartsWith("--")||!args[0].EndsWith("-test")){Launch(args);return;}
 using(var a=new Orbit())RunMain(a,args);}
 static void RunMain(Orbit a,string[] args){
 if(args.Length==1&&args[0]=="--tray-start-test"){a.SetupTray();a.RunInTray(true);return;}
 if(args.Length==1&&args[0]=="--avatar-test"){try{using(var pic=FetchAvatar("76561197960435530"))Environment.ExitCode=pic==null?1:0;}catch{Environment.ExitCode=2;}return;}
 if(args.Length==1&&args[0]=="--tray-test"){Environment.ExitCode=TrayTest(a)?0:1;return;}
 if(args.Length==1&&args[0]=="--stop-test"){
 a.Show();a.Lock(true);var p=Process.Start(new ProcessStartInfo(Application.ExecutablePath,"--mock"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true});a.proc=p;a.start.Enabled=true;a.start.PerformClick();bool success=p.WaitForExit(3500)&&p.ExitCode==0&&!a.start.Enabled;a.Stop();a.Close();Environment.ExitCode=success?0:1;return;}
 if(args.Length==1&&args[0]=="--bridge-test"){a.Show();a.Receive("{'event':'chat','steam_id':'76561190000000001','text':'OrbitLAN/MC1 56187'}");bool pass=a.remoteWorlds.Count==1&&BridgeTest();a.ReceiveWorld("76561190000000001","OrbitLAN/MC1 0");Environment.ExitCode=pass&&a.remoteWorlds.Count==0?0:1;a.Close();return;}
 if(args.Length==1&&args[0]=="--journal-test"){a.Show();a.journal.PerformClick();a.manual=true;bool ok=a.CanInstall();a.busy=true;ok&=!a.CanInstall();a.busy=false;a.updateDeferred=true;ok&=!a.CanInstall();a.Close();Environment.ExitCode=ok?0:1;return;}
 if(args.Length==1&&args[0]=="--mesh-test"){Environment.ExitCode=MeshTest(a)?0:1;return;}
 if(args.Length==1&&args[0]=="--network-test"){a.roomRoot=Path.Combine(Environment.CurrentDirectory,Guid.NewGuid().ToString("N"));using(var f=new Form()){var box=a.AdapterBox(f);bool ok=box.Items.Count>1&&a.SelectedNic()=="";if(ok){box.SelectedIndex=1;a.SaveNic(box);ok=a.SelectedNic()==((Nic)box.SelectedItem).id;box.SelectedIndex=0;a.SaveNic(box);ok&=a.SelectedNic()=="";}Environment.ExitCode=ok&&Task.Run(()=>Measure("127.0.0.1")).Result>=0?0:1;}return;}
 if(args.Length==1&&args[0]=="--world-test"){Environment.ExitCode=WorldTest()?0:1;return;}
 if(args.Length==1&&args[0]=="--detect-test"){Environment.ExitCode=MinecraftLogs().Count>0?0:1;return;}
 if(args.Length==1&&args[0]=="--update-test"){string hash;var doc=File.ReadAllText("update.txt");var version=SignedVersion(doc,out hash);bool ok=version!=null&&Matches("OrbitLAN-Setup.exe",hash)&&SignedVersion("1"+doc,out hash)==null;Environment.ExitCode=ok?0:1;return;} if(args.Length==1&&args[0]=="--rooms-test"){
 a.roomRoot=Path.Combine(Environment.CurrentDirectory,"test-"+Guid.NewGuid().ToString("N"));a.Mode(false);
 var x=a.MakeRoom("Выживание");x.Target="ABC123";x.Limit=16;x.Route=1;a.SaveRoom(x);
 a.SaveRoom(x);var y=a.MakeRoom("Творческий");a.SaveRoom(y);a.Mode(false);
 bool ok=a.rooms.Count==2&&x.Password!=y.Password&&!Encoding.UTF8.GetString(File.ReadAllBytes(a.RoomFile(x))).Contains(x.Password);
 a.picker.SelectedIndex=a.picker.Items.IndexOf(a.rooms.Find(v=>v.Id==x.Id));ok&=a.Args().Contains("--max-peers 16")&&a.Args().EndsWith(x.Password)&&a.route.SelectedIndex==1;
 a.Show();Application.DoEvents();using(var b=new Bitmap(a.Width,a.Height)){a.DrawToBitmap(b,new Rectangle(0,0,a.Width,a.Height));b.Save("rooms.png");}
 a.Mode(true);a.code.Text=Invite(x);var g=a.MakeRoom("Друзья");a.SaveRoom(g);a.Mode(true);a.picker.SelectedIndex=1;ok&=a.Args().Contains("connect ABC123 --password "+x.Password);
 a.Mode(false);ok&=a.picker.Items.Count==3;a.MarkRoom(g);ok&=a.RestoreRoom()&&a.guest&&a.current.Id==g.Id;a.MarkRoom(x);ok&=a.RestoreRoom()&&!a.guest&&a.current.Id==x.Id;a.SetResume(false);ok&=!a.RestoreRoom();a.SetResume(true);File.Delete(a.RoomFile(x));ok&=!a.RestoreRoom();a.Close();Environment.ExitCode=ok?0:1;return;}
 if(args.Length==1&&args[0]=="--ui-test"){a.Show();a.demoRoom=true;a.EditRoom();a.FriendsDialog(true);a.Close();return;}
 if(args.Length==1&&args[0]=="--auto-test"){
 a.Show();a.joinSteam=delegate{};a.BeginAuto();bool ok=a.listening!=""&&a.pump.Enabled;
 string invite="orbitlan://lan/ABC123/0123456789abcdef0123456789abcdef";
 int calls=0;a.joinSteam=delegate{if(a.guest&&a.Args().Contains("connect ABC123 --password 0123456789abcdef0123456789abcdef"))calls++;};a.busy=true;a.SteamAccepted(invite);a.SteamAccepted(invite);ok&=calls==0;ok&=a.pending.Count==1&&!a.guest;a.busy=false;a.OpenInbox();ok&=a.guest&&a.code.Text==invite&&a.pending.Count==0&&a.proc==null;
 a.Mode(false);a.acceptedAt=DateTime.MinValue;a.route.SelectedIndex=1;a.SteamAccepted(SteamFriends.Decode("ORBIT38_ABC123_0123456789abcdef0123456789abcdef"));a.SteamAccepted(invite);ok&=a.code.Text==invite&&a.guest&&a.proc==null&&calls==1&&a.route.SelectedIndex==1;
 a.EndListen();a.AutoListen();ok&=a.listening!="";a.Close();Environment.ExitCode=ok?0:1;return;}
 if(args.Length==1&&args[0]=="--friends-test"){
 try{SteamFriends.Open(a.dir,(76561197960265728UL+UInt64.Parse(a.Account())).ToString());SteamFriends.Get();SteamFriends.BeginListen();SteamFriends.Poll();SteamFriends.Close();SteamFriends.Open(a.dir,(76561197960265728UL+UInt64.Parse(a.Account())).ToString());SteamFriends.Get();SteamFriends.BeginListen();SteamFriends.Poll();Environment.ExitCode=SteamFriends.Decode("ORBIT38_ABC123_0123456789abcdef0123456789abcdef")=="orbitlan://lan/ABC123/0123456789abcdef0123456789abcdef"&&SteamFriends.Decode("OTHER")==null?0:1;}
 catch(Exception e){File.WriteAllText("friends-error.txt",e.Message);Environment.ExitCode=1;}finally{SteamFriends.Close();}return;}
 if(args.Length==1&&args[0]=="--appid-test"){ a.previewSettings=true;a.AppSettings(); string path=Path.Combine(Environment.CurrentDirectory,"test-id.txt"); StoreId(path,12345);bool ok=LoadId(path)==12345&&ValidApp("-1")==0&&ValidApp("0")==0;StoreId(path,480);Environment.ExitCode=ok&&LoadId(path)==480?0:1;return;} if(args.Length==1&&args[0]=="--test"){
 a.Show();Application.DoEvents();using(var b=new Bitmap(a.Width,a.Height)){a.DrawToBitmap(b,new Rectangle(0,0,a.Width,a.Height));b.Save("preview.png");}
 string cmd=a.Args(),pw=a.secret;
 a.Receive("{'event':'static_code','code':'ABC123'}");a.Receive("{'event':'lobby_ready'}");string link=a.code.Text;
 bool ok=cmd.Contains("--visibility friends --password "+pw)&&a.copy.Visible&&cmd.Contains("--addons virtual-lan")&&link=="orbitlan://lan/ABC123/"+pw;
  if(File.Exists(a.exe))a.PrepareRoster();
 a.Receive("{'event':'steam_id','steam_id':'1'}");
 a.Receive("{'event':'members','members':[{'steam_id':'1','name':'Local'},{'steam_id':'2','name':'Игрок'}]}");
 a.Receive("addon virtual-lan: ORBIT_ROW 2 10.99.15.12");
 a.Receive("{'event':'link','steam_id':'2','ping_ms':42,'relayed':true,'relay':'test'}");
 a.code.Clear();Application.DoEvents();using(var b=new Bitmap(a.Width,a.Height)){a.DrawToBitmap(b,new Rectangle(0,0,a.Width,a.Height));b.Save("sample.png");}
 a.rows.SelectedIndex=1;ok&=a.kick.Enabled&&a.KickCommand(a.players["2"])=="kick 2"&&a.KickCommand(a.players["1"])==null;a.guest=true;ok&=a.KickCommand(a.players["2"])==null;a.guest=false;
 ok&=a.players.Count==2&&a.players["2"].via=="Relay test"&&a.players["2"].ping==42&&a.players["2"].name=="Игрок"&&a.players["2"].ip=="10.99.15.12";
 a.Receive("{'event':'member','steam_id':'2','present':false,'name':'Игрок'}");
 ok&=a.players.Count==1;
 a.Mode(true);a.code.Text=link;ok&=a.Args().Contains("connect ABC123 --password "+pw);
 a.code.Text=link+" --auto-approve";ok&=a.ParseLink()==null;
 a.Mode(false);a.wider.Checked=true;ok&=a.Args().Contains("--visibility public --password "+a.secret);ok&=a.secret!=pw;a.Receive("invite only (code: 1044)");ok&=a.log.Text.Contains("1044.");a.Close();Environment.ExitCode=ok?0:1;return;}
 try{a.Register();}catch{a.Note("Не удалось зарегистрировать ссылки. Вставьте приглашение вручную.");}
 if(args.Length==1&&args[0]=="--tray"){a.SetupTray();a.RunInTray(false);return;}
 if(args.Length>0){a.Mode(true);if(args.Length==1&&args[0].Length<160)a.code.Text=args[0];if(a.ParseLink()==null){a.code.Clear();a.Note("Нужна новая ссылка Orbit LAN 3.");}else{var found=a.rooms.Find(x=>x.Guest&&Invite(x)==a.code.Text.Trim());if(found!=null){a.Populate(found);a.SelectRoom(found);}a.Note("Приглашение получено. Подтвердите подключение.");}}
 a.SetupTray();a.Shown+=delegate{a.Startup(args.Length==0);};Application.Run(a);}
}
