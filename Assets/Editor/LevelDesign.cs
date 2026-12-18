using System;
using System.Collections.Generic;
using System.Linq;

namespace GlideLab.EditorTools
{
    // Editing only changes the JSON data. The gameplay parser remains the authority on gate geometry.
    internal static class LevelDesign
    {
        public static LevelData Blank(int width=5,int height=5) => new LevelData{
            title="Màn mới",seconds=90,tip="Kéo khối đến cửa cùng màu.",
            grid=Enumerable.Repeat(new string('.',width),height).ToArray(),
            gates=Array.Empty<LevelData.GateData>()
        };

        public static void Resize(LevelData level,int width,int height){
            var grid=Blank(width,height).grid;
            for(int y=0;y<Math.Min(height,level.grid.Length);y++)
                grid[y]=level.grid[y].PadRight(width,'.').Substring(0,width);
            level.grid=grid;
        }

        public static void Paint(LevelData level,int x,int y,char id){
            var row=level.grid[y].ToCharArray();
            row[x]=id;
            level.grid[y]=new string(row);
        }

        public static bool IsBlock(char id)=>id>='A'&&id<='Z';
        public static int ColorOf(char id)=>(id-'A')%Piece.PaletteSize;
        public static string Key(int color)=>((char)('A'+color)).ToString();
        public static LevelData.GateData Gate(LevelData level,int color)=>
            Array.Find(level.gates,g=>g.color==Key(color));

        public static void SetGate(LevelData level,int color,string side,int start,int? span=null){
            string key=Key(color);
            var gates=level.gates.Where(g=>g.color!=key).ToList();
            if(side!=null)gates.Add(new LevelData.GateData{color=key,side=side,start=start,span=span??Gate(level,color)?.span??0});
            level.gates=gates.OrderBy(g=>g.color,StringComparer.Ordinal).ToArray();
        }

        public static void CheckFormat(LevelData data){
            var colors=new HashSet<string>();
            foreach(var gate in data.gates){
                if(gate==null||gate.color==null||gate.color.Length!=1||gate.color[0]<'A'||
                    gate.color[0]>='A'+Piece.PaletteSize||!colors.Add(gate.color))
                    throw new FormatException("Mỗi màu A–F chỉ có một cửa.");
                if(gate.span<0||gate.span>8)throw new FormatException("Độ rộng cửa phải từ 1 đến 8 hoặc 0 để tự tính.");
                if(gate.side==null||gate.side.Length!=1||!"LRUD".Contains(gate.side))
                    throw new FormatException("Cạnh cửa phải là L, R, U hoặc D.");
            }
            if(data.grid.Any(row=>row.Any(c=>c!='.'&&c!='#'&&!IsBlock(c))))
                throw new FormatException("Chỉ dùng A–Z, dấu chấm hoặc # trong lưới.");
        }

        public static Puzzle Validate(LevelData data){
            CheckFormat(data);
            if(string.IsNullOrWhiteSpace(data.title))throw new FormatException("Nhập tên màn.");
            if(data.seconds<1)throw new FormatException("Thời gian phải lớn hơn 0.");
            var blocks=Puzzle.Blocks(data.grid);
            if(blocks.Length==0)throw new FormatException("Vẽ khối đầu tiên rồi bấm viền bàn để đặt cửa.");
            for(int i=0;i<Piece.PaletteSize;i++){
                bool present=blocks.Any(p=>p.ColorId==i);
                var gate=Gate(data,i);
                if(gate==null&&present)throw new FormatException("Thiếu cửa màu "+Key(i)+". Chọn màu rồi bấm viền bàn.");
                if(gate==null)continue;
                if(!present)throw new FormatException("Cửa "+gate.color+" chưa có khối. Thêm khối hoặc xóa cửa.");
                int limit=gate.side=="L"||gate.side=="R"?data.grid.Length:data.grid[0].Length;
                int required=Puzzle.RequiredSpan(blocks,i,gate.side);
                int span=gate.span==0?required:gate.span;
                if(span<required)throw new FormatException($"Cửa {gate.color} quá hẹp. Cần rộng ít nhất {required} ô.");
                if(gate.start<0||gate.start>limit-span)
                    throw new FormatException("Cửa "+gate.color+" vượt cạnh bàn. Dời về phía đầu cạnh.");
            }
            try{return Puzzle.Create(data);}
            catch(FormatException error){
                switch(error.Message){
                    case "Overlapping gates":throw new FormatException("Hai cửa chồng lên nhau. Dời một cửa trên viền.");
                }
                if(error.Message.StartsWith("Flat leading edge required for "))
                    throw new FormatException("Khối "+error.Message.Last()+" cần cạnh phẳng về phía cửa.");
                throw;
            }
        }

        internal sealed class Step
        {
            public string[] Grid;
            public char Id;
            public int[] Path;
            public int Anchor,Index;
            public int[] Owners;
            public bool Exits;
        }

        internal sealed class Result
        {
            public bool Limited;
            public int States;
            public readonly List<Step> Steps=new List<Step>();
        }

        // Worker thread: no Unity API calls. Only keep the playback frames, not the whole BFS.
        public static Result Solve(Puzzle board,int budget=200000){
            var solver=new PuzzleSolver(board,budget);
            var result=new Result{Limited=solver.Limited,States=solver.States};
            int w=board.Width;
            var rows=Enumerable.Range(0,board.Height).Select(_=>new string('.',w).ToCharArray()).ToArray();
            var owners=Enumerable.Repeat(-1,board.Width*board.Height).ToArray();
            for(int i=0;i<board.Pieces.Length;i++){
                var piece=board.Pieces[i];
                for(int k=0;k<piece.DX.Length;k++){
                    int x=(int)piece.X+piece.DX[k],y=(int)piece.Y+piece.DY[k];
                    rows[y][x]=piece.Fixed?'#':(char)('A'+piece.Style);
                    owners[y*w+x]=i;
                }
            }
            foreach(var move in solver.Solution){
                var p=board.Pieces[move.Index];
                var gate=board.Gates[move.Index];
                var path=solver.Path(move).ToArray();
                var step=new Step{Grid=rows.Select(row=>new string(row)).ToArray(),Id=(char)('A'+p.Style),
                    Index=move.Index,Owners=(int[])owners.Clone(),Anchor=p.DX[0]+p.DY[0]*w,
                    Path=path,Exits=gate.Contains(move.Target%w,move.Target/w)};
                result.Steps.Add(step);
                for(int k=0;k<p.DX.Length;k++){
                    int from=path[0]+p.DX[k]+p.DY[k]*w;
                    rows[from/w][from%w]='.';owners[from]=-1;
                }
                if(!step.Exits)for(int k=0;k<p.DX.Length;k++){
                    int to=move.Target+p.DX[k]+p.DY[k]*w;
                    rows[to/w][to%w]=step.Id;owners[to]=move.Index;
                }
            }
            return result;
        }
    }
}
