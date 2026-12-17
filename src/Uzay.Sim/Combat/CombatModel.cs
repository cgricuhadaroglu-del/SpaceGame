using System.Numerics;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;

namespace Uzay.Sim.Combat;

/// <summary>Silah, kalkan, mermi ve hasar kuralları. Durumsuz; veri Ship/Simulation üzerinde.</summary>
public static class CombatModel
{
    // ------------------------------------------------------------- hedef ve ateş

    public static void UpdateShip(Ship ship, Simulation sim, float dt)
    {
        var cs = sim.Combat;
        World.Heat.Cooling(ship, dt);
        HullDamage.StepDirty(sim, ship);
        if (ship.CrewLog is not null || ship.Design.Parts.Count > 0 && World.Logistics.Physical(sim, ship)) { World.Logistics.State(ship); World.DamageControl.Step(sim, ship, dt); }

        // Kalkan yenilenmesi
        if (ship.ShieldMax > 0)
        {
            ship.ShieldRegenTimer -= dt;
            if (ship.ShieldRegenTimer <= 0 && ship.PowerRatio > 0.05f)
                ship.Shield += World.CrewDispatch.Recharge(ship, ship.CurrentStats.ShieldRegen * ship.ShieldBonus * ship.ShieldRegenFactor * World.Round21.StarShield(sim) * sim.Combat.DamageScale * ship.PowerRatio * dt);
        }

        // Hedef: elle seçilen (karar 347) yoksa en yakın düşman
        Ship? target = null;
        if (ship.Control.TargetId is int tid)
            target = sim.FindShip(tid);
        if (target is null || target.Destroyed)
            target = FindNearestHostile(ship, sim, ship.MaxWeaponRange * cs.AutoTargetRangeFactor);
        ship.CurrentTargetId = target?.Id;
        World.Capacitors.Step(ship, dt);
        World.Missiles.StepLock(sim, ship, target, dt);
        bool fireOk = ship.Faction != 0 || World.FireModes.Allows(sim, ship, target);
        bool seen = target is null || ship.MaxWeaponRange <= World.Sensors.Base || World.Sensors.Sees(sim, ship, target);

        var parts = ship.Design.Parts;
        if (ship.Disabled) return;
        foreach (int i in ship.Design.PrimaryGuns)
        {
            if (!ship.IsPartAlive(i)) continue;
            var def = parts[i].Def;

            ship.Cooldown[i] = MathF.Max(0, ship.Cooldown[i] - dt);
            Arsenal.StepSpin(ship, i, def, ship.Control.Fire && fireOk && ship.PowerRatio > 0.05f && (target is not null || ship.Control.AimPoint is not null), dt);
            // Fixed mounts have no tracking state. Keep spin and cooldown
            // live, but solve lead only on ticks that can produce a shot.
            bool blocked = !ship.Control.Fire || ship.Cooldown[i] > 0 || ship.PowerRatio <= 0.05f ||
                def.FireRate <= 0 || !fireOk || (!seen && def.Range > World.Sensors.Base);
            if (blocked && def.Category != PartCategory.Turret) continue;
            float mountAngle = ship.Angle + Deg(parts[i].Rot);
            var muzzle = ship.Position + FlightModel.Rotate(ship.Design.PartCenterLocal(i), ship.Angle);

            float? desired = null;
            if (target is not null)
                desired = LeadAngle(muzzle, ship.Velocity, target, def.ProjectileSpeed);
            else if (ship.Control.AimPoint is Vector2 aim)
                desired = MathF.Atan2(aim.Y - muzzle.Y, aim.X - muzzle.X);

            float fireAngle;
            bool aligned;
            if (def.Category == PartCategory.Turret)
            {
                // Taret: dünya açısı TurretAngle[i], hedefe döner
                float cur = ship.TurretAngle[i];
                if (desired is float d)
                {
                    float delta = Angles.Delta(cur, d);
                    float step = def.TurnRate * World.Round17.TurnRate(sim, ship) * dt;
                    cur = Angles.Normalize(cur + Math.Clamp(delta, -step, step));
                    ship.TurretAngle[i] = cur;
                    aligned = MathF.Abs(Angles.Delta(cur, d)) <= Deg(cs.TurretAimToleranceDegrees);
                }
                else aligned = true;
                fireAngle = cur;
            }
            else
            {
                fireAngle = mountAngle;
                aligned = true;
                if (desired is float d)
                {
                    float delta = Angles.Delta(mountAngle, d);
                    if (MathF.Abs(delta) <= Deg(World.Round17.Gimbal(sim, ship, cs.GimbalDegrees))) fireAngle = d;
                }
            }

            if (!aligned || blocked) continue;
            bool launcher = World.Missiles.IsLauncher(def);
            if (launcher && !World.Missiles.CanLaunch(sim, ship, target)) continue; // stok ve kilit
            if (!World.Logistics.CanFire(sim, ship, i)) continue; // mürettebat henüz mermi/enerji getirmedi (C11)
            var mt = launcher ? World.Missiles.TypeOf(sim, ship) : World.MissileType.He;
            bool needsAmmo = !launcher && def.Magazine > 0 && ship.UsesAmmo;
            if (needsAmmo && ship.Ammo <= 0) continue; // mermi bitti: yalnız enerji silahları ateşler

            int pellets = Math.Max(1, def.Pellets);
            var dir = new Vector2(MathF.Cos(fireAngle), MathF.Sin(fireAngle));
            var start = muzzle + dir * (MathF.Max(def.Width, def.Height) * 0.5f);
            for (int k = 0; k < pellets; k++)
            {
                // saçma: yayılma açısına eşit dağıtılır (rastgelesiz, belirlenimci)
                float a = pellets == 1 ? fireAngle : fireAngle + Deg(def.Spread) * (k / (float)(pellets - 1) - 0.5f);
                a += Arsenal.JitterAngle(def, ship.Id, i, sim.Clock.Tick, k);
                float life = def.Range / MathF.Max(def.ProjectileSpeed, 1f);
                var pd = new Vector2(MathF.Cos(a), MathF.Sin(a));
                sim.AddProjectile(new Projectile
                {
                    OwnerId = ship.Id,
                    Faction = ship.Faction,
                    Damage = (ship.Faction == 1 ? def.Damage * sim.Difficulty.EnemyDamage : def.Damage) * ship.DamageBonus * ship.Threat * World.Missiles.DamageFactor(mt),
                    Type = def.DamageType,
                    WeaponId = def.Id,
                    Position = start,
                    PrevPosition = start,
                    Velocity = pd * def.ProjectileSpeed * (launcher ? World.Missiles.StartSpeed : 1f) + ship.Velocity,
                    Missile = launcher, Hp = launcher ? World.Missiles.HpOf(def) : 1, Payload = (int)mt,
                    BoostTo = launcher ? def.ProjectileSpeed * World.Missiles.BoostMax : 0,
                    Life = life, Life0 = life, RangeDamage = def.RangeDamage, Gun = def,
                    HomingTargetId = def.Homing > 0 ? target?.Id : null,
                    Homing = def.Homing * (launcher ? World.Missiles.TurnFactor(sim, ship, mt) : 1f),
                    Size = def.WeaponSize,
                    Ion = def.HasTag("ion") || (launcher && mt == World.MissileType.Emp),
                    Rail = def.HasTag("rail") || (launcher && mt == World.MissileType.Ap),
                    Plasma = def.HasTag("plasma"),
                    Nova = def.HasTag("nova"),
                    Smart = def.HasTag("swarm"),
                    Tier = def.Tier,
                });
            }
            ship.Cooldown[i] = World.Round13.CooldownFactor(ship) * Arsenal.BaseCooldown(ship, i, def) / (ship.CrewFactor * ship.PowerRatio * World.Layout.FireFactor(ship, i) * World.Heat.FireFactor(ship) * World.Logistics.FireFactor(sim, ship) * World.Roster.GunFactor(sim, ship, i));
            World.Roster.OnShot(sim, ship, i);
            World.Heat.OnShot(ship, i);
            World.Logistics.OnShot(sim, ship, i);
            if (needsAmmo) ship.Ammo--;
            if (launcher) ship.Missiles--;
            sim.Emit(new CombatEvent(CombatEventKind.Fired, start, ship.Id, i, def.DamageType, def.Id));
        }
    }

    public static Ship? FindNearestHostile(Ship ship, Simulation sim, float range)
    {
        Ship? best = null;
        range *= World.Round21.StarSensor(sim); // kırmızı cüce (görev 509)
        float bestD = range * range;
        var cand = sim.QueryBuffer;
        cand.Clear();
        sim.Grid.Query(ship.Position, range, cand, ship.Faction);
        foreach (var other in cand)
        {
            if (other == ship || other.Destroyed || other.Disabled || other.Faction == ship.Faction) continue;
            float d = Vector2.DistanceSquared(other.Position, ship.Position);
            if (d <= bestD) { bestD = d; best = other; }
        }
        return best;
    }

    /// <summary>Mermi hızıyla hedefi önceden kestirerek nişan açısı.</summary>
    public static float LeadAngle(Vector2 from, Vector2 shooterVel, Ship target, float speed)
    {
        var relVel = target.Velocity - shooterVel;
        var aimAt = target.Position;
        for (int k = 0; k < 2; k++)
        {
            float t = Vector2.Distance(from, aimAt) / MathF.Max(speed, 1f);
            aimAt = target.Position + relVel * t;
        }
        return MathF.Atan2(aimAt.Y - from.Y, aimAt.X - from.X);
    }

    // ------------------------------------------------------------- mermiler

    public static void StepProjectiles(Simulation sim, float dt)
    {
        var list = sim.ProjectileList;
        if (list.Count == 0) return;
        var cover = RockCover.For(sim, list.Count);
        // Resolve hits in the same reverse order. Pack survivors into the tail
        // in place, then shift just once, preserving the order of the next salvo.
        int write = list.Count;
        for (int pi = list.Count - 1; pi >= 0; pi--)
        {
            var p = list[pi];
            if (p.Smart) World.Round13.Retarget(sim, p); // akıllı füze (görev 293)
            if (p.Missile) World.Missiles.Guide(sim, p, dt);
            if (p.Homing > 0 && p.HomingTargetId is int ht && sim.FindShip(ht) is { Destroyed: false } tgt)
            {
                // güdüm: hızın yönünü hedefe doğru sınırlı döndür, büyüklük aynı
                float speed = p.Velocity.Length();
                float cur = MathF.Atan2(p.Velocity.Y, p.Velocity.X);
                var toT = tgt.Position - p.Position;
                float want = MathF.Atan2(toT.Y, toT.X);
                float step = p.Homing * dt;
                cur += Math.Clamp(Angles.Delta(cur, want), -step, step);
                p.Velocity = new Vector2(MathF.Cos(cur), MathF.Sin(cur)) * speed;
            }
            p.PrevPosition = p.Position;
            var from = p.Position;
            var to = from + p.Velocity * dt;
            p.Position = to;
            p.Life -= dt;

            if (TryHit(sim, p, from, to)) continue;
            if (cover?.Blocks(to) ?? World.Round12.BlockedByRock(sim, to))
            {
                sim.Emit(new CombatEvent(CombatEventKind.Hit, to, 0, -1, p.Type, p.WeaponId));
                continue;
            }
            if (p.Life <= 0) continue;
            if (--write != pi) list[write] = p;
        }
        if (write != 0) list.RemoveRange(0, write);
    }

    private static bool TryHit(Simulation sim, Projectile p, Vector2 from, Vector2 to)
    {
        float segLen = Vector2.Distance(from, to);
        int samples = Math.Max(1, (int)MathF.Ceiling(segLen / 0.4f));
        var cand = sim.QueryBuffer;
        cand.Clear();
        sim.Grid.Query(from, sim.Grid.MaxRadius + segLen, cand, p.Faction);
        foreach (var ship in cand)
        {
            if (ship.Destroyed || ship.Faction == p.Faction || ship.Id == p.Ignore) continue;
            // kaba test: parçanın yarıçapı
            float r = ship.Design.Radius + segLen;
            if (Vector2.DistanceSquared(ship.Position, from) > r * r) continue;

            for (int k = 1; k <= samples; k++)
            {
                var pt = Vector2.Lerp(from, to, k / (float)samples);
                var local = FlightModel.Rotate(pt - ship.Position, -ship.Angle);
                if (!ship.Design.TryHit(local, out int part)) continue; // boş köşe: geçer
                if (!HullDamage.Solid(ship, local, part)) continue; // kopmuş kare: mermi delikten geçer
                // hıza göre sıyırma (görev 138): küçük ve hızlı gemi güdümsüz mermiden kaçabilir
                if (p.Homing <= 0 && World.Gunnery.Evades(sim, ship, p)) { p.Ignore = ship.Id; break; }
                part = World.Gunnery.AimedPart(sim, ship, p, part, pt); // hedefli ateş (görev 144)
                float dmg = p.Damage * sim.Combat.DamageScale * World.Gunnery.SizeFactor(p.Size, ship) * World.Criticals.Roll(sim, p, ship) * World.Round13.HitFactor(sim, p, ship, part) * Arsenal.RangeFactor(p);
                if (sim.Battle is not null && ship.Faction != 0 && sim.FindShip(p.OwnerId) is { Faction: 0 }) World.Battle.OnHitType(sim, ship, p.Type, dmg);
                ship.LastHitBy = p.OwnerId;
                if (sim.Battle is not null && ship.Faction != 0 && sim.FindShip(p.OwnerId) is { } shooter) World.Battle.OnHit(sim, shooter, dmg);
                if (p.Ion) World.Gunnery.IonHit(ship, dmg);
                float before=ship.ImpactReceived;
                ApplyHit(sim, ship, pt, part, dmg, p.Type, p.WeaponId, p.Gun);
                if(sim.FindShip(p.OwnerId) is {} owner)owner.ImpactDealt+=ship.ImpactReceived-before;
                World.Round12.TorpedoSplashAt(sim, p, ship, pt, dmg);
                World.Round13.AfterHit(sim, p, ship, pt, dmg);
                if (p.OwnerId == sim.PlayerShipId && ship.Faction != 0) World.OfficerXp.OnPlayerHit(sim);
                p.Position = pt;
                return true;
            }
        }
        return false;
    }

    // ------------------------------------------------------------- hasar

    /// <summary>Kalkan → zırh/parça → gövde (karar 348).</summary>
    public static void ApplyHit(Simulation sim, Ship ship, Vector2 worldPoint, int partIndex, float damage, DamageType type, string weaponId = "", PartDef? gun = null)
    {
        float vsShield = gun?.VsShield ?? 1f, vsArmor = gun?.VsArmor ?? 1f, vsHull = gun?.VsHull ?? 1f;
        var cs = sim.Combat;
        if (sim.Mech.God && ship == sim.PlayerShip) return; // hile: tanrı kipi
        ship.ShieldRegenTimer = cs.ShieldRegenDelay * World.Round15.RegenDelay(ship);

        // 1) Kalkan
        if (ship.Shield > 0)
        {
            float mul = cs.Multiplier(type, DamageLayer.Shield) * vsShield;
            float effective = damage * mul;
            float absorbed = MathF.Min(ship.Shield, effective);
            ship.Shield -= absorbed;
            ship.ImpactReceived+=absorbed;
            if (ship.Shield <= 0.0001f && absorbed > 0 && ship.ShieldMax > 0) World.Round15.OnShieldBreak(sim, ship, worldPoint); // kalkan çöküşü (görev 333)
            damage = mul > 0 ? (effective - absorbed) / mul : damage;
            sim.Emit(new CombatEvent(CombatEventKind.ShieldHit, worldPoint, ship.Id, partIndex, type, weaponId));
            if (damage <= 0.0001f) return;
        }

        sim.Emit(new CombatEvent(CombatEventKind.Hit, worldPoint, ship.Id, partIndex, type, weaponId));

        // 2) Parça (zırh plakası ya da başka parça)
        float hullDamage = 0, partDealt = 0, vsHullOnly = vsHull;
        if (partIndex >= 0 && ship.IsPartAlive(partIndex))
        {
            var def = ship.Design.Parts[partIndex].Def;
            var layer = def.Category == PartCategory.Armor ? DamageLayer.Armor : DamageLayer.Hull;
            float mul = cs.Multiplier(type, layer) * (layer == DamageLayer.Armor ? vsArmor : vsHull);
            if (layer == DamageLayer.Armor)
            {
                mul *= Arsenal.Resist(def, type); // zırh malzemesi (reaktif, seramik, kristal...)
                if (type == DamageType.Energy && def.HasTag("crystal") && ship.ShieldMax > 0) // kristal: emilen enerji kalkana
                    ship.Shield = MathF.Min(ship.ShieldMax, ship.Shield + damage * Arsenal.CrystalToShield);
            }
            float dealt = damage * mul;
            partDealt = dealt;
            ship.ImpactReceived+=Math.Min(dealt,Math.Max(0,ship.PartHp[partIndex]));
            float before = ship.PartHp[partIndex];
            ship.PartHp[partIndex] = before - dealt;
            if (ship.PartHp[partIndex] <= 0)
            {
                ship.PartHp[partIndex] = 0;
                float overflow = (dealt - before) / MathF.Max(mul, 0.0001f);
                hullDamage = overflow * cs.OverflowToHull;
                ship.OnPartDestroyed(partIndex);
                World.Roster.OnPartDestroyed(sim, ship, partIndex);
                sim.Emit(new CombatEvent(CombatEventKind.PartDestroyed, worldPoint, ship.Id, partIndex, type, weaponId));
                World.Criticals.ReactorBlast(sim, ship, worldPoint, def); // reaktör ikincil patlaması (görev 204)
            }
        }
        else
        {
            hullDamage = damage; // boş gövde hücresi ya da zaten yok olmuş parça
        }

        World.DamageControl.OnHit(sim, ship, partIndex, partDealt, hullDamage * cs.Multiplier(type, DamageLayer.Hull), type); // yangın / yırtılma (C12)

        // 3) Gövde: hasar vurulan kareye işler (küçük gövde, kule ve yuvada tek can)
        if (hullDamage > 0)
        {
            float dealt = hullDamage * cs.Multiplier(type, DamageLayer.Hull) * vsHullOnly;
            float hpBefore=ship.HullHp;
            if (HullDamage.Applies(ship)) HullDamage.Apply(sim, ship, worldPoint, dealt, type, weaponId);
            else ship.HullHp -= dealt;
            if (ship.HullHp <= 0) ship.HullHp = 0;
            ship.ImpactReceived+=Math.Max(0,hpBefore-ship.HullHp);
        }
        if (hullDamage > 0 || partDealt > 0) HullDamage.Fate(sim, ship);
    }

    private static float Deg(float d) => d * MathF.PI / 180f;
}
