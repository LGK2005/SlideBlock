using System;

namespace GlideLab
{
    // Coordinates are in cells. (0,0) is the top-left corner. No scene or physics dependencies.
    public sealed class Piece
    {
        public readonly int[] DX, DY;
        public readonly int Width, Height, Style;
        // Style corresponds to the grid letter. Disconnected pieces may share it.
        public const int PaletteSize=6;
        public int ColorId=>Style%PaletteSize;
        public readonly bool Fixed;
        public double X { get; internal set; }
        public double Y { get; internal set; }
        public Piece(int x, int y, int style, params string[] rows)
        {
            X=x; Y=y; Style=style; Fixed=style<0;
            Height=rows.Length; Width=rows[0].Length;
            int n=0;
            foreach(string row in rows)
            {
                if(row.Length!=Width) throw new ArgumentException("Unequal row sizes");
                foreach(char c in row) if(c=='X') n++;
            }
            if(n==0) throw new ArgumentException("Empty shape");
            DX=new int[n]; DY=new int[n];
            for(int j=0,k=0;j<Height;j++)
                for(int i=0;i<Width;i++) if(rows[j][i]=='X'){DX[k]=i; DY[k++]=j;}
        }
    }

    public sealed class SlideMotor
    {
        public const int Columns=9, Rows=8;
        public readonly Piece[] Pieces;
        public int Selected { get; private set; }=-1;
        public bool Settling { get; private set; }
        public bool Held => Selected>=0 && !Settling;
        public bool HitX { get; private set; }
        public bool HitY { get; private set; }
        public double TargetX { get; private set; }
        public double TargetY { get; private set; }
        public double ResponseMs=54, Speed=29, SnapMs=85;
        public bool Assist=true;
        public int Drops { get; private set; }
        public Piece Active => Selected<0 ? null : Pieces[Selected];
        public int SnapX => Active==null ? 0 : Settling ? endX : Pulling ? gateX : Predict(Active.X,Active.Y,TargetX,TargetY,true);
        public int SnapY => Active==null ? 0 : Settling ? endY : Pulling ? gateY : Predict(Active.Y,Active.X,TargetY,TargetX,false);
        int exitX,exitY,slack;
        int Offset(double target,int start)=>Math.Max(0,Math.Min(slack,(int)Math.Floor(target+.5)-start));
        int gateX=>exitX+(alongX?0:Offset(TargetX,exitX));
        int gateY=>exitY+(alongX?Offset(TargetY,exitY):0);
        bool hasExit,alongX,positive;
        public void SetExit(int x,int y,char side,int extra=0){
            exitX=x;exitY=y;slack=extra;alongX=side=='R'||side=='L';
            positive=side=='R'||side=='D';
            hasExit=Held;
        }
        // Only pull through the final clear cell. Keep the raw target so the
        // player can drag back out. At exactly one cell a stationary grab is safe.
        public bool Pulling {
            get {
                if(!Held||!hasExit||!Can(gateX,gateY))return false;
                double dx=Math.Abs(Active.X-gateX),dy=Math.Abs(Active.Y-gateY);
                double depth=alongX?dx:dy, lateral=alongX?dy:dx;
                if(depth>1 || lateral>.35 || (depth==1 && lateral>0))return false;
                double aimDepth=alongX?TargetX-gateX:TargetY-gateY;
                if(positive)aimDepth=-aimDepth;
                return aimDepth<.9999 && Math.Abs(alongX?TargetY-gateY:TargetX-gateX)<=.35;
            }
        }
        readonly bool[] free,occupied;
        readonly int cols,rows;
        double offsetX,offsetY,originX,originY,fromX,fromY,elapsed,snapSeconds;
        bool finishingGap;
        int endX,endY;
        public SlideMotor(Piece[] pieces,int width=Columns,int height=Rows)
        {
            cols=width; rows=height;
            free=new bool[width*height]; occupied=new bool[width*height];
            Pieces=pieces; Build(-1);
        }
        // Only one piece may move. Cache all possible integer anchors once per grab.
        void Build(int selected)
        {
            Array.Clear(occupied,0,occupied.Length);
            for(int j=0;j<Pieces.Length;j++) if(j!=selected)
            {
                Piece p=Pieces[j];
                for(int i=0;i<p.DX.Length;i++)
                {
                    int x=(int)p.X+p.DX[i], y=(int)p.Y+p.DY[i];
                    if(x<0||x>=cols||y<0||y>=rows||occupied[x+y*cols])
                        throw new ArgumentException("Invalid board at "+x+","+y);
                    occupied[x+y*cols]=true;
                }
            }
            if(selected<0) return;
            Piece a=Pieces[selected];
            for(int y=0;y<rows;y++) for(int x=0;x<cols;x++)
            {
                bool ok=x+a.Width<=cols && y+a.Height<=rows;
                for(int i=0;ok && i<a.DX.Length;i++)
                    ok=!occupied[x+a.DX[i]+cols*(y+a.DY[i])];
                free[y*cols+x]=ok;
            }
        }
        bool Can(int x,int y) => x>=0 && y>=0 && x<cols && y<rows && free[y*cols+x];
        public bool CanAnchor(int x,int y) => Active!=null && Can(x,y);
        public bool Grab(int index,double x,double y)
        {
            if(index<0 || index>=Pieces.Length || Pieces[index].Fixed || Held) return false;
            if(Settling) Finish();
            Selected=index;hasExit=false; Build(index);
            TargetX=originX=Active.X; TargetY=originY=Active.Y;
            offsetX=x-originX; offsetY=y-originY;
            HitX=HitY=false;
            return true;
        }
        public void Aim(double x,double y)
        {
            if(!Held) return;
            TargetX=x-offsetX; TargetY=y-offsetY;
        }
        // Any fractional placement covers the union of the surrounding integer footprints.
        // Test a swept axis at every integer boundary. At contact, preserve tangent motion.
        bool Open(int along,int low,int high,bool horizontal) =>
            horizontal ? Can(along,low) && Can(along,high) : Can(low,along) && Can(high,along);
        double Sweep(double start,double target,double cross,bool horizontal)
        {
            int lo=(int)Math.Floor(cross), hi=(int)Math.Ceiling(cross);
            if(target>start)
            {
                for(int k=(int)Math.Floor(start)+1;k-1<target;k++)
                    if(!Open(k,lo,hi,horizontal)) return k-1;
            }
            else if(target<start)
            {
                for(int k=(int)Math.Ceiling(start)-1;k+1>target;k--)
                    if(!Open(k,lo,hi,horizontal)) return k+1;
            }
            return target;
        }
        // Test the complete footprint, including arms of L/T pieces. Only a single
        // legal row/column between two blocked anchors counts as a narrow lane.
        const double LaneTolerance=.40;
        bool Narrow(int forward,int lane,bool alongX) =>
            Open(forward,lane,lane,alongX) &&
            !Open(forward,lane-1,lane-1,alongX) &&
            !Open(forward,lane+1,lane+1,alongX);
        double Guide(double before,double pos,double pointer,double wall,double advance,bool alongX,double step)
        {
            if(!Assist || wall==advance)return pos;
            int lane=(int)Math.Round(pos);
            if(pos==lane || Math.Abs(pos-lane)>LaneTolerance)return pos;
            int forward=(int)wall+Math.Sign(advance-wall);
            bool crossed=(before-lane)*(pos-lane)<=0;
            if(Narrow(forward,lane,alongX)){
                // A fast diagonal can pass the centre line between two simulated positions.
                if(!crossed && Math.Abs(pointer-lane)>LaneTolerance)return pos;
            }
            else if(Math.Abs(lane-pos)>.085 || Math.Abs(pointer-lane)>.12)return pos;
            if(Sweep(pos,lane,wall,!alongX)!=lane || Sweep(wall,advance,lane,alongX)==wall)return pos;
            // Centre at a bounded rate, except when returning to a line just crossed.
            double distance=lane-pos;
            return crossed || Math.Abs(distance)<=step ? lane : pos+Math.Sign(distance)*step;
        }
        void Step(double dt)
        {
            Piece p=Active;
            bool pull=Pulling;
            double goalX=pull?gateX:TargetX,goalY=pull?gateY:TargetY;
            double x=p.X,y=p.Y,dx=goalX-x,dy=goalY-y;
            double length=Math.Sqrt(dx*dx+dy*dy);
            if(length<1e-7) return;
            double factor=Math.Min(1-Math.Exp(-dt*1000/Math.Max(1,ResponseMs)),Speed*dt/length);
            double tx=Math.Abs(dx)<.0001 ? goalX : x+factor*dx;
            double ty=Math.Abs(dy)<.0001 ? goalY : y+factor*dy;
            // Lead with the larger component, then immediately retry after clearing a corner.
            bool firstX=Math.Abs(dx)>=Math.Abs(dy);
            if(firstX)x=Sweep(x,tx,y,true);
            y=Sweep(y,ty,x,false);
            x=Sweep(x,tx,y,true);
            if(!firstX)y=Sweep(y,ty,x,false);
            if(x!=tx && y==ty) { y=Guide(p.Y,y,TargetY,x,tx,true,Speed*dt); x=Sweep(x,tx,y,true); }
            else if(y!=ty && x==tx) { x=Guide(p.X,x,TargetX,y,ty,false,Speed*dt); y=Sweep(y,ty,x,false); }
            p.X=x; p.Y=y;
            HitX=Math.Abs(tx-x)>1e-7 && Sweep(x,tx,y,true)==x;
            HitY=Math.Abs(ty-y)>1e-7 && Sweep(y,ty,x,false)==y;
        }
        public void Tick(double seconds)
        {
            if(Selected<0 || seconds<=0) return;
            if(Settling)
            {
                elapsed+=seconds;
                double t=Math.Min(1.0,elapsed/snapSeconds);
                double k=finishingGap ? t*(2-t) : 1-(1-t)*(1-t)*(1-t);
                Active.X=fromX+(endX-fromX)*k; Active.Y=fromY+(endY-fromY)*k;
                if(t>=1) Finish();
                return;
            }
            seconds=Math.Min(seconds,.1);
            int steps=Math.Max(1,(int)Math.Ceiling(seconds*Math.Max(120,Speed*8)-1e-8));
            for(int i=0;i<steps;i++) Step(seconds/steps);
        }
        // On release the pointer may be beyond the opening while the visual still
        // lags inside it. Only complete an already entered, straight, one-cell neck.
        int Predict(double pos,double cross,double goal,double crossGoal,bool alongX)
        {
            int snapped=(int)Math.Floor(pos+.5);
            int lane=(int)Math.Round(cross);
            if(!Assist || cross!=lane || Math.Abs(crossGoal-lane)>LaneTolerance)return snapped;
            int direction=Math.Sign(goal-pos);
            if(direction==0)return snapped;
            int first=(int)Math.Floor(pos),last=(int)Math.Ceiling(pos);
            for(int gate=first;gate<=last;gate++){
                int exit=gate+direction;
                if(!Narrow(gate,lane,alongX) || Narrow(exit,lane,alongX))continue;
                if((goal-exit)*direction<-.001 || (exit-snapped)*direction<=0)continue;
                if(Sweep(pos,exit,cross,alongX)!=exit)continue;
                return exit;
            }
            return snapped;
        }
        public void Drop()
        {
            if(!Held)return;
            endX=SnapX; endY=SnapY;
            finishingGap=Math.Abs(endX-Active.X)>.5 || Math.Abs(endY-Active.Y)>.5;
            if(!Can(endX,endY)) throw new InvalidOperationException("Invalid snap");
            fromX=Active.X; fromY=Active.Y;
            snapSeconds=Math.Max(.001,SnapMs*.001);
            if(finishingGap)
                snapSeconds=Math.Max(snapSeconds,2*(Math.Abs(endX-fromX)+Math.Abs(endY-fromY))/Speed);
            elapsed=0; Settling=true; HitX=HitY=false; Drops++;
            if(SnapMs<=0 || (fromX==endX && fromY==endY)) Finish();
        }
        public void Finish()
        {
            if(!Settling)return;
            Active.X=endX; Active.Y=endY; Selected=-1; Settling=false;
        }
        public void Cancel()
        {
            if(Settling){Finish();return;}
            if(!Held)return;
            Active.X=originX; Active.Y=originY; Selected=-1; HitX=HitY=false;
        }
    }
}
