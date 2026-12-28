using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Runtime.InteropServices;
partial class Orbit {
 bool memberAccess,announce;
 Dictionary<string,string> bans=new Dictionary<string,string>();
 bool Allow(){return !guest&&current!=null&&current.AllowFriends;}
 bool CanInvite(){return live&&self!=""&&(guest?memberAccess&&code.Text.Length>0:key!="");}
 void SaveHost(){
  if(!live||!guest||current==null||!Regex.IsMatch(meshHost,@"^\d{17}$"))return;
  string nick=NameOf(meshHost);if(nick==meshHost)nick=current.HostId==meshHost?current.HostName:null;
  if(current.HostId==meshHost&&current.HostName==nick)return;
  current.HostId=meshHost;current.HostName=nick;
  if(nick!=null&&Regex.IsMatch(current.Name,@"^У друзей · \d\d\.\d\d \d\d:\d\d:\d\d$")){
   current.Name="У "+Short(nick,26)+" · "+current.Name.Substring(11,5);picker.Invalidate();
  }
  try{SaveRoom(current);}catch{Note("Не удалось сохранить владельца комнаты.");}
 }
 void HostStart(){announce=true;if(wider.Checked)Command("browser on Orbit LAN 4");}
 void Broadcast(){
  if(!live||sampleMode)return;SaveHost();
  if(!guest&&self==listening&&current!=null&&key!="")Presence(players.Count+"/"+current.Limit);
  if(announce&&self!=""&&players.Count>1)announce=!Command("chat OrbitLAN/VER1 4.2.2 "+(Allow()?"1":"0"));
 }
 void SendChat(){
  string s=Short(message.Text,250);
  if(s!=""&&!s.StartsWith("OrbitLAN/",StringComparison.OrdinalIgnoreCase)&&Command("chat "+s))message.Clear();
 }
 void Chat(string id,string text){
  if(text.StartsWith("OrbitLAN/",StringComparison.OrdinalIgnoreCase)){
   if(departed.ContainsKey(id))return;
   ReceiveWorld(id,text);
   var m=Regex.Match(text,@"\AOrbitLAN/VER1 (\d{1,3}\.\d{1,3}\.\d{1,3}) ([01])\z");
   Player p;if(m.Success&&players.TryGetValue(id,out p)){
    p.stats.version=m.Groups[1].Value;p.stats.access=m.Groups[2].Value=="1";
   }return;
  }
  if(!Regex.IsMatch(id,@"^\d{1,20}$"))return;
  if(history.Items.Count>=200)history.Items.RemoveAt(0);
  history.Items.Add(new ChatLine{id=id,name=id==self?"Вы":NameOf(id),time=DateTime.Now.ToString("HH:mm"),text=Short(text,500)});
  history.TopIndex=history.Items.Count-1;
 }
 class ChatLine{public string id,name,time,text;}
 const TextFormatFlags Wrap=TextFormatFlags.NoPrefix|TextFormatFlags.WordBreak|TextFormatFlags.TextBoxControl;
 void MeasureChat(object sender,MeasureItemEventArgs e){
  if(e.Index<0||e.Index>=history.Items.Count)return;
  var c=(ChatLine)history.Items[e.Index];
  e.ItemHeight=U(35)+TextRenderer.MeasureText(e.Graphics,c.text,history.Font,new Size(U(436),int.MaxValue),Wrap).Height;
 }
 void PaintChat(object sender,DrawItemEventArgs e){
  if(e.Index<0||e.Index>=history.Items.Count)return;
  var c=(ChatLine)history.Items[e.Index];int y=e.Bounds.Y;
  using(var b=new SolidBrush((e.State&DrawItemState.Selected)!=0?field:panel))e.Graphics.FillRectangle(b,e.Bounds);
  Player p;if(!players.TryGetValue(c.id,out p)&&!departed.TryGetValue(c.id,out p))p=new Player{id=c.id};
  PaintAvatar(e.Graphics,p,String.IsNullOrEmpty(c.name)?"?":c.name,y);
  Line(e.Graphics,c.name,48,y,258,23,c.id==self?Color.PeachPuff:mint);
  Line(e.Graphics,c.time,388,y,92,23,muted,9,true);
  TextRenderer.DrawText(e.Graphics,c.text,history.Font,new Rectangle(U(46),y+U(23),U(436),e.Bounds.Height-U(23)),Color.White,Wrap);
 }
 Form Dialog4(string title,int h){
  var f=new Form{Text="Orbit LAN    /    "+title,ClientSize=new Size(500,h),BackColor=bg,ForeColor=Color.White,Font=new Font("Segoe UI",11),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false};
  Dark(f);return f;
 }
 Button Action4(Form f,string t,int x,int y,int w,Action action){
  var b=DialogButton(t,x,y,w,40,field);f.Controls.Add(b);b.Click+=delegate{action();};return b;
 }
 void Card(){
  var p=FocusPeer();if(p==null)return;var session=proc;
  using(var f=Dialog4("Участник",428))
  using(var pic=p.avatar==null?null:new Bitmap(p.avatar)){
   var title=new Label{Left=85,Top=22,Width=395,Height=42,Font=new Font("Segoe UI Semibold",16),AutoEllipsis=true,UseMnemonic=false,Text=(IsOwner(p)?"♛ ":"")+NameOf(p.id)};
   var avatar=new PictureBox{Left=21,Top=17,Width=49,Height=49,SizeMode=PictureBoxSizeMode.Zoom,Image=pic,BackColor=field};
   var info=new Label{Left=22,Top=82,Width=460,Height=170,ForeColor=muted,UseMnemonic=false,Text=(p.ip??"IP ещё не получен")+"    ·    "+(PlayerRoute(p)??"LAN")+"    ·    Orbit "+(p.id==self?"4.2.2":p.stats.version)+"\r\nSteam ID   "+p.id+"\r\n"+(p.id==self?"":Details(p)+"\r\n"+Loss(p)+"    ·    "+Change(p))};
   if(p.offline)info.Text="Не в сети · вышел в "+p.left.ToString("HH:mm")+"\r\nSteam ID   "+p.id;
   f.Controls.AddRange(new Control[]{title,avatar,info});
   Action4(f,"Профиль Steam",22,258,165,delegate{try{Process.Start("https://steamcommunity.com/profiles/"+p.id);}catch{Note("Не удалось открыть профиль.");}}).Enabled=Regex.IsMatch(p.id,@"^\d{17}$");
   Action4(f,"Копировать IP",198,258,146,()=>Clip(p.ip)).Enabled=p.ip!=null;
   Action4(f,"Адрес мира",355,258,123,()=>Clip(World(p))).Enabled=World(p)!=null;
   if(KickCommand(p)!=null){
    Action4(f,"Исключить",22,316,145,delegate{if(proc==session&&KickCommand(p)!=null){rows.SelectedItem=p;KickSelected();f.Close();}});
    Action4(f,"Заблокировать до конца сеанса",178,316,300,delegate{
     if(MessageBox.Show(f,"Заблокировать игрока "+NameOf(p.id)+" в этой комнате до завершения сеанса?","Блокировка",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
     if(session==proc&&KickCommand(p)!=null&&Command("ban "+p.id)){bans[p.id]=NameOf(p.id);f.Close();}
    }).BackColor=Color.FromArgb(153,54,67);
   }
   Action4(f,"Закрыть",22,372,456,()=>f.Close());f.ShowDialog(this);
  }
 }
 void Manage(){
  if(!live||current==null)return;
  if(guest){MessageBox.Show(this,memberAccess?"Хозяин разрешил приглашать друзей.":"Игровые приглашения доступны хозяину комнаты.","Права участников");return;}
  var session=proc;
  using(var f=Dialog4("Управление комнатой",348)){
   var box=new CheckBox{Left=22,Top=15,Width=462,Height=42,Checked=Allow(),Text="Разрешить участникам приглашать друзей"};
   box.CheckedChanged+=delegate{
    if(session!=proc||current==null||guest||!Command("members-may-invite "+(box.Checked?"on":"off")))return;
    current.AllowFriends=box.Checked;announce=true;
    try{SaveRoom(current);}catch{Note("Настройка применена до выхода.");}
   };
   var list=new ListBox{Left=22,Top=159,Width=456,Height=110,BackColor=panel,ForeColor=Color.White,BorderStyle=BorderStyle.None};
   f.Controls.AddRange(new Control[]{box,list,new Label{Left=22,Top=62,Width=458,Height=94,ForeColor=muted,Text="Разрешение действует на приглашения в Orbit. Уже полученные ссылки можно переслать. Для отзыва смените ссылку в настройках комнаты.\r\nБлокировки в этом сеансе"}});
   foreach(var kv in bans)list.Items.Add(kv.Key+"    "+kv.Value);
   Action4(f,"Снять блокировку",22,287,223,delegate{
    if(session!=proc||list.SelectedIndex<0||guest)return;
    string id=list.Text.Split(' ')[0];if(bans.ContainsKey(id)&&Command("unban "+id)){bans.Remove(id);list.Items.RemoveAt(list.SelectedIndex);}
   });
   Action4(f,"Готово",255,287,223,()=>f.Close());f.ShowDialog(this);
  }
 }
 static partial class SteamFriends {
  [DllImport(lib,CallingConvention=cc)]static extern byte SteamAPI_ISteamFriends_SetRichPresence(IntPtr api,string key,string value);
  [DllImport(lib,CallingConvention=cc)]static extern IntPtr SteamAPI_ISteamFriends_GetFriendRichPresence(IntPtr api,ulong id,string key);
  [DllImport(lib,CallingConvention=cc)]static extern void SteamAPI_ISteamFriends_RequestFriendRichPresence(IntPtr api,ulong id);
  public static bool ShowCount(string value){return started&&api!=IntPtr.Zero&&SteamAPI_ISteamFriends_SetRichPresence(api,"orbit4_room",value)!=0;}
  public static string Count(ulong id,bool request){
   if(!started||api==IntPtr.Zero)return "";
   if(request)SteamAPI_ISteamFriends_RequestFriendRichPresence(api,id);
   string value=Utf8(SteamAPI_ISteamFriends_GetFriendRichPresence(api,id,"orbit4_room"));
   return Regex.IsMatch(value,@"^\d{1,3}/\d{1,3}$")?value:"";
  }
 }
 string shownCount="";
 void Presence(string value){
  if(shownCount==value||sampleMode)return;
  try{if(SteamFriends.ShowCount(value))shownCount=value;}catch(EntryPointNotFoundException){}
 }
}
