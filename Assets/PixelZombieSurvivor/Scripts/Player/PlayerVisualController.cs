using PixelZombieSurvivor.Core;
using PixelZombieSurvivor.Combat;
using UnityEngine;

namespace PixelZombieSurvivor.Player
{
    /// <summary>
    /// Swaps idle/walk animation clips based on the player's actual velocity. It is
    /// intentionally separate from PlayerController: movement and presentation can
    /// evolve independently.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerVisualController : MonoBehaviour
    {
        [Header("Animation")]
        [SerializeField] private SpriteAnimator animator;
        [SerializeField] private Sprite[] idleFrames;
        [SerializeField] private Sprite[] walkFrames;
        [SerializeField, Min(0.5f)] private float idleFps = 3f;
        [SerializeField, Min(0.5f)] private float walkFps = 10f;
        [SerializeField, Min(0f)] private float walkVelocityThreshold = 0.05f;

        private Rigidbody2D body;
        private PlayerController movement;
        private PlayerWeaponController weapons;
        private PlayerHealth health;
        private SpriteRenderer soldier;
        private Sprite[] runFrames, dashFrames;
        private float fellAt=-1, nextTrace;

        private static Sprite[] Frames(int first,int count)
        {
            var result=new Sprite[count];
            for(int i=0;i<count;i++)
            {
                int frame=first+i;
                result[i]=NightBase.Detail(frame%10*48,368+frame/10*48,48,48);
            }
            return result;
        }

        private void Awake()
        {
            body=GetComponent<Rigidbody2D>();
            movement=GetComponent<PlayerController>();
            weapons=GetComponent<PlayerWeaponController>();
            health=GetComponent<PlayerHealth>();
            soldier=GetComponent<SpriteRenderer>();
            if(!animator) animator=GetComponent<SpriteAnimator>();
        }

        private void Start()
        {
            idleFrames=Frames(0,2);
            walkFrames=Frames(2,8);
            runFrames=Frames(12,8);
            dashFrames=Frames(20,3);
            animator.Configure(idleFrames,idleFps,true);
            var shadow=transform.Find("Shadow");
            if(shadow)
            {
                shadow.localPosition=Vector3.down*.81f;
                shadow.localScale=new Vector3(.43f,.24f,1);
                var view=shadow.GetComponent<SpriteRenderer>();
                view.sprite=NightBase.Detail(368,264,96,48);
                view.color=Color.white;
            }
        }

        private void LateUpdate()
        {
            if(!health.IsAlive)
            {
                if(fellAt<0) fellAt=Time.unscaledTime;
                animator.Pause();
                int frame=Mathf.Min(4,(int)((Time.unscaledTime-fellAt)*13));
                soldier.sprite=NightBase.Detail((5+frame)*48,464,48,48);
                return;
            }
            float speed=body.linearVelocity.magnitude;
            if(movement.IsDashing) animator.Configure(dashFrames,19,true);
            else if(speed>4.65f) animator.Configure(runFrames,walkFps*1.35f,true);
            else if(speed>walkVelocityThreshold) animator.Configure(walkFrames,walkFps,true);
            else animator.Configure(idleFrames,idleFps,true);

            animator.RestoreFrame();
            if(movement.IsDashing && Time.time>=nextTrace && Time.deltaTime>0)
            {
                CombatEffects.Instance?.DashTrace(soldier);
                nextTrace=Time.time+.045f;
            }
            // Temporary poses override the current stride without changing the rigidbody.
            if(!movement.IsDashing && (weapons.Recoil>.18f || weapons.IsReloading))
                soldier.sprite=NightBase.Detail(weapons.IsReloading?192:144,464,48,48);
        }
    }
}
