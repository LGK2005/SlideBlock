using System;
using UnityEngine;

namespace GlideLab
{
    [RequireComponent(typeof(Camera))]
    public sealed partial class SlideGame : MonoBehaviour
    {
        public SpriteBoard boardView;
        Camera world;
        Round round;
        LevelData[] maps;
        int level;
        bool[] done;
        AudioSource speaker;
        AudioClip click,pick,drop,clear,freeze,hammer,colorClear,won,lost;

        int touch=-1;
        string clock="",moveText="";
        int oldSeconds=-1,oldMoves=-1;
        bool muted;
        AudioClip Tone(float f,float end,float duration){
            int count=(int)(duration*22050);
            var data=new float[count];
            for(int i=0;i<count;i++){
                float t=i/22050f,u=t/duration;
                data[i]=.19f*Mathf.Sin(2*Mathf.PI*t*(f+(end-f)*u*.5f))*Mathf.Min(1,t*120)*(1-u)*(1-u);
            }
            var soundClip=AudioClip.Create("Synth",count,1,22050,false);
            soundClip.SetData(data,0);return soundClip;
        }
        void Play(AudioClip clip,float volume){
            if(!muted&&clip!=null)speaker.PlayOneShot(clip,volume);
        }
        void Click()=>Play(click,.4f);
        void Awake(){
            world=GetComponent<Camera>();
            if(!GetComponent<AudioListener>())gameObject.AddComponent<AudioListener>();
            speaker=gameObject.AddComponent<AudioSource>();speaker.playOnAwake=false;
            click=Resources.Load<AudioClip>("SFX/UI-click");
            pick=Resources.Load<AudioClip>("SFX/block-pickup");
            drop=Resources.Load<AudioClip>("SFX/block-drop-down");
            clear=Resources.Load<AudioClip>("SFX/block-out");
            freeze=Resources.Load<AudioClip>("SFX/freeze");
            hammer=Resources.Load<AudioClip>("SFX/break");
            colorClear=Resources.Load<AudioClip>("SFX/break-all");
            won=Resources.Load<AudioClip>("SFX/win");
            lost=Tone(290,100,.55f);
            QualitySettings.vSyncCount=0;Application.targetFrameRate=90;
            var files=Resources.LoadAll<TextAsset>("Levels");
            Array.Sort(files,(a,b)=>string.CompareOrdinal(a.name,b.name));
            if(files.Length==0)throw new InvalidOperationException("No JSON files in Resources/Levels");
            maps=Array.ConvertAll(files,file=>LevelData.FromJson(file.text,file.name));
            done=new bool[maps.Length];
            InitHud();
            Load(0);
            InitMenu();
            RefreshUI();
            #if UNITY_STANDALONE_WIN
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-slidePreview")>=0)StartCoroutine(Capture());
            #endif
        }
        #if UNITY_STANDALONE_WIN
        System.Collections.IEnumerator Capture(){
            Application.runInBackground=true;
            yield return new WaitForSecondsRealtime(1.4f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.persistentDataPath,"preview.png"));
            yield return new WaitForSecondsRealtime(.5f);
            Application.runInBackground=false;
        }
        #endif
        void OnDestroy(){
            StopMenu();
            if(lost)Destroy(lost);
        }
        void Load(int index){
            speaker.Stop();
            level=index;round=new Round(Puzzle.Create(maps[level]));
            touch=-1;
            hover=null;
            boardView.Bind(round);
            Resize();
            Counters();
        }
        void Counters(){
            int t=Mathf.CeilToInt((float)round.TimeLeft);
            if(t!=oldSeconds){clock=$"{t/60:00}:{t%60:00}";oldSeconds=t;}
            if(oldMoves!=round.Moves){oldMoves=round.Moves;moveText=oldMoves.ToString("00");}
        }
        void Toggle(){
            if(round.Won||round.Lost)return;
            round.Cancel();round.Paused=!round.Paused;touch=-1;
        }
        void OnApplicationFocus(bool focus){
            if(!focus&&!inMenu&&round!=null&&round.Started&&!round.Paused)Toggle();
        }
        Piece Pick(double x,double y){
            foreach(var p in round.Motor.Pieces){
                if(p.Fixed)continue;
                for(int k=0;k<p.DX.Length;k++){
                    double u=x-p.X-p.DX[k],v=y-p.Y-p.DY[k];
                    if(u>=0&&u<1&&v>=0&&v<1)return p;
                }
            }
            return null;
        }
        Piece hover;
        void Press(double x,double y){
            if(round.Busy)return;
            var p=Pick(x,y);
            if(p==null)return;
            if(round.Targeting.HasValue){
                bool all=round.Targeting==Booster.ColorClear;
                if(round.Break(p))Play(all ? colorClear : hammer,all ? .65f : .52f);
                return;
            }
            if(round.Grab(Array.IndexOf(round.Motor.Pieces,p),x,y))Play(pick,.58f);
        }
        void Update(){
            UpdateBackdrop();
            Resize();
            if(inMenu){MenuInput();return;}
            if(Input.GetKeyDown(KeyCode.R)){Load(level);Click();}
            if(Input.GetKeyDown(KeyCode.Escape)&&round.Targeting.HasValue){round.CancelTarget();Click();}
            else if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.Space)){Toggle();Click();}
            bool down=Input.GetMouseButtonDown(0),up=Input.GetMouseButtonUp(0);
            Vector2 point=Input.mousePosition;
            if(Input.touchCount>0||touch!=-1){
                down=up=false;bool found=false;
                for(int i=0;i<Input.touchCount;i++){
                    Touch t=Input.GetTouch(i);
                    if(touch==-1&&t.phase==TouchPhase.Began){touch=t.fingerId;down=true;}
                    if(t.fingerId!=touch)continue;
                    point=t.position;found=true;
                    if(t.phase==TouchPhase.Canceled){round.Cancel();touch=-1;}
                    if(t.phase==TouchPhase.Ended){up=true;touch=-1;}
                    break;
                }
                if(!found){touch=-1;round.Cancel();}
            }
            var cell=PointerCell(point);
            double x=cell.x,y=cell.y;
            if(down&&!HitsUI(point))Press(x,y);
            hover=round.Targeting.HasValue?Pick(x,y):null;
            var motor=round.Motor;
            if(motor.Held)motor.Aim(x,y);
            var exit=round.Leaving;bool wasOver=round.Won||round.Lost;
            bool releasing=motor.Settling||(up&&motor.Held);
            round.Tick(Time.unscaledDeltaTime);
            if(up&&motor.Held)round.Drop();
            // A drop can finish several frames later, once the block snaps to the grid.
            if(exit==null&&round.Leaving!=null)Play(clear,.45f);
            else if(releasing&&!motor.Settling&&!round.Lost)Play(drop,.88f);
            if(!wasOver&&round.Won){done[level]=true;Play(won,.66f);}
            if(!wasOver&&round.Lost)Play(lost,1);
            Counters();
        }
        Vector2 PointerCell(Vector2 point){
            var position=world.ScreenToWorldPoint(new Vector3(point.x,point.y,-world.transform.position.z));
            return boardView.ToGrid(position);
        }
        void LateUpdate(){
            RefreshUI();
            if(!inMenu)boardView.Present(hover);
        }
    }
}
