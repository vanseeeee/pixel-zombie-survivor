using PixelZombieSurvivor.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PixelZombieSurvivor.UI
{
    public sealed partial class HudController
    {
        private RectTransform status;
        private Image reloadFill;
        private GameObject reloadTrack;
        private Font combatFont;
        private Sprite panelSkin;
        private readonly Image[] perkIcons=new Image[30];
        private readonly Text[] perkLevels=new Text[30];

        private void Style(Text label, int size)
        {
            if(!combatFont) combatFont=Resources.Load<Font>("OutpostGrid");
            if(!combatFont) return;
            label.font=combatFont;
            label.fontSize=size;
            label.resizeTextForBestFit=true;
            label.resizeTextMinSize=12;
            label.resizeTextMaxSize=size;
            label.horizontalOverflow=HorizontalWrapMode.Wrap;
            label.verticalOverflow=VerticalWrapMode.Truncate;
        }
        private Image weaponIcon, rotatingCoin, skull;
        private Camera hudCamera;
        private float cachedBossHp=-1;
        private int cachedPhase=-1;

        private static void Place(Graphic item,float x,float y,float width,float height)
        {
            UIFactory.Anchor(item.rectTransform,Vector2.up,Vector2.up,new Vector2(x,-y),new Vector2(width,height));
        }

        private Image Frame(string label,Vector2 anchor,float x,float y,float w,float h)
        {
            Image panel=UIFactory.CreatePanel(label,transform,new Color(.052f,.066f,.11f,.96f));
            UIFactory.Anchor(panel.rectTransform,anchor,anchor,new Vector2(x,y),new Vector2(w,h));
            if(!panelSkin)
                panelSkin=Sprite.Create(Resources.Load<Texture2D>("Mutants"),new Rect(0,152,40,40),
                    Vector2.one*.5f,100,0,SpriteMeshType.FullRect,new Vector4(12,12,12,12));
            panel.sprite=panelSkin;
            panel.type=Image.Type.Sliced;
            panel.color=Color.white;
            var shadow=panel.gameObject.AddComponent<Shadow>();
            shadow.effectColor=new Color(0,0,0,.62f);
            shadow.effectDistance=new Vector2(0,-4);
            return panel;
        }

        private static Image Icon(Image panel,int id,float x,float y,float size)
        {
            var icon=UIFactory.CreateImage("Icon",panel.transform,NightBase.Cut(192+id*16,496,16,16),Color.white);
            Place(icon,x,y,size,size);
            return icon;
        }

        private static Image Meter(Image panel,float x,float y,float w,float h,Color color)
        {
            var bg=UIFactory.CreatePanel("Track",panel.transform,Color.black);
            Place(bg,x,y,w,h);
            var fill=UIFactory.CreateImage("Value",bg.transform,RuntimeSprites.White,color,false);
            UIFactory.Stretch(fill.rectTransform,2,2,2,2);
            fill.type=Image.Type.Filled;
            fill.fillMethod=Image.FillMethod.Horizontal;
            fill.fillOrigin=0;
            return fill;
        }

        private void BuildHealthPanel()
        {
            var panel=Frame("HealthPanel",Vector2.up,24,-22,342,83);
            Icon(panel,0,9,5,36);
            Icon(panel,1,13,44,28);
            healthFill=Meter(panel,51,10,278,30,UiTheme.Health);
            shieldFill=Meter(panel,51,48,210,19,ShieldColor);
            healthText=UIFactory.CreateText("HP",panel.transform,"",20,UiTheme.Text,TextAnchor.MiddleCenter);
            Place(healthText,51,9,278,31);
            shieldText=UIFactory.CreateText("Shield",panel.transform,"",13,UiTheme.Text,TextAnchor.MiddleCenter);
            Place(shieldText,51,47,210,20);
            Style(healthText,24);
            Style(shieldText,14);
        }

        private void BuildWavePanel()
        {
            var panel=Frame("WavePanel",new Vector2(.5f,1),0,-14,316,78);
            waveTitle=UIFactory.CreateText("Title",panel.transform,"",24,UiTheme.Gold,TextAnchor.MiddleCenter);
            Place(waveTitle,0,5,316,34);
            skull=Icon(panel,3,96,42,26);
            remainingText=UIFactory.CreateText("Remaining",panel.transform,"",18,UiTheme.Text,TextAnchor.MiddleCenter);
            Place(remainingText,10,39,296,32);
            Style(waveTitle,30);
            Style(remainingText,23);
        }

        private void BuildCoinPanel()
        {
            var panel=Frame("CoinPanel",Vector2.one,-24,-22,190,54);
            rotatingCoin=Icon(panel,2,10,8,38);
            rotatingCoin.rectTransform.pivot=Vector2.one*.5f;
            rotatingCoin.rectTransform.anchoredPosition=new Vector2(29,-27);
            coinsText=UIFactory.CreateText("Balance",panel.transform,"",24,UiTheme.Text,TextAnchor.MiddleRight);
            Place(coinsText,48,6,126,42);
            Style(coinsText,28);
        }

        private void BuildWeaponPanel()
        {
            var panel=Frame("WeaponPanel",Vector2.right,-24,24,342,91);
            weaponIcon=UIFactory.CreateImage("Weapon",panel.transform,null,Color.white);
            Place(weaponIcon,7,5,144,74);
            weaponNameText=UIFactory.CreateText("Name",panel.transform,"",14,UiTheme.Gold);
            Place(weaponNameText,158,7,182,21);
            ammoText=UIFactory.CreateText("Ammo",panel.transform,"",28,UiTheme.Text);
            Place(ammoText,158,27,170,36);
            Style(ammoText,28);
            reloadText=UIFactory.CreateText("Reload",panel.transform,"",12,UiTheme.Muted);
            Place(reloadText,158,63,182,19);
            inventoryText=UIFactory.CreateText("Slots",panel.transform,"",12,UiTheme.Muted,TextAnchor.MiddleRight);
            Place(inventoryText,-112,-38,452,34);
        }

        private void BuildDashPanel()
        {
            hudCamera=Camera.main;
            var panel=UIFactory.CreatePanel("DashPanel",transform,UiTheme.Panel);
            status=panel.rectTransform;
            status.sizeDelta=new Vector2(72,12);
            dashFill=Meter(panel,0,0,72,12,UiTheme.Gold);
            reloadFill=Meter(panel,0,12,72,9,ShieldColor);
            reloadTrack=reloadFill.transform.parent.gameObject;
            reloadTrack.SetActive(false);
        }

        private void RefreshDash()
        {
            if (!status || !hudCamera || !player || !weapons) return;
            status.position=hudCamera.WorldToScreenPoint(player.transform.position+Vector3.down*1.09f);
            dashFill.fillAmount=playerController ? playerController.DashReady01 : 1;
            dashFill.color=playerController && playerController.IsSlowed ? Color.cyan : UiTheme.Gold;
            if(reloadTrack.activeSelf!=weapons.IsReloading) reloadTrack.SetActive(weapons.IsReloading);
            if(weapons.IsReloading) reloadFill.fillAmount=weapons.ReloadProgress;
            rotatingCoin.rectTransform.localScale=new Vector3(.25f+.75f*Mathf.Abs(Mathf.Cos(Time.time*2)),1,1);
        }
    }
}
