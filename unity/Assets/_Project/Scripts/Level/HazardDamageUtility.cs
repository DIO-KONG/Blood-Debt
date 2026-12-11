using System.Collections.Generic;
using BloodDebt.Core;
using UnityEngine;

namespace BloodDebt.Level
{
    public struct HazardBurstResult
    {
        public bool Triggered;
        public int EnemiesHit;
        public int EnemiesKilled;
        public int GoldReward;
        public int BloodDebtReward;
        public int AmmoReward;
        public bool GrantsMajorKillHeal;
    }

    /// <summary>
    /// Shared zero-GC radial damage helper for destructible environmental hazards
    /// (Explosive Barrels and Alchemical Vials) so combat rewards and VFX propagate uniformly.
    /// </summary>
    public static class HazardDamageUtility
    {
        private static readonly Collider2D[] OverlapBuffer = new Collider2D[24];
        private static readonly HashSet<EntityId> HitEntityIds = new HashSet<EntityId>(24);
        private static Sprite _sharedQuadSprite;
        private static Material _sharedUnlitMaterial;

        public static Sprite GetSharedQuadSprite()
        {
            if (_sharedQuadSprite == null)
            {
                var tex = new Texture2D(4, 4, TextureFormat.RGBA32, mipChain: false)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    name = "HazardQuad4x4"
                };
                var pixels = new Color32[16];
                for (int i = 0; i < 16; i++) pixels[i] = new Color32(255, 255, 255, 255);
                tex.SetPixels32(pixels);
                tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
                _sharedQuadSprite = Sprite.Create(tex, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f);
                _sharedQuadSprite.name = "HazardQuadSprite";
            }
            return _sharedQuadSprite;
        }

        public static Material GetSharedUnlitMaterial()
        {
            if (_sharedUnlitMaterial == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (shader == null)
                {
                    shader = Shader.Find("Sprites/Default");
                }
                if (shader != null)
                {
                    _sharedUnlitMaterial = new Material(shader) { name = "HazardUnlitMat" };
                }
            }
            return _sharedUnlitMaterial;
        }

        public static SpriteRenderer CreateVisualQuad(
            Transform parent,
            string childName,
            Vector3 localPos,
            Vector3 localScale,
            Color color,
            int sortingOrder = 15,
            float rotationZ = 0f)
        {
            Transform existing = parent.Find(childName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(childName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, rotationZ);
            go.transform.localScale = localScale;

            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr == null) sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetSharedQuadSprite();
            Material unlit = GetSharedUnlitMaterial();
            if (unlit != null) sr.sharedMaterial = unlit;
            sr.color = color;
            sr.sortingLayerName = "Fg_Weather_VFX";
            sr.sortingOrder = sortingOrder;
            return sr;
        }

        public static HazardBurstResult DealRadialEnemyDamage(
            Vector2 center,
            float radius,
            float damage,
            AttackKind kind,
            bool breakFrontShield,
            float knockbackSpeed,
            float impulseForce)
        {
            var result = new HazardBurstResult { Triggered = true };

            var filter = new ContactFilter2D { useTriggers = false, useLayerMask = true };
            filter.SetLayerMask(1 << BloodDebtConstants.LayerEnemy);

            int count = Physics2D.OverlapBox(center, new Vector2(radius * 2f, radius * 2f), 0f, filter, OverlapBuffer);
            HitEntityIds.Clear();

            for (int i = 0; i < count; i++)
            {
                Collider2D col = OverlapBuffer[i];
                if (col == null) continue;

                IDamageable target = col.GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive) continue;

                EntityId id = ((Component)target).GetEntityId();
                if (!HitEntityIds.Add(id)) continue;

                Vector2 closest = col.ClosestPoint(center);
                if (Vector2.Distance(center, closest) > radius) continue;

                Vector2 hitDir = (Vector2)col.transform.position - center;
                if (hitDir.sqrMagnitude < 0.001f) hitDir = Vector2.right;
                hitDir.Normalize();

                DamageReport rep = target.ReceiveDamage(new DamageRequest
                {
                    Amount = damage,
                    HitPoint = closest,
                    HitDirection = hitDir,
                    Kind = kind,
                    BloodDebtStacks = 0,
                    CanBreakFrontShield = breakFrontShield,
                    HitstopSec = 0.03f,
                    KnockbackSpeed = knockbackSpeed
                });

                if (rep.Outcome == DamageOutcome.Hit || rep.Outcome == DamageOutcome.Killed)
                {
                    result.EnemiesHit++;
                    if (rep.Outcome == DamageOutcome.Killed)
                    {
                        result.EnemiesKilled++;
                        result.GoldReward += rep.GoldReward;
                        result.BloodDebtReward += Mathf.Max(1, rep.BloodDebtReward);
                        result.AmmoReward += rep.AmmoReward;
                        if (rep.GrantsMajorKillHeal) result.GrantsMajorKillHeal = true;
                    }

                    CombatFeedbackBus.RaiseCombatHit(new HitContext
                    {
                        Point = closest,
                        Direction = hitDir,
                        Kind = kind,
                        Outcome = rep.Outcome,
                        IsElite = rep.TargetIsElite,
                        ShieldBroken = rep.ShieldWasBroken,
                        HitstopSec = 0.025f,
                        ImpulseForce = rep.Outcome == DamageOutcome.Killed ? 0.45f : impulseForce,
                        AppliedDamage = rep.AppliedDamage,
                        BloodDebtReward = rep.Outcome == DamageOutcome.Killed ? Mathf.Max(1, rep.BloodDebtReward) : 0
                    });
                }
            }

            if (result.EnemiesHit == 0)
            {
                CombatFeedbackBus.RaiseCombatHit(new HitContext
                {
                    Point = center,
                    Direction = Vector2.up,
                    Kind = kind,
                    Outcome = DamageOutcome.Hit,
                    HitstopSec = 0.03f,
                    ImpulseForce = impulseForce,
                    AppliedDamage = 0f
                });
            }

            return result;
        }
    }
}
