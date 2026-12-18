using System;
using UnityEngine;
using static GlideLab.LabSkin;

namespace GlideLab
{
    [RequireComponent(typeof(Camera))]
    public sealed class GlidePlayground : MonoBehaviour
    {
        const int Unit=68, Left=44, Top=119, Width=1080, Height=734;
        const int PickLayer=8;
        static readonly Color Background=Hex(0x101624), Card=Hex(0x1B2436), Muted=Hex(0xA2B2CA),
            White=Hex(0xEEF4FE), Mint=Ink[0], TileBase=Hex(0x252F43), Amber=Ink[3];
        static readonly string[] Titles={"Trượt qua góc","Khe một ô","Khối lồng nhau"};
        static readonly string[] Tips={
            "Kéo khối L sang phải sát trụ xám, rồi đưa con trỏ chéo lên trên.",
            "Thử luồn khối vuông qua khe. Khối cao hai ô sẽ bị chặn.",
            "Kéo khối U lên, rồi trượt sang bên để thử phần lõm quanh ô vàng."};
        static readonly string[] Labels={"Độ trễ bám","Tốc độ tối đa","Thời gian snap"};
        static readonly int[] Low={18,10,0},High={120,55,180},Defaults={54,29,85};
        readonly int[] values={54,29,85};
        readonly string[] numbers=new string[3];
        readonly Plane ground=new Plane(Vector3.up,Vector3.zero);
        readonly System.Collections.Generic.Dictionary<Collider,int> owners=new System.Collections.Generic.Dictionary<Collider,int>();
        SlideMotor motor;
        LabSkin skin;
        Tile[] tiles;
        GameObject geometry;
        Camera lens;
        Vector2 pointer,shift;
        float scale;
        int map,slider=-1,hover=-1;
        int screenW,screenH;
        bool assist=true,debug=false;
        GUIStyle normal,bold;
        Font font;
        float accumulated;
        int frames;
        string fps="...",coord=""; int lastX=-1,lastY=-1;
        bool testing;
        int pointerId=-1;
        void Awake()
        {
            lens=GetComponent<Camera>();lens.orthographic=true;lens.clearFlags=CameraClearFlags.SolidColor;
            lens.backgroundColor=Background;lens.cullingMask=0;lens.nearClipPlane=.1f;lens.farClipPlane=60;
            lens.transform.rotation=Quaternion.Euler(90,0,0);
            QualitySettings.vSyncCount=0;Application.targetFrameRate=120;
            skin=new LabSkin();
            font=Font.CreateDynamicFontFromOSFont(new[]{"Segoe UI","Arial","Roboto","DejaVu Sans"},16);
            normal=new GUIStyle{font=font,clipping=TextClipping.Clip,alignment=TextAnchor.MiddleLeft};
            bold=new GUIStyle(normal){fontStyle=FontStyle.Bold};
            Resize();Load(0);
            testing=Array.IndexOf(Environment.GetCommandLineArgs(),"-glideCheck")>=0;
            if(testing) {Application.runInBackground=true;StartCoroutine(Smoke());}
            else if(Array.IndexOf(Environment.GetCommandLineArgs(),"-previewLab")>=0)StartCoroutine(Preview());
        }
        void Resize()
        {
            screenW=Screen.width;screenH=Screen.height;
            scale=Mathf.Max(.05f,Mathf.Min(screenW/(float)Width,screenH/(float)Height));
            shift=new Vector2((screenW-Width*scale)*.5f,(screenH-Height*scale)*.5f);
            lens.orthographicSize=screenH/(2*Unit*scale);
            lens.transform.position=new Vector3((Width*.5f-Left)/Unit,18,-(Height*.5f-Top)/Unit);
        }
        void Load(int index)
        {
            map=index;slider=-1;hover=-1;lastX=-1;
            if(geometry){geometry.SetActive(false);Destroy(geometry);}
            geometry=new GameObject("Pick volumes");
            owners.Clear();motor=new SlideMotor(Decks.Create(map));
            tiles=new Tile[motor.Pieces.Length];
            for(int i=0;i<tiles.Length;i++)
            {
                Piece p=motor.Pieces[i];
                tiles[i]=skin.Make(p);
                if(p.Fixed)continue;
                var root=new GameObject("Piece "+i){layer=PickLayer};
                root.transform.SetParent(geometry.transform);
                var body=root.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;
                body.position=new Vector3((float)p.X,0,-(float)p.Y);
                for(int k=0;k<p.DX.Length;k++)
                {
                    var box=root.AddComponent<BoxCollider>();
                    box.size=new Vector3(.98f,.1f,.98f);
                    box.center=new Vector3(p.DX[k]+.5f,0,-p.DY[k]-.5f);
                    owners[box]=i;
                }
            }
            Physics.SyncTransforms();ApplyValues();
        }
        void ApplyValues()
        {
            motor.ResponseMs=values[0];motor.Speed=values[1];motor.SnapMs=values[2];motor.Assist=assist;
            for(int i=0;i<3;i++)numbers[i]=values[i]+(i==1?" ô/s":" ms");
        }
        void PlaceCollider(int id)
        {
            if(id<0)return;
            Piece p=motor.Pieces[id];
            foreach(var pair in owners)if(pair.Value==id){
                pair.Key.attachedRigidbody.position=new Vector3((float)p.X,0,-(float)p.Y);break;
            }
            Physics.SyncTransforms();
        }
        void OnApplicationFocus(bool focus){if(!focus && motor!=null && !testing)Cancel();}
        void OnDisable(){if(motor!=null)Cancel();}
        void OnDestroy(){skin?.Dispose();if(geometry)Destroy(geometry);if(font)Destroy(font);}
        void Cancel()
        {
            int id=motor.Selected;motor.Cancel();PlaceCollider(id);pointerId=-1;slider=-1;
        }
        static Rect MapTab(int n)=>new Rect(712+110*n,157,101,43);
        static Rect Track(int n)=>new Rect(720,315+n*75,306,28);
        static readonly Rect Reset=new Rect(712,637,156,44), DefaultBtn=new Rect(879,637,157,44);
        static readonly Rect AssistBtn=new Rect(712,535,324,40), ShowBtn=new Rect(712,580,324,40);
        void HandleUI(bool down,bool up)
        {
            if(down && !motor.Held)
            {
                for(int i=0;i<3;i++){
                    if(MapTab(i).Contains(pointer)){Load(i);return;}
                    Rect r=Track(i);r.xMin-=10;r.xMax+=10;
                    if(r.Contains(pointer))slider=i;
                }
                if(Reset.Contains(pointer))Load(map);
                if(DefaultBtn.Contains(pointer)){
                    Array.Copy(Defaults,values,3);assist=true;debug=false;ApplyValues();
                }
                if(AssistBtn.Contains(pointer)){assist=!assist;ApplyValues();}
                if(ShowBtn.Contains(pointer))debug=!debug;
            }
            if(slider>=0){
                Rect r=Track(slider);
                int next=Mathf.RoundToInt(Mathf.Lerp(Low[slider],High[slider],(pointer.x-r.x)/r.width));
                if(next!=values[slider]){values[slider]=next;ApplyValues();}
            }
            if(up)slider=-1;
        }
        void Update()
        {
            if(screenW!=Screen.width||screenH!=Screen.height){Cancel();Resize();}
            frames++;accumulated+=Time.unscaledDeltaTime;
            if(accumulated>=.4f){
                fps=Mathf.RoundToInt(frames/accumulated)+" FPS";frames=0;accumulated=0;
            }
            if(testing)return;
            if(Input.GetKeyDown(KeyCode.R)){Load(map);return;}
            if(Input.GetKeyDown(KeyCode.Escape)){Cancel();return;}
            if(Input.GetKeyDown(KeyCode.G))debug=!debug;
            for(int i=0;i<3;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))){Load(i);return;}
            Vector2 screen=Input.mousePosition;
            bool down=Input.GetMouseButtonDown(0),up=Input.GetMouseButtonUp(0);
            if(Input.touchCount>0){
                if(pointerId<0)pointerId=Input.GetTouch(0).fingerId;
                bool found=false;
                for(int j=0;j<Input.touchCount;j++){
                    Touch t=Input.GetTouch(j);
                    if(t.fingerId!=pointerId)continue;
                    if(t.phase==TouchPhase.Canceled){Cancel();return;}
                    down=t.phase==TouchPhase.Began;up=t.phase==TouchPhase.Ended;screen=t.position;
                    if(up)pointerId=-1;
                    found=true;break;
                }
                if(!found){Cancel();return;}
            }
            else if(pointerId>=0){Cancel();return;}
            Process(screen,down,up,Time.unscaledDeltaTime);
        }
        void Process(Vector2 screen,bool down,bool up,float dt)
        {
            pointer=(new Vector2(screen.x,screenH-screen.y)-shift)/scale;
            if(down && motor.Settling){
                int last=motor.Selected;motor.Finish();PlaceCollider(last);
            }
            HandleUI(down,up);
            Ray ray=lens.ScreenPointToRay(screen);
            hover=-1;
            if(!motor.Held && !motor.Settling && slider<0 && Physics.Raycast(ray,out var hit,35,1<<PickLayer,QueryTriggerInteraction.Ignore))
                if(owners.TryGetValue(hit.collider,out int hitId))hover=hitId;
            if(ground.Raycast(ray,out float distance)){
                Vector3 point=ray.GetPoint(distance);
                if(down && hover>=0)motor.Grab(hover,point.x,-point.z);
                if(motor.Held)motor.Aim(point.x,-point.z);
            }
            int id=motor.Selected;
            motor.Tick(dt);
            if(up && motor.Held)motor.Drop();
            if(id>=0 && motor.Selected<0)PlaceCollider(id);
            if(motor.Selected>=0 && (lastX!=motor.SnapX||lastY!=motor.SnapY)){
                lastX=motor.SnapX;lastY=motor.SnapY;coord="("+lastX+", "+lastY+")";
            }
        }
        void Text(float x,float y,float w,float h,string value,int size,Color color,bool heavy=false,TextAnchor align=TextAnchor.MiddleLeft)
        {
            var style=heavy?bold:normal;style.alignment=align;
            style.fontSize=Mathf.RoundToInt(size*scale);style.normal.textColor=color;
            GUI.Label(new Rect(shift.x+x*scale,shift.y+y*scale,w*scale,h*scale),value,style);
        }
        Rect R(float x,float y,float w,float h)=>new Rect(shift.x+x*scale,shift.y+y*scale,w*scale,h*scale);
        void Box(float x,float y,float w,float h,Color c,float radius=9)=>skin.Box(R(x,y,w,h),c,radius*scale);
        void Dot(float x,float y,float radius,Color c)=>skin.Dot(shift.x+x*scale,shift.y+y*scale,radius*scale,c);
        void Button(Rect r,string text,bool selected=false)
        {
            bool over=r.Contains(pointer)&&!motor.Held;
            Box(r.x,r.y,r.width,r.height,selected?Mint:over?Hex(0x3B4D6A):Hex(0x2C3950));
            Text(r.x,r.y,r.width,r.height,text,15,selected?Background:White,true,TextAnchor.MiddleCenter);
        }
        void Toggle(Rect r,string title,bool on)
        {
            Text(r.x,r.y,270,r.height,title,16,White);
            Box(r.xMax-46,r.y+9,46,23,on?Mint:Hex(0x46536B),12);
            Dot(r.xMax-(on?12:34),r.y+20.5f,8,on?Background:White);
        }
        void DrawPiece(int i)
        {
            Piece p=motor.Pieces[i];Tile t=tiles[i];
            bool active=i==motor.Selected;
            float x=Left+(float)p.X*Unit,y=Top+(float)p.Y*Unit;
            Rect r=R(x,y,p.Width*Unit,p.Height*Unit);
            var shade=r;shade.y+=(active?6:3)*scale;
            Tint(shade,t.Shade,Alpha(Color.black,.45f));
            Tint(r,active?t.Highlight:t.Face,hover==i && !active?new Color(1.08f,1.08f,1.08f):Color.white);
            if(!p.Fixed){
                float gx=x+(p.DX[0]+.5f)*Unit,gy=y+(p.DY[0]+.5f)*Unit;
                for(int a=-1;a<=1;a++)Dot(gx+a*7,gy,2,Alpha(Background,.32f));
            }
        }
        void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint || motor==null)return;
            int id=motor.Selected;
            Box(29,23,46,46,Mint,13);
            Box(39,33,11,26,Background,3);Box(48,48,17,11,Background,3);Box(54,33,11,11,Background,3);
            Text(89,16,270,54,"Slide Block",32,White,true);
            Text(285,22,426,48,"/    Thử chuyển động khối     v1.1",18,Muted);
            Dot(956,45,4,Mint);Text(971,27,83,36,fps,15,White,true);
            Box(26,99,648,584,Card,21);
            Box(38,113,624,556,Background,14);
            for(int j=0;j<8;j++)for(int i=0;i<9;i++){
                float x=Left+i*Unit,y=Top+j*Unit;
                Box(x+1,y+1,Unit-2,Unit-2,TileBase,7);
                Dot(x+34,y+34,2,Hex(0x3A4860));
            }
            if(debug && id>=0){
                for(int j=0;j<8;j++)for(int i=0;i<9;i++)if(motor.CanAnchor(i,j))
                    Dot(Left+(i+.5f)*Unit,Top+(j+.5f)*Unit,4,Alpha(Mint,.76f));
                var a=motor.Active;
                for(int k=0;k<a.DX.Length;k++)
                    Box(Left+Unit*(motor.SnapX+a.DX[k])+3,Top+Unit*(motor.SnapY+a.DY[k])+3,62,62,Alpha(Color.white,.32f));
            }
            for(int i=0;i<tiles.Length;i++)if(i!=id)DrawPiece(i);
            if(id>=0)DrawPiece(id);
            if(debug && motor.Held) {
                Dot(pointer.x,pointer.y,8,Alpha(White,.65f));Dot(pointer.x,pointer.y,4,Background);
            }
            Box(690,99,369,599,Card,21);
            Text(712,110,320,38,"BÀN THỬ",13,Muted,true);
            for(int i=0;i<3;i++)Button(MapTab(i),"0"+(i+1),map==i);
            Text(712,208,300,36,Titles[map],22,White,true);
            Box(712,260,324,1,Hex(0x354259),0);
            for(int i=0;i<3;i++){
                var r=Track(i);
                Text(712,r.y-30,210,32,Labels[i],16,White,true);
                Text(910,r.y-30,125,32,numbers[i],16,Mint,true,TextAnchor.MiddleRight);
                float t=(values[i]-Low[i])/(float)(High[i]-Low[i]);
                Box(r.x,r.y+12,r.width,5,Hex(0x43536B),2);
                Box(r.x,r.y+12,r.width*t,5,Mint,2);
                Dot(r.x+r.width*t,r.y+14.5f,slider==i?10:8,White);
            }
            Toggle(AssistBtn,"Hỗ trợ căn khe hẹp",assist);Toggle(ShowBtn,"Hiện ô neo hợp lệ",debug);
            Button(Reset,"Đặt lại bàn",true);Button(DefaultBtn,"Mặc định");
            bool blocked=motor.HitX||motor.HitY;
            string state=motor.Settling?"Về ô":!motor.Held?"Sẵn sàng":blocked?"Chạm cạnh":"Đang kéo";
            Dot(39,88,4,blocked?Amber:Mint);Text(51,73,124,28,state,14,blocked?Amber:Mint,true);
            Text(176,73,390,28,id<0?"Khối màu kéo được   /   Vân chéo cố định":debug?"Ô neo khi thả   "+coord:"Thả để căn ô   /   Esc để hủy",14,Muted);
            Text(22,692,680,27,Tips[map],16,White);
            Text(704,702,345,25,"1–3  Đổi bàn     R  Đặt lại     G  Xem ô neo",14,Muted);
        }
        System.Collections.IEnumerator Smoke()
        {
            for(int i=0;i<30;i++)yield return null;
            Vector2 At(float x,float y)=>new Vector2(shift.x+(Left+x*Unit)*scale,screenH-shift.y-(Top+y*Unit)*scale);
            Process(At(1.4f,3.35f),true,false,.016f);bool ok=motor.Selected==0;
            for(int i=0;i<40;i++)Process(At(6.4f,3.35f),false,false,1f/60);
            ok &= motor.HitX && motor.Active!=null && motor.Active.X==2;
            yield return new WaitForEndOfFrame();
            for(int i=0;i<60;i++)Process(At(5.4f,.35f),false,false,1f/60);
            ok &= motor.Active!=null && motor.Active.X>4.99 && motor.Active.Y<.01;
            Cancel();ok &= motor.Pieces[0].X==1 && motor.Pieces[0].Y==3;
            Load(2);Process(At(2.5f,2.5f),true,false,.016f);ok &= motor.Selected==1;
            for(int i=0;i<30;i++)Process(At(2.5f,.5f),false,false,.016f);
            Process(At(2.5f,.5f),false,true,.016f);Process(At(2.5f,.5f),false,false,.2f);
            ok &= motor.Pieces[1].Y==0;Process(At(2.5f,.5f),true,false,.016f);ok &= motor.Selected==1;
            Cancel();Load(1);Process(At(1.5f,6.5f),true,false,.016f);
            for(int i=0;i<30;i++)Process(At(4.5f,3.8f),false,false,1f/60);
            ok &= motor.Selected==2 && motor.Pieces[2].X==4;
            for(int i=0;i<30;i++)Process(At(7.5f,6.8f),false,false,1f/60);
            Process(At(7.5f,6.8f),false,true,.016f);Process(At(7.5f,6.8f),false,false,.2f);
            ok &= motor.Pieces[2].X==7 && motor.Pieces[2].Y==6;
            Cancel();Load(0);yield return null;yield return new WaitForEndOfFrame();
            Debug.Log(ok?"GLIDE_SMOKE_PASS":"GLIDE_SMOKE_FAIL");Application.Quit(ok?0:3);
        }
        System.Collections.IEnumerator Preview()
        {
            yield return new WaitForSecondsRealtime(1.6f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath),"GlideLab.png"));
        }
    }
}
