using System;
using System.Collections.Generic;
using UnityEngine;

namespace GlideLab
{
    // Cached procedural silhouettes. Cells share one continuous outline, even on an inside corner.
    public sealed class LabSkin : IDisposable
    {
        public static readonly Color[] Ink={
            Hex(0x4DE4C4),Hex(0x709CFF),Hex(0xF77E93),Hex(0xFFC268),Hex(0xAD93FC),Hex(0x5BCDFF)};
        public static Color Hex(int n) => new Color32((byte)(n>>16),(byte)(n>>8),(byte)n,255);
        public static Color Alpha(Color c,float a) {c.a=a;return c;}
        public readonly Texture2D Circle,Panel,Small;
        readonly List<Texture2D> all=new List<Texture2D>();
        public class Tile { public Texture2D Face,Highlight,Shade; }
        readonly Dictionary<string,Tile> cache=new Dictionary<string,Tile>();
        readonly Dictionary<char,Texture2D> exitIcons=new Dictionary<char,Texture2D>();
        readonly Dictionary<char,Texture2D> exitGlows=new Dictionary<char,Texture2D>();
        public LabSkin()
        {
            Circle=Round(40,20); Panel=Round(48,17); Small=Round(28,9);
        }
        Texture2D Image(int w,int h,Color32[] pixels)
        {
            var t=new Texture2D(w,h,TextureFormat.RGBA32,false);
            t.wrapMode=TextureWrapMode.Clamp;t.filterMode=FilterMode.Bilinear;
            t.SetPixels32(pixels);t.Apply(false,true);all.Add(t);return t;
        }
        Texture2D Round(int n,int r)
        {
            var c=new Color32[n*n];
            for(int i=0;i<n*n;i++){
                float x=Mathf.Max(0,Mathf.Abs(i%n+.5f-n*.5f)-n*.5f+r);
                float y=Mathf.Max(0,Mathf.Abs(i/n+.5f-n*.5f)-n*.5f+r);
                c[i]=Alpha(Color.white,Mathf.Clamp01(r+.5f-Mathf.Sqrt(x*x+y*y)));
            }
            return Image(n,n,c);
        }
        // Bake the ring and outlined triangle as one mask per direction, independent of fonts.
        public Texture2D ExitIcon(char side)
        {
            if(exitIcons.TryGetValue(side,out var icon))return icon;
            const int n=108;
            var pixels=new Color32[n*n];
            Vector2 axis=side=='L'?Vector2.left:side=='R'?Vector2.right:side=='U'?Vector2.up:Vector2.down;
            var edge=new Vector2(13,-7);
            for(int i=0;i<pixels.Length;i++){
                // Texture coordinates have their origin at the bottom left.
                var pos=new Vector2((i%n+.5f)/3-18,(i/n+.5f)/3-18);
                float along=Vector2.Dot(pos,axis);
                float across=Mathf.Abs(pos.x*axis.y-pos.y*axis.x);
                var v=new Vector2(along+5,across-7);
                float t=Mathf.Clamp01(Vector2.Dot(v,edge)/edge.sqrMagnitude);
                float diagonal=(v-t*edge).magnitude;
                float back=new Vector2(along+5,Mathf.Max(0,across-7)).magnitude;
                float ring=Mathf.Abs(pos.magnitude-15.5f);
                float distance=Mathf.Min(ring,Mathf.Min(back,diagonal));
                pixels[i]=Alpha(Color.white,Mathf.Clamp01(.5f+(1.5f-distance)*3));
            }
            icon=Image(n,n,pixels);
            exitIcons.Add(side,icon);
            return icon;
        }
        public Texture2D ExitGlow(char side)
        {
            if(exitGlows.TryGetValue(side,out var tex))return tex;
            const int n=64;
            var pixels=new Color32[n*n];
            for(int i=0;i<pixels.Length;i++){
                float x=(i%n+.5f)/n,y=(i/n+.5f)/n;
                float t=side=='L'?1-x:side=='R'?x:side=='D'?1-y:y;
                pixels[i]=Alpha(Color.white,t*t);
            }
            tex=Image(n,n,pixels);
            exitGlows.Add(side,tex);
            return tex;
        }
        static float Box(float x,float y,float w,float h,float radius)
        {
            float a=Mathf.Abs(x)-w+radius, b=Mathf.Abs(y)-h+radius;
            float u=Mathf.Max(a,0),v=Mathf.Max(b,0);
            return Mathf.Sqrt(u*u+v*v)+Mathf.Min(0,Mathf.Max(a,b))-radius;
        }
        struct ShapeRect
        {
            public float x,y,w,h;
            public ShapeRect(int left,int top,int width,int height){
                w=width*.5f;h=height*.5f;x=left+w;y=top+h;
            }
        }
        public Tile Make(Piece p)
        {
            string key=p.Style+"/"+string.Join(",",p.DX)+"/"+string.Join(",",p.DY);
            if(cache.TryGetValue(key,out var t))return t;
            const int unit=96;
            int w=p.Width*unit,h=p.Height*unit;
            var a=new Color32[w*h];var b=new Color32[w*h];var c=new Color32[w*h];
            bool[,] mask=new bool[p.Width+1,p.Height+1];
            for(int i=0;i<p.DX.Length;i++)mask[p.DX[i],p.DY[i]]=true;
            var rects=new List<ShapeRect>();
            for(int x=0;x<p.Width;x++)for(int y=0;y<p.Height;y++)if(mask[x,y]){
                bool right=mask[x+1,y],down=mask[x,y+1];
                if(right&&down&&mask[x+1,y+1])rects.Add(new ShapeRect(x,y,2,2));
                else {
                    rects.Add(new ShapeRect(x,y,right?2:1,1));
                    if(down)rects.Add(new ShapeRect(x,y,1,2));
                }
            }
            Color baseColor=p.Fixed?Hex(0x675795):Ink[p.ColorId];
            float[] d=new float[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                float min=9;
                foreach(var r in rects)
                    min=Mathf.Min(min,Box((x+.5f)/unit-r.x,(y+.5f)/unit-r.y,r.w-.063f,r.h-.063f,p.Fixed?.105f:.17f));
                d[y*w+x]=min*unit;
            }
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                int j=y*w+x,k=(h-1-y)*w+x;
                float edge=d[j],dy=d[Math.Min(h-1,y+1)*w+x]-d[Math.Max(0,y-1)*w+x];
                float tone=1.055f-.112f*y/h;
                if(p.Fixed)tone+=((x+y)%20<6)?.1f:0;
                Color col=baseColor*tone;
                if(dy>.22f && edge>-7)col=Color.Lerp(col,Hex(0x111A30),.26f);
                if(dy<-.22f && edge>-2.6f)col=Color.Lerp(col,Color.white,.42f);
                float alpha=Mathf.Clamp01(.5f-edge);
                a[k]=Alpha(col,alpha);
                b[k]=Alpha(Color.Lerp(Color.white,col,alpha),Mathf.Clamp01(5.5f-edge));
                c[k]=Alpha(Color.white,alpha);
            }
            t=new Tile{Face=Image(w,h,a),Highlight=Image(w,h,b),Shade=Image(w,h,c)};
            cache[key]=t;return t;
        }
        public static void Tint(Rect r,Texture2D texture,Color color)
        {
            GUI.color=color;GUI.DrawTexture(r,texture);GUI.color=Color.white;
        }
        public void Box(Rect r,Color color,float corner=8)
        {
            if(r.width<=0 || r.height<=0)return;
            if(corner<=0){Tint(r,Texture2D.whiteTexture,color);return;}
            GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,corner);
        }
        public void Dot(float x,float y,float r,Color color)=>Tint(new Rect(x-r,y-r,r*2,r*2),Circle,color);
        public void Dispose(){foreach(var t in all)UnityEngine.Object.Destroy(t);all.Clear();}
    }
}
