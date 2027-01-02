using PixelZombieSurvivor.Data;
using UnityEngine;

namespace PixelZombieSurvivor.Core
{
    // One cached set of frames per role and costume. Scaled at the same density as the player.
    internal sealed class HordeArt
    {
        private static Texture2D texture;
        private static readonly HordeArt[] rows=new HordeArt[16];
        private static readonly Sprite[] cues=new Sprite[4];

        internal readonly Sprite[] Walk=new Sprite[8];
        internal readonly Sprite[] Attack=new Sprite[6];
        internal readonly Sprite[] Fall=new Sprite[4];
        internal readonly Sprite[] Rise=new Sprite[2];

        private static Sprite Cut(int x,int y,int w,int h)
        {
            if(!texture) texture=Resources.Load<Texture2D>("Horde");
            return Sprite.Create(texture,new Rect(x,texture.height-y-h,w,h),Vector2.one*.5f,
                24,0,SpriteMeshType.FullRect);
        }

        private HordeArt(int row)
        {
            int x=0;
            void Load(Sprite[] frames)
            {
                for(int i=0;i<frames.Length;i++,x+=48) frames[i]=Cut(x,row*48,48,48);
            }
            Load(Walk);
            Load(Attack);
            Load(Fall);
            Load(Rise);
        }

        internal static HordeArt Get(ZombieRole role,int variant)
        {
            if(role==ZombieRole.Custom) return null;
            int row=((int)role-1)*2+variant;
            if(rows[row]==null || !rows[row].Walk[0]) rows[row]=new HordeArt(row);
            return rows[row];
        }

        internal enum Cue { Boundary, Timer, Dig, Aim }
        internal static Sprite Signal(Cue kind)
        {
            int i=(int)kind;
            if(!cues[i]) cues[i]=kind==Cue.Aim ? Cut(0,896,256,32) : Cut(i*128,768,128,128);
            return cues[i];
        }
    }
}
