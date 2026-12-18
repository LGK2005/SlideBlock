using System;
using System.Collections.Generic;
namespace GlideLab
{
    // BFS over drops. A nested flood fill enumerates all endpoints of one continuous drag.
    public sealed class PuzzleSolver
    {
        public struct Move
        {
            public string Parent;
            public int Index, Target;
        }
        public readonly List<Move> Solution=new List<Move>();
        public int States => seen.Count;
        public bool Limited {get;private set;}
        const int Gone=64;
        readonly Dictionary<string,Move> seen=new Dictionary<string,Move>();
        readonly Queue<string> open=new Queue<string>();
        readonly ulong[,] masks;
        readonly int[] queue=new int[64],prev=new int[64];
        readonly ulong[] goals;
        readonly int w,h,n;
        readonly ulong walls;
        // One character per piece encodes cells 0..63 or 64 for a removed piece.
        // Unlike a single packed integer this key also works on densely tiled boards.
        static int Pos(string state,int j)=>state[j];
        public PuzzleSolver(Puzzle level,int budget=200000,bool firstExit=false){
            w=level.Width;h=level.Height;n=level.Gates.Length;
            masks=new ulong[n,65];goals=new ulong[n];
            var cells=new char[n];
            for(int j=0;j<level.Pieces.Length;j++){
                var p=level.Pieces[j];
                if(p.Fixed){walls|=1UL<<((int)p.Y*w+(int)p.X);continue;}
                var gate=level.Gates[j];
                int stride=gate.Side=='L'||gate.Side=='R'?w:1;
                for(int k=0;k<=gate.Slack;k++)goals[j]|=1UL<<(gate.X+gate.Y*w+k*stride);
                cells[j]=(char)(p.X+p.Y*w);
                for(int y=0;y<=h-p.Height;y++)for(int x=0;x<=w-p.Width;x++)
                    for(int k=0;k<p.DX.Length;k++)
                        masks[j,x+y*w]|=1UL<<(x+p.DX[k]+(y+p.DY[k])*w);
            }
            string initial=new string(cells),finish=new string((char)Gone,n);
            seen.Add(initial,default);open.Enqueue(initial);
            while(open.Count!=0){
                string state=open.Dequeue();
                // Removing a reachable piece uses one mandatory drop and only frees space.
                // Its exit can be moved before any other moves in an optimal solution.
                // A piece already at its exit needs a tap, even on a completely full board.
                int ready=-1,target=-1;
                for(int j=0;j<n;j++)if(state[j]!=Gone&&(goals[j]&(1UL<<state[j]))!=0){
                    ready=j;target=state[j];break;
                }
                for(int j=0;ready<0&&j<n;j++)if(state[j]!=Gone){
                    int count=Flood(state,j);
                    for(int k=0;k<count;k++)if((goals[j]&(1UL<<queue[k]))!=0){
                        ready=j;target=queue[k];break;
                    }
                }
                state.CopyTo(0,cells,0,n);
                for(int j=0;j<n;j++){
                    int start=Pos(state,j);
                    if(start==Gone||(ready>=0&&j!=ready))continue;
                    int count=ready>=0?1:Flood(state,j);
                    for(int k=0;k<count;k++){
                        int cell=ready>=0?target:queue[k],end=ready>=0?Gone:cell;
                        if(end==start)continue;
                        cells[j]=(char)end;string next=new string(cells);cells[j]=(char)start;
                        if(seen.ContainsKey(next))continue;
                        seen.Add(next,new Move{Parent=state,Index=j,Target=cell});
                        if(next==finish || (firstExit && end==Gone)){
                            while(next!=initial){var step=seen[next];Solution.Add(step);next=step.Parent;}
                            Solution.Reverse();return;
                        }
                        if(seen.Count>=budget){Limited=true;return;}
                        open.Enqueue(next);
                    }
                }
            }
        }
        int Flood(string state,int j){
            ulong occupied=walls;
            for(int k=0;k<n;k++)if(k!=j)occupied|=masks[k,Pos(state,k)];
            for(int k=0;k<w*h;k++)prev[k]=-1;
            int first=Pos(state,j),tail=1;
            queue[0]=first;prev[first]=first;
            for(int head=0;head<tail;head++){
                int c=queue[head];
                for(int d=0;d<4;d++){
                    int t=d==0?c-w:d==1?c+w:d==2?c-1:c+1;
                    if(t<0||t>=w*h||prev[t]>=0||masks[j,t]==0||(masks[j,t]&occupied)!=0)continue;
                    if(d>=2&&c/w!=t/w)continue;
                    prev[t]=c;queue[tail++]=t;
                }
            }
            return tail;
        }
        public List<int> Path(Move step){
            Flood(step.Parent,step.Index);
            var path=new List<int>();
            for(int i=step.Target;;i=prev[i]){
                path.Add(i);
                if(prev[i]==i)break;
            }
            path.Reverse();return path;
        }
    }
}
