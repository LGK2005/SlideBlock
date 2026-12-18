using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static GlideLab.LabSkin;

namespace GlideLab
{
    public sealed class LevelCard : MonoBehaviour
    {
        public Button button;
        public Text number,title,dimensions;
        public Image cell;
        readonly List<Image> cells=new List<Image>();
        public void Bind(int index,LevelData data,bool done,Vector2 position,UnityAction choose){
            gameObject.SetActive(false);
            ((RectTransform)transform).anchoredPosition=position;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(choose);
            var grid=data.grid;
            int w=grid[0].Length,h=grid.Length;
            number.text=(index+1).ToString("00");
            title.text=data.title;
            dimensions.text=(done?"Đã qua · ":"")+w+" × "+h;
            dimensions.color=done?Hex(0xC6FF78):Hex(0xDFCBFF);
            float cw=130f/w,ch=130f/h;
            while(cells.Count<w*h)cells.Add(Instantiate(cell,cell.transform.parent));
            for(int i=0;i<cells.Count;i++){
                var image=cells[i];
                image.gameObject.SetActive(i<w*h);
                if(i>=w*h)continue;
                int x=i%w,y=i/w;
                char id=grid[y][x];
                image.color=id=='.'?Hex(0x392369):id=='#'?Hex(0x756997):Ink[(id-'A')%Piece.PaletteSize];
                image.rectTransform.anchoredPosition=new Vector2(6+x*cw,-6-y*ch);
                image.rectTransform.sizeDelta=new Vector2(cw-1.5f,ch-1.5f);
            }
            gameObject.SetActive(true);
        }
    }
}
