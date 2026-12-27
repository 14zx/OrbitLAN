using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Drawing;
using System.Windows.Forms;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.Collections.Generic;
using System.Threading.Tasks;

partial class Orbit {
 static partial class SteamFriends {
  [DllImport(lib,CallingConvention=cc)]static extern int SteamAPI_ISteamFriends_GetMediumFriendAvatar(IntPtr api,ulong id);
  [DllImport(lib,CallingConvention=cc)]static extern int SteamAPI_ISteamFriends_GetSmallFriendAvatar(IntPtr api,ulong id);
  [DllImport(lib,CallingConvention=cc)]static extern byte SteamAPI_ISteamFriends_RequestUserInformation(IntPtr api,ulong id,byte nameOnly);
  [DllImport(lib,CallingConvention=cc)]static extern byte SteamAPI_ISteamUtils_GetImageSize(IntPtr utils,int handle,out uint w,out uint h);
  [DllImport(lib,CallingConvention=cc)]static extern byte SteamAPI_ISteamUtils_GetImageRGBA(IntPtr utils,int handle,[Out] byte[] pixels,int bytes);
  [DllImport(lib,CallingConvention=cc)]static extern IntPtr SteamAPI_ISteamFriends_GetPersonaName(IntPtr api);
  public static string MyName(){return started?Utf8(SteamAPI_ISteamFriends_GetPersonaName(api)):"";}
  public static Bitmap Picture(ulong id,bool request){
   if(!started||api==IntPtr.Zero)return null;
   if(request)SteamAPI_ISteamFriends_RequestUserInformation(api,id,0);
   int handle=SteamAPI_ISteamFriends_GetMediumFriendAvatar(api,id);
   if(handle<=0)handle=SteamAPI_ISteamFriends_GetSmallFriendAvatar(api,id);
   uint w,h;var utils=SteamAPI_SteamUtils_v010();
   if(handle<=0||utils==IntPtr.Zero||SteamAPI_ISteamUtils_GetImageSize(utils,handle,out w,out h)==0||w==0||h==0||w>256||h>256)return null;
   var bytes=new byte[w*h*4];
   if(SteamAPI_ISteamUtils_GetImageRGBA(utils,handle,bytes,bytes.Length)==0)return null;
   for(int i=0;i<bytes.Length;i+=4){var red=bytes[i];bytes[i]=bytes[i+2];bytes[i+2]=red;}
   var pic=new Bitmap((int)w,(int)h,PixelFormat.Format32bppArgb);
   var data=pic.LockBits(new Rectangle(0,0,(int)w,(int)h),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
   try{Marshal.Copy(bytes,0,data.Scan0,bytes.Length);}finally{pic.UnlockBits(data);}
   return pic;
  }
  const string keyV2="orbit_room_v2";
  public static bool PublishState(string s){return started&&api!=IntPtr.Zero&&SteamAPI_ISteamFriends_SetRichPresence(api,keyV2,s)!=0;}
  public static string State(ulong id,bool request){
   if(!started||api==IntPtr.Zero)return "";
   if(request)SteamAPI_ISteamFriends_RequestFriendRichPresence(api,id);
   return Utf8(SteamAPI_ISteamFriends_GetFriendRichPresence(api,id,keyV2));
  }
 }
 async void LoadAvatar(Player p){
  ulong id;if(sampleMode||!ulong.TryParse(p.id,out id)||p.id.Length!=17)return;
  for(int n=0;;n++){
   Player now;
   if(closing||IsDisposed||!players.TryGetValue(p.id,out now)||p!=now)return;
   Bitmap img=null;
   try{img=SteamFriends.Picture(id,n==0||n%5==2);}catch(EntryPointNotFoundException){}
   if(img==null&&n==4)try{img=await Task.Run(()=>FetchAvatar(p.id));}catch{}
   if(img!=null){
    if(closing||IsDisposed||!players.TryGetValue(p.id,out now)||p!=now){img.Dispose();return;}
    if(p.avatar!=null)p.avatar.Dispose();p.avatar=img;rows.Invalidate();history.Invalidate();space.Invalidate();return;
   }
   await Task.Delay(n<4?750:15000);
  }
 }
 // The permanent Porthole code identifies the account, not a particular room.
 static string OwnerOf(Room r){
  if(r==null||!r.Guest)return "";
  ulong x=0;string code=(r.Target??"").ToUpperInvariant().Replace('O','0').Replace('I','1').Replace('L','1');
  if(code.Length==7){
   foreach(char c in code){int n="0123456789ABCDEFGHJKMNPQRSTVWXYZ".IndexOf(c);if(n<0)return "";x=x*32+(uint)n;}
   if((x>>32)==1)return (76561197960265728UL+(uint)x).ToString();
  }
  return r.HostId??"";
 }
 static long ClockSeconds(){return (DateTime.UtcNow.Ticks-621355968000000000L)/TimeSpan.TicksPerSecond;}
 static string Mark(Room r,string host,string data){
  using(var h=new HMACSHA256(Encoding.ASCII.GetBytes(r.Password.ToLowerInvariant())))
   return BitConverter.ToString(h.ComputeHash(Encoding.ASCII.GetBytes("Orbit-v2/"+host+"/"+data)),0,12).Replace("-","");
 }
 static string Beacon(Room r,string host,int n,long tick){
  string data=tick+"|"+n+"/"+r.Limit;
  return data+"|"+Mark(r,host,data);
 }
 static string ReadBeacon(Room r,string s,long now){
  var m=Regex.Match(s??"",@"\A(\d{10})\|(\d{1,3})/(\d{1,3})\|([A-F0-9]{24})\z");
  if(!m.Success)return "";
  long time=long.Parse(m.Groups[1].Value);int n=int.Parse(m.Groups[2].Value),limit=int.Parse(m.Groups[3].Value);
  if(time>now+45||now-time>100||n<1||limit<2||limit>250||n>limit)return "";
  return Mark(r,OwnerOf(r),time+"|"+n+"/"+limit)==m.Groups[4].Value?n+"/"+limit:"";
 }
 Dictionary<string,string> onlineRooms=new Dictionary<string,string>();
 static bool CurrentState(string value,long now){
  var m=Regex.Match(value??"", @"\A(\d{10})\|(?:idle|\d{1,3}/\d{1,3}\|[A-F0-9]{24})\z");
  return m.Success&&long.Parse(m.Groups[1].Value)>=now-100&&long.Parse(m.Groups[1].Value)<=now+45;
 }
 HashSet<string> closedRooms=new HashSet<string>();
 HashSet<string> offlineHosts=new HashSet<string>();
 DateTime nextSync,nextPublish,nextRequest;
 string published="",accountKey="";
 PictureBox accountPic;Label persona;
 void Withdraw(){
  if(!sampleMode&&published!="")try{SteamFriends.PublishState(null);}catch(EntryPointNotFoundException){}
  published="";nextPublish=DateTime.MinValue;Presence("");
 }
 void ResetSync(){
  Withdraw();onlineRooms.Clear();offlineHosts.Clear();closedRooms.Clear();nextRequest=nextSync=DateTime.MinValue;
  if(accountPic!=null){var img=accountPic.Image;accountPic.Image=null;if(img!=null)img.Dispose();persona.Text="Steam";}
 }
 void CheckStatus(){
  if(sampleMode||closing||DateTime.UtcNow<nextSync)return;
  nextSync=DateTime.UtcNow.AddSeconds(4);
  if(!active&&Enabled&&accountKey!=Account()){Mode(false);}
  if(listening==""||accountKey!=Account()||listening!=(76561197960265728UL+UInt64.Parse(accountKey)).ToString()){onlineRooms.Clear();closedRooms.Clear();offlineHosts.Clear();picker.Invalidate();RefreshPage();return;}
  try{
   ulong mine=ulong.Parse(listening);
   persona.Text=SteamFriends.MyName();
   if(accountPic.Image==null)accountPic.Image=SteamFriends.Picture(mine,true);
   if(live&&!guest&&current!=null&&self==listening&&key!=""&&current.Owner==Account()){
    string state=current.Id+"|"+players.Count+"/"+current.Limit;
    if(state!=published||DateTime.UtcNow>=nextPublish){
     if(SteamFriends.PublishState(Beacon(current,self,Math.Max(1,players.Count),ClockSeconds()))){
      published=state;nextPublish=DateTime.UtcNow.AddSeconds(25);
     }else Note("Steam не принял статус комнаты. Повторю автоматически.");
    }
   }else if(!active||guest){
    if((published!="idle"||DateTime.UtcNow>=nextPublish)&&SteamFriends.PublishState(ClockSeconds()+"|idle")){
     published="idle";nextPublish=DateTime.UtcNow.AddSeconds(25);
    }
   }else Withdraw();
   bool ask=DateTime.UtcNow>=nextRequest;if(ask)nextRequest=DateTime.UtcNow.AddSeconds(30);
   var hosts=SteamFriends.Get().ToDictionary(f=>f.Id);
   var states=new Dictionary<string,string>();offlineHosts.Clear();closedRooms.Clear();onlineRooms.Clear();
   foreach(var r in rooms.Where(x=>x.Guest)){
    ulong id;string owner=OwnerOf(r);Friend fr;
    if(!ulong.TryParse(owner,out id)||!hosts.TryGetValue(id,out fr))continue;
    if(fr.State==0){offlineHosts.Add(owner);continue;}
    if(!states.ContainsKey(owner))states[owner]=SteamFriends.State(id,ask);
    var count=ReadBeacon(r,states[owner],ClockSeconds());
    if(count==""&&CurrentState(states[owner],ClockSeconds()))closedRooms.Add(r.Id);
    if(count!=""){
     onlineRooms[r.Id]=count;
     if(r.Notify&&!(active&&current==r)){
      r.Notify=false;SaveRoom(r);
      string msg="Открыта комната «"+r.Name+"»";Note(msg);
      if(tray!=null&&tray.Visible)tray.ShowBalloonTip(6000,"Orbit LAN",msg,ToolTipIcon.Info);
     }
    }
   }
  }catch(Exception e){onlineRooms.Clear();offlineHosts.Clear();closedRooms.Clear();Note("Статус Steam недоступен. "+e.Message);nextSync=DateTime.UtcNow.AddSeconds(20);}
  picker.Invalidate();RefreshPage();
 }
 Room Available(string host){return rooms.FirstOrDefault(x=>x.Guest&&OwnerOf(x)==host&&onlineRooms.ContainsKey(x.Id));}
 async void SyncTest(){
  try{
   var r=new Room{Guest=true,Target="4000001",Password=RandomSecret(),Limit=8};
   string owner=OwnerOf(r);long t=ClockSeconds();var s=Beacon(r,owner,3,t);
   if(!CurrentState(t+"|idle",t)||CurrentState(t+"|idle",t+101)||!CurrentState(s,t)||CurrentState("",t)||owner!="76561197960265729"||ReadBeacon(r,s,t)!="3/8"||ReadBeacon(r,s,t+101)!=""||s.Contains(r.Password))throw new Exception("Room tag");
   r.Password=RandomSecret();if(ReadBeacon(r,s,t)!="")throw new Exception("Other room");
   EnsureListen();ulong id=ulong.Parse(listening);
   var contacts=SteamFriends.Get().Where(x=>x.State>0).Take(4).ToList();
   bool mine=false,friend=false;
   for(int i=0;i<25;i++){
    SteamFriends.Poll();
    using(var pic=SteamFriends.Picture(id,i==0)){
     if(pic!=null)mine=true;
     foreach(var contact in contacts){
      SteamFriends.State(contact.Id,i==0);
      using(var other=SteamFriends.Picture(contact.Id,i==0))if(other!=null)friend=true;
     }
     if(mine&&(friend||i==24)){File.WriteAllText("sync-test.txt","Steam avatar OK, friend "+friend+"; room matching, expiry, rotation OK");return;}
    }
    await Task.Delay(250);
   }
   throw new Exception("Steam avatar unavailable");
  }catch(Exception ex){File.WriteAllText("sync-test.txt",ex.ToString());Environment.ExitCode=1;}finally{Close();}
 }
}
