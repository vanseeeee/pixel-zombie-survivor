using UnityEngine;

namespace PixelZombieSurvivor.Core
{
    internal static class FieldArt
    {
        private static readonly Sprite[] sprites=new Sprite[32];
        internal static Sprite Get(int id)
        {
            if(!sprites[id])
                sprites[id]=Sprite.Create(Resources.Load<Texture2D>("Field"),
                    new Rect(id%8*32,96-id/8*32,32,32),Vector2.one*.5f,24,0,SpriteMeshType.FullRect);
            return sprites[id];
        }
    }
}
