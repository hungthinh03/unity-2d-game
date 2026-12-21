using NordicPlatformer.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace NordicPlatformer.World.Midgard
{
    public sealed class MidgardMerchant : MonoBehaviour
    {
        public MidgardRun run;
        private GameObject panel;
        private Text balance;
        private Button shieldButton, axeButton;
        private bool gifted, upgraded;
        public bool IsOpen => panel != null && panel.activeSelf;
        private void Start()
        {
            if (run == null || run.status == null || run.result == null) return;
            var canvas=run.status.GetComponentInParent<Canvas>();
            panel=new GameObject("MidgardMerchantShop",typeof(RectTransform),typeof(Image));panel.transform.SetParent(canvas.transform,false);
            var r=(RectTransform)panel.transform;r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.sizeDelta=new Vector2(680,460);
            panel.GetComponent<Image>().color=new Color(.07f,.16f,.14f,.98f);
            Label("THỢ RÈN MIDGARD",new Vector2(0,170),30);
            balance=Label("",new Vector2(0,115),22);
            shieldButton=Button("KHIÊN · LẦN ĐẦU MIỄN PHÍ",new Vector2(0,50),()=>BuyShield());
            axeButton=Button("RÌU CƯỜNG HÓA · 30 XU",new Vector2(0,-20),()=>BuyAxe());
            Button("ĐÓNG · TIẾP TỤC",new Vector2(0,-130),Close);panel.SetActive(false);
        }
        public void Open()
        {
            if(panel==null || run.session.State!=NordicPlatformer.Core.SessionState.Playing)return;
            panel.SetActive(true);run.session.Input.SetGameplayEnabled(false);Refresh();
        }
        public void Close() { if(panel==null)return;panel.SetActive(false);if(run.session.State==NordicPlatformer.Core.SessionState.Playing)run.session.Input.SetGameplayEnabled(true); }
        private void Update() { if(IsOpen && run.session.State!=NordicPlatformer.Core.SessionState.Playing)Close(); }
        public bool BuyShield()
        {
            if(!IsOpen || run.health.Shielded)return false;
            if(gifted && !run.session.TrySpendCoins(20)){balance.text="Chưa đủ 20 xu để mua khiên";return false;}
            gifted=true;run.health.GiveShield();Refresh();return true;
        }
        public bool BuyAxe()
        {
            if(!IsOpen || upgraded)return false;
            if(!run.session.TrySpendCoins(30)){balance.text="Chưa đủ 30 xu để cường hóa rìu";return false;}
            upgraded=true;run.health.GetComponent<PlayerAttack>().UpgradeAxe();Refresh();return true;
        }
        private void Refresh()
        {
            balance.text="Túi xu: "+run.session.Coins+" · Khiên đỡ một đòn đánh";
            shieldButton.interactable=!run.health.Shielded;shieldButton.GetComponentInChildren<Text>().text=run.health.Shielded?"ĐANG CÓ KHIÊN":gifted?"KHIÊN · 20 XU":"KHIÊN · LẦN ĐẦU MIỄN PHÍ";
            axeButton.interactable=!upgraded;axeButton.GetComponentInChildren<Text>().text=upgraded?"RÌU ĐÃ CƯỜNG HÓA":"RÌU CƯỜNG HÓA · 30 XU";
        }
        private Text Label(string content,Vector2 at,int size)
        {
            var go=new GameObject("Label",typeof(RectTransform),typeof(Text));go.transform.SetParent(panel.transform,false);
            var r=(RectTransform)go.transform;r.anchoredPosition=at;r.sizeDelta=new Vector2(620,60);
            var t=go.GetComponent<Text>();t.font=run.result.font;t.fontSize=size;t.alignment=TextAnchor.MiddleCenter;t.text=content;t.color=new Color(1,.91f,.69f);t.raycastTarget=false;return t;
        }
        private Button Button(string title,Vector2 at,UnityEngine.Events.UnityAction action)
        {
            var go=new GameObject(title,typeof(RectTransform),typeof(Image),typeof(Button));go.transform.SetParent(panel.transform,false);
            var r=(RectTransform)go.transform;r.anchoredPosition=at;r.sizeDelta=new Vector2(540,56);go.GetComponent<Image>().color=new Color(.22f,.38f,.27f);
            var b=go.GetComponent<Button>();b.onClick.AddListener(action);var t=Label(title,Vector2.zero,22);t.transform.SetParent(go.transform,false);return b;
        }
    }
}
