using GlideLab;
using System;
using System.IO;
using System.Linq;

static class Campaign
{
    static void Require(bool value,string message){if(!value)throw new Exception(message);}
    static LevelData.GateData Gate(string color,string side,int start)=>
        new LevelData.GateData{color=color,side=side,start=start};
    static Puzzle TestBoard(string[] grid,params LevelData.GateData[] gates)=>
        Puzzle.Create(new LevelData{title="Test",seconds=30,grid=grid,gates=gates});
    static void CheckGatePull(){
        foreach(char side in "LRUD"){
            var r=new Round(TestBoard(new[]{"...",".A.","..."},Gate("A",side.ToString(),1)));
            var g=r.Board.Gates[0];var m=r.Motor;
            double dx=g.X-1,dy=g.Y-1;
            r.Grab(0,1.5,1.5);r.Tick(.05);
            Require(!m.Pulling&&m.Active.X==1&&m.Active.Y==1,"stationary grab");
            m.Aim(1.5+dx*.18+dy*.6,1.5+dy*.18+dx*.6);
            Require(!m.Pulling,"off axis");
            m.Aim(1.5+dx*.18,1.5+dy*.18);r.Tick(.06);
            Require(m.Pulling && m.SnapX==g.X && m.SnapY==g.Y,"attract "+side);
            Require((m.Active.X-1)*dx+(m.Active.Y-1)*dy>.5,"moves beyond pointer");
            m.Aim(1.5-dx*.3,1.5-dy*.3);
            for(int k=0;k<10;k++)r.Tick(.04);
            Require(!m.Pulling&&m.SnapX==1&&m.SnapY==1,"retreat");
            m.Aim(1.5+dx*.18,1.5+dy*.18);
            for(int k=0;k<15;k++)r.Tick(.04);
            Require(g.Matches(m.Active)&&!r.Won&&r.Leaving==null,"hold at gate");
            r.Drop();r.Tick(.3);
            Require(r.Won&&r.Moves==1,"exit on release "+side);
        }
        var blocked=new Round(TestBoard(new[]{"...",".AB","..."},Gate("A","R",1),Gate("B","U",2)));
        blocked.Grab(0,1.5,1.5);blocked.Motor.Aim(3,1.5);blocked.Tick(.1);
        Require(!blocked.Motor.Pulling&&blocked.Motor.Active.X==1,"occupied gate");
        var far=new Round(TestBoard(new[]{"...","A..","..."},Gate("A","R",1)));
        far.Grab(0,.5,1.5);far.Motor.Aim(3,1.5);
        Require(!far.Motor.Pulling,"pointer alone cannot pull from outside");
        Console.WriteLine("PASS gate pull L/R/U/D, release, retreat, blocked, off-axis and range");
    }
    static void CheckGateWidths(){
        var rows=new[]{"ABCDE","BADCF","ABCDE","BADCF","ABCDE"};
        var gates=new[]{Gate("A","U",0),Gate("B","U",1),Gate("C","U",2),
            Gate("D","U",3),Gate("E","U",4),Gate("F","R",1)};
        var board=TestBoard(rows,gates);
        Require(board.Pieces.Length==25&&board.Gates.All(g=>g.Span==1),"separate diagonal cells");
        gates[0].span=1;
        var game=new Round(TestBoard(rows,gates));
        game.Grab(0,.5,.5);game.Drop();game.Tick(.3);
        Require(game.Cleared==1&&game.Motor.Pieces.Count(p=>p.Style==0)==4,"separate same letter");
        foreach(char side in "LRUD"){
            var gate=Gate("A",side.ToString(),0);gate.span=2;
            var round=new Round(TestBoard(new[]{"...",".A.","..."},gate));
            int dx=side=='L'?-1:side=='R'?1:0,dy=side=='U'?-1:side=='D'?1:0;
            round.Grab(0,1.5,1.5);
            round.Motor.Aim(1.5+dx*.2,1.5+dy*.2);
            Require(round.Motor.Pulling&&round.Motor.SnapX==1+dx&&round.Motor.SnapY==1+dy,"pull at far end "+side);
            round.Drop();round.Tick(.2);round.Tick(.3);
            Require(round.Won,"exit at far end "+side);
        }
        var wide=Gate("A","U",0);wide.span=2;
        var route=new PuzzleSolver(TestBoard(new[]{"#..","#A."},wide));
        Require(route.Solution.Count==1&&route.Solution[0].Target==1,"solver uses unblocked end");
        var mixed=TestBoard(new[]{"AA.A","...."},wide);
        Require(mixed.Gates.All(g=>g.Span==2)&&!mixed.Gates[1].Matches(mixed.Pieces[1]),"outside opening");
        bool rejected=false;
        wide.span=1;
        try{TestBoard(new[]{"AA",".."},wide);}catch(FormatException){rejected=true;}
        Require(rejected,"narrow gate");
        var large=Enumerable.Range(0,8).Select(i=>i%2==0?"ABABABAB":"BABABABA").ToArray();
        var many=TestBoard(large,Gate("A","U",0),Gate("B","U",1));
        Require(many.Pieces.Length==64&&new PuzzleSolver(many,2).Limited,"64 piece board");
        Console.WriteLine("PASS manual and automatic spans, independent islands, multiple anchors, 64 pieces");
    }
    public static void CheckAll(){
        CheckGatePull();
        CheckGateWidths();
        int last=0;
        foreach(string file in Directory.GetFiles(Directory.Exists("Assets")?"Assets/Resources/Levels":"../Assets/Resources/Levels","*.json").OrderBy(x=>x,StringComparer.Ordinal)){
            var data=LevelData.FromJson(File.ReadAllText(file),file);
            var board=Puzzle.Create(data);
            var solver=new PuzzleSolver(board);
            Console.WriteLine($"{file}: {solver.Solution.Count} drags, {solver.States} states");
            Require(solver.Solution.Count>0,"Solution check failed");
            last=solver.Solution.Count;
            var tools=new Round(Puzzle.Create(data));
            string grid=string.Concat(data.grid);
            if(!grid.Contains('.')&&!grid.Contains('#')){
                int openers=board.Pieces.Count(p=>board.Exit(p).Matches(p));
                Require(openers>0,"no playable first tap");
                Require(board.Pieces.Sum(p=>p.DX.Length)==board.Width*board.Height,"board not packed");
                var selected=tools.Motor.Pieces.First(p=>tools.Board.Exit(p).Matches(p));
                int starter=Array.IndexOf(tools.Motor.Pieces,selected);
                Require(tools.Grab(starter,selected.X+selected.DX[0]+.5,selected.Y+selected.DY[0]+.5),"grab opener");
                tools.Drop();tools.Tick(.3);
                Require(tools.Cleared==1&&tools.Moves==1,"opening tap");
                Console.WriteLine($"  {board.Width}x{board.Height} filled, {board.Pieces.Length} pieces, {openers} opener(s)");
            }
            foreach(int hz in new[]{30,60,120}){
                var r=new Round(Puzzle.Create(data));
                foreach(var move in solver.Solution){
                    var path=solver.Path(move);
                    int index=Array.IndexOf(r.Motor.Pieces,r.Board.Pieces[move.Index]);
                    var piece=r.Motor.Pieces[index];
                    double dx=piece.DX[0]+.5,dy=piece.DY[0]+.5;
                    Require(r.Grab(index,piece.X+dx,piece.Y+dy),"grab failed");
                    Require(!r.Boost(Booster.Hammer)&&!r.Boost(Booster.Freeze)&&!r.Boost(Booster.ColorClear),"boosters disabled during drag");
                    foreach(int cell in path){
                        int x=cell%board.Width,y=cell/board.Width;
                        r.Motor.Aim(x+dx,y+dy);
                        for(int k=0;k<hz*.65 && (piece.X!=x||piece.Y!=y);k++)r.Tick(1d/hz);
                        Require(piece.X==x&&piece.Y==y,"path blocked");
                    }
                    r.Drop();
                    for(int k=0;k<hz*.4;k++)r.Tick(1d/hz);
                }
                Require(r.Won&&!r.Lost&&r.Moves==last,"playback failed");
            }
            var timer=new Round(Puzzle.Create(data));timer.Tick(999);
            Require(timer.TimeLeft==board.Seconds,"clock started early");
            timer.Grab(0,0,0);timer.Paused=true;timer.Tick(999);
            Require(!timer.Lost,"paused");timer.Paused=false;timer.Tick(999);
            Require(timer.Lost&&!timer.Won&&!timer.Motor.Held,"timeout");
        }
        Require(last>0,"No JSON levels found");
        var r1=new Round(TestBoard(new[]{"AGB","M#."},Gate("A","L",0),Gate("B","U",2)));
        var a=r1.Motor.Pieces;
        Require(r1.Boost(Booster.Freeze)&&!r1.Boost(Booster.Freeze),"freeze once");
        r1.Tick(20);Require(r1.FreezeLeft==10&&!r1.Started,"wait for first action");
        Require(r1.Boost(Booster.Hammer)&&!r1.Break(a[4])&&!r1.Break(null),"invalid targets");
        Require(r1.Boost(Booster.Hammer)&&!r1.Targeting.HasValue&&!r1.Used(Booster.Hammer),"cancel");
        Require(r1.Boost(Booster.Hammer)&&r1.Break(a[0])&&!r1.Boost(Booster.ColorClear),"hammer");
        r1.Tick(.25);Require(r1.Cleared==1&&!r1.Boost(Booster.Hammer),"one removed");
        r1.Paused=true;r1.Tick(50);r1.Paused=false;r1.Tick(9.5);
        Require(r1.TimeLeft==30&&r1.FreezeLeft==.25,"freeze respects pause");
        r1.Tick(.75);Require(r1.TimeLeft==29.5&&r1.FreezeLeft==0,"freeze expires");
        Require(r1.Boost(Booster.ColorClear)&&!r1.Break(a[0])&&r1.Break(a[2]),"pick color");
        r1.Tick(.3);
        Require(r1.Cleared==3&&r1.Motor.Pieces.Length==2&&r1.Motor.Pieces[1].Fixed&&!r1.Boost(Booster.ColorClear),"same color only");
        Require(r1.Grab(0,2.5,.5),"grab after clear");r1.Drop();r1.Tick(.3);
        Require(r1.Won&&r1.Moves==1,"win by playing");
        var finish=new Round(TestBoard(new[]{"AG",".."},Gate("A","L",0)));
        finish.Boost(Booster.ColorClear);finish.Break(finish.Motor.Pieces[1]);finish.Tick(.3);
        Require(finish.Won&&finish.Cleared==2&&!finish.CanBoost,"win by color clear");
        var stuck=TestBoard(new[]{"A#.","###"},Gate("A","R",0));
        var result=new PuzzleSolver(stuck);
        Require(!result.Limited&&result.Solution.Count==0,"impossible level");
        var bonus=new Round(TestBoard(new[]{"A.",".B"},Gate("A","U",0),Gate("B","R",1)));
        bonus.Grab(0,0,0);bonus.Drop();bonus.Tick(.3);
        bonus.Grab(0,1,1);bonus.Drop();bonus.Tick(.3);
        Require(bonus.Won&&bonus.TimeLeft==30,"no bonus on consecutive exits");
        Console.WriteLine("PASS campaign at 30/60/120 Hz, pause, loss, impossible board, three boosters, no time bonus");
    }
}
