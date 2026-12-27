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
 var req=(HttpWebRequest)base.GetWebRequest(uri);req.Timeout=6000;req.ReadWriteTimeout=12000;req.UserAgent="OrbitLAN";return req;
 }}
 bool manual;
 async Task<bool> Upgrade(){
 try{
 string digest=null;
 var version=await Task.Run(()=>{using(var wc=new ReleaseClient())return SignedVersion(wc.DownloadString(Releases+"latest/download/update.txt"),out digest);});
 if(version==null)throw new Exception("Подпись не совпадает.");
 if(version<=new Version(Application.ProductVersion)||closing||manual)return false;
 Note("Загружаю Orbit LAN "+version+"…");
 string folder=Path.Combine(Path.GetDirectoryName(PrefPath()),"updates");Directory.CreateDirectory(folder);
 string setup=Path.Combine(folder,"Orbit-"+version+"-"+Guid.NewGuid().ToString("N")+".exe");
 await Task.Run(()=>{using(var wc=new ReleaseClient())wc.DownloadFile(Releases+"download/v"+version+"/OrbitLAN-Setup.exe",setup);});
 using(var locked=new FileStream(setup,FileMode.Open,FileAccess.Read,FileShare.Read)){
 if(!Matches(setup,digest))throw new Exception("Ошибка проверки установщика.");
 if(closing||manual||proc!=null||busy||!Enabled)return false;
 Process.Start(new ProcessStartInfo(setup,"/SILENT /NORESTART /NOCLOSEAPPLICATIONS /ORBITUPDATE=1 "+(startHidden&&!Visible?"/ORBITTRAY=1 ":"")+"/DIR=\""+Application.StartupPath+"\""){UseShellExecute=false,WorkingDirectory=folder});
 }
 ExitOrbit();return true;
 }catch(Exception e){if(!closing)Note("Обновление отложено. "+e.Message);return false;}
 }
 async void Startup(bool normal){
 foreach(Control c in Controls)c.MouseDown+=delegate{manual=true;};
 KeyPreview=true;KeyDown+=delegate{manual=true;};
 if(normal&&File.Exists(Path.Combine(Application.StartupPath,"orbit-installed.flag"))&&await Upgrade())return;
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

