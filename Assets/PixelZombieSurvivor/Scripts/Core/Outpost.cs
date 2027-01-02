using System.Collections.Generic;
using UnityEngine;

namespace PixelZombieSurvivor.Core
{
    // One decor layer owned by NightBase. The sector switch hides it as a unit.
    internal sealed class Outpost
    {
        private static readonly Dictionary<RectInt, Sprite> cache = new Dictionary<RectInt, Sprite>();
        private readonly GameObject yard = new GameObject("Motor pool");
        internal bool Visible => yard.activeInHierarchy;
        private readonly NightBase scene;
        private readonly SpriteRenderer[] lamps = new SpriteRenderer[8];
        private readonly SpriteRenderer[] glow = new SpriteRenderer[8];
        private readonly SpriteRenderer[] beams = new SpriteRenderer[2];
        private readonly SpriteRenderer[] flames = new SpriteRenderer[2];
        private readonly SpriteRenderer[] firelight = new SpriteRenderer[2];
        private readonly Sprite[] frames = new Sprite[4];
        private readonly SpriteRenderer window, power;
        private static readonly Color amber = new Color(1,.51f,.13f);

        internal static Sprite Cut(int x,int y,int w,int h)
        {
            var key = new RectInt(x,y,w,h);
            if(!cache.TryGetValue(key,out var sprite) || !sprite)
            {
                sprite = Sprite.Create(Resources.Load<Texture2D>("Outpost"),new Rect(x,512-y-h,w,h),
                    Vector2.one*.5f,24,0,SpriteMeshType.FullRect);
                cache[key] = sprite;
            }
            return sprite;
        }

        private SpriteRenderer Place(string label,Sprite sprite,float x,float y,int order)
        {
            var r = scene.Put(label,sprite,x,y,order);
            r.transform.SetParent(yard.transform,true);
            return r;
        }

        private SpriteRenderer Light(float x,float y,float size)
        {
            var r = Place("Light spill",Cut(0,192,128,128),x,y,-3);
            r.transform.localScale = Vector3.one*size;
            return r;
        }

        internal Outpost(NightBase owner)
        {
            scene = owner;
            yard.transform.SetParent(scene.transform,false);
            PaintYard();
            Place("Guard post",Cut(0,96,96,96),-6.55f,8.52f,-13);
            window = Light(-7,8.23f,1.34f);
            Place("Patrol truck",Cut(0,0,144,96),-14.2f,-7.42f,-10);
            Place("Tracked carrier",Cut(144,0,144,96),14.45f,6.83f,-13);
            Place("North freight",Cut(288,0,112,80),-14.7f,7.63f,-14);
            Place("South freight",Cut(400,0,112,80),15.08f,-7.54f,-14);
            Place("Cable",Cut(256,96,96,64),12.92f,2.38f,-32);
            Place("Power unit",Cut(192,96,64,64),15.25f,3.54f,-14);
            power = Light(15.25f,3.18f,.89f);
            Place("Broken barrier",Cut(96,96,96,48),-15.53f,4.78f,-12);
            Place("Broken barrier",Cut(96,96,96,48),11.47f,-7.23f,-12).flipX = true;
            Place("Drum",Cut(352,96,48,48),-16.72f,5.08f,-11);
            Place("Drum",Cut(352,96,48,48),16.7f,-5.7f,-11);

            for(int i=0;i<frames.Length;i++) frames[i]=Cut(384+i*32,144,32,48);
            for(int i=0;i<2;i++)
            {
                int side = i*2-1;
                float x = side*16.17f, y = -side*2.08f;
                Place("Burn barrel",Cut(352,96,48,48),x,y,-11);
                flames[i] = Place("Flames",frames[i],x,y+1.23f,-9);
                firelight[i] = Light(x,y+.74f,1.91f);
                beams[i] = Place("Searchlight",Cut(128,192,128,192),0,0,-28);
            }
            for(int i=0;i<lamps.Length;i++)
            {
                float a = (i+.5f)*Mathf.PI/4;
                float x = 4.12f*Mathf.Cos(a), y = 3.42f*Mathf.Sin(a);
                lamps[i] = Place("Inset lamp",Cut(424,96,16,16),x,y,-31);
                glow[i] = Light(x,y,.38f);
            }
        }

        private void PaintYard()
        {
            var dirt = Cut(384,432,128,80);
            var grass = Cut(440,96,48,48);
            var rubble = Cut(448,256,64,64);
            for(int side=-1;side<=1;side+=2)
            {
                var bay = Place("Bay lines",Cut(256,320,192,112),side*13.36f,side*6.38f,-46);
                bay.flipY = side<0;
                Place("Bay number",Cut(448,384,64,48),side*8.14f,side*5.25f,-46);
                Place("Direction",Cut(448,320,64,64),side*6.13f,-side*5.3f,-46).flipY = side<0;
                Place("Oil",dirt,side*10.86f,side*2.32f,-44).flipX = side>0;
                Place("Ruts",Cut(0,320,128,192),side*11,side*4.04f,-45)
                    .transform.rotation = Quaternion.Euler(0,0,32);
                Place("Drain",Cut(384,256,64,48),side*13.05f,-side*2,-42);
                Place("Gravel",rubble,side*13.53f,-side*5.95f,-38);
                Place("Gravel",rubble,side*16.32f,side*1.14f,-38).flipY = true;
                Place("Tuft",grass,side*13.97f,-side*5.5f,-8);
                Place("Tuft",grass,side*16.83f,side*.35f,-8).flipX = true;
                Place("Tuft",grass,side*8.96f,-side*7.9f,-8);
                Place("Spill",Cut(256,256,128,64),side*14.23f,-side*3.85f,-43);
                for(int i=0;i<4;i++)
                    Place("Lane dash",Cut(256,432,128,80),side*(5.72f+i*3.33f),-.78f,-46)
                        .transform.rotation = Quaternion.Euler(0,0,90);
                for(int i=0;i<2;i++)
                    Place("Lane dash",Cut(256,432,128,80),0,side*(5.3f+i*3.33f),-46);
            }
        }

        internal void Animate(float t,bool onBase,bool detailed,bool dark,float day)
        {
            if(yard.activeSelf!=onBase) yard.SetActive(onBase);
            if(!onBase) return;
            bool powered = !dark && detailed;
            float strength = powered ? 1-.64f*day : 0;
            window.color = new Color(1,.49f,.11f,.54f*strength);
            power.color = new Color(.07f,.93f,1,.46f*strength);
            for(int i=0;i<2;i++)
            {
                int side = i*2-1;
                var beam = beams[i];
                beam.enabled = powered;
                if(powered)
                {
                    var q = Quaternion.Euler(0,0,side*(33+23*Mathf.Sin(.43f*t+i*2)));
                    var origin = new Vector3(side*4.15f,8.43f);
                    beam.transform.SetPositionAndRotation(origin+q*(Vector3.down*4),q);
                    beam.color = new Color(1,1,1,.86f*strength);
                }
                int frame = ((int)(t*9)+i*2)%frames.Length;
                if(flames[i].sprite!=frames[frame]) flames[i].sprite = frames[frame];
                firelight[i].enabled = detailed;
                firelight[i].color = new Color(1,.32f,.043f,.62f+.09f*Mathf.Sin(21*t+i));
            }
            for(int i=0;i<lamps.Length;i++)
            {
                float pulse = .5f+.5f*Mathf.Cos(3*t+(i%2)*Mathf.PI);
                lamps[i].color = Color.white*(dark?.3f:.69f+.31f*pulse);
                glow[i].enabled = powered;
                glow[i].color = new Color(amber.r,amber.g,amber.b,strength*(.22f+.4f*pulse));
            }
        }
    }
}
