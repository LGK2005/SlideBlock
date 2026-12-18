using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using static GlideLab.EditorTools.LevelDesign;

namespace GlideLab.EditorTools
{
    public sealed class SlideLevelEditor : EditorWindow
    {
        [SerializeField] LevelData data;
        [SerializeField] string source="",saved="";
        [SerializeField] int selected;
        enum Brush { Block, Wall, Erase }
        Brush brush;
        Puzzle valid;
        Result result;
        Task<Result> job;
        int revision,jobRevision,step=-1,strokeControl;
        int filled,openers;
        Piece[] pieces;
        static readonly string[] WidthLabels={"Tự động","1","2","3","4","5","6","7","8"};
        char paint;
        Vector2Int lastCell;
        string issue="",failure="";
        Vector2 scroll;
        static readonly string[] Directions={"","L","R","U","D"};
        static readonly string[] Sides={"Không","Trái","Phải","Trên","Dưới"};
        static readonly string[] SizeOptions={"2","3","4","5","6","7","8"};
        static readonly int[] Sizes={2,3,4,5,6,7,8};
        static readonly Color Navy=LabSkin.Hex(0x16172C),Panel=LabSkin.Hex(0x252741),
            Text=LabSkin.Hex(0xF3F5FF),Subtle=LabSkin.Hex(0xB7BFDA),Gold=LabSkin.Hex(0xFFCE76),
            Mint=LabSkin.Ink[0],Coral=LabSkin.Ink[2];
        int Width=>data.grid[0].Length;
        int Height=>data.grid.Length;
        int Palette=>selected%Piece.PaletteSize;
        string DirectoryPath=>Path.Combine(Application.dataPath,"Resources","Levels");
        bool Previewing=>step>=0&&result!=null&&step<result.Steps.Count;
        Step Current=>Previewing?result.Steps[step]:null;

        [MenuItem("Slide Block/Level Editor",false,1)]
        public static void Open(){
            var window=GetWindow<SlideLevelEditor>();
            window.titleContent=new GUIContent("Slide Block · Level Editor");
            window.Show();
        }

        void OnEnable(){
            minSize=new Vector2(890,670);
            wantsMouseMove=true;
            saveChangesMessage="Lưu màn đang thiết kế thành JSON trước khi đóng?";
            Undo.undoRedoPerformed+=OnUndo;
            if(data==null||data.grid==null||data.grid.Length==0)Replace(Blank(),"");
            else Changed();
        }
        void OnDisable(){Undo.undoRedoPerformed-=OnUndo;}
        void OnUndo(){Changed();}
        void Before(string action){
            Undo.RegisterCompleteObjectUndo(this,action);
        }
        void Changed(){
            revision++;result=null;step=-1;failure="";issue="";valid=null;openers=0;
            string cells=string.Concat(data.grid);
            filled=cells.Count(IsBlock);pieces=Puzzle.Blocks(data.grid);
            try{
                valid=Validate(data);
                openers=valid.Pieces.Count(p=>!p.Fixed&&valid.Exit(p).Matches(p));
            }catch(FormatException error){issue=error.Message;}
            hasUnsavedChanges=JsonUtility.ToJson(data)!=saved;
            Repaint();
        }
        void Replace(LevelData level,string path){
            Undo.ClearUndo(this);
            data=level;source=path;saved=JsonUtility.ToJson(data);
            selected=0;brush=Brush.Block;
            Changed();
        }
        bool MayReplace(){
            if(!hasUnsavedChanges)return true;
            int choice=EditorUtility.DisplayDialogComplex("Slide Block","Lưu thay đổi của màn hiện tại?",
                "Lưu","Hủy","Bỏ thay đổi");
            return choice==2||(choice==0&&Save(false));
        }
        void NewLevel(){
            if(MayReplace())Replace(Blank(),"");
        }
        void LoadFile(string path){
            if(string.IsNullOrEmpty(path)||!MayReplace())return;
            try{
                var level=LevelData.FromJson(File.ReadAllText(path),Path.GetFileName(path));
                CheckFormat(level);
                Replace(level,Path.GetFullPath(path));
            }catch(Exception e){EditorUtility.DisplayDialog("Không thể mở JSON",e.Message,"OK");}
        }
        void ListLevels(){
            Directory.CreateDirectory(DirectoryPath);
            var choices=new GenericMenu();
            foreach(var path in Directory.GetFiles(DirectoryPath,"*.json").OrderBy(f=>f,StringComparer.Ordinal)){
                string label=Path.GetFileName(path);
                try{label+="    "+LevelData.FromJson(File.ReadAllText(path),label).title.Replace("/","-");}
                catch(Exception){label+="    (JSON lỗi)";}
                choices.AddItem(new GUIContent(label),Path.GetFullPath(path)==source,()=>LoadFile(path));
            }
            choices.AddSeparator("");
            choices.AddItem(new GUIContent("Mở JSON khác…"),false,()=>
                LoadFile(EditorUtility.OpenFilePanel("Mở màn",DirectoryPath,"json")));
            choices.ShowAsContext();
        }
        string NextFile(){
            int number=1;
            foreach(string path in Directory.GetFiles(DirectoryPath,"*.json"))
                if(int.TryParse(Path.GetFileNameWithoutExtension(path),out int n)&&n>=number)number=n+1;
            return number.ToString("00")+".json";
        }
        internal static void WriteFile(LevelData level,string path){
            Validate(level);
            File.WriteAllText(path,JsonUtility.ToJson(level,true)+"\n",new UTF8Encoding(false));
        }
        bool Save(bool copy){
            if(valid==null){
                EditorUtility.DisplayDialog("Màn chưa hợp lệ",issue,"OK");
                return false;
            }
            if(result!=null&&result.Steps.Count==0&&!EditorUtility.DisplayDialog("Kiểm tra màn",
                result.Limited?"Chưa xác định được lời giải. Vẫn xuất JSON?":"Màn vô nghiệm nếu không dùng booster. Vẫn xuất JSON?",
                "Xuất","Hủy"))return false;
            try{
                Directory.CreateDirectory(DirectoryPath);
                string path=source;
                if(copy||string.IsNullOrEmpty(path))
                    path=EditorUtility.SaveFilePanel("Xuất màn JSON",DirectoryPath,NextFile(),"json");
                if(string.IsNullOrEmpty(path))return false;
                if(!path.EndsWith(".json",StringComparison.OrdinalIgnoreCase))path+=".json";
                path=Path.GetFullPath(path);
                WriteFile(data,path);
                string relative=FileUtil.GetProjectRelativePath(path.Replace('\\','/'));
                if(!string.IsNullOrEmpty(relative))AssetDatabase.ImportAsset(relative,ImportAssetOptions.ForceSynchronousImport);
                source=path;saved=JsonUtility.ToJson(data);hasUnsavedChanges=false;
                Undo.ClearUndo(this);
                ShowNotification(new GUIContent("Đã lưu "+Path.GetFileName(path)));
                return true;
            }catch(Exception e){EditorUtility.DisplayDialog("Không thể lưu",e.Message,"OK");return false;}
        }
        public override void SaveChanges(){if(Save(false))base.SaveChanges();}

        void BeginSolve(){
            if(valid==null||job!=null)return;
            var snapshot=valid;
            jobRevision=revision;result=null;step=-1;failure="";
            job=Task.Run(()=>Solve(snapshot));
        }
        void Update(){
            if(job==null||!job.IsCompleted)return;
            var finished=job;job=null;
            if(finished.IsFaulted){
                var error=finished.Exception.GetBaseException();
                if(jobRevision==revision)failure=error.Message;
                Debug.LogException(error);
            }else if(jobRevision==revision)result=finished.Result;
            Repaint();
        }

        static void Fill(Rect rect,Color color)=>EditorGUI.DrawRect(rect,color);
        static GUIStyle textStyle;
        static void Label(Rect r,string text,Color color,int size=12,bool bold=false,bool center=false){
            if(Event.current.type!=EventType.Repaint)return;
            if(textStyle==null)textStyle=new GUIStyle(EditorStyles.label){clipping=TextClipping.Clip};
            textStyle.fontSize=size;
            textStyle.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            textStyle.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            textStyle.normal.textColor=color;
            GUI.Label(r,text,textStyle);
        }
        static bool Button(Rect r,string text,Color color,bool active=false){
            bool hit=GUI.Button(r,GUIContent.none,GUIStyle.none);
            bool hover=GUI.enabled&&r.Contains(Event.current.mousePosition);
            if(active){Fill(r,Text);r=new Rect(r.x+2,r.y+2,r.width-4,r.height-4);}
            if(hover)color=Color.Lerp(color,Color.white,.14f);
            if(!GUI.enabled)color=Color.Lerp(color,Panel,.68f);
            Fill(r,color);
            Label(r,text,color.grayscale>.57f?Navy:Text,12,true,true);
            if(hover)EditorGUIUtility.AddCursorRect(r,MouseCursor.Link);
            return hit;
        }
        void Header(float w){
            Fill(new Rect(0,0,w,51),Panel);
            Label(new Rect(18,0,150,51),"SLIDE BLOCK",Mint,16,true);
            Label(new Rect(163,0,w-610,51),(source==""?"Màn chưa lưu":Path.GetFileName(source))+(hasUnsavedChanges?"  *":""),Text,14,true);
            if(Button(new Rect(w-429,10,74,30),"Mới",Navy))NewLevel();
            if(Button(new Rect(w-349,10,108,30),"Mở màn  ▾",Navy))ListLevels();
            if(Button(new Rect(w-235,10,78,30),"Lưu",Navy))Save(false);
            if(Button(new Rect(w-151,10,135,30),"Xuất JSON…",Mint))Save(true);
        }
        void Sidebar(){
            Label(new Rect(26,75,170,20),"Tên màn",Subtle);
            Label(new Rect(214,75,85,20),"Giây",Subtle);
            string title=EditorGUI.TextField(new Rect(26,98,180,21),data.title);
            int seconds=EditorGUI.IntField(new Rect(214,98,78,21),data.seconds);
            Label(new Rect(26,125,266,20),"Hướng dẫn mở đầu",Subtle);
            string tip=EditorGUI.TextField(new Rect(26,147,266,21),data.tip??"");
            if(data.title!=title||seconds!=data.seconds||tip!=(data.tip??"")){
                Before("Sửa thông tin màn");data.title=title;data.seconds=seconds;data.tip=tip;Changed();
            }
            Label(new Rect(26,181,42,20),"Cột",Subtle);
            Label(new Rect(166,181,50,20),"Hàng",Subtle);
            int width=EditorGUI.IntPopup(new Rect(69,182,81,20),Width,SizeOptions,Sizes);
            int height=EditorGUI.IntPopup(new Rect(214,182,78,20),Height,SizeOptions,Sizes);
            if(width!=Width||height!=Height){
                Before("Đổi kích thước bàn");Resize(data,width,height);Changed();
            }
            Fill(new Rect(26,216,266,1),Navy);
            for(int i=0;i<3;i++){
                var tool=(Brush)i;
                if(Button(new Rect(26+i*90,230,86,29),i==0?"Vẽ khối":i==1?"Tường":"Tẩy",
                    brush==tool?LabSkin.Hex(0x7651CD):Navy))brush=tool;
            }
            Label(new Rect(26,271,266,18),"MÀU KHỐI VÀ CỬA",Subtle,11,true);
            for(int i=0;i<Piece.PaletteSize;i++){
                if(Button(new Rect(26+i*45,295,40,32),Key(i),LabSkin.Ink[i],Palette==i)){
                    selected=i;brush=Brush.Block;
                }
            }
            Label(new Rect(26,337,266,19),"MÃ KHỐI   ·   CÙNG MÀU, KHÁC KHỐI",Subtle,11,true);
            for(int id=Palette,n=0;id<26;id+=Piece.PaletteSize,n++){
                bool used=data.grid.Any(row=>row.Contains(Key(id)));
                Rect key=new Rect(26+n*54,361,49,30);
                if(Button(key,Key(id),selected==id?LabSkin.Ink[Palette]:Navy)){
                    selected=id;brush=Brush.Block;
                }
                if(used)Fill(new Rect(key.x+4,key.yMax-4,key.width-8,2),selected==id?Navy:LabSkin.Ink[Palette]);
            }
            GateRows();
        }
        int Span(int color,string side){
            int manual=Gate(data,color)?.span??0;
            return manual>0?manual:Puzzle.RequiredSpan(pieces,color,side);
        }
        void GateRows(){
            Label(new Rect(26,404,45,20),"CỬA",Subtle,11,true);
            Label(new Rect(75,404,78,20),"Cạnh",Subtle);
            Label(new Rect(154,404,60,20),"Bắt đầu",Subtle);
            Label(new Rect(226,404,66,20),"Rộng",Subtle);
            for(int i=0;i<Piece.PaletteSize;i++){
                int y=429+i*27;
                var gate=Gate(data,i);
                if(Button(new Rect(26,y,38,22),Key(i),LabSkin.Ink[i],Palette==i)){selected=i;brush=Brush.Block;}
                int old=gate==null?0:Array.IndexOf(Directions,gate.side);
                int side=EditorGUI.Popup(new Rect(72,y+1,77,20),old,Sides);
                int start=gate?.start??0;
                int span=gate?.span??0;
                using(new EditorGUI.DisabledScope(side==0)){
                    start=EditorGUI.IntField(new Rect(155,y+1,51,20),start);
                    int limit=side==1||side==2?Height:Width;
                    WidthLabels[0]=side==0?"—":"Tự ("+Puzzle.RequiredSpan(pieces,i,Directions[side])+")";
                    var labels=WidthLabels.Take(Math.Max(limit,Math.Min(span,8))+1).ToArray();
                    span=EditorGUI.Popup(new Rect(212,y+1,80,20),span,labels);
                }
                if(side!=old||start!=(gate?.start??0)||span!=(gate?.span??0)){
                    Before("Đặt cửa");SetGate(data,i,side==0?null:Directions[side],start,span);Changed();
                }
            }
        }

        void DrawRim(Rect grid,float cell,string[] rows,string side,int count){
            bool vertical=side=="L"||side=="R";
            float depth=cell*.53f;
            float x=side=="L"?grid.x-depth:side=="R"?grid.xMax:grid.x;
            float y=side=="U"?grid.y-depth:side=="D"?grid.yMax:grid.y;
            int current=-1;
            for(int i=0;i<count;i++){
                Rect r=vertical?new Rect(x,y+i*cell,depth,cell):new Rect(x+i*cell,y,cell,depth);
                Fill(new Rect(r.x+2,r.y+2,r.width-4,r.height-4),Panel);
                Label(r,i.ToString(),Subtle,11,false,true);
                if(!Previewing&&r.Contains(Event.current.mousePosition))current=i;
            }
            int owner=-1;
            foreach(var gate in data.gates){
                if(gate.side!=side)continue;
                int color=gate.color[0]-'A';
                if(Previewing&&!rows.Any(row=>row.Any(id=>IsBlock(id)&&ColorOf(id)==color)))continue;
                int start=gate.start;
                if(start<0||start>=count)continue;
                int span=Math.Min(Span(color,side),count-start);
                if(current>=start&&current<start+span)owner=color;
                Rect r=vertical?new Rect(x+2,y+cell*start+3,depth-4,span*cell-6)
                    :new Rect(x+cell*start+3,y+2,span*cell-6,depth-4);
                Fill(r,LabSkin.Ink[color]);
                string arrow=side=="U"?"↑":side=="D"?"↓":side=="L"?"←":"→";
                Label(r,arrow,Navy,Mathf.Min(19,(int)(depth*.68f)),true,true);
            }
            if(current<0)return;
            int length=Span(Palette,side);
            var tint=length+current>count?Coral:LabSkin.Ink[Palette];
            int extent=Math.Min(length,count-current);
            Fill(vertical?new Rect(x,y+cell*current,depth,cell*extent):new Rect(x+cell*current,y,cell*extent,depth),
                new Color(tint.r,tint.g,tint.b,.42f));
            var e=Event.current;
            if(!GUI.enabled||e.type!=EventType.MouseDown||e.button>1||GUIUtility.hotControl!=0)return;
            GUI.FocusControl(null);
            if(e.button==1){
                if(owner>=0){Before("Xóa cửa");SetGate(data,owner,null,0);Changed();}
            }else{
                Before("Đặt cửa");SetGate(data,Palette,side,current);Changed();
            }
            e.Use();
        }
        void DrawGrid(Rect area){
            var rows=Current?.Grid??data.grid;
            float cell=Mathf.Floor(Mathf.Min((area.width-12)/(Width+1.1f),(area.height-12)/(Height+1.1f)));
            Rect rect=new Rect(Mathf.Round(area.center.x-cell*Width/2),Mathf.Round(area.center.y-cell*Height/2),
                cell*Width,cell*Height);
            DrawRim(rect,cell,rows,"L",Height);DrawRim(rect,cell,rows,"R",Height);
            DrawRim(rect,cell,rows,"U",Width);DrawRim(rect,cell,rows,"D",Width);
            var preview=Current;
            bool Joined(int x,int y,int a,int b)=>preview==null?rows[y][x]==rows[b][a]:
                preview.Owners[x+y*Width]==preview.Owners[a+b*Width];
            for(int y=0;y<Height;y++)for(int x=0;x<Width;x++){
                char id=rows[y][x];
                Rect r=new Rect(rect.x+x*cell,rect.y+y*cell,cell,cell);
                bool block=IsBlock(id);
                var color=block?LabSkin.Ink[ColorOf(id)]:id=='#'?LabSkin.Hex(0x606B88):Panel;
                bool focused=preview!=null&&preview.Owners[x+y*Width]==preview.Index;
                if(Previewing&&block&&!focused)color=Color.Lerp(color,Navy,.44f);
                float l=block&&x>0&&Joined(x,y,x-1,y)?0:2;
                float t=block&&y>0&&Joined(x,y,x,y-1)?0:2;
                float b=block&&y<Height-1&&Joined(x,y,x,y+1)?0:2;
                float right=block&&x<Width-1&&Joined(x,y,x+1,y)?0:2;
                Rect face=new Rect(r.x+l,r.y+t,cell-l-right,cell-t-b);
                if(focused){
                    Fill(face,Text);
                    face=Rect.MinMaxRect(face.x+l,face.y+t,face.xMax-right,face.yMax-b);
                }
                Fill(face,color);
                if(!block||l+t>0)
                    Label(r,id=='.'?"·":id.ToString(),block?Navy:Subtle,(int)Mathf.Min(cell*.34f,21),true,true);
                if(!Previewing&&r.Contains(Event.current.mousePosition))
                    Fill(r,new Color(1,1,1,.26f));
            }
            if(Previewing)DrawPath(Current,rect,cell);
            else HandlePaint(rect,cell);
        }
        void HandlePaint(Rect rect,float cell){
            var e=Event.current;
            int control=GUIUtility.GetControlID(FocusType.Passive);
            if(e.type==EventType.MouseUp&&strokeControl!=0&&GUIUtility.hotControl==strokeControl){
                GUIUtility.hotControl=strokeControl=0;e.Use();return;
            }
            if(!rect.Contains(e.mousePosition))return;
            int x=(int)((e.mousePosition.x-rect.x)/cell),y=(int)((e.mousePosition.y-rect.y)/cell);
            if(e.type==EventType.MouseDown&&GUIUtility.hotControl==0){
                GUI.FocusControl(null);
                if(e.button==2||e.alt){
                    char id=data.grid[y][x];
                    if(IsBlock(id)){selected=id-'A';brush=Brush.Block;}
                    e.Use();Repaint();return;
                }
                paint=e.button==1||brush==Brush.Erase?'.':brush==Brush.Wall?'#':(char)('A'+selected);
                GUIUtility.hotControl=strokeControl=control;
                lastCell=new Vector2Int(x,y);
                Before("Vẽ lưới");
            }else if(e.type!=EventType.MouseDrag||strokeControl==0||GUIUtility.hotControl!=strokeControl)return;
            // Fill skipped cells during a fast drag, keeping the stroke edge-connected.
            bool edited=false;
            int a=lastCell.x,b=lastCell.y;
            while(true){
                if(data.grid[b][a]!=paint){Paint(data,a,b,paint);edited=true;}
                if(a==x&&b==y)break;
                if(Math.Abs(x-a)>=Math.Abs(y-b))a+=Math.Sign(x-a);else b+=Math.Sign(y-b);
            }
            lastCell=new Vector2Int(x,y);
            if(edited)Changed();
            e.Use();
        }
        void DrawPath(Step action,Rect rect,float cell){
            if(Event.current.type!=EventType.Repaint)return;
            Vector3 Point(int point){
                int pos=point+action.Anchor;
                return new Vector3(rect.x+(pos%Width+.5f)*cell,rect.y+(pos/Width+.5f)*cell,0);
            }
            var points=Array.ConvertAll(action.Path,Point);
            Color previous=Handles.color;
            Handles.color=Navy;
            if(points.Length>1)Handles.DrawAAPolyLine(7,points);
            Handles.DrawSolidDisc(points[0],Vector3.forward,6);
            Handles.color=Gold;
            if(points.Length>1)Handles.DrawAAPolyLine(3,points);
            Handles.DrawSolidDisc(points[points.Length-1],Vector3.forward,6);
            Handles.color=previous;
        }
        void Footer(float w,float y){
            Fill(new Rect(14,y,w-28,112),Panel);
            using(new EditorGUI.DisabledScope(job!=null||valid==null)){
                if(Button(new Rect(26,y+14,174,36),job!=null?"Đang tìm…":"Kiểm tra lời giải",Mint))BeginSolve();
            }
            string status=issue;
            Color tone=Gold;
            if(failure.Length>0){status=failure;tone=Coral;}
            else if(job!=null)status=jobRevision==revision?"Đang chạy solver…":"Đã sửa bàn. Đang bỏ kết quả cũ…";
            else if(result!=null){
                tone=result.Limited?Gold:result.Steps.Count>0?Mint:Coral;
                status=(result.Limited?"Chưa kết luận · đạt giới hạn tìm kiếm":result.Steps.Count==0?"Vô nghiệm":
                    "Giải được   ·   "+result.Steps.Count+" lượt tối thiểu")+"   ·   "+result.States.ToString("N0")+" trạng thái";
            }else if(valid!=null){status="Bố cục hợp lệ. Chưa kiểm tra lời giải.";tone=Text;}
            Label(new Rect(215,y+12,w-244,39),status,tone,13,true);
            Fill(new Rect(26,y+60,w-52,1),Navy);
            if(result==null||result.Steps.Count==0){
                Label(new Rect(26,y+68,w-52,32),"Solver tính theo lượt kéo, không dùng booster và không xét giới hạn thời gian.",Subtle);
                return;
            }
            if(!Previewing){
                if(Button(new Rect(26,y+71,174,29),"Xem từng lượt",Gold))step=0;
                Label(new Rect(215,y+68,w-242,32),"Xem đường đi trên bàn mà không thay đổi dữ liệu gốc.",Subtle);
                return;
            }
            if(Button(new Rect(26,y+71,110,29),"Sửa bàn",Gold)){step=-1;return;}
            using(new EditorGUI.DisabledScope(step==0))
                if(Button(new Rect(145,y+71,65,29),"Trước",Navy))step--;
            Label(new Rect(214,y+71,82,29),(step+1)+" / "+result.Steps.Count,Text,12,true,true);
            using(new EditorGUI.DisabledScope(step==result.Steps.Count-1))
                if(Button(new Rect(300,y+71,65,29),"Sau",Navy))step++;
            var action=Current;
            int start=action.Path[0],end=action.Path[action.Path.Length-1];
            string move=start==end?"Chạm để thoát":"("+start%Width+", "+start/Width+") → ("+end%Width+", "+end/Width+")"+(action.Exits?" · Thoát":" · Dời khối");
            Label(new Rect(382,y+70,w-408,30),"Khối "+action.Id+"   ·   "+move,Text,13,true);
        }
        void OnGUI(){
            if(data==null)return;
            var e=Event.current;
            if(e.type==EventType.MouseMove)Repaint();
            if(e.type==EventType.KeyDown&&e.keyCode==KeyCode.Escape&&Previewing){step=-1;e.Use();}
            float w=Mathf.Max(position.width-16,894),h=Mathf.Max(position.height-16,738);
            scroll=GUI.BeginScrollView(new Rect(0,0,position.width,position.height),scroll,new Rect(0,0,w,h));
            Fill(new Rect(0,0,w,h),Navy);
            Header(w);
            Fill(new Rect(14,63,290,h-203),Panel);
            using(new EditorGUI.DisabledScope(Previewing))Sidebar();
            float l=320;
            Label(new Rect(l,60,w-l-12,31),Previewing?"XEM LỜI GIẢI   ·   Điểm vàng là đích":
                Width+" × "+Height+"     /     "+pieces.Length+" khối     /     "+filled+" trên "+Width*Height+" ô     /     "+
                (valid!=null?openers+" khối thoát ngay":"Đang thiết kế"),Text,13,true,true);
            DrawGrid(new Rect(l,94,w-l-14,h-272));
            string help=Previewing?"Bàn trước lượt kéo. Tọa độ tính từ góc trên trái của khối.":
                "Kéo để vẽ   ·   Chuột phải xóa   ·   Alt + bấm chọn khối   ·   Bấm viền đặt cửa";
            Label(new Rect(l,h-174,w-l-12,36),help,Subtle,12,false,true);
            Footer(w,h-126);
            GUI.EndScrollView();
        }
    }
}
