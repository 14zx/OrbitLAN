using System;
using System.IO;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Windows.Forms;
using System.Drawing;
using System.Collections.Generic;
using System.Threading.Tasks;
using Event=System.Threading.EventWaitHandle;

partial class Orbit {
 class Nic {
  public string id="",title="Автоматически (маршрут Windows)";
  public override string ToString(){return title;}
 }
 static List<Nic> Interfaces(){
  var list=new List<Nic>{new Nic()};
  foreach(var n in NetworkInterface.GetAllNetworkInterfaces()){
   Guid guid;
   if(!Guid.TryParse(n.Id,out guid)||n.OperationalStatus!=OperationalStatus.Up||
     (n.NetworkInterfaceType!=NetworkInterfaceType.Ethernet&&n.NetworkInterfaceType!=NetworkInterfaceType.Wireless80211))continue;
   foreach(var a in n.GetIPProperties().UnicastAddresses){
    if(a.Address.AddressFamily!=AddressFamily.InterNetwork||IPAddress.IsLoopback(a.Address)||a.Address.ToString().StartsWith("169.254."))continue;
    if(n.Name.StartsWith("porthole",StringComparison.OrdinalIgnoreCase))continue;
    list.Add(new Nic{id=guid.ToString("B"),title=n.Name+"   ·   "+a.Address});break;
   }
  }
  return list;
 }
 string NicPath(){return Path.Combine(roomRoot,"adapter.txt");}
 string SelectedNic(){return File.Exists(NicPath())?File.ReadAllText(NicPath()).Trim():"";}
 void SaveNic(ComboBox box){
  SaveAdapter((Nic)box.SelectedItem);
 }
 void SaveAdapter(Nic net){
  Directory.CreateDirectory(roomRoot);
  if(net.id=="")File.Delete(NicPath());else File.WriteAllText(NicPath(),net.id);
 }
 ComboBox AdapterBox(Form f){
  var label=new Label{Left=22,Top=181,Width=480,Height=24,Text="Сетевой адаптер Orbit   ·   со следующего сеанса",ForeColor=Color.LightSkyBlue};
  var box=new ComboBox{Left=22,Top=211,Width=481,BackColor=field,ForeColor=Color.White,FlatStyle=FlatStyle.Flat,DropDownStyle=ComboBoxStyle.DropDownList};
  StyleList(box);var id=SelectedNic();var items=Interfaces();
  var chosen=items.Find(x=>x.id==id);
  if(chosen==null){chosen=new Nic{id=id,title="Адаптер недоступен — выберите другой"};items.Add(chosen);}
  foreach(var i in items)box.Items.Add(i);
  box.SelectedItem=chosen;
  var note=new Label{Left=22,Top=252,Width=486,Height=53,ForeColor=muted,Font=new Font("Segoe UI",9),Text="Ручной выбор ограничивает внешний трафик Porthole и требует прав администратора. Если VPN перехватывает маршрут, соединение может не установиться."};
  f.Controls.AddRange(new Control[]{label,box,note});return box;
 }
 string ServicePath{get{return Path.Combine(roomRoot,"use-lan-service");}}
 bool UseService{get{return File.Exists(ServicePath);}}
 void SaveService(bool enabled){
  Directory.CreateDirectory(roomRoot);
  if(enabled)File.WriteAllText(ServicePath,"service");else File.Delete(ServicePath);
  if(!active&&!busy&&!preparing&&(!enabled||filterNic!=SelectedNic()))ReleaseFilter();
 }
 string filterNic="";
 Process filterProcess;
 Event filterStop;
 void EndSessionFilter(){
  try{
   if(closing||filterNic==""||!UseService||filterProcess==null||filterProcess.HasExited||filterNic!=SelectedNic())ReleaseFilter();
  }catch(IOException){ReleaseFilter();}catch(UnauthorizedAccessException){ReleaseFilter();}
 }
 void ReleaseFilter(){
  filterNic="";
  if(filterStop!=null){filterStop.Set();filterStop.Dispose();filterStop=null;}
  if(filterProcess!=null){filterProcess.Dispose();filterProcess=null;}
 }
 async Task RestrictAdapter(){
  var id=SelectedNic();
  if(id==""||filterNic!=id||!UseService)ReleaseFilter();
  if(id=="")return;
  var selected=Interfaces().Find(n=>n.id==id);
  if(selected==null)throw new Exception("Выбранный адаптер недоступен. Проверьте настройки Orbit.");
  if(filterProcess!=null&&!filterProcess.HasExited&&filterNic==id){
   Note("Фильтр Orbit уже активен: "+selected.title);return;
  }
  ReleaseFilter();
  var tool=Path.Combine(Application.StartupPath,"OrbitAdapter.exe");
  if(!File.Exists(tool))throw new Exception("Нет OrbitAdapter.exe. Переустановите Orbit LAN.");
  Note("Адаптер "+selected.title+". Подтвердите временный фильтр Windows.");
  var token=Guid.NewGuid().ToString("N");var prefix=@"Local\OrbitLAN-"+token;
  using(var ready=new Event(false,System.Threading.EventResetMode.ManualReset,prefix+"-ready")){
   filterStop=new Event(false,System.Threading.EventResetMode.ManualReset,prefix+"-stop");
   var args=Process.GetCurrentProcess().Id+" "+selected.id+" "+token+" \""+meshExe+"\"";
   var p=Process.Start(new ProcessStartInfo(tool,args){UseShellExecute=true,Verb="runas",WorkingDirectory=Application.StartupPath});
   filterProcess=p;
   for(int i=0;i<100;i++){
    if(closing||p!=filterProcess)throw new OperationCanceledException();
    if(p.HasExited)throw new Exception("Фильтр Windows не запущен (0x"+p.ExitCode.ToString("X8")+"). Проверьте адаптер.");
    if(ready.WaitOne(0)){filterNic=id;Note("Фильтр Orbit активен: "+selected.title);return;}
    await Task.Delay(100);
   }
   throw new Exception("Нет ответа фильтра Windows. Запуск отменён.");
  }
 }
 static async Task<int> Measure(string ip){
  try{using(var ping=new Ping()){
   var r=await ping.SendPingAsync(ip,1100);
   if(r.Status==IPStatus.Success&&r.Address.ToString()==ip)return (int)r.RoundtripTime;
  }}catch(PingException){}catch(SocketException){}catch(InvalidOperationException){}
  return -1;
 }
 int probes,offset;
 async void Probe(Player p){
  string ip=p.ip;var session=proc;p.probing=true;probes++;
  try{
   int ms=await Measure(ip);
   Player active;
   if(closing||session!=proc||p.ip!=ip||!players.TryGetValue(p.id,out active)||active!=p)return;
   p.stats.probes.Enqueue(new Sample(ms));p.stats.Trim();
   if(ms>=0){
    p.lan=ms;p.measured=DateTime.UtcNow;p.failed=0;
    if(!p.reported){Note("Пинг LAN · "+ip+" · "+ms+" мс");p.reported=true;}
   }else if(++p.failed>=2)p.lan=-1;
   rows.Invalidate();
  }finally{probes--;p.probing=false;}
 }
 void NetworkTick(){
  if(proc==null||closing)return;
  if(filterProcess!=null&&filterProcess.HasExited){
   Note("Фильтр адаптера остановлен. Сеанс завершён.");Stop();return;
  }
  if(!live||address==""||players.Count==0)return;
  var list=new List<Player>(players.Values);
  for(int i=0;i<list.Count&&probes<8;i++){
   var p=list[offset++%list.Count];
   if(p.id==self||p.probing||!SameLan(address,p.ip)||DateTime.UtcNow<p.nextProbe)continue;
   p.nextProbe=DateTime.UtcNow.AddSeconds(4);Probe(p);
  }
 }
}
