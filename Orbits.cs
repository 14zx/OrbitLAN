using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Linq;

partial class Orbit {
 static GraphicsPath Rounded(RectangleF r,float k){
  var p=new GraphicsPath();float d=2*k;
  p.AddArc(r.Left,r.Top,d,d,180,90);p.AddArc(r.Right-d,r.Top,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.Left,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;
 }
 void Boxed(Graphics g,RectangleF r,Color fill,Color edge,float radius){
  using(var path=Rounded(r,radius))using(var b=new SolidBrush(fill))using(var pen=new Pen(edge)){g.FillPath(b,path);g.DrawPath(pen,path);}
 }
 void WindowPaint(object sender,PaintEventArgs e){
  var g=e.Graphics;g.ScaleTransform(zoom,zoom);g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var b=new SolidBrush(rail)){g.FillRectangle(b,0,0,235,674);g.FillRectangle(b,0,674,1200,46);}
  using(var pen=new Pen(field)){g.DrawLine(pen,235,0,235,674);g.DrawLine(pen,0,674,1200,674);g.DrawLine(pen,16,608,219,608);}
  var save=g.Save();g.TranslateTransform(41,40);g.RotateTransform(-29);
  using(var b=new SolidBrush(mint))g.FillEllipse(b,-14,-14,28,28);
  using(var pen=new Pen(rail,5))g.DrawEllipse(pen,-20,-6,40,12);
  using(var pen=new Pen(mint,2))g.DrawEllipse(pen,-20,-6,40,12);g.Restore(save);
  if(!InSession){
   Boxed(g,new RectangleF(258,161,918,490),panel,field,16);
   Planet(g,715,263,48,viewed==null?0:Math.Max(0,rooms.IndexOf(viewed)),true);
   return;
  }
  using(var pen=new Pen(field))g.DrawLine(pen,258,143,1176,143);
  using(var pen=new Pen(mint,2))g.DrawLine(pen,mapOpen?398:258,143,mapOpen?602:379,143);
  Boxed(g,new RectangleF(841,163,335,261),panel,field,16);
  Boxed(g,new RectangleF(841,439,335,214),panel,field,16);
  if(mapOpen)return;
  Boxed(g,new RectangleF(258,163,568,84),panel,field,16);
  Boxed(g,new RectangleF(258,263,568,390),panel,field,16);
  Boxed(g,new RectangleF(278,585,527,48),field,field,12);
  using(var b=new SolidBrush(Color.FromArgb(150,205,98)))g.FillPolygon(b,new[]{new Point(278,192),new Point(300,180),new Point(322,192),new Point(300,205)});
  using(var b=new SolidBrush(Color.FromArgb(149,93,53)))g.FillPolygon(b,new[]{new Point(278,192),new Point(300,205),new Point(300,229),new Point(278,216)});
  using(var b=new SolidBrush(Color.FromArgb(92,60,44)))g.FillPolygon(b,new[]{new Point(300,205),new Point(322,192),new Point(322,216),new Point(300,229)});
  using(var pen=new Pen(Color.FromArgb(86,150,60),7))g.DrawLines(pen,new[]{new Point(279,196),new Point(300,209),new Point(321,196)});
 }
 static Color[] hues={Color.FromArgb(79,222,189),Color.FromArgb(178,149,247),Color.FromArgb(255,176,112),Color.FromArgb(99,184,245)};
 void Planet(Graphics g,float x,float y,float radius,int i,bool ring){
  var state=g.Save();g.TranslateTransform(x,y);g.RotateTransform(-20);g.ScaleTransform(radius/75,radius/75);
  var c=hues[i%4];var disk=new RectangleF(-75,-75,150,150);
  if(ring)using(var pen=new Pen(Color.FromArgb(150,c),6))g.DrawEllipse(pen,-122,-22,244,44);
  using(var path=new GraphicsPath()){
   path.AddEllipse(disk);
   using(var fill=new SolidBrush(c))g.FillPath(fill,path);
   var clipped=g.Save();g.SetClip(path,CombineMode.Intersect);
   if(ring||radius<19){
    for(int k=0;k<15;k++)using(var p=new Pen(k%2==0?Color.FromArgb(70,Color.White):Color.FromArgb(88,Color.FromArgb(5,32,55)),5+k%5)){
     int h=-90+12*k;g.DrawBezier(p,-90,h,-25,h+12,42,h+12,95,h-6);
    }
   }else using(var b=new SolidBrush(Color.FromArgb(60,Color.Black))){g.FillEllipse(b,-44,-16,26,26);g.FillEllipse(b,15,-42,15,15);g.FillEllipse(b,8,18,33,33);}
   g.Restore(clipped);
   using(var shade=new PathGradientBrush(path)){
    shade.CenterPoint=new PointF(-19,-36);shade.CenterColor=Color.FromArgb(123,Color.White);shade.SurroundColors=new[]{Color.FromArgb(205,5,21,34)};
    shade.InterpolationColors=new ColorBlend{Positions=new float[]{0,.44f,.83f,1},Colors=new[]{Color.FromArgb(140,4,22,32),Color.FromArgb(65,7,28,43),Color.Transparent,Color.FromArgb(125,Color.White)}};
    g.FillPath(shade,path);
   }
  }
  if(ring){
   using(var pen=new Pen(ControlPaint.Light(c),6))g.DrawArc(pen,-122,-22,244,44,0,180);
   using(var pen=new Pen(Color.FromArgb(170,c),1))g.DrawArc(pen,-130,-29,260,58,0,180);
  }
  g.Restore(state);
 }
 void Line(Graphics g,string value,int x,int y,int w,int h,Color color,int size=10,bool right=false){
  using(var font=new Font(size>9?"Segoe UI Semibold":"Segoe UI",size*zoom))
   TextRenderer.DrawText(g,value,font,new Rectangle(U(x),y,U(w),U(h)),color,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|(right?TextFormatFlags.Right:0));
 }
 void DrawRoom(object sender,DrawItemEventArgs e){
  if(e.Index<0||e.Index>=picker.Items.Count)return;var r=(Room)picker.Items[e.Index];int y=e.Bounds.Y;
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;bool selected=viewed==r;
  using(var b=new SolidBrush(rail))g.FillRectangle(b,e.Bounds);
  if(selected)Boxed(g,new Rectangle(1,y+1,e.Bounds.Width-3,U(55)),Color.FromArgb(26,54,49),rail,U(11));
  var save=g.Save();g.TranslateTransform(0,y);g.ScaleTransform(zoom,zoom);Planet(g,24,29,16,e.Index,false);g.Restore(save);
  int w=(int)(e.Bounds.Width/zoom);
  Line(g,r.Name,49,y+U(6),w-69,24,selected?mint:Color.White);
  Line(g,StateOf(r),49,y+U(29),w-62,21,muted,9);
  using(var b=new SolidBrush(active&&r==current&&live||onlineRooms.ContainsKey(r.Id)?mint:Color.SlateGray))g.FillEllipse(b,U(w-15),y+U(25),U(8),U(8));
 }
 static string Latency(Player p){
  bool lan=p.lan>=0&&(DateTime.UtcNow-p.measured).TotalSeconds<12;
  return lan?p.lan+" мс":Fresh(p)?p.ping+" мс":"—";
 }
 void DrawPlayer(object sender,DrawItemEventArgs e){
  if(e.Index<0||e.Index>=rows.Items.Count)return;
  var p=(Player)rows.Items[e.Index];var g=e.Graphics;int y=e.Bounds.Y,w=(int)(e.Bounds.Width/zoom);
  using(var b=new SolidBrush(panel))g.FillRectangle(b,e.Bounds);
  if(FocusPeer()==p)Boxed(g,new Rectangle(1,y+1,e.Bounds.Width-3,U(56)),field,field,U(10));
  string name=NameOf(p.id);PaintAvatar(g,p,name==""?"?":name,y+U(6));
  if(p.offline){
   Line(g,NameOf(p.id),47,y+U(7),w-134,23,muted);
   Line(g,"Вышел в "+p.left.ToString("HH:mm"),47,y+U(30),150,20,muted,9);
   Line(g,"Не в сети",w-97,y+U(14),89,30,muted,10,true);return;
  }
  Line(g,(IsOwner(p)?"♛ ":"")+name,47,y+U(7),w-120,23,Color.White);
  Line(g,p.ip??"Ожидание IP",47,y+U(30),128,20,muted,9);
  Line(g,p.id==self?"Вы":Latency(p),w-84,y+U(7),76,23,mint,10,true);
  Line(g,p.id==self?(guest?"Игрок":"Хост"):PlayerRoute(p)??"—",w-123,y+U(30),115,20,muted,9,true);
 }
 Dictionary<Rectangle,Player> nodes=new Dictionary<Rectangle,Player>();
 void PickPlanet(object sender,MouseEventArgs e){
  foreach(var entry in nodes)if(entry.Key.Contains(e.Location)){
   var p=entry.Value;if(!rows.Items.Contains(p))return;
   if(rows.SelectedItem==p)Card();else rows.SelectedItem=p;return;
  }
 }
 void PaintSpace(object sender,PaintEventArgs e){
  nodes.Clear();var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  var original=g.Save();g.ScaleTransform(zoom,zoom);
  using(var path=new GraphicsPath()){
   path.AddEllipse(-145,-92,855,667);
   using(var b=new PathGradientBrush(path)){b.CenterColor=Color.FromArgb(24,78,78);b.SurroundColors=new[]{Color.FromArgb(9,18,28)};g.FillRectangle(b,0,0,568,490);}
  }
  var random=new Random(478);for(int i=0;i<196;i++){float d=1+i%3*.65f;using(var b=new SolidBrush(Color.FromArgb(50+i%122,170,230,245)))g.FillEllipse(b,random.Next(568),random.Next(490),d,d);}
  var tilt=g.Save();g.TranslateTransform(282,220);g.RotateTransform(-22);
  using(var pen=new Pen(Color.FromArgb(54,150,210,220)))foreach(int radius in new[]{174,232,296})g.DrawEllipse(pen,-radius,-radius*.58f,radius*2,radius*1.16f);
  g.Restore(tilt);
  var host=players.Values.FirstOrDefault(IsOwner);var selected=FocusPeer();
  var satellites=players.Values.Where(x=>x!=host).OrderByDescending(x=>x.id==self).ThenBy(x=>x.id).ToList();
  int total=satellites.Count;
  if(total>6){
   satellites=satellites.Take(6).ToList();
   if(selected!=null&&!selected.offline&&selected!=host&&!satellites.Contains(selected))satellites[5]=selected;
  }
  var points=new Dictionary<Player,Point>();
  if(host!=null)points.Add(host,new Point(282,220));
  var slots=new[]{new Point(115,111),new Point(451,312),new Point(445,92),new Point(116,330),new Point(280,54),new Point(281,377)};
  for(int j=0;j<satellites.Count;j++)points[satellites[j]]=slots[j];
  var me=points.Keys.FirstOrDefault(x=>x.id==self);
  if(me!=null)foreach(var p in points.Keys)if(p!=me){
   string via=PlayerRoute(p)??"";bool direct=via=="Прямой P2P",relay=via.StartsWith("Relay");
   using(var pen=new Pen(direct?mint:relay?hues[1]:muted,1.8f)){
    pen.DashStyle=direct?DashStyle.Solid:relay?DashStyle.Dash:DashStyle.Dot;
    if(via=="Через хоста"&&host!=null)g.DrawLine(pen,points[host],points[p]);else g.DrawLine(pen,points[me],points[p]);
   }
  }
  Planet(g,282,220,75,0,true);
  int seq=0;foreach(var pair in points){
   var pt=pair.Value;var p=pair.Key;bool owner=p==host;
   if(!owner)Planet(g,pt.X,pt.Y,21,2-seq++%2,false);
   int top=pt.Y+(owner?84:28);
   Boxed(g,new Rectangle(pt.X-78,top,156,33),rail,p==selected?mint:Color.DarkSlateGray,16);
   nodes[new Rectangle(U(pt.X-78),U(pt.Y-(owner?74:23)),U(156),U(owner?192:84))]=p;
  }
  g.Restore(original);
  foreach(var pair in points){
   var p=pair.Key;var pt=pair.Value;
   int top=U(pt.Y+(p==host?84:28));
   var state=g.Save();g.TranslateTransform(U(pt.X-75),top);g.ScaleTransform(.7f,.7f);
   PaintAvatar(g,p,NameOf(p.id)==""?"?":NameOf(p.id),0);g.Restore(state);
   Line(g,Short(NameOf(p.id),10)+"   "+(p==host?"♛":p.id==self?"Вы":Latency(p)),pt.X-43,top,118,33,p==selected?mint:Color.White,9);
  }
  Line(g,"ОРБИТА КОМНАТЫ",18,U(12),224,24,muted,9);
  if(total>6)Line(g,"Ещё "+(total-6)+" в списке",366,U(12),180,24,muted,9,true);
  if(host==null)Line(g,"Ожидание хоста",218,U(303),170,24,muted);
  Line(g,"━━  Прямой P2P",19,U(448),142,28,mint,9);
  Line(g,"┄┄  Steam Relay",172,U(448),148,28,hues[1],9);
  Line(g,"···  Через хоста / нет данных",321,U(448),240,28,muted,9);
 }
}
