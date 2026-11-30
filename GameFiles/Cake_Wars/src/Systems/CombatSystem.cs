using System.Numerics;
using Raylib_cs;

namespace CakeWars;

public static class CombatSystem
{
    public static void HandleKill(GameState state, Unit u)
    {
        if (u.Faction == Faction.Enemy)
        {
            state.Crumbs += u.CrumbReward;
            state.CakeExp += u.ExpReward;

            foreach (var quest in state.ActiveQuests)
            {
                if (!quest.Completed)
                {
                    quest.CurrentCount++;
                    if (quest.CurrentCount >= quest.TargetCount)
                    {
                        quest.Completed = true;
                        quest.ApplyBuff();
                    }
                }
            }
        }
    }

    public static void UpdateUnits(GameState state, float dt)
    {
        for (int i = state.Units.Count - 1; i >= 0; i--)
        {
            var u = state.Units[i];
            if (u.AttackVisualTimer > 0) u.AttackVisualTimer -= dt;
            u.Speed = u.BaseSpeed;

            if (u.StunTimer > 0)
            {
                u.StunTimer -= dt;
                continue;
            }

            u.AttackTimer -= dt;
            bool isAirUnit = (u.Type == UnitType.Flying);

            if (u.Faction == Faction.Ally && u.Position.X + u.Size.X >= GameConfig.TableWidth - 140f)
            {
                state.WindowSealed += GameConfig.WindowSealPerAllyPerSecond * dt;
                continue;
            }

            if (u.Faction == Faction.Enemy && u.Position.X <= 180f)
            {
                if (u.AttackTimer <= 0)
                {
                    state.CakeHp -= u.Damage;
                    u.AttackTimer = u.AttackCooldown;
                    u.AttackVisualTimer = 0.18f;
                }
                continue;
            }

            bool blockedByFriend = false;
            foreach (var friend in state.Units)
            {
                if (friend == u || friend.Faction != u.Faction) continue;

                bool friendIsAir = (friend.Type == UnitType.Flying);
                if (isAirUnit != friendIsAir) continue;

                float gap = (u.Faction == Faction.Ally)
                    ? (friend.Position.X - (u.Position.X + u.Size.X))
                    : (u.Position.X - (friend.Position.X + friend.Size.X));

                if (gap >= -15f && gap < 8f)
                {
                    if ((u.Faction == Faction.Ally && friend.Position.X > u.Position.X) ||
                        (u.Faction == Faction.Enemy && friend.Position.X < u.Position.X))
                    {
                        blockedByFriend = true;
                        break;
                    }
                }
            }

            Unit? target = null;
            float closestEdgeDist = u.AttackRange;

            foreach (var other in state.Units)
            {
                if (other.Faction == u.Faction) continue;

                if (u.Type != UnitType.Flying && u.Type != UnitType.Ranged && other.Type == UnitType.Flying)
                    continue;

                float edgeDist = (u.Faction == Faction.Ally)
                    ? (other.Position.X - (u.Position.X + u.Size.X))
                    : (u.Position.X - (other.Position.X + other.Size.X));

                if (edgeDist >= -12f && edgeDist <= closestEdgeDist)
                {
                    closestEdgeDist = edgeDist;
                    target = other;
                }
            }

            if (target != null)
            {
                if (u.AttackTimer <= 0)
                {
                    if (u.Type == UnitType.Ranged || u.Type == UnitType.Flying)
                    {
                        float spawnX = (u.Faction == Faction.Ally) ? (u.Position.X + u.Size.X) : u.Position.X;
                        Vector2 spawnPos = new Vector2(spawnX, u.Position.Y + u.Size.Y / 2);
                        Vector2 targetCenter = target.Position + target.Size / 2;
                        Vector2 dir = Vector2.Normalize(targetCenter - spawnPos);

                        state.Projectiles.Add(new Projectile
                        {
                            Position = spawnPos,
                            Velocity = dir * 420f,
                            Damage = u.Damage,
                            Radius = 5f,
                            Faction = u.Faction,
                            IsAoe = false,
                            VisualColor = u.Faction == Faction.Ally ? Color.Brown : Color.Purple
                        });
                    }
                    else
                    {
                        target.Hp -= u.Damage;
                    }

                    u.AttackTimer = u.AttackCooldown;
                    u.AttackVisualTimer = 0.18f;
                }
            }
            else if (!blockedByFriend)
            {
                float dir = (u.Faction == Faction.Ally) ? 1f : -1f;
                u.Position.X += dir * u.Speed * dt;
            }

            if (u.Hp <= 0)
            {
                HandleKill(state, u);
                state.Units.RemoveAt(i);
            }
        }
    }

    public static void UpdateTurrets(GameState state, float dt)
    {
        for (int i = 0; i < 3; i++)
        {
            var t = state.CakeTurrets[i];
            if (!t.Unlocked || !t.HasTurret) continue;

            // Recover recoil kickback smoothly
            if (t.RecoilOffset > 0f)
                t.RecoilOffset = MathF.Max(0f, t.RecoilOffset - 45f * dt);

            // Pivot point matches the center of the turret sprite (+10, +10 from slot offset)
            Vector2 turretPivot = new Vector2(20, GameConfig.GroundY) + t.RelativeOffset + new Vector2(10, 10);

            // Find closest enemy within range every frame so the barrel tracks continuously
            Unit? target = null;
            float closestDist = float.MaxValue;

            foreach (var u in state.Units)
            {
                if (u.Faction == Faction.Enemy)
                {
                    float dist = u.Position.X - turretPivot.X;
                    if (dist >= -20f && dist <= t.Range && dist < closestDist)
                    {
                        closestDist = dist;
                        target = u;
                    }
                }
            }

            // Smoothly aim barrel toward target (or return to 0° horizontal when idle)
            float desiredAngle = 0f;
            if (target != null && !t.IsFlamethrower)
            {
                Vector2 targetCenter = target.Position + target.Size / 2f;
                Vector2 aimDiff = targetCenter - turretPivot;

                if (t.Type == TurretType.PoppingCandy || t.Type == TurretType.Marshmallow || t.Type == TurretType.WhippedCream)
                {
                    // Aim upward at a 35-degree lob angle for arcing AOE turrets
                    desiredAngle = -35f;
                }
                else
                {
                    // Direct angle in degrees, clamped so the barrel doesn't twist awkwardly backward
                    float rawDeg = MathF.Atan2(aimDiff.Y, aimDiff.X) * (180f / MathF.PI);
                    desiredAngle = Math.Clamp(rawDeg, -65f, 45f);
                }
            }

            // Smooth rotation interpolation
            float lerpSpeed = Math.Clamp(12f * dt, 0f, 1f);
            t.CurrentAngle += (desiredAngle - t.CurrentAngle) * lerpSpeed;

            // 1. Flamethrower Melters
            if (t.IsFlamethrower)
            {
                t.CooldownTimer -= dt;
                if (t.CooldownTimer <= 0)
                {
                    for (int uIdx = state.Units.Count - 1; uIdx >= 0; uIdx--)
                    {
                        var u = state.Units[uIdx];
                        if (u.Faction == Faction.Enemy)
                        {
                            float dist = u.Position.X - turretPivot.X;
                            if (dist >= 0 && dist <= t.Range)
                            {
                                u.Hp -= t.Damage * state.AllyDamageMultiplier;
                                if (u.Hp <= 0)
                                {
                                    HandleKill(state, u);
                                    state.Units.RemoveAt(uIdx);
                                }
                            }
                        }
                    }
                    t.CooldownTimer = t.Cooldown;
                }
                continue;
            }

            // 2. Projectile Turrets
            t.CooldownTimer -= dt;
            if (t.CooldownTimer <= 0 && target != null)
            {
                float rad = t.CurrentAngle * (MathF.PI / 180f);
                Vector2 barrelDir = new Vector2(MathF.Cos(rad), MathF.Sin(rad));
                Vector2 barrelPerp = new Vector2(-barrelDir.Y, barrelDir.X);
                Vector2 spawnPos = turretPivot + (barrelDir * 36f);
                Vector2 targetCenter = target.Position + target.Size / 2f;

                if (t.Type == TurretType.PoppingCandy || t.Type == TurretType.Marshmallow || t.Type == TurretType.WhippedCream)
                {
                    float aoeRadius = t.Type == TurretType.PoppingCandy ? 60f : (t.Type == TurretType.Marshmallow ? 85f : 110f);
                    Color bulletColor = t.Type == TurretType.WhippedCream ? Color.RayWhite : (t.Type == TurretType.Marshmallow ? Color.Pink : Color.Orange);
                    string ammoKey = t.Type == TurretType.PoppingCandy ? "Aoe_1"
                                   : (t.Type == TurretType.Marshmallow ? "Aoe_2" : "Aoe_3");

                    int bulletCount = t.Type == TurretType.WhippedCream ? 3
                                    : (t.Type == TurretType.Marshmallow ? 2 : 1);
                    float splitDamage = (t.Damage * state.AllyDamageMultiplier) / bulletCount;

                    Vector2[] barrelMuzzles = bulletCount switch
                    {
                        2 => new[]
                        {
                            turretPivot + (barrelDir * 34f) + (barrelPerp * -8f),
                            turretPivot + (barrelDir * 34f) + (barrelPerp * 8f)
                        },
                        3 => new[]
                        {
                            turretPivot + (barrelDir * 38f),
                            turretPivot + (barrelDir * 24f) + (barrelPerp * -12f),
                            turretPivot + (barrelDir * 24f) + (barrelPerp * 12f)
                        },
                        _ => new[]
                        {
                            turretPivot + (barrelDir * 36f)
                        }
                    };

                    float[] targetOffsetsX = bulletCount switch
                    {
                        2 => new[] { -22f, 22f },
                        3 => new[] { 0f, -35f, 35f },
                        _ => new[] { 0f }
                    };

                    for (int b = 0; b < bulletCount; b++)
                    {
                        Vector2 muzzle = barrelMuzzles[b];
                        float aimedX = targetCenter.X + targetOffsetsX[b];
                        float dx = aimedX - muzzle.X;
                        float flightTime = Math.Clamp(dx / 320f, 0.6f, 1.4f);
                        float vx = dx / flightTime;
                        float gravity = 550f;
                        float vy = ((targetCenter.Y - muzzle.Y) - (0.5f * gravity * flightTime * flightTime)) / flightTime;

                        state.Projectiles.Add(new Projectile
                        {
                            Position = muzzle,
                            Velocity = new Vector2(vx, vy),
                            Damage = splitDamage,
                            Radius = 7f,
                            Faction = Faction.Ally,
                            IsAoe = true,
                            AoeRadius = aoeRadius,
                            AppliesStun = (t.Type == TurretType.WhippedCream),
                            StunDuration = 1.2f,
                            AffectedByGravity = true,
                            VisualColor = bulletColor,
                            TextureKey = ammoKey
                        });
                    }
                }
                else
                {
                    Vector2 diff = targetCenter - spawnPos;
                    Vector2 dir = diff.LengthSquared() > 0.001f ? Vector2.Normalize(diff) : barrelDir;

                    float projSpeed = t.Type == TurretType.CherryCannon ? 620f : 500f;
                    float projRadius = t.Type == TurretType.CherryCannon ? 9f : 6f;
                    Color bulletColor = t.Type == TurretType.CherryCannon ? Color.Maroon : (t.Type == TurretType.ChocolateChip ? Color.DarkBrown : Color.Magenta);

                    string ammoKey = t.Type == TurretType.Sprinkles ? "Single_1"
                                   : (t.Type == TurretType.ChocolateChip ? "Single_2" : "Single_3");

                    int bulletCount = t.Type == TurretType.CherryCannon ? 3
                                    : (t.Type == TurretType.ChocolateChip ? 2 : 1);
                    float splitDamage = (t.Damage * state.AllyDamageMultiplier) / bulletCount;

                    Vector2[] barrelMuzzles = bulletCount switch
                    {
                        2 => new[]
                        {
                            turretPivot + (barrelDir * 36f),
                            turretPivot + (barrelDir * 14f) + (barrelPerp * -15f)
                        },
                        3 => new[]
                        {
                            turretPivot + (barrelDir * 36f),
                            turretPivot + (barrelDir * 14f) + (barrelPerp * -15f),
                            turretPivot + (barrelDir * 14f) + (barrelPerp * 15f)
                        },
                        _ => new[]
                        {
                            turretPivot + (barrelDir * 36f)
                        }
                    };

                    float[] spreadAnglesDeg = bulletCount switch
                    {
                        2 => new[] { 1.5f, -2.5f },
                        3 => new[] { 0f, -3.5f, 3.5f },
                        _ => new[] { 0f }
                    };

                    for (int b = 0; b < bulletCount; b++)
                    {
                        float spreadRad = spreadAnglesDeg[b] * (MathF.PI / 180f);
                        float cos = MathF.Cos(spreadRad);
                        float sin = MathF.Sin(spreadRad);
                        Vector2 spreadDir = new Vector2(
                            dir.X * cos - dir.Y * sin,
                            dir.X * sin + dir.Y * cos
                        );

                        state.Projectiles.Add(new Projectile
                        {
                            Position = barrelMuzzles[b],
                            Velocity = spreadDir * projSpeed,
                            Damage = splitDamage,
                            Radius = projRadius,
                            Faction = Faction.Ally,
                            IsAoe = false,
                            AffectedByGravity = false,
                            VisualColor = bulletColor,
                            TextureKey = ammoKey
                        });
                    }
                }

                t.RecoilOffset = 7f;
                t.CooldownTimer = t.Cooldown;
            }
        }
    }

    public static void UpdateProjectiles(GameState state, float dt)
    {
        for (int i = state.Projectiles.Count - 1; i >= 0; i--)
        {
            var p = state.Projectiles[i];

            if (p.AffectedByGravity)
            {
                p.Velocity.Y += 550f * dt;
            }

            Vector2 nextPos = p.Position + p.Velocity * dt;
            bool explode = false;

            if (p.AffectedByGravity && nextPos.Y >= GameConfig.GroundY - 10f)
            {
                explode = true;
                nextPos.Y = GameConfig.GroundY - 10f;
            }

            for (int uIdx = state.Units.Count - 1; uIdx >= 0; uIdx--)
            {
                var u = state.Units[uIdx];
                if (u.Faction != p.Faction)
                {
                    Rectangle rect = new Rectangle(u.Position.X, u.Position.Y, u.Size.X, u.Size.Y);

                    if (Raylib.CheckCollisionCircleRec(nextPos, p.Radius, rect) ||
                        Raylib.CheckCollisionPointRec(p.Position, rect))
                    {
                        explode = true;
                        if (!p.IsAoe)
                        {
                            u.Hp -= p.Damage;
                            if (u.Hp <= 0)
                            {
                                HandleKill(state, u);
                                state.Units.RemoveAt(uIdx);
                            }
                        }
                        break;
                    }
                }
            }

            if (explode && p.IsAoe)
            {
                for (int uIdx = state.Units.Count - 1; uIdx >= 0; uIdx--)
                {
                    var u = state.Units[uIdx];
                    if (u.Faction != p.Faction)
                    {
                        Vector2 uCenter = u.Position + u.Size / 2;
                        if (Vector2.Distance(nextPos, uCenter) <= p.AoeRadius)
                        {
                            u.Hp -= p.Damage;
                            if (p.AppliesStun)
                            {
                                u.StunTimer = p.StunDuration;
                            }

                            if (u.Hp <= 0)
                            {
                                HandleKill(state, u);
                                state.Units.RemoveAt(uIdx);
                            }
                        }
                    }
                }
            }

            p.Position = nextPos;

            if (explode || p.Position.X < 0 || p.Position.X > GameConfig.TableWidth || p.Position.Y > GameConfig.GroundY + 30f)
            {
                state.Projectiles.RemoveAt(i);
            }
        }
    }
}