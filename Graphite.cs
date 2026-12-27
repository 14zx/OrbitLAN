using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
using System.Windows.Forms;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

partial class Orbit {
 readonly Color rail=Color.FromArgb(17,24,30),mint=Color.FromArgb(93,230,189);
 Room preview;
 Room viewed{get{return preview??current;}}
 bool InSession{get{return active&&preview==null;}}
 bool mapOpen;
 Button tabRoom,tabMap,edit,connect,watch,back,again,newRoom,byLink;
 Label meta,caption,intro,roomsTitle,elapsed;
 PictureBox space;
 List<Control> common=new List<Control>(),play=new List<Control>();
 class GraphButton:Button {
  public string glyph="";
  bool over;
  public GraphButton(){DoubleBuffered=true;UseMnemonic=false;}
  protected override void OnMouseEnter(EventArgs e){over=true;base.OnMouseEnter(e);Invalidate();}
  protected override void OnMouseLeave(EventArgs e){over=false;base.OnMouseLeave(e);Invalidate();}
  protected override void OnPaint(PaintEventArgs e){
   Color fill=over&&Enabled?ControlPaint.Light(BackColor,.18f):BackColor;
   var canvas=e.Graphics;canvas.SmoothingMode=SmoothingMode.AntiAlias;
   var window=Parent as Orbit;
   Color surface=window==null?Parent.BackColor:Left<window.U(235)||Top>=window.U(674)?window.rail:Top<window.U(150)?window.bg:window.panel;
   canvas.Clear(surface);
   using(var path=Rounded(new RectangleF(0,0,Width-1,Height-1),Math.Min(Height/3,10)))
   using(var brush=new SolidBrush(fill))canvas.FillPath(brush,path);
   Color ink=Enabled?(fill.GetBrightness()>.56?Color.FromArgb(11,39,34):ForeColor):Color.FromArgb(126,148,158);
   var flags=TextFormatFlags.NoPadding|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis;
   if(glyph=="")TextRenderer.DrawText(e.Graphics,Text,Font,ClientRectangle,ink,flags|TextFormatFlags.HorizontalCenter);
   else using(var f=new Font("Segoe MDL2 Assets",Font.Size+2)){
    int w=TextRenderer.MeasureText(Text,Font).Width,icon=(int)(Font.Height*1.35);
    int left=TextAlign==ContentAlignment.MiddleLeft?12:Math.Max(2,(Width-icon-w)/2);
    TextRenderer.DrawText(e.Graphics,glyph,f,new Rectangle(left,0,icon,Height),ink,flags|TextFormatFlags.HorizontalCenter);
    if(Text!="")TextRenderer.DrawText(e.Graphics,Text,Font,new Rectangle(left+icon+3,0,Width-left-icon-4,Height),ink,flags);
   }
   if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(e.Graphics,Rectangle.Inflate(ClientRectangle,-5,-5),ink,fill);
  }
 }
 Button ActionAt(int x,int y,int w,string s,string glyph,Action fn,Color color,int h=40){
  var b=(GraphButton)B(x,y,w,s,fn,h);b.BackColor=color;b.Font=new Font("Segoe UI Semibold",10);
  b.glyph=glyph==""?"":Char.ConvertFromUtf32(Convert.ToInt32(glyph,16));return b;
 }
 Label LabelAt(int x,int y,int w,string s,int size,Color color,int h=29){
  var c=L(x,y,w,s,size,h);c.BackColor=color;c.ForeColor=Color.White;c.AutoEllipsis=true;c.Font=new Font("Segoe UI Semibold",size);return c;
 }
 void BuildGraphite(){
  LabelAt(68,23,154,"Orbit LAN",16,rail,38);
  newRoom=ActionAt(16,84,203,"Создать комнату","E710",()=>RoomDialog(null),blue);
  byLink=ActionAt(16,131,203,"Войти по ссылке","E71B",JoinDialog,field);
  roomsTitle=LabelAt(24,194,190,"КОМНАТЫ",9,rail);roomsTitle.ForeColor=muted;
  picker=Put(new ListBox{BorderStyle=BorderStyle.None,IntegralHeight=false,ItemHeight=58,DrawMode=DrawMode.OwnerDrawFixed},14,222,207,235,"",10);
  picker.BackColor=rail;picker.DrawItem+=DrawRoom;
  picker.SelectedIndexChanged+=delegate{if(!populating&&picker.SelectedIndex>=0)SelectRoom((Room)picker.SelectedItem);};
  picker.DoubleClick+=delegate{if(!InSession&&viewed!=null)SwitchTo(viewed,null);};
  var friends=ActionAt(16,462,203,"Друзья Steam","E716",()=>Discover(false),rail,33);
  var browse=ActionAt(16,497,203,"Публичные комнаты","E774",()=>Discover(true),rail,33);
  settings=ActionAt(16,532,203,"Настройки","E713",AppSettings,rail,33);
  updates=ActionAt(16,567,203,"Обновления","E895",UpdateClicked,rail,33);
  foreach(var b in new[]{friends,browse,settings,updates}){b.TextAlign=ContentAlignment.MiddleLeft;b.ForeColor=muted;}
  accountPic=Put(new PictureBox{SizeMode=PictureBoxSizeMode.Zoom},16,618,38,38,"");Round(accountPic,18);
  accountPic.Click+=delegate{try{Process.Start("steam://open/main");}catch{Note("Запустите Steam.");}};
  accountPic.Cursor=Cursors.Hand;
  persona=LabelAt(63,615,110,"Steam",10,rail,21);
  steamState=L(63,638,114,"",9,23);steamState.BackColor=rail;
  inbox=ActionAt(173,617,56,"","EA8F",OpenInbox,rail);
  route=new ComboBox();route.Items.AddRange(new[]{"Автоматически","Приоритет прямого P2P","Только Steam Relay"});route.SelectedIndex=0;
  wider=new CheckBox();code=new TextBox{UseSystemPasswordChar=true};
  roomTitle=LabelAt(255,19,403,"",22,bg,43);
  meta=L(258,66,407,"");meta.BackColor=bg;
  edit=ActionAt(976,35,48,"","E713",()=>{if(InSession)Manage();else RoomDialog(viewed);},field);
  copy=ActionAt(846,35,120,"Ссылка","E71B",()=>Clip(code.Text),field);
  start=ActionAt(1034,35,142,"Закрыть","E8BB",LeaveRoom,field);start.ForeColor=Color.LightSalmon;
  tabRoom=ActionAt(251,100,132,"Комната","E8BD",()=>SetMap(false),bg);
  tabMap=ActionAt(391,100,216,"Карта соединений","E774",()=>SetMap(true),bg);
  elapsed=LabelAt(825,111,345,"",10,bg);elapsed.TextAlign=ContentAlignment.MiddleRight;elapsed.ForeColor=muted;
  space=Put(new PictureBox(),258,163,568,490,"");space.Paint+=PaintSpace;space.MouseClick+=PickPlanet;Round(space,15);
  common.AddRange(new Control[]{tabRoom,tabMap,elapsed});
  SetupRoster();
  profile=ActionAt(1047,175,112,"Профиль","E77B",Card,field,33);
  routeInfo=LabelAt(859,454,173,"",10,panel);routeInfo.ForeColor=mint;
  var report=ActionAt(1033,447,126,"Отчёт","E8C8",()=>Clip(Report()),field,32);
  graph=Put(new PictureBox(),860,490,297,57,"");graph.BackColor=panel;graph.Paint+=Chart;graph.Click+=delegate{Card();};graph.Cursor=Cursors.Hand;
  netInfo=L(860,555,302,"",10,90);
  common.AddRange(new Control[]{rows,count,profile,routeInfo,report,graph,netInfo});
  rows.SelectedIndexChanged+=delegate{space.Invalidate();};
  play.Add(LabelAt(337,177,315,"Миры Minecraft",12,panel));
  worlds=Put(new ListBox{DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=18,BorderStyle=BorderStyle.None,IntegralHeight=false},337,206,339,36,"",10);worlds.BackColor=panel;
  worlds.DrawItem+=delegate(object sender,DrawItemEventArgs e){
   if(e.Index<0||e.Index>=worlds.Items.Count)return;
   using(var brush=new SolidBrush(panel))e.Graphics.FillRectangle(brush,e.Bounds);Line(e.Graphics,worlds.Items[e.Index].ToString(),0,e.Bounds.Top,311,18,worlds.SelectedIndex==e.Index&&worldCopy.Enabled?mint:muted,9);
  };
  worlds.DoubleClick+=delegate{CopyWorld();};
  worldCopy=ActionAt(689,185,118,"Адрес","E8C8",CopyWorld,field);
  play.Add(LabelAt(279,284,360,"Чат комнаты",14,panel,38));
  history=Put(new ListBox{DrawMode=DrawMode.OwnerDrawVariable,IntegralHeight=false,BorderStyle=BorderStyle.None},282,322,516,250,"",11);history.BackColor=panel;
  history.MeasureItem+=MeasureChat;history.DrawItem+=PaintChat;history.DoubleClick+=delegate{var line=history.SelectedItem as ChatLine;if(line!=null)Clip(line.text);};
  message=Box(292,600,444);message.Font=new Font("Segoe UI",11);message.MaxLength=250;message.BorderStyle=BorderStyle.None;
  message.KeyDown+=delegate(object o,KeyEventArgs e){if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;SendChat();}};
  var send=ActionAt(755,591,43,"","E724",SendChat,blue,36);
  play.AddRange(new Control[]{history,message,send,worldCopy,worlds});
  caption=LabelAt(346,348,736,"",20,panel,44);caption.TextAlign=ContentAlignment.MiddleCenter;
  intro=L(389,400,650,"",11,60);intro.TextAlign=ContentAlignment.MiddleCenter;
  connect=ActionAt(592,480,246,"Открыть комнату","E768",EnterViewed,blue,46);
  watch=ActionAt(571,537,287,"Сообщить об открытии","EA8F",ToggleWatch,panel);
  back=ActionAt(859,102,312,"Вернуться в активную комнату","E72B",()=>{Populate(current);SelectRoom(current);},field);
  status=L(22,689,329,"",10);status.BackColor=rail;status.ForeColor=mint;status.AutoEllipsis=true;status.Cursor=Cursors.Hand;status.Click+=delegate{Clip(address);};
  summary=L(355,689,479,"",10);summary.BackColor=rail;summary.AutoEllipsis=true;
  again=ActionAt(841,679,214,"Переподключиться","E72C",Reconnect,rail,36);
  journal=ActionAt(1060,679,126,"Журнал","E756",Journal,rail,36);
  log=new TextBox{Multiline=true,ReadOnly=true,BackColor=panel,ForeColor=muted,BorderStyle=BorderStyle.None,ScrollBars=ScrollBars.Vertical};
  status.Text="Нет подключения";var tip=new ToolTip();
  tip.SetToolTip(inbox,"Приглашения Steam");tip.SetToolTip(edit,"Настройки комнаты");tip.SetToolTip(status,"Копировать IP");tip.SetToolTip(graph,"Пинг Steam за 2 минуты");tip.SetToolTip(accountPic,"Открыть Steam");
  tip.SetToolTip(message,"Введите сообщение и нажмите Enter");tip.SetToolTip(space,"Выберите игрока. Повторный щелчок открывает профиль.");
  Disposed+=delegate{tip.Dispose();code.Dispose();log.Dispose();route.Dispose();wider.Dispose();kick.Dispose();};
 }
 void Journal(){
  if(log.Parent!=null){log.FindForm().Activate();return;}
  var f=Dialog4("Журнал",420);f.Width=780;log.Dock=DockStyle.Fill;f.Controls.Add(log);
  f.FormClosing+=delegate{f.Controls.Remove(log);};f.Show(this);log.SelectionStart=log.TextLength;log.ScrollToCaret();
 }
 void SetMap(bool on){mapOpen=on;RefreshPage();}
 string StateOf(Room r){
  if(r==current&&active)return !live?"Подключение…":"В сети  ·  "+players.Count+(guest?"":" / "+r.Limit);
  if(!r.Guest)return "Моя  ·  закрыта";
  if(onlineRooms.ContainsKey(r.Id))return "Открыта  ·  "+onlineRooms[r.Id];
  if(offlineHosts.Contains(OwnerOf(r)))return "Хост вне сети";
  if(closedRooms.Contains(r.Id))return r.Notify?"Жду открытия":"Закрыта";
  return r.Notify?"Жду открытия":"Нет данных";
 }
 void RefreshPage(){
  if(space==null||IsDisposed)return;
  Room r=viewed;bool on=InSession,raw=!on&&r==null&&guest&&code.TextLength>0;
  webDirty=true;
  roomsTitle.Text="КОМНАТЫ    "+rooms.Count;picker.Invalidate();
  roomTitle.Text=r!=null?r.Name:raw||on&&guest?"Приглашение":"Твои комнаты";
  meta.Text=r==null?(on?"Подключение…":"Orbit LAN   /   Виртуальная сеть"):StateOf(r)+"   ·   "+(r.Guest?"Хост  "+(r.HostName??"Steam"):"Вы хост");
  foreach(var c in common)c.Visible=on;
  foreach(var c in play)c.Visible=on&&!mapOpen;
  space.Visible=on&&mapOpen;space.Invalidate();
  tabRoom.ForeColor=mapOpen?muted:mint;tabMap.ForeColor=mapOpen?mint:muted;
  count.Text="Участники   "+players.Count;
  empty.Visible=on&&players.Count==0;again.Visible=active;back.Visible=active&&!on;
  inviteSteam.Visible=on&&CanInvite();copy.Visible=on&&CanInvite();
  edit.Visible=r!=null;start.Visible=on;
  if(start.Enabled||!busy)start.Text=guest?"Выйти":"Закрыть";
  elapsed.Text=(guest?"Гость":current!=null&&current.Public?"Публичная комната":"По приглашению")+"    ·    "+(DateTime.Now-since).ToString(@"hh\:mm\:ss");
  caption.Visible=intro.Visible=connect.Visible=!on;
  watch.Visible=!on&&r!=null&&r.Guest&&!onlineRooms.ContainsKey(r.Id);
  if(!on){
   bool own=r!=null&&!r.Guest;
   caption.Text=raw?"Приглашение получено":r==null?"Собери друзей в одной сети":own?"Комната закрыта":onlineRooms.ContainsKey(r.Id)?"Можно подключиться":offlineHosts.Contains(OwnerOf(r))?"Хост вне сети":closedRooms.Contains(r.Id)?"Комната закрыта":"Статус неизвестен";
   intro.Text=raw?"Участники смогут обращаться к сетевым службам ПК. Входи только по доверенной ссылке.":r==null?"Создай комнату или открой ссылку друга. Orbit сохранит сеть для следующей игры.":own?"Открой комнату, чтобы друзья могли зайти по постоянной ссылке.":onlineRooms.ContainsKey(r.Id)?"Хост открыл комнату. Ссылка уже сохранена.":"Steam не подтвердил доступность этой комнаты. Можно попробовать войти вручную или дождаться уведомления.";
   connect.Text=r==null&&!raw?"Создать комнату":own?"Открыть комнату":"Подключиться";
   watch.Text=r!=null&&r.Notify?"Не уведомлять":"Сообщить об открытии";
  }
  Invalidate();
 }
 void ToggleWatch(){
  var r=viewed;if(r==null||r.Owner!=Account())return;
  r.Notify=!r.Notify;try{SaveRoom(r);}catch(Exception e){r.Notify=!r.Notify;Note(e.Message);}RefreshPage();
 }
 void EnterViewed(){if(preparing||installing){Note("Идёт подготовка Orbit.");return;}if(viewed!=null)SwitchTo(viewed,null);else if(guest&&code.TextLength>0)Run();else RoomDialog(null);}
 void LeaveRoom(){
  if(!active)return;var session=proc;
  if(live&&!guest&&MessageBox.Show(this,"Все игроки отключатся. Сохранённая ссылка продолжит работать при следующем открытии.","Закрыть комнату для всех?",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
  if(proc==session&&session!=null)RequestStop();
 }
 int nextRoute=-1;
 string nextId,nextLink,nextAccount;
 bool SwitchTo(Room r,string link,int preferred=-1,bool confirmed=false){
  if(preparing||installing||closing||nextAccount!=null||busy&&proc==null){Note("Дождитесь завершения текущей операции.");return false;}
  if(!Online()){Note("Сначала войдите в Steam.");return false;}
  if(r!=null&&r.Owner!=Account())return false;
  if(link!=null){
   link=Canonical(link);
   var local=rooms.Find(x=>!x.Guest&&Canonical(Invite(x))==link);
   if(local!=null){r=local;link=null;}
  }
  if(active){
   if(current!=null&&(r==current||guest&&link==Invite(current))){Populate(current);SelectRoom(current);return true;}
   var p=proc;if(p==null||!start.Enabled)return false;
   string msg=guest?"Вы выйдете из текущей комнаты.":"Текущая комната закроется для всех участников.";
   if(!confirmed&&MessageBox.Show(this,msg+"\nПерейти в «"+(r==null?"Приглашение":r.Name)+"»?","Сменить сеть",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes||proc!=p)return false;
   QueueSwitch(r,link,preferred);return true;
  }
  if(link!=null){LoadSteamInvite(link);if(preferred>=0&&current==null)route.SelectedIndex=preferred;}
  else{
   Mode(r.Guest);var saved=rooms.Find(x=>x.Id==r.Id);if(saved==null)return false;
   Populate(saved);SelectRoom(saved);
  }
  joinSteam();return true;
 }
 void QueueSwitch(Room r,string link,int preferred){
  nextId=r==null?null:r.Id;nextLink=link;nextRoute=preferred;nextAccount=Account();RequestStop();
 }
 async void SwitchTest(){
  sampleMode=true;roomRoot=Path.Combine(Environment.CurrentDirectory,Guid.NewGuid().ToString("N"));
  try{
   Mode(false);var first=MakeRoom("A");first.Target="4000001";SaveRoom(first);
   var other=MakeRoom("B");other.Guest=true;other.Target="4000002";other.Notify=true;other.Route=1;SaveRoom(other);
   Mode(false);first=rooms.Find(x=>x.Name=="A");other=rooms.Find(x=>x.Name=="B");
   SelectRoom(first);Lock(true);live=true;busy=true;
   var p=Process.Start(new ProcessStartInfo(Application.ExecutablePath,"--mock"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true});proc=p;
   SelectRoom(other);
   if(current!=first||preview!=other||guest||!active||!live||!back.Visible)throw new Exception("preview");
   int calls=0;joinSteam=delegate{calls++;};QueueSwitch(other,null,-1);
   if(!await System.Threading.Tasks.Task.Run(()=>p.WaitForExit(3500))||p.ExitCode!=0||calls!=0)throw new Exception("stop");
   Stop();busy=false;FinishSwitch();FinishSwitch();
   if(current.Id!=other.Id||!guest||calls!=1||route.SelectedIndex!=1||!current.Notify||!Args().Contains(other.Password))throw new Exception("switch");
   LoadSteamInvite(Invite(other)+"/");
   if(current.Id!=other.Id||rooms.Count!=2)throw new Exception("duplicate");
  }catch(Exception e){File.WriteAllText("switch-test.txt",e.ToString());Environment.ExitCode=1;}
  finally{Close();}
 }
 void FinishSwitch(){
  int preferred=nextRoute;nextRoute=-1;var account=nextAccount;nextAccount=null;var id=nextId;var link=nextLink;nextId=nextLink=null;
  if(closing||account==null||account!=Account()||proc!=null)return;
  var r=rooms.Find(x=>x.Id==id);if(r!=null||link!=null)SwitchTo(r,link,preferred);
 }
 static string Canonical(string s){
  var m=Regex.Match(s.Trim(),@"\Aorbitlan://lan/([a-z0-9]{3,24})/([a-f0-9]{32})/?\z",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
  return m.Success?"orbitlan://lan/"+m.Groups[1].Value.ToUpperInvariant()+"/"+m.Groups[2].Value.ToLowerInvariant():s;
 }
 void JoinDialog(){
  using(var f=Dialog4("Войти по ссылке",340)){
   var box=new TextBox{MaxLength=160,UseSystemPasswordChar=true};
   f.Controls.Add(new Label{Left=22,Top=20,Width=460,Height=54,Text="Вставь ссылку Orbit LAN от друга. После входа комната появится в списке."});
   f.Controls.Add(InputFrame(box,22,81,455));
   f.Controls.Add(new Label{Left=22,Top=125,Width=460,Height=56,ForeColor=muted,Text="Участники сети могут обращаться к сетевым службам ПК. Входи только по доверенной ссылке."});
   var modes=new ComboBox{Left=22,Top=218,Width=456,FlatStyle=FlatStyle.Flat,DropDownStyle=ComboBoxStyle.DropDownList,BackColor=field};
   modes.Items.AddRange(route.Items.Cast<object>().ToArray());modes.SelectedIndex=0;StyleList(modes);
   f.Controls.Add(modes);f.Controls.Add(new Label{Left=22,Top=183,Width=460,Height=33,Text="Для новой сети · прямой P2P раскрывает ваш IP",ForeColor=muted});
   Action4(f,"Вставить",22,280,165,delegate{try{box.Text=Clipboard.GetText().Trim();}catch{Note("Буфер обмена занят.");}});
   f.AcceptButton=Action4(f,"Подключиться",198,280,279,delegate{
    string s=box.Text.Trim().TrimEnd('/');
    if(!Regex.IsMatch(s,@"\Aorbitlan://lan/[a-zA-Z0-9]{3,24}/[a-f0-9]{32}\z",RegexOptions.IgnoreCase)){MessageBox.Show(f,"Проверьте ссылку Orbit LAN.");return;}
    int mode=modes.SelectedIndex;f.Close();SwitchTo(null,Canonical(s),mode);
   });((Button)f.AcceptButton).BackColor=blue;if(sampleMode)Snapshot(f,"link4.png");f.ShowDialog(this);
  }
 }
 void RoomDialog(Room original){
  if(original!=null&&active&&original==current){Manage();return;}
  var account=Account();if(!demoRoom&&(account==""||account=="0"||original!=null&&account!=original.Owner)){Note("Сначала войдите в Steam.");return;}
  bool own=original==null||!original.Guest;
  using(var f=Dialog4(original==null?"Создать комнату":"Настройки комнаты",469)){
   var name=new TextBox{MaxLength=44,Text=original==null?"Моя комната "+(rooms.Count+1):original.Name};
   var cap=new TextBox{MaxLength=3,Text=original==null?"8":original.Limit.ToString()};
   f.Controls.Add(new Label{Left=22,Top=21,Width=450,Text="Название на этом компьютере"});
   f.Controls.Add(InputFrame(name,22,50,456));
   f.Controls.Add(new Label{Left=22,Top=112,Width=335,Height=46,Text=own?"Лимит игроков, включая вас":"Сохранённое приглашение"});
   var num=InputFrame(cap,378,102,100);num.Visible=own;f.Controls.Add(num);
   var pub=new CheckBox{Left=22,Top=150,Width=455,Height=32,Text="Показывать в публичном поиске Steam",Visible=own,Checked=original!=null&&original.Public};
   var reset=new CheckBox{Left=22,Top=187,Width=450,Height=32,Text="Сменить ссылку и отключить старую",Visible=own&&original!=null};
   var modes=new ComboBox{Left=22,Top=260,Width=456,FlatStyle=FlatStyle.Flat,DropDownStyle=ComboBoxStyle.DropDownList,BackColor=field};
   modes.Items.AddRange(route.Items.Cast<object>().ToArray());modes.SelectedIndex=original==null?0:original.Route;StyleList(modes);
   f.Controls.AddRange(new Control[]{pub,reset,modes,new Label{Left=22,Top=230,Width=440,Text="Маршрут соединения"},new Label{Left=22,Top=311,Width=455,Height=91,ForeColor=muted,Text="Прямой P2P может раскрыть ваш внешний IP. Участники сети могут обращаться к сетевым службам ПК. Делитесь ссылкой только со знакомыми."}});
   Action4(f,own?"Удалить":"Забыть",22,406,117,delegate{
    if(account!=Account()||MessageBox.Show(f,"Убрать «"+original.Name+"» из списка?","Orbit LAN",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
    try{File.Delete(RoomFile(original));rooms.Remove(original);if(original==current)current=null;Populate(current);SelectRoom(current);f.Close();}catch(Exception e){MessageBox.Show(f,e.Message);}
   }).Visible=original!=null;
   var cancel=Action4(f,"Отмена",147,406,110,()=>f.Close());f.CancelButton=cancel;
   var save=Action4(f,original==null?"Создать и открыть":"Сохранить",268,406,210,delegate{
    try{
     if(account!=Account())throw new Exception("Сменился аккаунт Steam.");
     int n;if(name.Text.Trim()==""||!int.TryParse(cap.Text,out n)||n<2||n>250)throw new Exception("Введите название и лимит от 2 до 250.");
     if(rooms.Any(x=>x!=original&&x.Guest!=own&&String.Equals(x.Name,name.Text.Trim(),StringComparison.OrdinalIgnoreCase)))throw new Exception("Это название уже занято.");
     var js=new JavaScriptSerializer();var r=original==null?new Room{Id=Guid.NewGuid().ToString("N"),Owner=account,Password=RandomSecret(),Used=DateTime.UtcNow.Ticks,Unvisited=true}:js.Deserialize<Room>(js.Serialize(original));
     r.Limit=n;r.Public=own&&pub.Checked;r.Name=name.Text.Trim();r.Route=modes.SelectedIndex;
     if(reset.Checked){r.Password=RandomSecret();r.Target=null;}
     SaveRoom(r);rooms.Remove(original);rooms.Insert(0,r);Populate(r);SelectRoom(r);f.Close();
     if(original==null)SwitchTo(r,null);
    }catch(Exception e){MessageBox.Show(f,e.Message);}
   });save.BackColor=blue;f.AcceptButton=save;
   if(demoRoom)Snapshot(f,"editor.png");f.ShowDialog(this);
  }
 }
}
