// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
// Week 4: Claude added optional particle visuals.
// 13 Dec (Kerem, sound only): a skeleton archer's arrow plays SFX_Arrow_Impact where it lands.
//
// Slow magic bolt shot by enemies (Ghost). Hurts the player, stops at walls.
// Passes through the player while she is dodging (Health.Invulnerable),
// so dodging through a bolt feels good.
// 14 Dec (Tala): keepHeight = true lets a shot fly up or down (archers on high ground shoot down at you).
// 21 Dec (Tala: the high-ground archer couldn't hit her): a keepHeight shot ignores walls/floors for its first 1.5 m,
//   so it doesn't break on the ledge it's fired over. It still hits the player, and walls further away.
// 21 Dec ("more VFX"): every enemy shot gets a trail in its monster's soul colour and a Hovl hit where it lands
//   (HadesFeel).

using HollowTower.Core;
using HollowTower.Spells;
using UnityEngine;

namespace HollowTower.Enemies
{
    public class EnemyProjectile : MonoBehaviour
    {
        private const float MaxLifetime = 6f;

        private Vector3 direction;
        private float speed, radius, damage, life, travelled;
        private bool overLedge; // 21 Dec
        private Color soul;
        private GameObject owner;
        private Color color;
        private readonly RaycastHit[] hits = new RaycastHit[16];

        private GameObject visual, hitVfx;
        private float vfxScale = 1f;

        public static EnemyProjectile Spawn(Vector3 origin, Vector3 dir, float speed, float radius,
                                            float damage, Color color, GameObject owner,
                                            GameObject vfx = null, GameObject hitVfx = null, float vfxScale = 1f, bool keepHeight = false)
        {
            var go = new GameObject("EnemyBolt");
            go.transform.position = origin;
            var p = go.AddComponent<EnemyProjectile>();
            if (!keepHeight) dir.y = 0f;
            p.direction = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.forward;
            p.speed = speed;
            p.radius = radius;
            p.damage = damage;
            p.owner = owner;
            p.color = color;
            go.transform.rotation = Quaternion.LookRotation(p.direction);
            p.hitVfx = hitVfx;
            p.vfxScale = vfxScale;
            if (vfx != null) p.visual = SpellVfx.Attach(go.transform, vfx, vfxScale);
            else SpellVisuals.AttachBall(go.transform, color, radius * 2f);
            p.overLedge = keepHeight;
            // 21 Dec: soul-colour glow and trail
            var eb = owner != null ? owner.GetComponent<EnemyBase>() : null;
            p.soul = eb != null ? HadesFeel.SoulColorOf(eb) : color;
            HadesFeel.AddTrail(go, p.soul, false, false);
            return p;
        }

        private void Update()
        {
            life += Time.deltaTime;
            if (life > MaxLifetime) { End(); return; }

            float step = speed * Time.deltaTime;
            Vector3 pos = transform.position;
            int count = Physics.SphereCastNonAlloc(pos, radius, direction, hits, step, ~0, QueryTriggerInteraction.Ignore);

            float nearest = float.MaxValue;
            int nearestIndex = -1;
            for (int i = 0; i < count; i++)
            {
                var col = hits[i].collider;
                if (owner != null && col.transform.IsChildOf(owner.transform)) continue;
                if (HollowTower.Run.PlayerOnlyWall.ShotsPassThrough(col)) continue; // 9 Dec: invisible pit walls
                var h = col.GetComponentInParent<Health>();
                if (h != null && (h.Team == Team.Enemy || h.IsDead || h.Invulnerable)) continue; // fly through allies / dodging player
                if (h == null && overLedge && travelled + hits[i].distance < 1.5f) continue; // 21 Dec: the ledge it's fired over
                if (hits[i].distance < nearest) { nearest = hits[i].distance; nearestIndex = i; }
            }

            if (nearestIndex >= 0)
            {
                var hit = hits[nearestIndex];
                var h = hit.collider.GetComponentInParent<Health>();
                if (h != null) h.TakeDamage(damage, owner);
                Vector3 at = hit.distance <= 0f ? pos : hit.point;
                if (hitVfx != null) SpellVfx.Spawn(hitVfx, at, Quaternion.LookRotation(-direction), vfxScale);
                else SpellVisuals.Burst(at, color, 0.8f);
                HadesFeel.EnemyShotLand(at, soul); // 21 Dec
                var archer = owner != null ? owner.GetComponent<SkeletonEnemy>() : null; // sound
                if (archer != null && archer.kind == SkeletonKind.Archer) HollowTower.Audio.Sound.PlayAt(at, "SFX_Arrow_Impact", 0.6f, 0.1f, 0.08f); // sound
                End();
                return;
            }

            transform.position = pos + direction * step;
            travelled += step;
        }

        private void End()
        {
            SpellVfx.DetachAndFade(visual);
            Destroy(gameObject);
        }
    }
}
