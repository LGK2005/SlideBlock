using System;
using System.Diagnostics;
using GlideLab;
class Program
{
 static int checks;
 static void Check(bool yes,string name){if(!yes)throw new Exception(name);checks++;}
 static void Valid(SlideMotor m){
  var a=m.Active;if(a==null)return;
  Check(a.X>=0 && a.X+a.Width<=9 && a.Y>=0 && a.Y+a.Height<=8,"bounds");
  Check(m.CanAnchor(m.SnapX,m.SnapY),"no legal snap");
  foreach(var b in m.Pieces)if(a!=b)
   for(int i=0;i<a.DX.Length;i++)for(int j=0;j<b.DX.Length;j++)
     if(Math.Abs(a.X+a.DX[i]-b.X-b.DX[j])<.9999999 && Math.Abs(a.Y+a.DY[i]-b.Y-b.DY[j])<.9999999) throw new Exception("overlap");
 }
 static SlideMotor Opening(bool vertical, bool reverse, double cross, bool assist=true) {
  int start=reverse?6:0;
  var m=new SlideMotor(vertical?
     new[]{new Piece((int)cross,start,0,"X"),new Piece(0,3,-1,"XXX"),new Piece(4,3,-1,"XXXXX")}:
     new[]{new Piece(start,(int)cross,0,"X"),new Piece(3,0,-1,"X","X","X"),new Piece(3,4,-1,"X","X","X","X")});
  m.Assist=assist;
  m.Grab(0,m.Pieces[0].X+.37,m.Pieces[0].Y+.73);return m;
 }
 static void Drag(SlideMotor m,bool vertical,double along,double across,double dt){
  m.Aim((vertical?across:along)+.37,(vertical?along:across)+.73);m.Tick(dt);Valid(m);
 }
 static void FastGaps(){
  int pass=0,total=0;var modes=new int[4];
  foreach(int fps in new[]{24,30,60,90,120,144})
  foreach(bool vert in new[]{false,true})
  foreach(bool reverse in new[]{false,true})
  foreach(double side in new[]{-1.0,1.0})
  foreach(int mode in new[]{0,1,2,3}){
   double dt=1d/fps, start=reverse?6:0, end=6-start;
   double c=(mode==0||mode==3)?3:3+side*2;
   var m=Opening(vert,reverse,c);
   if(mode==1) for(int i=0;i<fps/3;i++)Drag(m,vert,end,c,dt);
   int frames=Math.Max(2,(int)Math.Ceiling(.085*fps));
   for(int i=1;i<=frames;i++){
    double k=(double)i/frames;
    double v=mode==1?3-side*2:mode==2?3+side*.26:3+side*.32;
    Drag(m,vert,mode==1?end:start+(end-start)*k,c+(v-c)*k,dt);
   }
   if(mode!=3) for(int i=0;i<fps/2;i++)m.Tick(dt);
   m.Drop();for(int j=0;j<24;j++){m.Tick(.0125);Valid(m);}
   double at=vert?m.Pieces[0].Y:m.Pieces[0].X;
   total++;if(reverse?at<=2:at>=4){pass++;modes[mode]++;}
  }
  Console.WriteLine($"Fast swipes crossing a one-cell gap: {pass}/{total}, by case {string.Join(",",modes)}");
  Check(pass==total,"missed fast drag");
 }
 static void BoardTwo(){
  foreach(int fps in new[]{24,30,60,90,120,144}){
   double dt=1d/fps;
   var m=new SlideMotor(Decks.Create(1));
   m.Grab(2,1.5,6.5);
   for(int j=0;j<fps/2;j++){m.Aim(4.5,3.8);m.Tick(dt);Valid(m);}
   Check(m.Active.X==4,"first narrow slot");
   for(int j=0;j<fps/2;j++){m.Aim(7.5,6.8);m.Tick(dt);Valid(m);}
   Check(m.Active.X>6.9,"second narrow slot");
   m.Cancel();m.Grab(0,1.5,2.5);
   for(int j=0;j<fps;j++){m.Aim(8.5,3.5);m.Tick(dt);Valid(m);}
   Check(m.Active.X<=2,"tall shape cannot squeeze through");
   foreach(bool on in new[]{false,true}){
    var c=Opening(false,false,1,on);
    for(int j=0;j<fps;j++)Drag(c,false,7,on?2.45:3.22,dt);
    Check(c.Active.X==2,on?"no pull from outside tolerance":"assist disabled");
   }
   var blocked=new SlideMotor(new[]{new Piece(1,3,0,"X"),new Piece(3,0,-1,"X","X","X"),
      new Piece(3,4,-1,"X","X","X","X"),new Piece(4,3,1,"X")});
   blocked.Grab(0,1,3);
   for(int j=0;j<fps;j++){blocked.Aim(7,3.2);blocked.Tick(dt);Valid(blocked);}
   blocked.Drop();blocked.Tick(.3);Check(blocked.Pieces[0].X==3,"exit occupied");
  }
 }
 static void Main(){
  Campaign.CheckAll();
  BoardTwo();
  FastGaps();
  foreach(int fps in new[]{24,30,60,90,120,144}){
   var m=new SlideMotor(new[]{new Piece(1,4,0,"X.","X.","XX"),new Piece(4,3,-1,"X","X","X")});
   Check(!m.Grab(1,4,3),"static");
   m.Grab(0,1.33,5.8);m.Aim(1.33,5.8);m.Tick(.05);
   Check(m.Active.X==1 && m.Active.Y==4,"offset");
   m.Aim(500.33,5.8);
   for(int i=0;i<fps;i++){m.Tick(1d/fps);Valid(m);}
   Check(m.Active.X==3,"L concavity");
   m.Aim(6.33,1.8);m.Tick(.08);Check(m.Active.Y==4,"hook remains locked");
   m.Aim(2.33,4.8);
   for(int i=0;i<fps;i++)m.Tick(1d/fps);
   m.Aim(6.33,1.8);
   for(int i=0;i<fps;i++){m.Tick(1d/fps);Valid(m);}
   Check(Math.Abs(m.Active.X-6)<.01 && m.Active.Y<.01,"slide");
   m.Drop();m.Tick(1);Check(m.Pieces[0].X==6 && m.Pieces[0].Y==0,"snap");
   var c=new SlideMotor(new[]{new Piece(0,3,0,"X"),new Piece(3,0,-1,"X","X","X"),new Piece(3,4,-1,"X","X","X","X")});
   c.Grab(0,0,3);c.Aim(8,3.06);for(int i=0;i<fps;i++){c.Tick(1d/fps);Valid(c);}
   Check(c.Active.X>7.9,"guide");
  }
  var rng=new Random(9203);
  for(int k=0;k<3;k++){
   var m=new SlideMotor(Decks.Create(k));
   for(int j=0;j<600;j++){
    int id=rng.Next(4);var a=m.Pieces[id];
    m.Grab(id,a.X,a.Y);
    m.Speed=rng.Next(12,55);m.ResponseMs=rng.Next(22,110);m.Assist=j%2==0;
    for(int i=0;i<24;i++){
     if(i%6==0)m.Aim(rng.NextDouble()*24-8,rng.NextDouble()*22-7);
     m.Tick(1d/rng.Next(8,170));Valid(m);
    }
    if(j%9==0)m.Cancel();else{m.Drop();m.Tick(.02);Valid(m);m.Tick(.2);}
    Check(a.X==Math.Round(a.X)&&a.Y==Math.Round(a.Y),"fractional drop");
   }
  }
  var run=new SlideMotor(Decks.Create(0));run.Grab(0,1,4);
  for(int i=0;i<10000;i++)run.Tick(.016);
  var sw=new Stopwatch();long gc=GC.GetAllocatedBytesForCurrentThread();sw.Start();
  for(int i=0;i<200000;i++){run.Aim((i/50)%2*7,(i/40)%2*6);run.Tick(1d/60);}
  sw.Stop();long mem=GC.GetAllocatedBytesForCurrentThread()-gc;
  Console.WriteLine($"PASS checks={checks} mean={sw.Elapsed.TotalMilliseconds*1000/200000:0.000} us/tick. GC={mem} bytes over 200k ticks.");
 }
}

