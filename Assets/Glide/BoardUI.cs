using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static GlideLab.LabSkin;

namespace GlideLab
{
    public sealed partial class SlideGame
    {
        const int PageSize=5;
        bool selecting,portrait;
        int cardPage,shownPage=-1;
        bool pagePortrait;
        static readonly Color Bg=Hex(0x211043),Rim=Hex(0x6D42BD),White=Hex(0xF5F8FF),Mint=Ink[0];
        static readonly string[] boostNames={"Đóng băng thời gian 10 giây","Phá một khối","Phá các khối cùng màu"};
        [Serializable] public class BoosterSlot {
            public Button button;
            [NonSerialized] public PointerFeedback feedback;
            public GameObject highlight;
            public Image badge;
            public Text count;
        }
        [Serializable] public class Layout {
            public GameObject hud,picker;
            public Button pause,retry,back,previous,next;
            public Text level,clock,cleared,tip,page;
            public Image bar;
            public BoosterSlot[] slots;
            public LevelCard template;
            [NonSerialized] public LevelCard[] cards=new LevelCard[PageSize];
        }
        [Header("Gameplay and selection")]
        public CanvasScaler scaler;
        public GraphicRaycaster raycaster;
        public Layout landscape,vertical;
        [Header("Pause and results")]
        public GameObject popup;
        public Text heading,caption,summary,actionText,pauseSound,pauseMotion;
        public Button action,select,menu;
        readonly List<RaycastResult> hits=new List<RaycastResult>();
        bool HitsUI(Vector2 at){
            hits.Clear();
            raycaster.Raycast(new PointerEventData(EventSystem.current){position=at},hits);
            return hits.Count!=0;
        }
        void InitHud(){
            foreach(var layout in new[]{landscape,vertical}){
                layout.pause.onClick.AddListener(()=>{Toggle();Click();});
                layout.retry.onClick.AddListener(()=>{Load(level);Click();});
                layout.back.onClick.AddListener(()=>{OpenMenu();Click();});
                layout.previous.onClick.AddListener(()=>{cardPage--;Click();});
                layout.next.onClick.AddListener(()=>{cardPage++;Click();});
                for(int i=0;i<layout.slots.Length;i++){
                    var kind=(Booster)i;
                    layout.slots[i].feedback=layout.slots[i].button.GetComponent<PointerFeedback>();
                    layout.slots[i].button.onClick.AddListener(()=>{
                        if(!round.Boost(kind))return;
                        if(kind==Booster.Freeze)Play(freeze,.56f);
                        else Click();
                    });
                }
            }
            menu.onClick.AddListener(()=>{OpenMenu();Click();});
            select.onClick.AddListener(PlayFromMenu);
            action.onClick.AddListener(()=>{
                if(round.Paused)Toggle();
                else Load(round.Won?(level+1)%maps.Length:level);
                Click();
            });
            pauseSound.GetComponentInParent<Button>(true).onClick.AddListener(ToggleSound);
            pauseMotion.GetComponentInParent<Button>(true).onClick.AddListener(ToggleMotion);
        }
        int lastWidth,lastHeight;
        bool wasHome;
        void Resize(){
            bool start=inMenu&&!selecting;
            if(lastWidth==Screen.width&&lastHeight==Screen.height&&wasHome==start)return;
            lastWidth=Screen.width;lastHeight=Screen.height;wasHome=start;
            portrait=Screen.width<=Screen.height;
            float width=start||portrait?650:1200;
            float height=start?734:portrait?980:720;
            float scale=Mathf.Max(.01f,Mathf.Min(Screen.width/width,Screen.height/height));
            scaler.scaleFactor=scale;
            world.orthographicSize=Screen.height/(2*scale*SpriteBoard.Pixels);
            boardView.transform.localPosition=Vector3.up*((portrait?32:10)/SpriteBoard.Pixels);
        }
        void Page(Layout ui){
            if(shownPage==cardPage&&pagePortrait==portrait)return;
            shownPage=cardPage;pagePortrait=portrait;
            int first=PageSize*cardPage,count=Math.Min(PageSize,maps.Length-first);
            int pages=(maps.Length+PageSize-1)/PageSize;
            for(int i=0;i<PageSize;i++){
                int index=first+i;
                var card=ui.cards[i];
                if(i>=count){
                    if(card)card.gameObject.SetActive(false);
                    continue;
                }
                if(!card)card=ui.cards[i]=Instantiate(ui.template,ui.template.transform.parent);
                int columns=portrait?(i<3?Math.Min(3,count):count-3):count;
                float x=((portrait?i%3:i)-(columns-1)*.5f)*(portrait?208:212);
                float y=portrait?(i<3?124:-171):-49;
                card.Bind(index,maps[index],done[index],new Vector2(x,y),()=>Choose(index));
            }
            ui.previous.gameObject.SetActive(cardPage>0);
            ui.next.gameObject.SetActive(cardPage+1<pages);
            ui.page.gameObject.SetActive(pages>1);
            ui.page.text=$"{cardPage+1} / {pages}";
        }
        static void Badge(Image badge,Text label,bool on){
            badge.color=on?Mint:Rim;label.color=on?Bg:White;label.text=on?"Bật":"Tắt";
        }
        void RefreshUI(){
            Resize();
            RefreshBackdrop();
            home.SetActive(inMenu&&!settings&&!selecting);
            options.SetActive(inMenu&&settings);
            landscape.picker.SetActive(selecting&&!portrait);
            vertical.picker.SetActive(selecting&&portrait);
            landscape.hud.SetActive(!inMenu&&!portrait);
            vertical.hud.SetActive(!inMenu&&portrait);
            boardView.gameObject.SetActive(!inMenu);
            bool modal=!inMenu&&(round.Paused||round.Won||round.Lost);
            popup.SetActive(modal);
            var ui=portrait?vertical:landscape;
            if(selecting)Page(ui);else shownPage=-1;
            if(settings){Badge(audioBadge,audioText,!muted);Badge(motionBadge,motionText,motion);}
            if(inMenu)return;
            Hud(ui);
            if(modal)Overlay();
        }
        int hudLevel=-1,hudCleared=-1,hudMoves=-1;
        Layout previousHud;
        string movesLabel;
        void Hud(Layout ui){
            if(previousHud!=ui||hudLevel!=level){
                ui.level.text=$"Level {level+1:00}";
                hudLevel=level;previousHud=ui;hudCleared=-1;
            }
            if(hudMoves!=round.Moves){
                hudMoves=round.Moves;movesLabel=moveText+" lượt kéo";
            }
            string tip=round.Started?movesLabel:round.Board.Tip;
            for(int i=0;i<3;i++){
                var slot=ui.slots[i];
                var kind=(Booster)i;
                bool used=round.Used(kind);
                slot.button.interactable=!used&&round.CanBoost;
                slot.highlight.SetActive(round.Targeting==kind);
                slot.count.text=used?"0":"1";
                slot.badge.color=used?Rim:Hex(0x54CB30);
                if(!used&&slot.feedback.Hovered)tip=boostNames[i];
            }
            bool frozen=round.FreezeLeft>0;
            Color ice=Hex(0x7DF3FF);
            ui.clock.text=clock;
            ui.clock.color=frozen?ice:round.TimeLeft<=10?Ink[2]:White;
            float fraction=Mathf.Clamp01((float)round.TimeLeft/round.Board.Seconds);
            if(ui.bar.rectTransform.anchorMax.x!=fraction)ui.bar.rectTransform.anchorMax=new Vector2(fraction,1);
            ui.bar.color=frozen?ice:round.TimeLeft<=10?Ink[2]:Hex(0x95EE36);
            if(ui.cleared&&hudCleared!=round.Cleared){
                hudCleared=round.Cleared;
                ui.cleared.text=$"Đã dọn   {round.Cleared} / {round.Board.Gates.Length}";
            }
            if(round.Targeting.HasValue)tip=round.Targeting==Booster.Hammer?
                "Chọn một khối để phá · Bấm lại búa để hủy":"Chọn một khối để phá cả màu · Bấm lại để hủy";
            if(frozen)tip="Đóng băng "+Math.Ceiling(round.FreezeLeft)+"s  ·  "+tip;
            ui.tip.text=tip;
        }
        void Overlay(){
            caption.text=$"MÀN {level+1:00}  /  {round.Board.Title}";
            bool end=level==maps.Length-1;
            heading.text=round.Paused?"Tạm dừng":round.Lost?"Hết giờ":end&&Array.TrueForAll(done,x=>x)?"Hoàn tất!":"Qua màn!";
            summary.text=$"{round.Moves} lượt kéo   /   {round.Cleared} khối đã dọn";
            pauseSound.transform.parent.gameObject.SetActive(round.Paused);
            pauseMotion.transform.parent.gameObject.SetActive(round.Paused);
            pauseSound.text=muted?"Âm tắt":"Âm bật";pauseSound.color=muted?White:Mint;
            pauseMotion.text=motion?"Nền bật":"Nền tắt";pauseMotion.color=motion?Mint:White;
            actionText.text=round.Paused?"Tiếp tục":round.Lost?"Thử lại":end?"Về màn 01":"Màn tiếp theo";
        }
    }
}
