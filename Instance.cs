using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class Orbit {
 [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);
 [DllImport("kernel32.dll")] static extern bool GetNamedPipeServerProcessId(Microsoft.Win32.SafeHandles.SafePipeHandle pipe,out int pid);
 static bool restartAfterExit;
 static string InstanceKey(){
  return "OrbitLAN-"+WindowsIdentity.GetCurrent().User.Value+"-"+Process.GetCurrentProcess().SessionId;
 }
 static bool Claim(Mutex gate){
  try{return gate.WaitOne(0);}catch(AbandonedMutexException){return true;}
 }
 static void Forward(string name,string link){
  using(var client=new NamedPipeClientStream(".",name,PipeDirection.Out,PipeOptions.None,TokenImpersonationLevel.Identification)){
   client.Connect(4000);
   int pid;
   if(GetNamedPipeServerProcessId(client.SafePipeHandle,out pid))AllowSetForegroundWindow(pid);
   var bytes=Encoding.UTF8.GetBytes(link);
   client.WriteByte((byte)bytes.Length);
   if(bytes.Length>0)client.Write(bytes,0,bytes.Length);
  }
 }
 void ActivateExisting(string link){
  if(closing)return;
  RestoreWindow();
  if(!Enabled&&Form.ActiveForm!=null)Form.ActiveForm.Activate();
  if(link.Length==0)return;
  if(!Regex.IsMatch(link,@"\Aorbitlan://lan/[a-zA-Z0-9]{3,24}/[a-fA-F0-9]{32}/?\z",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant)){
   Note("Некорректная ссылка Orbit LAN.");return;
  }
  manual=true;updateDeferred=true;
  if(busy||proc!=null||preparing||!Enabled){QueueInvite(link);return;}
  LoadSteamInvite(link);
  Note("Приглашение получено. Подтвердите подключение.");
 }
 void ListenForLaunch(string name){
  var handle=Handle;
  var acl=new PipeSecurity();
  acl.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User,PipeAccessRights.FullControl,AccessControlType.Allow));
  Task.Run(delegate{
   while(!closing){
    try{
     using(var server=new NamedPipeServerStream(name,PipeDirection.In,1,PipeTransmissionMode.Byte,PipeOptions.None,256,256,acl)){
      server.WaitForConnection();
      using(var reader=new BinaryReader(server)){
       int n=reader.ReadByte();
       var bytes=reader.ReadBytes(n);
       if(bytes.Length==n)BeginInvoke((Action)(()=>ActivateExisting(Encoding.UTF8.GetString(bytes))));
      }
     }
    }catch(IOException){Thread.Sleep(30);}catch(InvalidOperationException){return;}
   }
  });
 }
 static bool InstanceTest(){
  var name=InstanceKey();
  using(var gate=new Mutex(false,@"Local\"+name)){
   if(!Claim(gate))return false;
   try{
    using(var a=new Orbit()){
     a.SetupTray();a.ListenForLaunch(name);
     a.Show();a.Lock(true);a.live=true;a.busy=true;
     var original=a.Handle;
     foreach(string arg in new[]{"","--tray","orbitlan://lan/ABC123/0123456789abcdef0123456789abcdef"}){
      a.HideToTray();
      using(var child=Process.Start(new ProcessStartInfo(Application.ExecutablePath,arg){UseShellExecute=false})){
       var clock=Stopwatch.StartNew();
       do{Application.DoEvents();Thread.Sleep(10);}
       while(clock.ElapsedMilliseconds<5500&&(!child.HasExited||(arg!="--tray"&&!a.Visible)));
       if(!child.HasExited||child.ExitCode!=0||a.Visible==(arg=="--tray")||a.Handle!=original||!a.live)return false;
      }
     }
     bool ok=a.pending.Count==1&&!a.tray.Visible;
     a.ExitOrbit();return ok;
    }
   }finally{gate.ReleaseMutex();}
  }
 }
 static void Launch(string[] args){
  bool background=args.Length==1&&args[0]=="--tray";
  var name=InstanceKey();
  using(var gate=new Mutex(false,@"Local\"+name)){
   if(!Claim(gate)){
    if(background)return;
    try{Forward(name,args.Length==1&&args[0].Length<160?args[0]:"");return;}
    catch(IOException){}catch(TimeoutException){}
    if(!Claim(gate)){MessageBox.Show("Orbit LAN уже запущен. Откройте его через значок в трее.","Orbit LAN");return;}
   }
   try{
    using(var window=new Orbit()){
     window.ListenForLaunch(name);
     RunMain(window,args);
    }
   }finally{gate.ReleaseMutex();}
  }
  if(restartAfterExit){
   var next=new ProcessStartInfo(Application.ExecutablePath,"--restarted "+Process.GetCurrentProcess().Id){UseShellExecute=false};
   SetSteamId(LoadId(PrefPath()),next);
   Process.Start(next);
  }
 }
}
