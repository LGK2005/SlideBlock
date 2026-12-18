using System;
using System.Collections.Generic;
using UnityEngine;
using static GlideLab.LabSkin;

namespace GlideLab
{
    // Board coordinates are centered here. Presentation never writes back to the model.
    public sealed class SpriteBoard : MonoBehaviour
    {
        public const float Pixels=100;
        public Transform grid,gates,blocks,effects;
        public Sprite panel;
        public Font markerFont;
        static readonly Color Bg=Hex(0x211043),White=Hex(0xF5F8FF);
        readonly Dictionary<Texture2D,Sprite> sprites=new Dictionary<Texture2D,Sprite>();
        LabSkin skin;
        Round round;
        float unit,left,top;
        class BlockView {
            public Transform root;
            public SpriteRenderer shade,face;
            public Sprite normal,highlight;
            public MeshRenderer letter;
            public SpriteRenderer mark;
        }
        readonly Dictionary<Piece,BlockView> views=new Dictionary<Piece,BlockView>();
        readonly List<SpriteRenderer> particles=new List<SpriteRenderer>();
        readonly List<SpriteRenderer> openings=new List<SpriteRenderer>();
        int used,order;
        List<SpriteRenderer> pool;
        Transform layer;
        Piece[] lastPieces;
        Piece lastHeld,lastHover;
        Booster? lastTarget;
        SpriteRenderer ghost;

        static Vector3 Pos(float x,float y)=>new Vector3(x,-y,0)/Pixels;
        public Vector2 ToGrid(Vector3 world){
            Vector3 local=transform.InverseTransformPoint(world);
            return new Vector2((local.x*Pixels-left)/unit,(-local.y*Pixels-top)/unit);
        }
        Sprite From(Texture2D tex){
            if(!sprites.TryGetValue(tex,out var sprite)){
                sprite=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Vector2.one*.5f,Pixels,0,SpriteMeshType.FullRect);
                sprites.Add(tex,sprite);
            }
            return sprite;
        }
        void OnDestroy(){
            foreach(var sprite in sprites.Values)Destroy(sprite);
            skin?.Dispose();
        }
        static SpriteRenderer New(Transform parent,string title,int depth){
            var s=new GameObject(title,typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            s.transform.SetParent(parent,false);
            s.sortingOrder=depth;
            return s;
        }
        static void Place(SpriteRenderer s,float x,float y,float w,float h,Sprite sprite,Color tint){
            s.sprite=sprite;
            s.color=tint;
            s.drawMode=SpriteDrawMode.Simple;
            s.transform.localPosition=Pos(x+w/2,y+h/2);
            s.transform.localScale=new Vector3(w/sprite.rect.width,h/sprite.rect.height,1);
        }
        // Reuse renderers as a gate changes state or a particle effect advances.
        void Begin(Transform parent,int depth,List<SpriteRenderer> items=null){
            layer=parent;order=depth;pool=items;used=0;
        }
        SpriteRenderer Next(string title){
            if(pool==null)return New(layer,title,order++);
            if(used==pool.Count)pool.Add(New(layer,title,order+used));
            var s=pool[used++];s.enabled=true;
            return s;
        }
        void End(){
            for(int i=used;i<pool.Count&&pool[i].enabled;i++)pool[i].enabled=false;
        }
        void Box(float x,float y,float w,float h,Color color,float radius){
            var s=Next("Panel");
            s.sprite=panel;s.color=color;
            float scale=Mathf.Max(.001f,radius/panel.border.x);
            s.drawMode=SpriteDrawMode.Sliced;
            s.size=new Vector2(w,h)/(Pixels*scale);
            s.transform.localPosition=Pos(x+w/2,y+h/2);
            s.transform.localScale=new Vector3(scale,scale,1);
        }
        void Dot(float x,float y,float r,Color c)=>Place(Next("Dot"),x-r,y-r,2*r,2*r,From(skin.Circle),c);
        void Tint(Rect r,Texture2D texture,Color c)=>Place(Next("Arrow or glow"),r.x,r.y,r.width,r.height,From(texture),c);
        static void Clear(Transform parent){
            foreach(Transform child in parent){child.gameObject.SetActive(false);Destroy(child.gameObject);}
        }
        public void Bind(Round value){
            round=value;
            skin??=new LabSkin();
            unit=480f/Mathf.Max(round.Board.Width,round.Board.Height);
            left=-unit*round.Board.Width/2;top=-unit*round.Board.Height/2;
            Clear(grid);Clear(blocks);views.Clear();
            Begin(grid,0);
            Frame();
            ghost=New(blocks,"Snap target",800);
            ghost.enabled=false;
            foreach(var p in round.Motor.Pieces)views.Add(p,CreateBlock(p));
            lastPieces=null;
            Present(null);
        }
        BlockView CreateBlock(Piece p){
            var tile=skin.Make(p);
            var v=new BlockView();
            v.root=new GameObject(p.Fixed?"Wall":"Block "+(char)('A'+p.Style)).transform;
            v.root.SetParent(blocks,false);
            v.normal=From(tile.Face);
            v.highlight=From(tile.Highlight);
            float w=p.Width*unit,h=p.Height*unit;
            v.shade=New(v.root,"Shadow",400);
            Place(v.shade,0,3,w,h,From(tile.Shade),Alpha(Color.black,.45f));
            v.face=New(v.root,"Face",401);
            Place(v.face,0,0,w,h,v.normal,Color.white);
            if(!p.Fixed){
                bool rect=p.DX.Length==p.Width*p.Height;
                float cx=rect?w/2:(p.DX[0]+.5f)*unit,cy=rect?h/2:(p.DY[0]+.5f)*unit;
                float r=unit*.18f;
                v.mark=New(v.root,"Badge",402);
                Place(v.mark,cx-r,cy-r,2*r,2*r,From(skin.Circle),Bg);
                var label=new GameObject("Color",typeof(TextMesh)).GetComponent<TextMesh>();
                label.transform.SetParent(v.root,false);
                label.transform.localPosition=Pos(cx,cy);
                label.anchor=TextAnchor.MiddleCenter;
                label.alignment=TextAlignment.Center;
                label.font=markerFont;label.fontSize=64;
                label.characterSize=10*Mathf.Floor(r*1.2f)/(64*Pixels);
                label.text=((char)('A'+p.ColorId)).ToString();
                label.color=Ink[p.ColorId];
                v.letter=label.GetComponent<MeshRenderer>();
                v.letter.sharedMaterial=markerFont.material;
                v.letter.sortingOrder=403;
            }
            return v;
        }
        void Show(Piece p,Piece hover){
            var v=views[p];
            bool held=round.Motor.Active==p,leaving=round.Leaving==p;
            float x=left+unit*(float)p.X,y=top+unit*(float)p.Y;
            float w=p.Width*unit,h=p.Height*unit,opacity=1;
            if(leaving){
                float t=(float)round.ExitProgress;
                char side=round.Board.Exit(p).Side;
                x+=(side=='L'?-1:side=='R'?1:0)*unit*t;
                y+=(side=='U'?-1:side=='D'?1:0)*unit*t;
                opacity=1-t*t;
            }
            if(round.Breaking!=null&&Array.IndexOf(round.Breaking,p)>=0){
                v.root.gameObject.SetActive(false);
                BreakEffect(p,x,y);
                return;
            }
            v.root.localPosition=Pos(x,y);
            int depth=held||leaving?810:400;
            v.shade.sortingOrder=depth;v.face.sortingOrder=depth+1;
            v.shade.transform.localPosition=Pos(w/2,h/2+(held?7:3));
            v.shade.color=Alpha(Color.black,.45f*opacity);
            v.face.sprite=held||round.Targets(p,hover)?v.highlight:v.normal;
            v.face.color=Alpha(Color.white,opacity);
            if(p.Fixed)return;
            v.mark.enabled=v.letter.enabled=!leaving;
            v.mark.sortingOrder=depth+2;v.letter.sortingOrder=depth+3;
            var m=round.Motor;
            if(held)Place(ghost,left+unit*m.SnapX,top+unit*m.SnapY,w,h,v.shade.sprite,Alpha(White,.23f));
            if(held||leaving){
                var g=round.Board.Exit(p);
                if(leaving)DrawPull(g,1-(float)round.ExitProgress);
                else if(m.Pulling||(m.Settling&&g.Contains(m.SnapX,m.SnapY)))DrawPull(g,1);
            }
        }
        public void Present(Piece hover){
            var m=round.Motor;
            bool changed=lastPieces!=m.Pieces||lastHeld!=m.Active;
            if(changed){
                if(lastPieces!=null&&lastPieces!=m.Pieces){
                    foreach(var p in lastPieces)if(Array.IndexOf(m.Pieces,p)<0)views[p].root.gameObject.SetActive(false);
                }
                Begin(gates,200,openings);
                int shown=0;
                foreach(var p in m.Pieces)if(!p.Fixed&&(shown&(1<<p.ColorId))==0){
                    shown|=1<<p.ColorId;Gate(round.Board.Exit(p));
                }
                End();
                lastHeld=m.Active;lastPieces=m.Pieces;
            }
            // Idle boards need no transform, color or sorting updates.
            bool refresh=changed||hover!=lastHover||round.Targeting!=lastTarget;
            lastHover=hover;lastTarget=round.Targeting;
            if(!refresh&&m.Active==null&&round.Leaving==null&&round.Breaking==null)return;
            ghost.enabled=m.Active!=null;
            Begin(effects,900,particles);
            if(refresh||round.Breaking!=null){
                foreach(var p in m.Pieces)Show(p,hover);
            }else Show(round.Leaving??m.Active,hover);
            End();
        }
        void Gate(Puzzle.Gate gate){
            char side=gate.Side;bool vert=side=='L'||side=='R';
            // Wrap the 52-unit rim. The long edge follows the entire opening.
            const float depth=50,mid=26;
            float span=unit*gate.Span-8;
            float x=left+(vert?(side=='L'?-mid:round.Board.Width*unit+mid):(gate.X+gate.Span*.5f)*unit);
            float y=top+(vert?(gate.Y+gate.Span*.5f)*unit:(side=='U'?-mid:round.Board.Height*unit+mid));
            Color c=Ink[gate.ColorId];
            bool focus=round.Motor.Active?.ColorId==gate.ColorId;
            float w=vert?depth:span,h=vert?span:depth;
            Box(x-w/2,y-h/2,w,h,c,10);
            if(!focus)Box(x-w/2+3,y-h/2+3,w-6,h-6,Color.Lerp(Bg,c,.15f),7);
            Tint(new Rect(x-18,y-18,36,36),skin.ExitIcon(side),focus?Bg:c);
        }
        // The field is exactly one tile deep, aligned with the full gate opening.
        void DrawPull(Puzzle.Gate g,float opacity){
            bool horizontal=g.Side=='L'||g.Side=='R';
            float x=left+(g.Side=='R'?round.Board.Width:g.X)*unit;
            float y=top+(g.Side=='D'?round.Board.Height:g.Y)*unit;
            float inward=g.Side=='L'||g.Side=='U'?1:-1;
            float span=g.Span*unit;
            Rect field=horizontal?new Rect(x+Mathf.Min(0,inward*unit),y+4,unit,span-8)
                                 :new Rect(x+4,y+Mathf.Min(0,inward*unit),span-8,unit);
            float time=Time.unscaledTime;
            Color glow=Color.Lerp(Ink[g.ColorId],Color.white,.55f);
            Tint(field,skin.ExitGlow(g.Side),Alpha(glow,opacity*(.57f+.1f*Mathf.Sin(time*10))));
            if(horizontal)Box(x-1.5f,y+6,3,span-12,Alpha(Color.white,.94f*opacity),2);
            else Box(x+6,y-1.5f,span-12,3,Alpha(Color.white,.94f*opacity),2);
            // Stagger the streaks and accelerate them toward the edge.
            int count=g.Span*8;
            for(int i=0;i<count;i++){
                float t=Mathf.Repeat(time*(1.55f+.17f*(i%3))+i*.618f,1);
                float d=(.96f-.92f*t*t)*unit;
                float streak=Mathf.Min(unit-d,unit*(.035f+.19f*t));
                float across=span*(.5f+((i+.5f)/count-.5f)*(.94f-.18f*t*t));
                float px=x+(horizontal?inward*d:across),py=y+(horizontal?across:inward*d);
                float width=unit*(i%3==0?.035f:.022f);
                Color c=Alpha(Color.white,opacity*Mathf.Sin(t*Mathf.PI));
                float start=Mathf.Min(0,inward*streak);
                if(horizontal)Box(px+start,py-width/2,streak,width,c,width/2);
                else Box(px-width/2,py+start,width,streak,c,width/2);
                Dot(px,py,width*.85f,c);
            }
        }
        void BreakEffect(Piece p,float x,float y){
            float t=(float)round.ExitProgress;
            for(int i=0;i<p.DX.Length;i++){
                float cellX=x+(p.DX[i]+.5f)*unit,cellY=y+(p.DY[i]+.5f)*unit;
                float size=unit*.82f*(1-t);
                Box(cellX-size/2,cellY-size/2,size,size,Color.Lerp(Ink[p.ColorId],White,t),size*.2f);
                for(int j=0;j<4;j++)
                    Dot(cellX+unit*t*(j%2==0?-.46f:.46f),cellY+unit*t*(j<2?-.46f:.46f),unit*.09f*(1-t),White);
            }
        }
        void Frame(){
            float bx=-292,by=-292;
            Box(bx,by+8,584,584,Alpha(Hex(0x180831),.70f),36);
            Box(bx,by,584,584,Hex(0x260A52),36);
            Box(bx+3,by+3,578,578,Hex(0xBD85FF),34);
            Box(bx+6,by+9,572,571,Hex(0x6029AC),30);
            Box(bx+12,by+14,560,556,Hex(0x3C1B76),25);
            Box(left-6,top-6,round.Board.Width*unit+12,round.Board.Height*unit+12,Bg,19);
            for(int y=0;y<round.Board.Height;y++)for(int x=0;x<round.Board.Width;x++){
                float u=left+x*unit,v=top+y*unit;
                Box(u+1.5f,v+1.5f,unit-3,unit-3,Hex(0x412879),11);
                Dot(u+unit/2,v+unit/2,2.5f,Hex(0x6548A6));
            }
        }
    }
}
