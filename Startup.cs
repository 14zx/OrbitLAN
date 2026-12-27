using System;
using System.IO;
using System.Net;
using System.Text;
using System.Diagnostics;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
partial class Orbit {
 const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
 bool exitRequested, startHidden;
 bool closeToTray=true;
 string CloseFlag(){return Path.Combine(roomRoot,"exit-on-close");}
 string LoginCommand(){return "\""+Application.ExecutablePath+"\" --tray";}
 bool LoginEnabled(){
 return String.Equals(Convert.ToString(Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\"+RunKey,"OrbitLAN","")),LoginCommand(),StringComparison.OrdinalIgnoreCase);
 }
 void SaveOptions(bool resume,bool login,bool toTray){
 SetResume(resume);
 if(toTray)File.Delete(CloseFlag());else File.WriteAllText(CloseFlag(),"exit");
 closeToTray=toTray;
 if(login!=LoginEnabled()){
 using(var key=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey)){
 if(login)key.SetValue("OrbitLAN",LoginCommand());else key.DeleteValue("OrbitLAN",false);
 }}
 }
 void ExitOrbit(){exitRequested=true;Close();}
 void HideToTray(){tray.Visible=true;Hide();}
 void RunInTray(bool test){
 startHidden=true;
 var handle=Handle;
 tray.Visible=true;
 FormClosed+=delegate{Application.ExitThread();};
 BeginInvoke((Action)delegate{
 if(!test){Startup(true);return;}
 bool pass=!Visible&&tray.Visible&&LoginCommand().EndsWith("\" --tray");
 RestoreWindow();pass&=Visible&&!tray.Visible;
 closeToTray=true;Close();pass&=!Visible&&tray.Visible&&!closing;
 Environment.ExitCode=pass?0:1;
 ExitOrbit();
 });
 Application.Run();
 }
 const string ReleaseKey="<RSAKeyValue><Modulus>txZXgQycjPLBREmZE3gX1mSxzmNozQhl3Oa4RusB2ZDFoN/L59b8tidNLVdDzTtU7uqaz5Ad3u1zxUOo8pnwdSeBhvVvCkxOxVKFv3zlRBOuFpNO1lYIJhN7FGaNMzid3BrFDgNpFu4fqwEUu4TuR0BkOonNvw9kkC8otXq+sx32FiNs1bVN4+s5LwpYTwc9qGxpOBZ/Q90JwMP88G6wsKYyOahGzOjVIkcsZgPd+m89dl3ROeOneRqxYDf5wORmKQlCJvC7B9Y83cIayGPDQUWOuUnim6oQM/k5QQyigRfb6ebN2nv0zDTfs/6/BpJCMg0tBscww1agq3JWnHrtP59lldDGNWxA5aF/ESZoiSylUQjcbzEHgheR2gEwNSxHSn1aoYmvR0F2EzVRnWaNbUmfN/y0kh75aMkAKAnHN23KLvVaRt3kjNDlfge9EXa21algIAfn81aFqTxG0Gmyg8PXSi18yyKuDbBxeQ5HPxGa+d4+JQLdZs3MrkP9cmwh</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>";
 const string Releases="https://github.com/14zx/OrbitLAN/releases/";
 string LastPath(){return Path.Combine(roomRoot,"last-"+Account()+".txt");}
 string DisabledPath(){return Path.Combine(roomRoot,"no-resume");}
 bool ResumeEnabled(){return !File.Exists(DisabledPath());}
 void SetResume(bool enabled){
 Directory.CreateDirectory(roomRoot);
 if(enabled)File.Delete(DisabledPath());else File.WriteAllText(DisabledPath(),"off");
 }
 void MarkRoom(Room r){
 if(r.Owner==Account())File.WriteAllText(LastPath(),r.Id);
 }
 bool RestoreRoom(){
 if(!ResumeEnabled()||!File.Exists(LastPath()))return false;
 var id=File.ReadAllText(LastPath());LoadRooms();
 var r=rooms.Find(x=>x.Id==id&&x.Owner==Account()&&!String.IsNullOrEmpty(x.Target));
 if(r==null)return false;
 Mode(r.Guest);r=rooms.Find(x=>x.Id==id&&x.Owner==Account());
 if(r==null)return false;
 Populate(r);SelectRoom(r);return true;
 }
 static Version SignedVersion(string doc,out string hash){
 var parts=doc.Trim().Split('|');hash="";
 if(parts.Length!=3||!Regex.IsMatch(parts[0],@"\A\d+\.\d+\.\d+\z")||!Regex.IsMatch(parts[1],@"\A[A-F0-9]{64}\z"))return null;
 using(var rsa=new RSACryptoServiceProvider()){
 rsa.PersistKeyInCsp=false;rsa.FromXmlString(ReleaseKey);
 if(!rsa.VerifyData(Encoding.ASCII.GetBytes(parts[0]+"|"+parts[1]),"SHA256",Convert.FromBase64String(parts[2])))return null;
 }
 hash=parts[1];return new Version(parts[0]);
 }
 static bool Matches(string file,string hash){
 using(var sha=SHA256.Create())using(var stream=File.OpenRead(file))
 return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","")==hash;
 }
 class ReleaseClient:WebClient{
 protected override WebRequest GetWebRequest(Uri uri){
 var req=(HttpWebRequest)base.GetWebRequest(uri);req.CachePolicy=new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);req.Timeout=8000;req.ReadWriteTimeout=12000;req.UserAgent="OrbitLAN";return req;
 }}
 bool manual,checkingRelease,installing,previewUpdate;
 Button updates;
 Version available;
 string availableHash;
 readonly Timer releaseTimer=new Timer{Interval=30*60*1000};
 bool CanInstall(){return !closing&&proc==null&&!busy&&!preparing&&pending.Count==0;}
 void UpdateCaption(){
 if(closing)return;
 updates.Enabled=!checkingRelease&&!installing;
 updates.Text=installing?"Загрузка…":checkingRelease?"Проверяю…":available==null?"Обновления":"Обновиться";
 updates.BackColor=available==null?rail:blue;
 }
 void SetAvailable(Version version,string digest){
 bool fresh=version>new Version(Application.ProductVersion);
 bool notify=fresh&&available!=version;
 available=fresh?version:null;availableHash=fresh?digest:null;
 UpdateCaption();
 if(notify){
  Note("Доступна версия "+version+". Нажмите «Обновиться» слева.");
  if(tray!=null&&tray.Visible)tray.ShowBalloonTip(5000,"Orbit LAN "+version,"Доступно обновление. Откройте Orbit, чтобы установить его.",ToolTipIcon.Info);
 }
 }
 async Task CheckRelease(bool interactive){
 if(checkingRelease||installing||closing)return;
 checkingRelease=true;UpdateCaption();
 try{
  string digest=null;
  var version=await Task.Run(()=>{using(var wc=new ReleaseClient())return SignedVersion(wc.DownloadString(Releases+"latest/download/update.txt"),out digest);});
  if(closing)return;
  if(version==null)throw new Exception("Подпись не совпадает.");
  SetAvailable(version,digest);
  if(interactive&&available==null)Note("Установлена последняя версия Orbit LAN.");
 }catch(Exception e){if(!closing)Note("Не удалось проверить обновления. "+e.Message);}
 finally{checkingRelease=false;UpdateCaption();}
 }
 bool OfferUpdate(){
 using(var f=new Form{Text="Orbit LAN  •  Обновление",ClientSize=new System.Drawing.Size(440,205),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=bg,ForeColor=System.Drawing.Color.White,Font=new System.Drawing.Font("Segoe UI",11)}){
  Dark(f);
  var title=new Label{Left=22,Top=18,Width=400,Height=38,Text="Доступна версия "+available,Font=new System.Drawing.Font("Segoe UI Semibold",16)};
  var note=new Label{Left=22,Top=65,Width=397,Height=64,ForeColor=muted,Text="После установки Orbit перезапустится. Если отложить обновление, его можно запустить кнопкой в верхней панели."};
  var later=DialogButton("Позже",22,142,163,42,field);later.DialogResult=DialogResult.Cancel;
  var now=DialogButton("Обновиться",197,142,221,42,blue);now.DialogResult=DialogResult.OK;
  f.Controls.AddRange(new Control[]{title,note,later,now});f.CancelButton=later;
  if(previewUpdate)Snapshot(f,"update-prompt.png");
  return f.ShowDialog(this)==DialogResult.OK;
 }}
 async Task<bool> OfferAndInstall(){
 if(available==null||installing||closing||!Enabled)return false;
 if(!CanInstall()){Note("Для обновления завершите сеанс и проверьте входящие приглашения.");return false;}
 if(!OfferUpdate()||!CanInstall())return false;
 installing=true;UpdateCaption();
 try{return await Upgrade(available,availableHash);}
 finally{installing=false;UpdateCaption();}
 }
 async void UpdateClicked(){
 if(available==null)await CheckRelease(true);
 if(!installing&&!closing)await OfferAndInstall();
 }
 async void PeriodicCheck(object sender,EventArgs e){await CheckRelease(false);}
 static void DownloadSetup(string url,string file,Action<int> report){
  var req=(HttpWebRequest)WebRequest.Create(url);
  req.Timeout=20000;req.ReadWriteTimeout=20000;req.UserAgent="OrbitLAN";
  using(var response=req.GetResponse())
  using(var stream=response.GetResponseStream())
  using(var dst=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
   long total=response.ContentLength,read=0;
   var buffer=new byte[65536];int count,last=-1;
   while((count=stream.Read(buffer,0,buffer.Length))>0){
    read+=count;
    if(read>160*1024*1024)throw new InvalidDataException("Слишком большой установщик.");
    dst.Write(buffer,0,count);
    int progress=total>0?(int)(100*read/total):(int)(read/1048576);
    if(progress!=last){last=progress;report(total>0?progress:-progress-1);}
   }
   if(read==0||(total>0&&read!=total))throw new IOException("Загрузка прервалась.");
  }
 }
 async Task<bool> Upgrade(Version version,string digest){
 string temp=null;
 try{
 string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OrbitLAN","updates");Directory.CreateDirectory(folder);
 string setup=Path.Combine(folder,"Orbit-"+version+"-"+digest.Substring(0,12)+".exe");
 if(!File.Exists(setup)||!Matches(setup,digest)){
  Note("Загружаю Orbit LAN "+version+"…");
  var progress=new Progress<int>(value=>{if(!closing&&temp!=null)summary.Text="Orbit LAN "+version+"  ·  "+(value<0?(-value-1)+" МБ":value+"%");});
  for(int attempt=0;attempt<2;attempt++){
   temp=setup+"."+Guid.NewGuid().ToString("N")+".part";
   string file=temp;
   try{
    await Task.Run(()=>DownloadSetup(Releases+"download/v"+version+"/OrbitLAN-Setup.exe",file,((IProgress<int>)progress).Report));
    if(!Matches(file,digest))throw new InvalidDataException("Ошибка проверки установщика.");
    if(File.Exists(setup))File.Replace(file,setup,null);else File.Move(file,setup);
    temp=null;break;
   }catch(Exception e){
    if(closing)return false;
    if(attempt!=0||(!(e is WebException)&&!(e is IOException)))throw;
    Note("Ошибка загрузки. Повтор через 2 секунды…");
    if(File.Exists(file))File.Delete(file);
   }
   await Task.Delay(2000);if(closing)return false;
  }
 }
 if(closing)return false;
 Note("Обновление "+version+" загружено и проверено.");
 while(!Enabled&&CanInstall())await Task.Delay(300);
 if(closing)return false;
 if(!CanInstall()){Note("Установщик сохранён. Нажмите «Обновиться» после завершения сеанса.");return false;}
 using(var locked=new FileStream(setup,FileMode.Open,FileAccess.Read,FileShare.Read)){
 if(!Matches(setup,digest))throw new Exception("Ошибка проверки установщика.");
 Note("Устанавливаю Orbit LAN "+version+"…");
 var install=new ProcessStartInfo(setup,"/SILENT /NORESTART /NOCLOSEAPPLICATIONS /ORBITUPDATE=1 "+(startHidden&&!Visible?"/ORBITTRAY=1 ":"")+"/DIR=\""+Application.StartupPath+"\""){UseShellExecute=false,WorkingDirectory=folder};
 foreach(string key in AppKeys)install.EnvironmentVariables.Remove(key);
 Process.Start(install);
 }
 ExitOrbit();return true;
 }catch(Exception e){if(!closing)Note("Обновление отложено. "+e.Message);return false;}
 finally{if(temp!=null)try{File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}}
 }
 async void Startup(bool normal){
 foreach(Control c in Controls)if(c!=journal)c.MouseDown+=delegate{manual=true;};
 KeyPreview=true;KeyDown+=delegate{manual=true;};
 releaseTimer.Tick+=PeriodicCheck;releaseTimer.Start();
 if(normal&&!startHidden){
  var check=CheckRelease(false);await Task.WhenAny(check,Task.Delay(4000));
  if(!webModal&&!manual&&!closing&&Visible&&available!=null&&CanInstall()&&await OfferAndInstall())return;
 }else PeriodicCheck(this,EventArgs.Empty);
 while(installing&&!closing)await Task.Delay(150);
 if(closing)return;
 BeginAuto();
 if(!normal||!ResumeEnabled())return;
 try{
 for(int i=0;i<240&&!manual&&!closing&&!busy&&proc==null&&pending.Count==0;i++){
 if(!preparing&&Online()&&listening!=""&&Enabled){
 if(RestoreRoom()){Note(guest?"Автовход в "+current.Name:"Автоматически открываю "+current.Name);Run();}
 return;
 }
 await Task.Delay(500);
 }
 }catch(Exception e){if(!closing)Note("Автовход пропущен. "+e.Message);}
 }
}
