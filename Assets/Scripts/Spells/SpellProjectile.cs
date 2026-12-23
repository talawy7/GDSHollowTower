// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
// 10 Dec: Claude made spells fly over railings too (PlayerOnlyWall.ShotsPassThrough).
// Week 4: Claude added particle visuals (cast flash, flying effect, hit effect).
// 5 Dec: SpellFeel adds element trails/glow, cast kick, impact debris and hit-stop; the Orb is bigger.
//
// A moving spell ball. Used by every attack (GDD 5.3):
//   Normal / Projectile: stops at the first enemy
//   Orb:                 passes through enemies (each hit once)
//   Nova:                explodes on impact and hits everything around it
// Uses sphere casts every frame so fast shots can't pass through thin walls.
// 14 Dec (Tala): aiming roughly at an Archer or Mage on high ground tilts your shot up to hit it (HighGroundAim).

using System.Collections.Generic;
using HollowTower.Core;
using HollowTower.Data;
using UnityEngine;

namespace HollowTower.Spells
{
    public class SpellProjectile : MonoBehaviour
    {
        private SpellPayload payload;
        private Vector3 direction;
        private float speed, radius, distanceLeft, explosionRadius;
        private bool pierces;
        private GameObject visual, extraVisual;

        private readonly HashSet<Health> alreadyHit = new HashSet<Health>();
        private readonly RaycastHit[] hitBuffer = new RaycastHit[32];

        public static SpellProjectile Spawn(SpellPayload p, Vector3 origin, Vector3 dir)
        {
            var go = new GameObject(p.FullName);
            go.transform.position = origin;

            var proj = go.AddComponent<SpellProjectile>();
            proj.payload = p;
            proj.direction = Flat(dir);
            if (p.casterTeam == Team.Player) proj.direction = HighGroundAim(origin, proj.direction);
            proj.speed = p.attack.speed;
            bool orb = p.delivery == DeliveryType.Orb;
            bool mine = p.casterTeam == Team.Player;
            proj.radius = p.attack.radius * (orb ? SpellFeel.OrbHitSize : 1f);
            proj.distanceLeft = p.attack.maxDistance;
            proj.pierces = p.attack.piercesEnemies;
            proj.explosionRadius = p.attack.explosionRadius;

            go.transform.rotation = Quaternion.LookRotation(proj.direction);
            float size = orb ? SpellFeel.OrbSize : 1f;
            bool iceNormal = mine && !p.delivery.HasValue && p.fusionElement == null && SpellFeel.KindOf(p.element) == SpellFeel.Kind.Ice;
            if (iceNormal) IceShardVisual.Attach(go.transform, p.Color, 1.2f); // 5 Dec: custom ice crystal
            else if (p.attack.vfx != null) proj.visual = SpellVfx.Attach(go.transform, p.attack.vfx, p.attack.vfxScale * size, p.Color);
            else SpellVisuals.AttachBall(go.transform, p.Color, p.attack.radius * 2f * size);
            SpellFeel.AddAura(go, p.element, orb, mine);
            // Fusion Strike: the second element's effect flies inside the first one.
            if (p.fusionElement != null)
            {
                var second = p.fusionElement.GetDelivery(DeliveryType.Orb);
                if (second != null && second.vfx != null) proj.extraVisual = SpellVfx.Attach(go.transform, second.vfx, p.attack.vfxScale * 0.75f, p.fusionElement.color);
                else SpellVisuals.AttachBall(go.transform, p.fusionElement.color, p.attack.radius * 1.6f);
            }
            SpellVfx.Spawn(p.attack.castVfx, origin, go.transform.rotation, p.attack.vfxScale * (orb ? 1.4f : 1f), p.Color);
            if (mine) SpellFeel.Cast(origin, proj.direction, p.element, p.delivery.HasValue, orb);
            HollowTower.Audio.GameAudio.SpellFlying(p, go.transform); // sound (23 Dec: the 3 sound lines are back, they were lost in the 5 Dec merge)
            return proj;
        }

        private void Update()
        {
            float step = speed * Time.deltaTime;
            Vector3 pos = transform.position;

            int count = Physics.SphereCastNonAlloc(pos, radius, direction, hitBuffer, step, ~0, QueryTriggerInteraction.Ignore);
            SortByDistance(hitBuffer, count);

            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = hitBuffer[i];
                if (HollowTower.Run.PlayerOnlyWall.ShotsPassThrough(hit.collider)) continue; // invisible pit walls and railings: spells fly over
                Vector3 point = hit.distance <= 0f ? pos : hit.point; // overlapping at start: Unity gives zero

                var h = hit.collider.GetComponentInParent<Health>();
                if (h != null)
                {
                    if (!SpellHit.IsEnemy(h, payload.casterTeam)) continue; // our side or dead: fly through

                    if (explosionRadius > 0f) { Explode(point); return; }

                    if (pierces)
                    {
                        if (alreadyHit.Add(h))
                        {
                            SpellHit.Hit(payload, h);
                            SpellFeel.Impact(point, payload.element, false, payload.casterTeam == Team.Player);
                        }
                        continue;
                    }

                    SpellHit.Hit(payload, h);
                    Impact(point, true);
                    return;
                }

                // No Health = wall, pillar or prop.
                if (explosionRadius > 0f) Explode(point);
                else Impact(point);
                return;
            }

            transform.position = pos + direction * step;
            distanceLeft -= step;
            if (distanceLeft <= 0f)
            {
                if (explosionRadius > 0f) Explode(transform.position);
                else Impact(transform.position);
            }
        }

        private void Explode(Vector3 point)
        {
            SpellHit.Explode(payload, point, explosionRadius);
            HollowTower.Audio.GameAudio.SpellImpact(payload, true, point); // sound
            SpellFeel.Impact(point, payload.element, true, payload.casterTeam == Team.Player);
            SpellFX.Hit(point, payload.Color, true);
            if (payload.fusionElement != null) { SpellFX.Hit(point, payload.fusionElement.color, true); SpellFX.Shake(SpellFX.FusionShake); }
            if (payload.attack.hitVfx != null)
                SpellVfx.Spawn(payload.attack.hitVfx, point, Quaternion.LookRotation(-direction), payload.attack.vfxScale * 1.5f, payload.Color);
            else SpellVisuals.Burst(point, payload.Color, explosionRadius * 0.8f);
            End();
        }

        private void Impact(Vector3 point, bool hitEnemy = false)
        {
            HollowTower.Audio.GameAudio.SpellImpact(payload, false, point); // sound
            if (payload.casterTeam == HollowTower.Core.Team.Player) SpellFX.Hit(point, payload.Color, false);
            SpellFeel.Impact(point, payload.element, payload.delivery.HasValue || payload.fusionElement != null, payload.casterTeam == HollowTower.Core.Team.Player, hitEnemy && (payload.delivery.HasValue || payload.fusionElement != null));
            if (payload.attack.hitVfx != null)
                SpellVfx.Spawn(payload.attack.hitVfx, point, Quaternion.LookRotation(-direction), payload.attack.vfxScale, payload.Color);
            else SpellVisuals.Burst(point, payload.Color, Mathf.Max(0.5f, radius * 3f));
            End();
        }

        private void End()
        {
            SpellVfx.DetachAndFade(visual); // trails and smoke fade out instead of vanishing
            SpellVfx.DetachAndFade(extraVisual);
            Destroy(gameObject);
        }

        /// <summary>If a perched enemy is close to where you aim (within ~12 degrees), aim at its chest instead.</summary>
        private static Vector3 HighGroundAim(Vector3 origin, Vector3 flatDir)
        {
            HollowTower.Enemies.SkeletonEnemy best = null;
            float bestAngle = 12f;
            foreach (var e in HollowTower.Enemies.SkeletonEnemy.Perched)
            {
                Vector3 to = e.transform.position - origin;
                if (to.y < 0.8f) continue; // not above you
                Vector3 flat = to; flat.y = 0f;
                if (flat.magnitude > 32f || flat.sqrMagnitude < 0.01f) continue;
                float a = Vector3.Angle(flatDir, flat);
                if (a < bestAngle) { bestAngle = a; best = e; }
            }
            if (best == null) return flatDir;
            Vector3 aim = best.transform.position + Vector3.up * 1.1f - origin;
            return aim.normalized;
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward;
        }

        private static void SortByDistance(RaycastHit[] hits, int count)
        {
            for (int i = 1; i < count; i++)
            {
                var key = hits[i];
                int j = i - 1;
                while (j >= 0 && hits[j].distance > key.distance) { hits[j + 1] = hits[j]; j--; }
                hits[j + 1] = key;
            }
        }
    }
}
