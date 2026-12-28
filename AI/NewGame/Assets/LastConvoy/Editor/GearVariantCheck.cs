using System;
using System.IO;
using UnityEngine;

namespace LastConvoy.Editor
{
    internal static class GearVariantCheck
    {
        static void Check(bool ok, string reason)
        {
            if (!ok) throw new InvalidOperationException("[Gear] " + reason);
        }

        static int Rifle(ConvoyLibrary gear)
        {
            int index = Array.FindIndex(gear.weapons, w => w.family == WeaponFamily.Direct && w.bullet == BulletKind.Rifle);
            return index >= 0 ? index : Array.FindIndex(gear.weapons, w => w.family == WeaponFamily.Direct);
        }

        static void VerifyDraft(ConvoyLibrary source)
        {
            var draft = ConvoyLibrary.Parse(JsonUtility.ToJson(source));
            int index = GearDraft.Duplicate(draft, Rifle(draft));
            var gun = draft.weapons[index];
            var original = draft.weapons[Rifle(draft)];
            Check(gun.hotkey == 0 && gun.id != original.id && gun.pool != original.pool &&
                  gun.interval == original.interval && gun.art == original.art &&
                  gun.reloadStyle == original.reloadStyle && gun.action == original.action, "Copy defaults");
            draft.startWeapon = draft.trialWeapon = gun.id;
            draft.rangeWeapons = new[] { gun.id, original.id };
            foreach (var item in draft.weapons) if(item.hotkey==9) item.hotkey=0;
            gun.hotkey=9;
            string renamed = gun.id + "-renamed";
            GearDraft.Rename(draft, index, renamed);
            Check(gun.id == renamed && draft.startWeapon == gun.id && draft.trialWeapon == gun.id &&
                  draft.rangeWeapons[0] == gun.id && draft.rangeWeapons[1] == original.id, "Rename references");

            int melee = Array.FindIndex(draft.weapons, w => w.Melee);
            int copy = GearDraft.Duplicate(draft, melee);
            draft.Validate();
            Check(draft.WeaponForKey(9)==index && draft.WeaponIndex(renamed)==index, "Renamed weapon binding");
            var hit = draft.weapons[melee].Action.strikes[0];
            int damage = hit.damage;
            draft.weapons[copy].Action.strikes[0].damage++;
            Check(hit.damage == damage, "Melee variant edited the original action");
            string saved = JsonUtility.ToJson(draft);
            ConvoyLayerPreview.CheckArt(ConvoyLibrary.Parse(saved));

            void Reject(Action<ConvoyLibrary> edit, string reason)
            {
                var invalid = ConvoyLibrary.Parse(saved);
                edit(invalid);
                try { invalid.Validate(); }
                catch (InvalidDataException) { return; }
                throw new InvalidOperationException("[Gear] Accepted " + reason);
            }
            Reject(g => g.weapons[index].hotkey = g.weapons[Rifle(g)].hotkey = 9, "duplicate hotkey");
            Reject(g => {
                g.weapons[index].pool = original.pool;
                g.weapons[index].capacity = original.capacity + 1;
            }, "incompatible magazines");
            Reject(g => g.weapons[index].reloadMount = 1.2f, "invalid reload mount");
            Reject(g => g.rangeWeapons[0] = "", "missing range weapon");
            Reject(g => g.rangeWeapons[0] = g.rangeWeapons[1], "duplicate range selection");
            Reject(g => g.weapons[index].reloadStyle = ReloadStyle.Drum, "wrong reload style");
            Reject(g => g.startWeapon = "", "missing starter");
            Array.Reverse(draft.weapons);
            draft.Validate();
            Check(draft.weapons[draft.WeaponForKey(9)].id==renamed &&
                  draft.WeaponForKey(9)==draft.WeaponIndex(draft.startWeapon),"Reordered weapon binding");
        }

        internal static void Verify(FarmMission game)
        {
            var gear = ConvoyLibrary.Gear;
            VerifyDraft(gear);
            // Keep the same library instance used by the HUD, rig and combat.
            // No asset import, file write or cache reset during Play Mode.
            var weapons = gear.weapons;
            var actions = gear.actions;
            var range = gear.rangeWeapons;
            int initial = (int)game.rig.weapon;
            bool auto = game.autoAttack;
            try
            {
                int rifle = Rifle(gear);
                int index = GearDraft.Duplicate(gear, rifle);
                var variant = gear.weapons[index];
                variant.capacity = 3;
                variant.damage = 47;
                variant.reload = .4f;
                variant.bullet = BulletKind.Rifle;
                variant.pellets = 1;
                variant.bulletSpeed = 1200;
                variant.spread = 0;
                gear.rangeWeapons = new string[range.Length + 1];
                gear.rangeWeapons[0] = variant.id;
                range.CopyTo(gear.rangeWeapons, 1);
                gear.Validate();
                game.StartRange();
                var w = game.weapons;
                Check(game.rig.Equipped == variant && w.Ammo == 3, "Range did not select variant");
                var target = game.Boss.Position + Vector2.up * (30 * FarmMap.Px);
                void Step(bool fire = false) => game.Step(1f/60, Vector2.zero, target, fire, false);
                for (int i = 0; i < 12 && w.Ammo == 3; i++) Step(true);
                Check(w.Ammo == 2 && w.BulletsInFlight == variant.pellets, "Variant shot");
                game.Wear(5, rifle);
                Check(w.Ammo == weapons[rifle].capacity, "Original shared variant magazine");
                for (int i = 0; i < 90 && w.BulletsInFlight > 0; i++) Step();
                Check(game.Boss.MaxHealth - game.Boss.Health == 47, "Variant damage after switch");
                game.RangeGun(0);
                Check(w.Ammo == 2, "Variant lost remaining rounds");
                w.Reload();
                for (int i = 0; i < 12; i++) Step();
                Check(Mathf.Abs(w.Pose.reloadProgress - .5f) < .001f && w.Ammo == 2, "Variant reload timing");
                for (int i = 0; i < 13; i++) Step();
                Check(w.Ammo == 3 && w.ReloadProgress == 0, "Variant reload completion");
                Debug.Log($"[PlayCheck] Gear | copy, rename, validation, melee isolation, weapon #{index+1}, range, shot, hit and reload OK");
            }
            finally
            {
                gear.weapons = weapons;
                gear.actions = actions;
                gear.rangeWeapons = range;
                gear.Validate();
                game.Wear(5, initial);
                game.Begin(FarmMission.Mode.Ready);
                game.autoAttack = auto;
            }
        }
    }
}
