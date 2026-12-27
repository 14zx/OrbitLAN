using System;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
using System.Security.Cryptography;

partial class Orbit {
 string meshExe {get{return Path.Combine(dir,"OrbitMesh.exe");}}
 void PrepareMesh(){
  var src=Path.Combine(System.Windows.Forms.Application.StartupPath,"OrbitMesh.exe");
  string hash;
  using(var sha=SHA256.Create())using(var f=File.OpenRead(src))hash=BitConverter.ToString(sha.ComputeHash(f)).Replace("-","");
  if(File.Exists(meshExe)&&Matches(meshExe,hash))return;
  var tmp=meshExe+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   File.Copy(src,tmp);
   if(!Matches(tmp,hash))throw new IOException("Не удалось проверить Orbit Mesh.");
   if(File.Exists(meshExe))File.Replace(tmp,meshExe,null);else File.Move(tmp,meshExe);
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 static readonly string[] AppKeys={"PORTHOLE_APP_ID","SteamAppId","SteamGameId"};
 static void SetSpacewar(ProcessStartInfo child){
  foreach(string key in AppKeys){
   if(child==null)Environment.SetEnvironmentVariable(key,appId.ToString());
   else child.EnvironmentVariables[key]=appId.ToString();
  }
 }
 string meshHost="";
 HashSet<string> linkedMembers=new HashSet<string>();
 DateTime meshUpdate;
 void ReceiveMesh(Dictionary<string,object> d){
  if(!guest)return;
  var connected=new HashSet<string>();
  foreach(var x in (System.Collections.IEnumerable)d["links"])connected.Add(Convert.ToString(x));
  meshHost=Convert.ToString(d["host"]);linkedMembers=connected;meshUpdate=DateTime.UtcNow;
  rows.Invalidate();
 }
 string PlayerRoute(Player p){
  if(p.id==self)return null;
  bool known=guest&&meshHost!=""&&p.id!=meshHost&&(DateTime.UtcNow-meshUpdate).TotalSeconds<8;
  if(known&&!linkedMembers.Contains(p.id))return "Через хоста";
  if(p.via!=null&&(DateTime.UtcNow-p.seen).TotalSeconds<15)return p.via;
  return known?"Канал игрока":null;
 }
 static bool MeshTest(Orbit a){
  a.Mode(true);a.self="1";var p=a.FindPlayer("3");
  a.Receive("{'event':'orbit_mesh','host':'2','links':[]}");
  if(a.PlayerRoute(p)!="Через хоста")return false;
  a.Receive("{'event':'orbit_mesh','host':'2','links':['3']}");
  a.Receive("{'event':'link','steam_id':'3','ping_ms':9,'relayed':false}");
  if(a.PlayerRoute(p)!="Прямой P2P")return false;
  a.Receive("{'event':'link','steam_id':'3','ping_ms':55,'relayed':true,'relay':'sto'}");
  if(a.PlayerRoute(p)!="Relay sto")return false;
  a.Receive("{'event':'orbit_mesh','host':'2','links':[]}");
  var child=new ProcessStartInfo{UseShellExecute=false};
  foreach(var k in AppKeys)child.EnvironmentVariables[k]="12345";SetSpacewar(child);
  foreach(var k in AppKeys)if(child.EnvironmentVariables[k]!="480")return false;
  return a.PlayerRoute(p)=="Через хоста";
 }
}
