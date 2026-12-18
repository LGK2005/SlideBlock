using System;
using System.Collections.Generic;
using System.Linq;

namespace GlideLab
{
    public sealed class Puzzle
    {
        public string Title, Tip;
        public int Width,Height,Seconds;
        public Piece[] Pieces;
        public Gate[] Gates;
        public struct Gate
        {
            public int Style, X,Y,Span,Slack;
            public int ColorId=>Style%Piece.PaletteSize;
            public char Side;
            // X,Y is the first legal anchor. Wider openings also accept offsets up to Slack.
            public bool Contains(double x,double y) => Side=='L'||Side=='R'
                ? x==X && y>=Y && y<=Y+Slack
                : y==Y && x>=X && x<=X+Slack;
            public bool Matches(Piece p) => p.Style==Style && Contains(p.X,p.Y);
        }

        // Only edge-connected cells of the same letter form a piece. Each component
        // keeps its own identity even if pieces of the same letter touch later.
        public static Piece[] Blocks(string[] grid){
            int w=grid[0].Length,h=grid.Length;
            var items=new List<Piece>();
            var seen=new bool[w,h];
            var cells=new List<int>();
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                char id=grid[y][x];
                if(seen[x,y]||id=='.'||id=='#')continue;
                if(id<'A'||id>'Z')throw new FormatException("Use A-Z, # or .");
                cells.Clear();
                void Add(int col,int row){
                    if(col<0||col>=w||row<0||row>=h||seen[col,row]||grid[row][col]!=id)return;
                    seen[col,row]=true;
                    cells.Add(row*w+col);
                }
                Add(x,y);
                int l=x,r=x,b=y;
                for(int i=0;i<cells.Count;i++){
                    int col=cells[i]%w,row=cells[i]/w;
                    l=Math.Min(l,col);r=Math.Max(r,col);b=Math.Max(b,row);
                    Add(col-1,row);Add(col+1,row);Add(col,row-1);Add(col,row+1);
                }
                var rows=new string[b-y+1];
                for(int row=y;row<=b;row++){
                    var line=new string('.',r-l+1).ToCharArray();
                    foreach(int cell in cells)if(cell/w==row)line[cell%w-l]='X';
                    rows[row-y]=new string(line);
                }
                items.Add(new Piece(l,y,id-'A',rows));
            }
            return items.OrderBy(p=>p.Style).ToArray();
        }

        public static int RequiredSpan(Piece[] pieces,int color,string side){
            bool vertical=side=="L"||side=="R";
            int span=1;
            foreach(var p in pieces)if(p.ColorId==color)span=Math.Max(span,vertical?p.Height:p.Width);
            return span;
        }

        public static Puzzle Create(LevelData data)
        {
            var grid=data.grid;
            var level=new Puzzle{Title=data.title,Seconds=data.seconds,Tip=data.tip??"",
                Width=grid[0].Length,Height=grid.Length};
            int w=level.Width,h=level.Height;
            if(w<2||h<2||w>8||h>8||level.Seconds<1)throw new FormatException("Board or time out of range");
            if(grid.Any(row=>row.Length!=w))throw new FormatException("Uneven rows");
            var blocks=Blocks(grid);
            var gates=new List<Gate>();
            var specs=new Dictionary<char,LevelData.GateData>();
            foreach(var spec in data.gates){
                if(spec==null||spec.color==null||spec.color.Length!=1||spec.side==null||spec.side.Length!=1)
                    throw new FormatException("Each gate needs a color and a side");
                if(specs.ContainsKey(spec.color[0]))throw new FormatException("Duplicate gate "+spec.color);
                specs.Add(spec.color[0],spec);
            }
            var colors=new HashSet<char>(blocks.Select(p=>(char)('A'+p.ColorId)));
            if(blocks.Length==0||!colors.SetEquals(specs.Keys))throw new FormatException("One gate per color");
            foreach(var shape in blocks){
                var spec=specs[(char)('A'+shape.ColorId)];
                char side=spec.side[0];
                bool vertical=side=='L'||side=='R';
                if(!vertical&&side!='U'&&side!='D')throw new FormatException("Unknown edge");
                int start=spec.start;
                int across=vertical?shape.Height:shape.Width;
                int span=spec.span==0?RequiredSpan(blocks,shape.ColorId,spec.side):spec.span;
                if(span<across)throw new FormatException("Gate too narrow for "+(char)('A'+shape.Style));
                var gate=new Gate{Style=shape.Style,Side=side,Span=span,Slack=span-across,
                    X=vertical?(side=='L'?0:w-shape.Width):start,
                    Y=vertical?start:(side=='U'?0:h-shape.Height)};
                if(start<0||start>(vertical?h:w)-span)throw new FormatException("Gate outside board");
                foreach(var other in gates)if(side==other.Side){
                    if(other.ColorId==gate.ColorId)continue;
                    int offset=vertical?other.Y:other.X;
                    if(start<offset+other.Span && offset<start+gate.Span)throw new FormatException("Overlapping gates");
                }
                // An exit animation must never cross a neighbour in a concave shape.
                for(int k=0;k<across;k++){
                    bool touches=false;
                    for(int j=0;j<shape.DX.Length;j++){
                        int x=shape.DX[j],y=shape.DY[j];
                        if(vertical?y==k&&x==(side=='L'?0:shape.Width-1):x==k&&y==(side=='U'?0:shape.Height-1))
                            touches=true;
                    }
                    if(!touches)throw new FormatException("Flat leading edge required for "+(char)('A'+shape.Style));
                }
                gates.Add(gate);
            }
            var items=new List<Piece>(blocks);
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
                if(grid[y][x]=='#')items.Add(new Piece(x,y,-1,"X"));
            level.Pieces=items.ToArray();level.Gates=gates.ToArray();
            return level;
        }
        public Gate Exit(Piece p) => Gates[Array.IndexOf(Pieces,p)];
    }

    public enum Booster { Freeze, Hammer, ColorClear }

    // Time and completion are driven by the same state transitions in play and in tests.
    public sealed class Round
    {
        public readonly Puzzle Board;
        public SlideMotor Motor {get; private set;}
        public int Moves, Cleared;
        public double TimeLeft;
        public bool Started, Paused, Lost;
        public bool Won => Cleared==Board.Gates.Length;
        public bool Busy => Paused||Lost||Won||Leaving!=null||Breaking!=null;
        public Piece Leaving {get;private set;}
        public double ExitProgress {get;private set;}
        Piece released;
        double ox,oy;
        public const double FreezeSeconds=10;
        public double FreezeLeft {get;private set;}
        public Booster? Targeting {get;private set;}
        public Piece[] Breaking {get;private set;}
        readonly HashSet<Booster> used=new HashSet<Booster>();
        public bool Used(Booster kind)=>used.Contains(kind);
        public bool CanBoost=>!Busy&&Motor.Selected<0;
        public void CancelTarget()=>Targeting=null;
        public bool Boost(Booster kind){
            if(!CanBoost||Used(kind))return false;
            if(kind==Booster.Freeze){
                used.Add(kind);
                FreezeLeft=FreezeSeconds;
            }else if(Targeting==kind)CancelTarget();
            else Targeting=kind;
            return true;
        }
        public bool Targets(Piece p,Piece focus)=>Targeting.HasValue && focus!=null &&
            !focus.Fixed && !p.Fixed && (p==focus || (Targeting==Booster.ColorClear && p.ColorId==focus.ColorId));
        public bool Break(Piece target){
            if(!CanBoost||!Targeting.HasValue||target==null||target.Fixed||Array.IndexOf(Motor.Pieces,target)<0)return false;
            Breaking=Array.FindAll(Motor.Pieces,p=>Targets(p,target));
            used.Add(Targeting.Value);
            CancelTarget();
            Started=true;ExitProgress=0;
            return true;
        }
        public Round(Puzzle board){
            Board=board;TimeLeft=board.Seconds;
            Motor=new SlideMotor(board.Pieces,board.Width,board.Height);
        }
        public bool Grab(int index,double x,double y){
            if(Busy||Targeting.HasValue||Motor.Selected>=0||!Motor.Grab(index,x,y))return false;
            var gate=Board.Exit(Motor.Active);
            Motor.SetExit(gate.X,gate.Y,gate.Side,gate.Slack);
            Started=true;ox=Motor.Active.X;oy=Motor.Active.Y;return true;
        }
        public void Cancel(){CancelTarget();if(Motor.Held)Motor.Cancel();}
        public void Drop(){
            if(!Motor.Held||Busy)return;
            released=Motor.Active;Motor.Drop();Resolve();
        }
        void Resolve(){
            if(released==null||Motor.Selected>=0)return;
            Piece p=released;released=null;
            bool exits=Board.Exit(p).Matches(p);
            if(p.X!=ox||p.Y!=oy||exits)Moves++;
            if(exits){Leaving=p;ExitProgress=0;}
        }
        public void Tick(double dt){
            if(Paused||Lost||Won)return;
            double frozen=Started?Math.Min(dt,FreezeLeft):0;
            FreezeLeft-=frozen;
            if(Leaving!=null||Breaking!=null){
                ExitProgress+=dt/.24;
                if(ExitProgress>=1){
                    var left=new List<Piece>(Motor.Pieces);
                    if(Leaving!=null)left.Remove(Leaving);
                    else foreach(var p in Breaking)left.Remove(p);
                    Cleared+=Motor.Pieces.Length-left.Count;
                    Motor=new SlideMotor(left.ToArray(),Board.Width,Board.Height);
                    Leaving=null;Breaking=null;
                }
                return;
            }
            if(Started){
                TimeLeft=Math.Max(0,TimeLeft-(dt-frozen));
                if(TimeLeft<=0){CancelTarget();Motor.Cancel();Lost=true;return;}
            }
            Motor.Tick(dt);Resolve();
        }
    }
}
