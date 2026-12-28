using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Direction = LastConvoy.ConvoyLayerPreview.Direction;
using Mode = LastConvoy.FarmMission.Mode;

namespace LastConvoy.Editor
{
    internal static class ReloadPoseCheck
    {
        // Resolve the actual glove UVs instead of assuming a painter's order.
        [Serializable] sealed class Catalog { public Piece[] entries; }
        [Serializable] sealed class Piece { public string name; public int id, x, y, w, h; }

        sealed class Pose
        {
            public Vector2 right, left, muzzle, off;
            public int props;
            public readonly List<(SpriteRenderer, Sprite, Vector3, Quaternion, Vector3, Color, int)> layers =
                new List<(SpriteRenderer, Sprite, Vector3, Quaternion, Vector3, Color, int)>();

            public bool Same(Pose other) => muzzle == other.muzzle && off == other.off &&
                                            layers.SequenceEqual(other.layers);
        }

        static void Check(bool ok, string why)
        {
            if (!ok) throw new InvalidOperationException("[Reload] " + why);
        }

        internal static void Verify(FarmMission game)
        {
            var rig = game.rig;
            var gear = ConvoyLibrary.Gear;
            var old = new[] { (int)rig.head, (int)rig.jacket, (int)rig.trousers,
                              (int)rig.pack, (int)rig.scarf, (int)rig.weapon };
            bool auto = game.autoAttack;
            var parts = Resources.Load<Texture2D>("ConvoyLayers/Parts");
            var atlas = JsonUtility.FromJson<Catalog>(Resources.Load<TextAsset>("ConvoyLayers/Catalog").text);
            var gloves = atlas.entries.Where(p => p.name == "glove").ToDictionary(
                p => p.id, p => new Rect(p.x, parts.height - p.y - p.h, p.w, p.h));
            var previous = rig.muzzleMarker;
            var marker = new GameObject("Reload check muzzle").transform;
            marker.SetParent(rig.transform, false);
            rig.muzzleMarker = marker;

            Pose Read(string context)
            {
                var pose = new Pose { muzzle = rig.MuzzleLocal, off = rig.OffMuzzleLocal };
                Check(marker.localPosition == (Vector3)pose.muzzle, context + " detached muzzle marker");
                Rect glove = gloves[gear.slots[1].items[(int)rig.jacket].art];
                int right = 0, left = 0;
                foreach (var view in rig.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (!view.enabled || !view.gameObject.activeInHierarchy) continue;
                    var t = view.transform;
                    var p = t.localPosition;
                    var s = t.localScale;
                    var q = t.localRotation;
                    Check(view.sprite && view.sprite.texture && p.sqrMagnitude < 16 && s.sqrMagnitude < 100 &&
                          Mathf.Abs(q.z) <= 1.001f && Mathf.Abs(q.w) <= 1.001f, context + " invalid " + view.name);
                    pose.layers.Add((view, view.sprite, p, q, s, view.color, view.sortingOrder));
                    if (view.name.StartsWith("Reload prop ", StringComparison.Ordinal))
                    {
                        Check(t.parent == rig.transform && view.gameObject.layer == rig.gameObject.layer,
                              context + " detached prop");
                        if (view.color.a > 0 && s.x * s.y != 0) pose.props++;
                    }
                    else if (view.sprite.texture == parts && view.sprite.rect == glove)
                    {
                        if (s.x > 0) { right++; pose.right = p; }
                        else { left++; pose.left = p; }
                    }
                }
                Check(right == 1 && left == 1, context + " missing or duplicate glove");
                Check(pose.layers.Count - pose.props >= 18, context + " incomplete outfit");
                return pose;
            }

            try
            {
                int cases = 0;
                for (int gun = 0; gun < gear.weapons.Length; gun++)
                {
                    var spec = gear.weapons[gun];
                    if (spec.Melee) continue;
                    float grasp = spec.family == WeaponFamily.Dual ? .51f*(1-spec.handDelay) : .46f;
                    var phases = new[] { .22f, grasp, .72f, .9f };
                    for (int d = 0; d < 8; d++)
                    foreach (bool moving in new[] { false, true })
                    {
                        rig.ResetPose();
                        rig.Wear(0, 0, 0, 0, 0, gun);
                        var axis = new Vector2(Mathf.Cos(-d*Mathf.PI/4), Mathf.Sin(-d*Mathf.PI/4));
                        var frame = new ActorFrame {
                            run = (Direction)((d+2)%8), aim = (Direction)d, moving = moving,
                            shotAge = 10, batFrame = -1, rollDirection = (Direction)d, rollPhase = .5f,
                            action = new ActionPose { weapon = spec, rightAim = axis, leftAim = axis,
                                                      rightAge = 10, leftAge = 10 }
                        };
                        string context = $"{spec.id}/{frame.aim}/{(moving ? "run" : "idle")}";
                        Pose Sample(float progress, bool roll = false)
                        {
                            frame.action.reloadProgress = progress;
                            frame.rolling = roll;
                            rig.SampleFrame(frame);
                            return Read(context + " at " + progress);
                        }

                        var rest = Sample(0);
                        Check(rest.props == 0, context + " prop before reload");
                        bool right = false, left = false, muzzle = false, off = false;
                        foreach (float phase in phases)
                        {
                            var p = Sample(phase);
                            right |= p.right != rest.right;
                            left |= p.left != rest.left;
                            muzzle |= p.muzzle != rest.muzzle;
                            off |= p.off != rest.off;
                            if (phase != grasp) continue;
                            Check(p.props > 0 && p.Same(Sample(phase)), context + " paused reload");
                            rig.Wear(2, 2, 2, 4, 4, gun);
                            var dressed = Sample(phase);
                            Check(dressed.props > 0 && dressed.muzzle == p.muzzle && dressed.off == p.off &&
                                  dressed.left == p.left && dressed.right == p.right, context + " wardrobe drift");
                            rig.Wear(0, 0, 0, 0, 0, gun);
                            Check(Sample(phase, true).props == 0, context + " prop during roll");
                            Check(p.Same(Sample(phase)), context + " failed to resume after roll");
                        }
                        Check(right && left && muzzle && (spec.family != WeaponFamily.Dual || off),
                              context + " static glove or muzzle");
                        Check(rest.Same(Sample(1)) && rest.Same(Sample(0)), context + " incomplete return");
                        cases++;
                    }
                }
                Check(cases >= 6*8*2, "Missing firearm poses");

                // Exercise the combat-to-rig handoff and holstering without advancing a tick.
                game.Wear(5, gear.WeaponIndex("rifle"));
                game.Begin(Mode.Practice);
                game.autoAttack = false;
                var w = game.weapons;
                var target = game.Feet + Vector2.right * 6 + Vector2.up * (17 * FarmMap.Px);
                game.Step(1f/60, Vector2.zero, target, true, false);
                w.Reload();
                for (int i = 0; i < 90 && w.ReloadProgress < .46f; i++)
                    game.Step(1f/60, Vector2.zero, target, false, false);
                Check(w.ReloadProgress >= .46f && Read("live reload").props > 0, "Combat did not drive the pose");
                game.Wear(5, gear.WeaponIndex("fire-axe"));
                Check(w.ReloadProgress == 0 && Read("swap").props == 0, "Reload leaked into melee");
                Debug.Log($"[PlayCheck] Reload | {cases} poses, gloves, muzzle, pause, wardrobe, roll, switch OK");
            }
            finally
            {
                rig.muzzleMarker = previous;
                UnityEngine.Object.Destroy(marker.gameObject);
                rig.Wear(old[0], old[1], old[2], old[3], old[4], old[5]);
                game.Begin(Mode.Ready);
                game.autoAttack = auto;
            }
        }
    }
}
