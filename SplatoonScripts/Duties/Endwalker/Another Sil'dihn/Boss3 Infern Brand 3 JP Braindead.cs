using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons;
using ECommons.DalamudServices;
using ECommons.GameFunctions;
using ECommons.Hooks.ActionEffectTypes;
using Splatoon;
using Splatoon.Memory;
using Splatoon.SplatoonScripting;
using Splatoon.Utility;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace SplatoonScriptsOfficial.Duties.Endwalker.Another_Sil_dihn;

public class Boss3_Infern_Brand_3_JP_Braindead : SplatoonScript
{
    #region Metadata

    public override Metadata? Metadata => new(1, "mirage");
    public override HashSet<uint>? ValidTerritories => [1075, 1076];

    #endregion

    #region Constants

    private const string Step2Layout = "step2";
    private const string Step3Layout = "step3";
    private const string GuideName = "Guide";
    private const float PortalLength = 10f;
    private const float FieldX = 289f;
    private const float FieldZ = -105f;
    private const float PortalNearRange = 4f;
    private const uint PortalId = 0x1EB761;
    private const uint StatusCallOfThePortal = 3276;
    private const uint StatusRiteOfPassage = 3277;

    #endregion

    #region Config

    private IPlayerCharacter BasePlayer => Controller.BasePlayer;

    #endregion

    #region State

    private int _brand;
    private long _brand3At;
    private readonly List<Portal> _portals = [];
    private bool _destKnown;
    private Dest _dest;
    private bool _sawRite;
    private bool _done;

    #endregion

    #region Types

    // No IEzConfig in this script.

    private enum Dest
    {
        NorthOuter,
        NorthInner,
        SouthInner,
        SouthOuter,
    }

    private struct Portal
    {
        public Vector3 Origin;
        public Vector3 Dest;
    }

    #endregion

    #region LifeCycle

    public override void OnSetup()
    {
        Controller.RegisterElementFromCode(GuideName, """{"Name":"Guide","Enabled":false,"refX":0.0,"refY":0.0,"refZ":0.0,"radius":1.0,"Filled":false,"fillIntensity":0.5,"thicc":6.0,"tether":true}""", overwrite: true);

        if(Controller.TryRegisterLayoutFromCode(Step2Layout, """
            ~Lv2~{"Name":"step2","ZoneLockH":[1076,1075],"ElementsL":[{"Name":"North Outer","type":0,"Enabled":false,"refX":286.848,"refY":-119.958,"refZ":533.0,"radius":1.0,"Filled":false,"fillIntensity":0.5,"thicc":6.0,"tether":true},{"Name":"North Inner","type":0,"Enabled":false,"refX":282.719,"refY":-112.071,"refZ":533.0,"radius":1.0,"Filled":false,"fillIntensity":0.5,"thicc":6.0,"tether":true},{"Name":"South Inner","type":0,"Enabled":false,"refX":295.162,"refY":-98.098,"refZ":533.0,"radius":1.0,"Filled":false,"fillIntensity":0.5,"thicc":6.0,"tether":true},{"Name":"South Outer","type":0,"Enabled":false,"refX":291.415,"refY":-90.068,"refZ":533.0,"radius":1.0,"Filled":false,"fillIntensity":0.5,"thicc":6.0,"tether":true}]}
            """, out var step2, overwrite: true))
            step2.Enabled = false;

        if(Controller.TryRegisterLayoutFromCode(Step3Layout, """
            ~Lv2~{"Name":"step3","ZoneLockH":[1076,1075],"ElementsL":[{"Name":"North Outer","type":0,"Enabled":false,"refX":286.848,"refY":-119.958,"refZ":533.0,"radius":1.0,"Filled":false,"fillIntensity":0.5,"thicc":6.0,"tether":true},{"Name":"North Inner","type":0,"Enabled":false,"refX":282.719,"refY":-112.071,"refZ":533.0,"radius":1.0,"Filled":false,"fillIntensity":0.5,"thicc":6.0,"tether":true},{"Name":"South Inner","type":0,"Enabled":false,"refX":295.162,"refY":-98.098,"refZ":533.0,"radius":1.0,"Filled":false,"fillIntensity":0.5,"thicc":6.0,"tether":true},{"Name":"South Outer","type":0,"Enabled":false,"refX":291.415,"refY":-90.068,"refZ":533.0,"radius":1.0,"Filled":false,"fillIntensity":0.5,"thicc":6.0,"tether":true}]}
            """, out var step3, overwrite: true))
            step3.Enabled = false;
    }

    public override void OnStartingCast(uint source, uint castId)
    {
        if(castId != 29841) return;
        _brand++;
        if(_brand != 3) return;
        _brand3At = Environment.TickCount64;
        _portals.Clear();
        _destKnown = false;
        _sawRite = false;
        _done = false;
    }

    public override void OnObjectEffect(uint target, uint data1, uint data2)
    {
        var turn = data1 is 64 or 128 || data2 is 64 or 128 ? -MathF.PI / 2f
            : data1 is 256 or 512 || data2 is 256 or 512 ? MathF.PI / 2f
            : 0f;
        if(turn == 0f || !target.TryGetObject(out var source) || source == null) return;
        if(_brand != 3 || MathF.Abs(source.Position.Z - FieldZ) < 15f) return;

        var origin = source.Position;
        var dest = origin + PortalLength * new Vector3(MathF.Sin(source.Rotation + turn), 0f, MathF.Cos(source.Rotation + turn));
        for(var index = 0; index < _portals.Count; index++)
        {
            var dx = _portals[index].Origin.X - origin.X;
            var dz = _portals[index].Origin.Z - origin.Z;
            if(dx * dx + dz * dz > 1f) continue;
            _portals[index] = new Portal { Origin = origin, Dest = dest };
            return;
        }

        _portals.Add(new Portal { Origin = origin, Dest = dest });
    }

    public override void OnVFXSpawn(uint target, string vfxPath)
    {
        if(_brand != 3) return;
        Dest dest;
        if(vfxPath == "vfx/common/eff/m0058stlp8c0c.avfx") dest = Dest.NorthOuter;
        else if(vfxPath == "vfx/common/eff/m0058stlp11c0c.avfx") dest = Dest.NorthInner;
        else if(vfxPath == "vfx/common/eff/m0058stlp7c0c.avfx") dest = Dest.SouthInner;
        else if(vfxPath == "vfx/common/eff/m0058stlp12c0c.avfx") dest = Dest.SouthOuter;
        else return;

        if(!target.TryGetObject(out var obj) || obj == null) return;
        if(obj.EntityId != BasePlayer.EntityId)
        {
            if(obj.DataId != PortalId || MathF.Abs(obj.Position.Z - FieldZ) >= 15f) return;
            var dx = obj.Position.X - BasePlayer.Position.X;
            var dz = obj.Position.Z - BasePlayer.Position.Z;
            if(dx * dx + dz * dz > PortalNearRange) return;
        }

        _destKnown = true;
        _dest = dest;
    }

    public override void OnActionEffectEvent(ActionEffectSet set)
    {
        if(_brand != 3 || !_sawRite) return;
        var rite = false;
        foreach(var status in BasePlayer.StatusList)
        {
            if(status != null && status.StatusId == StatusRiteOfPassage)
                rite = true;
        }

        if(rite) return;
        if(set.Header.ActionID is 29883 or 30413)
            _done = true;
    }

    public override void OnUpdate()
    {
        var call = false;
        var rite = false;
        foreach(var status in BasePlayer.StatusList)
        {
            if(status == null) continue;
            if(status.StatusId == StatusCallOfThePortal) call = true;
            if(status.StatusId == StatusRiteOfPassage) rite = true;
        }

        if(rite)
            _sawRite = true;

        if(_brand == 3)
        {
            Dest playerDest = default;
            var playerPath = "";
            var playerTime = 0L;
            if(BasePlayer.TryGetVfx(out var playerFx) && playerFx != null)
            {
                foreach(var pair in playerFx)
                {
                    if(pair.Value.SpawnTime < _brand3At || pair.Value.SpawnTime < playerTime) continue;
                    if(pair.Key == "vfx/common/eff/m0058stlp8c0c.avfx") playerDest = Dest.NorthOuter;
                    else if(pair.Key == "vfx/common/eff/m0058stlp11c0c.avfx") playerDest = Dest.NorthInner;
                    else if(pair.Key == "vfx/common/eff/m0058stlp7c0c.avfx") playerDest = Dest.SouthInner;
                    else if(pair.Key == "vfx/common/eff/m0058stlp12c0c.avfx") playerDest = Dest.SouthOuter;
                    else continue;
                    playerPath = pair.Key;
                    playerTime = pair.Value.SpawnTime;
                }
            }

            IGameObject? near = null;
            var bestDist = PortalNearRange;
            foreach(var obj in Svc.Objects)
            {
                if(obj.DataId != PortalId || MathF.Abs(obj.Position.Z - FieldZ) >= 15f) continue;
                var dx = obj.Position.X - BasePlayer.Position.X;
                var dz = obj.Position.Z - BasePlayer.Position.Z;
                var dist = dx * dx + dz * dz;
                if(dist > bestDist) continue;
                bestDist = dist;
                near = obj;
            }

            Dest portalDest = default;
            var portalPath = "";
            var portalTime = 0L;
            if(near != null && near.TryGetVfx(out var portalFx) && portalFx != null)
            {
                foreach(var pair in portalFx)
                {
                    if(pair.Value.SpawnTime < _brand3At || pair.Value.SpawnTime < portalTime) continue;
                    if(pair.Key == "vfx/common/eff/m0058stlp8c0c.avfx") portalDest = Dest.NorthOuter;
                    else if(pair.Key == "vfx/common/eff/m0058stlp11c0c.avfx") portalDest = Dest.NorthInner;
                    else if(pair.Key == "vfx/common/eff/m0058stlp7c0c.avfx") portalDest = Dest.SouthInner;
                    else if(pair.Key == "vfx/common/eff/m0058stlp12c0c.avfx") portalDest = Dest.SouthOuter;
                    else continue;
                    portalPath = pair.Key;
                    portalTime = pair.Value.SpawnTime;
                }
            }

            if(playerPath.Length > 0 || portalPath.Length > 0)
            {
                var usePortal = portalPath.Length > 0 && (playerPath.Length == 0 || portalTime > playerTime);
                _destKnown = true;
                _dest = usePortal ? portalDest : playerDest;
            }
        }

        var step2 = Controller.GetRegisteredLayouts().SafeSelect(Step2Layout);
        var step3 = Controller.GetRegisteredLayouts().SafeSelect(Step3Layout);
        if(_brand != 3 || _done || !_destKnown)
        {
            if(Controller.TryGetElementByName(GuideName, out var hideGuide))
                hideGuide.Enabled = false;
            if(step2 != null)
            {
                step2.Enabled = false;
                foreach(var name in new[] { "North Outer", "North Inner", "South Inner", "South Outer" })
                {
                    var element = step2.GetElement(name);
                    if(element != null)
                        element.Enabled = false;
                }
            }

            if(step3 != null)
            {
                step3.Enabled = false;
                foreach(var name in new[] { "North Outer", "North Inner", "South Inner", "South Outer" })
                {
                    var element = step3.GetElement(name);
                    if(element != null)
                        element.Enabled = false;
                }
            }

            return;
        }

        if(call)
        {
            if(step2 != null)
            {
                step2.Enabled = false;
                foreach(var name in new[] { "North Outer", "North Inner", "South Inner", "South Outer" })
                {
                    var element = step2.GetElement(name);
                    if(element != null)
                        element.Enabled = false;
                }
            }

            if(step3 != null)
            {
                step3.Enabled = false;
                foreach(var name in new[] { "North Outer", "North Inner", "South Inner", "South Outer" })
                {
                    var element = step3.GetElement(name);
                    if(element != null)
                        element.Enabled = false;
                }
            }

            var north = _dest is Dest.NorthOuter or Dest.NorthInner;
            Portal portal = default;
            var found = false;
            foreach(var candidate in _portals)
            {
                if(MathF.Abs(candidate.Origin.Z - FieldZ) < 15f) continue;
                if(MathF.Abs(candidate.Dest.X - FieldX) > 15f || MathF.Abs(candidate.Dest.Z - FieldZ) > 20f) continue;
                if(north != candidate.Origin.Z < FieldZ) continue;
                if(north && candidate.Dest.Z <= candidate.Origin.Z) continue;
                if(!north && candidate.Dest.Z >= candidate.Origin.Z) continue;
                if(found && MathF.Abs(candidate.Origin.Z - FieldZ) <= MathF.Abs(portal.Origin.Z - FieldZ)) continue;
                portal = candidate;
                found = true;
            }

            if(!found)
            {
                if(Controller.TryGetElementByName(GuideName, out var missing))
                    missing.Enabled = false;
                return;
            }

            var point = _dest is Dest.NorthOuter or Dest.SouthOuter ? portal.Origin : portal.Dest;
            if(!Controller.TryGetElementByName(GuideName, out var guide)) return;
            guide.SetRefPosition(point);
            guide.color = Controller.AttentionColor;
            guide.Enabled = true;
            return;
        }

        if(rite)
        {
            if(Controller.TryGetElementByName(GuideName, out var hideGuide))
                hideGuide.Enabled = false;
            if(step3 != null)
            {
                step3.Enabled = false;
                foreach(var name in new[] { "North Outer", "North Inner", "South Inner", "South Outer" })
                {
                    var element = step3.GetElement(name);
                    if(element != null)
                        element.Enabled = false;
                }
            }

            var swapped = _dest switch
            {
                Dest.NorthOuter => Dest.NorthInner,
                Dest.NorthInner => Dest.NorthOuter,
                Dest.SouthInner => Dest.SouthOuter,
                _ => Dest.SouthInner,
            };
            var label = swapped switch
            {
                Dest.NorthOuter => "North Outer",
                Dest.NorthInner => "North Inner",
                Dest.SouthInner => "South Inner",
                _ => "South Outer",
            };
            if(step2 == null) return;
            step2.Enabled = true;
            foreach(var name in new[] { "North Outer", "North Inner", "South Inner", "South Outer" })
            {
                var element = step2.GetElement(name);
                if(element == null) continue;
                var show = name == label;
                element.Enabled = show;
                if(show)
                    element.color = Controller.AttentionColor;
            }

            return;
        }

        if(_sawRite)
        {
            if(Controller.TryGetElementByName(GuideName, out var hideGuide))
                hideGuide.Enabled = false;
            if(step2 != null)
            {
                step2.Enabled = false;
                foreach(var name in new[] { "North Outer", "North Inner", "South Inner", "South Outer" })
                {
                    var element = step2.GetElement(name);
                    if(element != null)
                        element.Enabled = false;
                }
            }

            var label = _dest switch
            {
                Dest.NorthOuter => "North Outer",
                Dest.NorthInner => "North Inner",
                Dest.SouthInner => "South Inner",
                _ => "South Outer",
            };
            if(step3 == null) return;
            step3.Enabled = true;
            foreach(var name in new[] { "North Outer", "North Inner", "South Inner", "South Outer" })
            {
                var element = step3.GetElement(name);
                if(element == null) continue;
                var show = name == label;
                element.Enabled = show;
                if(show)
                    element.color = Controller.AttentionColor;
            }

            return;
        }

        if(Controller.TryGetElementByName(GuideName, out var idleGuide))
            idleGuide.Enabled = false;
        if(step2 != null)
        {
            step2.Enabled = false;
            foreach(var name in new[] { "North Outer", "North Inner", "South Inner", "South Outer" })
            {
                var element = step2.GetElement(name);
                if(element != null)
                    element.Enabled = false;
            }
        }

        if(step3 != null)
        {
            step3.Enabled = false;
            foreach(var name in new[] { "North Outer", "North Inner", "South Inner", "South Outer" })
            {
                var element = step3.GetElement(name);
                if(element != null)
                    element.Enabled = false;
            }
        }
    }

    public override void OnReset()
    {
        _brand = 0;
        _brand3At = 0;
        _portals.Clear();
        _destKnown = false;
        _sawRite = false;
        _done = false;
        if(Controller.TryGetElementByName(GuideName, out var guide))
            guide.Enabled = false;
        var step2 = Controller.GetRegisteredLayouts().SafeSelect(Step2Layout);
        var step3 = Controller.GetRegisteredLayouts().SafeSelect(Step3Layout);
        if(step2 != null)
        {
            step2.Enabled = false;
            foreach(var name in new[] { "North Outer", "North Inner", "South Inner", "South Outer" })
            {
                var element = step2.GetElement(name);
                if(element != null)
                    element.Enabled = false;
            }
        }

        if(step3 != null)
        {
            step3.Enabled = false;
            foreach(var name in new[] { "North Outer", "North Inner", "South Inner", "South Outer" })
            {
                var element = step3.GetElement(name);
                if(element != null)
                    element.Enabled = false;
            }
        }
    }

    #endregion
}
