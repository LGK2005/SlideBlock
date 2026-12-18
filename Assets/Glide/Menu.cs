using UnityEngine;
using UnityEngine.Video;
using UnityEngine.UI;
using static GlideLab.LabSkin;

namespace GlideLab
{
    public sealed partial class SlideGame
    {
        bool inMenu,settings,motion;
        [Header("Menu")]
        public GameObject home,options;
        public Button playButton,settingsButton,audioButton,motionButton,backButton;
        public Image audioBadge,motionBadge;
        public Text audioText,motionText;
        public RawImage video;
        public Image dimmer;
        VideoPlayer background;
        long lastVideoFrame;
        double nextVideoCheck;
        const string SoundKey="SlideBlock.Sound",MotionKey="SlideBlock.Motion";
        void InitMenu(){
            playButton.onClick.AddListener(PlayFromMenu);
            settingsButton.onClick.AddListener(()=>{settings=true;Click();});
            backButton.onClick.AddListener(CloseSettings);
            audioButton.onClick.AddListener(ToggleSound);
            motionButton.onClick.AddListener(ToggleMotion);
            muted=PlayerPrefs.GetInt(SoundKey,1)==0;
            motion=PlayerPrefs.GetInt(MotionKey,1)!=0;
            background=gameObject.AddComponent<VideoPlayer>();
            background.playOnAwake=false;
            background.source=VideoSource.Url;
            background.url=Application.streamingAssetsPath+"/bg-loop-video.mp4";
            background.renderMode=VideoRenderMode.APIOnly;
            background.audioOutputMode=VideoAudioOutputMode.None;
            background.isLooping=true;
            background.waitForFirstFrame=true;
            OpenMenu();
        }
        void OpenMenu(){
            bool entering=!inMenu;
            if(entering)speaker.Stop();
            touch=-1;inMenu=true;settings=false;selecting=false;
            // Reopen the decoder after gameplay, but keep the loop running between menu pages.
            if(entering&&(motion||background.frame<0))StartBackdrop();
        }
        void StartBackdrop(){
            background.Stop();
            background.Play();
            lastVideoFrame=-1;
            nextVideoCheck=Time.realtimeSinceStartupAsDouble+2;
        }
        void UpdateBackdrop(){
            // Play can finish preparing after the user has already left the menu.
            if(!inMenu||!motion){
                if(background.isPlaying&&background.frame>=0)background.Pause();
                return;
            }
            if(Time.realtimeSinceStartupAsDouble<nextVideoCheck)return;
            long frame=background.frame;
            // A stalled decoder can still report isPlaying.
            if(frame==lastVideoFrame){
                StartBackdrop();
                if(frame<0)nextVideoCheck+=3; // Allow extra time for a cold decoder.
                return;
            }
            lastVideoFrame=frame;
            nextVideoCheck=Time.realtimeSinceStartupAsDouble+1.5;
        }
        void StopMenu(){
            if(background!=null)background.Stop();
        }
        void PlayFromMenu(){
            OpenMenu();selecting=true;cardPage=level/PageSize;Click();
        }
        void Choose(int index){
            selecting=false;inMenu=false;settings=false;touch=-1;
            background.Pause();
            Load(index);
            Click();
        }
        void ToggleMotion(){
            motion=!motion;
            PlayerPrefs.SetInt(MotionKey,motion?1:0);PlayerPrefs.Save();
            if(inMenu&&motion)StartBackdrop();else background.Pause();
            Click();
        }
        void ToggleSound(){
            muted=!muted;
            PlayerPrefs.SetInt(SoundKey,muted?0:1);PlayerPrefs.Save();
            if(muted)speaker.Stop();else Click();
        }
        void CloseSettings(){settings=false;Click();}
        void MenuInput(){
            if(Input.GetKeyDown(KeyCode.Escape)){
                if(selecting){OpenMenu();Click();}
                else if(settings)CloseSettings();
            }else if(!selecting&&!settings&&(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter))){
                PlayFromMenu();
            }
        }
        void RefreshBackdrop(){
            var frame=background.texture;
            video.enabled=frame!=null;
            if(frame!=null){
                video.texture=frame;
                float ratio=(float)Screen.width*frame.height/(Screen.height*frame.width);
                float w=Mathf.Min(1,ratio),h=Mathf.Min(1,1/ratio);
                video.uvRect=new Rect((1-w)/2,(1-h)/2,w,h);
            }
            dimmer.color=!inMenu?Alpha(Hex(0x361163),.86f):
                Alpha(Hex(0x18082F),selecting?.80f:settings?.68f:.43f);
        }
    }
}
