using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons;
using ECommons.Configuration;
using ECommons.DalamudServices;
using ECommons.GameFunctions;
using ECommons.Hooks.ActionEffectTypes;
using Splatoon;
using Splatoon.Memory;
using Splatoon.SplatoonScripting;
using Splatoon.Utility;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace SplatoonScriptsOfficial.Duties.Endwalker.Another_Sil_dihn;

public class Boss3_Visualizer : SplatoonScript
{
    #region Metadata

    public override Metadata? Metadata => new(1, "mirage");
    public override HashSet<uint>? ValidTerritories => [1075, 1076];

    #endregion

    #region Constants

    private const string Brand1Layout = "Infern Brand 1";
    private const string Brand2Layout = "Infern Brand 2";
    private const string Brand3Layout = "Infern Brand 3";
    private const string Brand4Layout = "Infern Brand 4";
    private const string StrikeLayout = "Firesteel Strike";
    private const int BurnCount = 4;
    private const int PartyCount = 4;
    private const int JumpCount = 2;
    private const float BeaconLength = 65f;
    private const float BeaconHalfWidth = 4f;
    private const int EastFontCount = 3;
    private const int NorthFontCount = 2;
    private const int PortalCount = 4;
    private const float FontLength = 100f;
    private const float MirrorLength = 60f;
    private const float PortalLength = 10f;
    private const float FieldX = 289f;
    private const float FieldZ = -105f;
    private const float WaitOffset = 5f;
    private const float LaserLength = 40f;
    private const float Near = 1f;
    private const float PortalNearRange = 4f;
    private const uint BossNorth = 0x39AA;
    private const uint BossSouth = 0x39E1;
    private const uint LaserNorth = 0x39AC;
    private const uint LaserSouth = 0x39E2;
    private const uint FontNameId = 0x2C85;
    private const uint PortalId = 0x1EB761;
    private const uint StatusCallOfThePortal = 3276;
    private const uint StatusRiteOfPassage = 3277;
    private const uint ColorGreen = 3355508480;
    private const uint ColorBlue = 3372154880;
    private const uint ColorRed = 3355443455;
    private const uint ColorBlack = 3355443200;

    #endregion

    #region Config

    private Config C => Controller.GetConfig<Config>();
    private IPlayerCharacter BasePlayer => Controller.BasePlayer;

    #endregion

    #region State

    private int _brand;
    private long _brand3At;
    private readonly List<Vector3> _burns = [];
    private readonly List<Mirror> _mirrors = [];
    private readonly List<Portal> _portals = [];
    private bool? _fontWaveEastWest;
    private bool _fontWaveHit;
    private bool _shadowFirstHit;
    private bool _shadowSecondHit;
    private bool _sawFirstLasers;
    private bool _firstHalfDone;
    private bool _playerPortalKnown;
    private bool _playerNorth;
    private bool _strikeActive;
    private bool _beaconActive;
    private int _cleaves;
    private readonly List<uint> _jumpTargets = [];

    #endregion

    #region Types

    private sealed class Config : IEzConfig
    {
        public bool EnableBrand1 = true;
        public bool EnableBrand2 = true;
        public bool ShowStartPosition = true;
        public bool ShowWrongLaser = true;
        public bool ShowLaserNumber = true;
        public bool EnableBrand3 = true;
        public bool ShowInvalidTeleporter;
        public bool EnableBrand4 = true;
        public bool EnableFiresteelStrike = true;
        public Vector4 BallsOfFireColor = 0xFF0050FFu.ToVector4();
        public Vector4 ArcaneFontColor = 0xFF0050FFu.ToVector4();
        public Vector4 CastShadowColor = 0xFF00FFFFu.ToVector4();
        public Vector4 FiresteelStrikeColor = 0xFF0000FFu.ToVector4();
    }

    private struct Mirror
    {
        public Vector3 Position;
        public float Rotation;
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
        if(Controller.TryRegisterLayoutFromCode(Brand1Layout, """
            ~Lv2~{"Name":"Infern Brand 1","ZoneLockH":[1076,1075],"ElementsL":[{"Name":"Burn 1","type":0,"Enabled":false,"radius":12.0,"color":4278210815,"Filled":true,"fillIntensity":0.2},{"Name":"Burn 2","type":0,"Enabled":false,"radius":12.0,"color":4278210815,"Filled":true,"fillIntensity":0.2},{"Name":"Burn 3","type":0,"Enabled":false,"radius":12.0,"color":4278210815,"Filled":true,"fillIntensity":0.2},{"Name":"Burn 4","type":0,"Enabled":false,"radius":12.0,"color":4278210815,"Filled":true,"fillIntensity":0.2}]}
            """, out var brand1, overwrite: true))
            brand1.Enabled = false;

        if(Controller.TryRegisterLayoutFromCode(Brand2Layout, """
            ~Lv2~{"Name":"Infern Brand 2","ZoneLockH":[1076,1075],"ElementsL":[{"Name":"Laser Red 1 N","type":3,"offY":40.0,"radius":0.0,"color":3355443455,"thicc":4.0,"Filled":false,"refActorDataID":14764,"refActorComparisonType":3,"refActorRequireBuff":true,"refActorBuffId":[2397],"refActorUseBuffParam":true,"refActorBuffParam":450,"includeRotation":true},{"Name":"Laser Red 1 S","type":3,"offY":40.0,"radius":0.0,"color":3355443455,"thicc":4.0,"Filled":false,"refActorDataID":14818,"refActorComparisonType":3,"refActorRequireBuff":true,"refActorBuffId":[2397],"refActorUseBuffParam":true,"refActorBuffParam":450,"includeRotation":true},{"Name":"Laser Red 2 N","type":3,"offY":40.0,"radius":0.0,"color":3355443455,"thicc":4.0,"Filled":false,"refActorDataID":14764,"refActorComparisonType":3,"refActorRequireBuff":true,"refActorBuffId":[2397],"refActorUseBuffParam":true,"refActorBuffParam":451,"includeRotation":true},{"Name":"Laser Red 2 S","type":3,"offY":40.0,"radius":0.0,"color":3355443455,"thicc":4.0,"Filled":false,"refActorDataID":14818,"refActorComparisonType":3,"refActorRequireBuff":true,"refActorBuffId":[2397],"refActorUseBuffParam":true,"refActorBuffParam":451,"includeRotation":true},{"Name":"Laser Red 3 N","type":3,"offY":40.0,"radius":0.0,"color":3355443455,"thicc":4.0,"Filled":false,"refActorDataID":14764,"refActorComparisonType":3,"refActorRequireBuff":true,"refActorBuffId":[2397],"refActorUseBuffParam":true,"refActorBuffParam":452,"includeRotation":true},{"Name":"Laser Red 3 S","type":3,"offY":40.0,"radius":0.0,"color":3355443455,"thicc":4.0,"Filled":false,"refActorDataID":14818,"refActorComparisonType":3,"refActorRequireBuff":true,"refActorBuffId":[2397],"refActorUseBuffParam":true,"refActorBuffParam":452,"includeRotation":true},{"Name":"Laser Red 4 N","type":3,"offY":40.0,"radius":0.0,"color":3355443455,"thicc":4.0,"Filled":false,"refActorDataID":14764,"refActorComparisonType":3,"refActorRequireBuff":true,"refActorBuffId":[2397],"refActorUseBuffParam":true,"refActorBuffParam":453,"includeRotation":true},{"Name":"Laser Red 4 S","type":3,"offY":40.0,"radius":0.0,"color":3355443455,"thicc":4.0,"Filled":false,"refActorDataID":14818,"refActorComparisonType":3,"refActorRequireBuff":true,"refActorBuffId":[2397],"refActorUseBuffParam":true,"refActorBuffParam":453,"includeRotation":true},{"Name":"Laser Blue 1 N","type":3,"offY":40.0,"radius":0.0,"color":3372154880,"thicc":4.0,"Filled":false,"refActorDataID":14764,"refActorComparisonType":3,"refActorRequireBuff":true,"refActorBuffId":[2397],"refActorUseBuffParam":true,"refActorBuffParam":454,"includeRotation":true},{"Name":"Laser Blue 1 S","type":3,"offY":40.0,"radius":0.0,"color":3372154880,"thicc":4.0,"Filled":false,"refActorDataID":14818,"refActorComparisonType":3,"refActorRequireBuff":true,"refActorBuffId":[2397],"refActorUseBuffParam":true,"refActorBuffParam":454,"includeRotation":true},{"Name":"Laser Blue 2 N","type":3,"offY":40.0,"radius":0.0,"color":3372154880,"thicc":4.0,"Filled":false,"refActorDataID":14764,"refActorComparisonType":3,"refActorRequireBuff":true,"refActorBuffId":[2397],"refActorUseBuffParam":true,"refActorBuffParam":455,"includeRotation":true},{"Name":"Laser Blue 2 S","type":3,"offY":40.0,"radius":0.0,"color":3372154880,"thicc":4.0,"Filled":false,"refActorDataID":14818,"refActorComparisonType":3,"refActorRequireBuff":true,"refActorBuffId":[2397],"refActorUseBuffParam":true,"refActorBuffParam":455,"includeRotation":true},{"Name":"Laser Blue 3 N","type":3,"offY":40.0,"radius":0.0,"color":3372154880,"thicc":4.0,"Filled":false,"refActorDataID":14764,"refActorComparisonType":3,"refActorRequireBuff":true,"refActorBuffId":[2397],"refActorUseBuffParam":true,"refActorBuffParam":456,"includeRotation":true},{"Name":"Laser Blue 3 S","type":3,"offY":40.0,"radius":0.0,"color":3372154880,"thicc":4.0,"Filled":false,"refActorDataID":14818,"refActorComparisonType":3,"refActorRequireBuff":true,"refActorBuffId":[2397],"refActorUseBuffParam":true,"refActorBuffParam":456,"includeRotation":true},{"Name":"Laser Blue 4 N","type":3,"offY":40.0,"radius":0.0,"color":3372154880,"thicc":4.0,"Filled":false,"refActorDataID":14764,"refActorComparisonType":3,"refActorRequireBuff":true,"refActorBuffId":[2397],"refActorUseBuffParam":true,"refActorBuffParam":457,"includeRotation":true},{"Name":"Laser Blue 4 S","type":3,"offY":40.0,"radius":0.0,"color":3372154880,"thicc":4.0,"Filled":false,"refActorDataID":14818,"refActorComparisonType":3,"refActorRequireBuff":true,"refActorBuffId":[2397],"refActorUseBuffParam":true,"refActorBuffParam":457,"includeRotation":true},{"Name":"Correct 1","type":2,"Enabled":false,"radius":0.0,"color":3355508480,"thicc":8.0,"Filled":false},{"Name":"Correct 2","type":2,"Enabled":false,"radius":0.0,"color":3355508480,"thicc":8.0,"Filled":false},{"Name":"East 1","type":2,"Enabled":false,"radius":5.0,"color":4278210815,"Filled":true,"fillIntensity":0.2,"thicc":0.0},{"Name":"East 2","type":2,"Enabled":false,"radius":5.0,"color":4278210815,"Filled":true,"fillIntensity":0.2,"thicc":0.0},{"Name":"East 3","type":2,"Enabled":false,"radius":5.0,"color":4278210815,"Filled":true,"fillIntensity":0.2,"thicc":0.0},{"Name":"North 1","type":2,"Enabled":false,"radius":5.0,"color":4278210815,"Filled":true,"fillIntensity":0.2,"thicc":0.0},{"Name":"North 2","type":2,"Enabled":false,"radius":5.0,"color":4278210815,"Filled":true,"fillIntensity":0.2,"thicc":0.0},{"Name":"Shadow 1","type":4,"radius":65.0,"coneAngleMin":-15,"coneAngleMax":15,"color":4294902015,"Filled":true,"fillIntensity":0.2,"refActorNPCNameID":11393,"refActorRequireCast":true,"refActorCastId":[29852,30397],"refActorComparisonType":6,"includeRotation":true},{"Name":"Shadow 2","type":4,"radius":65.0,"coneAngleMin":-15,"coneAngleMax":15,"color":4294902015,"Filled":true,"fillIntensity":0.2,"refActorNPCNameID":11393,"refActorRequireCast":true,"refActorCastId":[29854,30398],"refActorUseCastTime":true,"refActorCastTimeMin":5.5,"refActorCastTimeMax":7.5,"refActorComparisonType":6,"includeRotation":true},{"Name":"Debuff 1","type":1,"radius":0.0,"color":0,"Filled":false,"overlayBGColor":0,"overlayTextColor":3355508480,"overlayVOffset":2.0,"overlayFScale":5.0,"thicc":5.0,"overlayText":"","refActorRequireBuff":true,"refActorBuffId":[3268,3272],"refActorComparisonType":1,"refActorType":1,"includeRotation":true,"onlyVisible":true},{"Name":"Debuff 2","type":1,"radius":0.0,"color":0,"Filled":false,"overlayBGColor":0,"overlayTextColor":3355508480,"overlayVOffset":2.0,"overlayFScale":5.0,"thicc":5.0,"overlayText":"","refActorRequireBuff":true,"refActorBuffId":[3269,3273],"refActorComparisonType":1,"refActorType":1,"includeRotation":true,"onlyVisible":true},{"Name":"Debuff 3","type":1,"radius":0.0,"color":0,"Filled":false,"overlayBGColor":0,"overlayTextColor":3355508480,"overlayVOffset":2.0,"overlayFScale":5.0,"thicc":5.0,"overlayText":"","refActorRequireBuff":true,"refActorBuffId":[3270,3274],"refActorComparisonType":1,"refActorType":1,"includeRotation":true,"onlyVisible":true},{"Name":"Debuff 4","type":1,"radius":0.0,"color":0,"Filled":false,"overlayBGColor":0,"overlayTextColor":3355508480,"overlayVOffset":2.0,"overlayFScale":5.0,"thicc":5.0,"overlayText":"","refActorRequireBuff":true,"refActorBuffId":[3271,3275],"refActorComparisonType":1,"refActorType":1,"includeRotation":true,"onlyVisible":true},{"Name":"Blue 1 A","type":0,"Enabled":false,"radius":0.0,"Filled":false,"overlayBGColor":0,"overlayTextColor":3372154880,"overlayVOffset":1.12,"overlayFScale":3.0,"thicc":0.0,"overlayText":""},{"Name":"Blue 1 B","type":0,"Enabled":false,"radius":0.0,"Filled":false,"overlayBGColor":0,"overlayTextColor":3372154880,"overlayVOffset":1.12,"overlayFScale":3.0,"thicc":0.0,"overlayText":""},{"Name":"Blue 2 A","type":0,"Enabled":false,"radius":0.0,"Filled":false,"overlayBGColor":0,"overlayTextColor":3372154880,"overlayVOffset":1.12,"overlayFScale":3.0,"thicc":0.0,"overlayText":""},{"Name":"Blue 2 B","type":0,"Enabled":false,"radius":0.0,"Filled":false,"overlayBGColor":0,"overlayTextColor":3372154880,"overlayVOffset":1.12,"overlayFScale":3.0,"thicc":0.0,"overlayText":""},{"Name":"Blue 3 A","type":0,"Enabled":false,"radius":0.0,"Filled":false,"overlayBGColor":0,"overlayTextColor":3372154880,"overlayVOffset":1.12,"overlayFScale":3.0,"thicc":0.0,"overlayText":""},{"Name":"Blue 3 B","type":0,"Enabled":false,"radius":0.0,"Filled":false,"overlayBGColor":0,"overlayTextColor":3372154880,"overlayVOffset":1.12,"overlayFScale":3.0,"thicc":0.0,"overlayText":""},{"Name":"Blue 4 A","type":0,"Enabled":false,"radius":0.0,"Filled":false,"overlayBGColor":0,"overlayTextColor":3372154880,"overlayVOffset":1.12,"overlayFScale":3.0,"thicc":0.0,"overlayText":""},{"Name":"Blue 4 B","type":0,"Enabled":false,"radius":0.0,"Filled":false,"overlayBGColor":0,"overlayTextColor":3372154880,"overlayVOffset":1.12,"overlayFScale":3.0,"thicc":0.0,"overlayText":""},{"Name":"Red 1 A","type":0,"Enabled":false,"radius":0.0,"Filled":false,"overlayBGColor":0,"overlayTextColor":3355443455,"overlayVOffset":1.12,"overlayFScale":3.0,"thicc":0.0,"overlayText":""},{"Name":"Red 1 B","type":0,"Enabled":false,"radius":0.0,"Filled":false,"overlayBGColor":0,"overlayTextColor":3355443455,"overlayVOffset":1.12,"overlayFScale":3.0,"thicc":0.0,"overlayText":""},{"Name":"Red 2 A","type":0,"Enabled":false,"radius":0.0,"Filled":false,"overlayBGColor":0,"overlayTextColor":3355443455,"overlayVOffset":1.12,"overlayFScale":3.0,"thicc":0.0,"overlayText":""},{"Name":"Red 2 B","type":0,"Enabled":false,"radius":0.0,"Filled":false,"overlayBGColor":0,"overlayTextColor":3355443455,"overlayVOffset":1.12,"overlayFScale":3.0,"thicc":0.0,"overlayText":""},{"Name":"Red 3 A","type":0,"Enabled":false,"radius":0.0,"Filled":false,"overlayBGColor":0,"overlayTextColor":3355443455,"overlayVOffset":1.12,"overlayFScale":3.0,"thicc":0.0,"overlayText":""},{"Name":"Red 3 B","type":0,"Enabled":false,"radius":0.0,"Filled":false,"overlayBGColor":0,"overlayTextColor":3355443455,"overlayVOffset":1.12,"overlayFScale":3.0,"thicc":0.0,"overlayText":""},{"Name":"Red 4 A","type":0,"Enabled":false,"radius":0.0,"Filled":false,"overlayBGColor":0,"overlayTextColor":3355443455,"overlayVOffset":1.12,"overlayFScale":3.0,"thicc":0.0,"overlayText":""},{"Name":"Red 4 B","type":0,"Enabled":false,"radius":0.0,"Filled":false,"overlayBGColor":0,"overlayTextColor":3355443455,"overlayVOffset":1.12,"overlayFScale":3.0,"thicc":0.0,"overlayText":""},{"Name":"Wait 1","type":0,"Enabled":false,"radius":1.5,"thicc":4.0,"Filled":false,"color":3355508480,"overlayText":"start","overlayTextColor":3355508480,"overlayBGColor":2684354560,"overlayFScale":1.4},{"Name":"Wait 2","type":0,"Enabled":false,"radius":1.5,"thicc":4.0,"Filled":false,"color":3355508480,"overlayText":"start","overlayTextColor":3355508480,"overlayBGColor":2684354560,"overlayFScale":1.4}]}
            """, out var brand2, overwrite: true))
            brand2.Enabled = false;

        if(Controller.TryRegisterLayoutFromCode(Brand3Layout, """
            ~Lv2~{"Name":"Infern Brand 3","ZoneLockH":[1076,1075],"ElementsL":[{"Name":"From 1","type":0,"Enabled":false,"radius":1.8,"color":3355508480,"thicc":5.0,"Filled":true,"fillIntensity":0.505},{"Name":"From 2","type":0,"Enabled":false,"radius":1.8,"color":3355508480,"thicc":5.0,"Filled":true,"fillIntensity":0.505},{"Name":"From 3","type":0,"Enabled":false,"radius":1.8,"color":3355508480,"thicc":5.0,"Filled":true,"fillIntensity":0.505},{"Name":"From 4","type":0,"Enabled":false,"radius":1.8,"color":3355508480,"thicc":5.0,"Filled":true,"fillIntensity":0.505},{"Name":"Turn 1","type":0,"Enabled":false,"radius":1.8,"color":3355508480,"thicc":5.0,"Filled":true,"fillIntensity":0.505},{"Name":"Turn 2","type":0,"Enabled":false,"radius":1.8,"color":3355508480,"thicc":5.0,"Filled":true,"fillIntensity":0.505},{"Name":"Turn 3","type":0,"Enabled":false,"radius":1.8,"color":3355508480,"thicc":5.0,"Filled":true,"fillIntensity":0.505},{"Name":"Turn 4","type":0,"Enabled":false,"radius":1.8,"color":3355508480,"thicc":5.0,"Filled":true,"fillIntensity":0.505},{"Name":"Line 1","type":2,"Enabled":false,"radius":0.3,"color":3355508480,"thicc":5.0,"Filled":true,"fillIntensity":0.498},{"Name":"Line 2","type":2,"Enabled":false,"radius":0.3,"color":3355508480,"thicc":5.0,"Filled":true,"fillIntensity":0.498},{"Name":"Line 3","type":2,"Enabled":false,"radius":0.3,"color":3355508480,"thicc":5.0,"Filled":true,"fillIntensity":0.498},{"Name":"Line 4","type":2,"Enabled":false,"radius":0.3,"color":3355508480,"thicc":5.0,"Filled":true,"fillIntensity":0.498}]}
            """, out var brand3, overwrite: true))
            brand3.Enabled = false;

        if(Controller.TryRegisterLayoutFromCode(Brand4Layout, """
            ~Lv2~{"Name":"Infern Brand 4","ZoneLockH":[1076,1075],"ElementsL":[{"Name":"East 1","type":2,"Enabled":false,"radius":5.0,"color":4278210815,"Filled":true,"fillIntensity":0.2},{"Name":"East 2","type":2,"Enabled":false,"radius":5.0,"color":4278210815,"Filled":true,"fillIntensity":0.2},{"Name":"East 3","type":2,"Enabled":false,"radius":5.0,"color":4278210815,"Filled":true,"fillIntensity":0.2},{"Name":"North 1","type":2,"Enabled":false,"radius":5.0,"color":4278210815,"Filled":true,"fillIntensity":0.2},{"Name":"North 2","type":2,"Enabled":false,"radius":5.0,"color":4278210815,"Filled":true,"fillIntensity":0.2}]}
            """, out var brand4, overwrite: true))
            brand4.Enabled = false;

        if(Controller.TryRegisterLayoutFromCode(StrikeLayout, """
            ~Lv2~{"Name":"Firesteel Strike","ZoneLockH":[1076,1075],"ElementsL":[{"Name":"Strike 1","type":0,"Enabled":false,"radius":9.5,"Donut":0.5,"color":4278190335,"Filled":true,"fillIntensity":0.2},{"Name":"Strike 2","type":0,"Enabled":false,"radius":9.5,"Donut":0.5,"color":4278190335,"Filled":true,"fillIntensity":0.2},{"Name":"Strike 3","type":0,"Enabled":false,"radius":9.5,"Donut":0.5,"color":4278190335,"Filled":true,"fillIntensity":0.2},{"Name":"Strike 4","type":0,"Enabled":false,"radius":9.5,"Donut":0.5,"color":4278190335,"Filled":true,"fillIntensity":0.2},{"Name":"Beacon 1","type":2,"Enabled":false,"radius":4.0,"color":3355443455,"Filled":true,"fillIntensity":0.2},{"Name":"Beacon 2","type":2,"Enabled":false,"radius":4.0,"color":3355443455,"Filled":true,"fillIntensity":0.2}]}
            """, out var strike, overwrite: true))
            strike.Enabled = false;
    }

    public override void OnStartingCast(uint source, uint castId)
    {
        if(castId == 29841)
        {
            _brand++;
            if(_brand == 1)
            {
                // inferno brand 1 start
                _burns.Clear();
            }
            if(_brand == 2)
            {
                // inferno brand 2 start
                _fontWaveEastWest = null;
                _fontWaveHit = false;
                _shadowFirstHit = false;
                _shadowSecondHit = false;
                _sawFirstLasers = false;
                _firstHalfDone = false;
            }
            if(_brand == 3)
            {
                // inferno brand 3 start
                _brand3At = Environment.TickCount64;
                _portals.Clear();
                _playerPortalKnown = false;
                _playerNorth = false;
            }
            if(_brand == 4)
            {
                // inferno brand 4 start
                _mirrors.Clear();
            }
        }
        if(castId == 29872)
        {
            // firesteel strike start
            _strikeActive = true;
            _beaconActive = false;
            _cleaves = 0;
            _jumpTargets.Clear();
        }

        if(castId == 29875)
        {
            // blessed beacon start
            _beaconActive = true;
            _cleaves = 0;
        }
    }

    public override void OnObjectEffect(uint target, uint data1, uint data2)
    {
        var turn = data1 is 64 or 128 || data2 is 64 or 128 ? -MathF.PI / 2f
            : data1 is 256 or 512 || data2 is 256 or 512 ? MathF.PI / 2f
            : 0f;
        if(turn == 0f || !target.TryGetObject(out var source) || source == null) return;
        var dest = source.Position + PortalLength * Direction(source.Rotation + turn);
        if(_brand == 1 && _burns.Count < BurnCount && ActorNear(source.Position, 0x39B0, 0x39E4) != null)
        {
            // inferno brand 1 portal
            _burns.Add(dest);
        }
        if(_brand == 4)
        {
            var font = ActorNear(source.Position, 0x39B2, 0x39E5);
            if(font != null)
            {
                // inferno brand 4 portal
                _mirrors.Add(new Mirror { Position = dest, Rotation = font.Rotation });
            }
        }

        if(_brand != 3 || !WallPortal(source.Position)) return;
        // inferno brand 3 portal
        for(var index = 0; index < _portals.Count; index++)
        {
            if(Flat(_portals[index].Origin, source.Position) > Near) continue;
            _portals[index] = new Portal { Origin = source.Position, Dest = dest };
            return;
        }

        if(_portals.Count >= PortalCount) return;
        _portals.Add(new Portal { Origin = source.Position, Dest = dest });
    }

    public override void OnVFXSpawn(uint target, string vfxPath)
    {
        if(_brand != 3) return;
        // inferno brand 3 player vfx
        var north = vfxPath is "vfx/common/eff/m0058stlp8c0c.avfx" or "vfx/common/eff/m0058stlp7c0c.avfx";
        if(!north && vfxPath is not ("vfx/common/eff/m0058stlp11c0c.avfx" or "vfx/common/eff/m0058stlp12c0c.avfx")) return;
        if(!target.TryGetObject(out var obj) || obj == null) return;
        if(obj.EntityId != BasePlayer.EntityId && (obj.DataId != PortalId || WallPortal(obj.Position) || Flat(obj.Position, BasePlayer.Position) > PortalNearRange)) return;
        _playerPortalKnown = true;
        _playerNorth = north;
    }

    public override void OnActionEffectEvent(ActionEffectSet set)
    {
        var id = set.Header.ActionID;
        if(id is 29840 or 30395 && set.Source != null)
        {
            // inferno brand 1 burn hit
            RemoveNear(_burns, set.Source.Position);
        }
        else if(id is 29852 or 30397)
        {
            // inferno brand 2 shadow first hit
            _shadowFirstHit = true;
        }
        else if(id is 29854 or 30398)
        {
            // inferno brand 2 shadow second hit
            _shadowSecondHit = true;
        }
        else if(id is 29862 or 30401 && set.Source != null)
        {
            if(_brand == 2)
            {
                // inferno brand 2 font hit
                _fontWaveHit = true;
            }
            // inferno brand 4 font hit
            _mirrors.RemoveAll(mirror => Flat(mirror.Position, set.Source.Position) <= Near);
        }
        else if(id is 29873 or 29874 or 30406 or 30407)
        {
            // firesteel strike jump hit
            IPlayerCharacter? target = set.Target as IPlayerCharacter;
            if(target == null)
            {
                foreach(var effect in set.TargetEffects)
                {
                    if(((uint)effect.TargetID).GetObject() is IPlayerCharacter player)
                    {
                        target = player;
                        break;
                    }
                }
            }

            if(target != null && !_jumpTargets.Contains(target.EntityId))
                _jumpTargets.Add(target.EntityId);
            if(_jumpTargets.Count >= JumpCount)
                _strikeActive = false;
        }
        else if(id is 29876 or 29877 or 30408 or 30409)
        {
            // blessed beacon hit
            _cleaves++;
            if(_cleaves >= JumpCount)
                _beaconActive = false;
        }
    }

    public override void OnUpdate()
        => Apply();

    public override void OnReset()
    {
        _brand = 0;
        _brand3At = 0;
        _burns.Clear();
        _mirrors.Clear();
        _portals.Clear();
        _playerPortalKnown = false;
        _strikeActive = false;
        _beaconActive = false;
        _cleaves = 0;
        _jumpTargets.Clear();
        _fontWaveEastWest = null;
        _fontWaveHit = false;
        _shadowFirstHit = false;
        _shadowSecondHit = false;
        _sawFirstLasers = false;
        _firstHalfDone = false;
        Apply();
    }

    public override void OnSettingsDraw()
    {
        ImGui.TextDisabled("Visualizer");
        ImGui.Separator();
        ImGui.Checkbox("Enable Infern Brand 1", ref C.EnableBrand1);
        ImGui.Checkbox("Enable Infern Brand 2", ref C.EnableBrand2);
        ImGui.Indent();
        ImGui.BeginDisabled(!C.EnableBrand2);
        ImGui.Checkbox("Show Start Position", ref C.ShowStartPosition);
        ImGui.Checkbox("Show Wrong Laser", ref C.ShowWrongLaser);
        ImGui.Checkbox("Show Laser Number", ref C.ShowLaserNumber);
        ImGui.EndDisabled();
        ImGui.Unindent();
        ImGui.Checkbox("Enable Infern Brand 3", ref C.EnableBrand3);
        ImGui.Indent();
        ImGui.BeginDisabled(!C.EnableBrand3);
        ImGui.Checkbox("Show Invalid Teleporter", ref C.ShowInvalidTeleporter);
        ImGui.EndDisabled();
        ImGui.Unindent();
        ImGui.Checkbox("Enable Infern Brand 4", ref C.EnableBrand4);
        ImGui.Checkbox("Enable Firesteel Strike", ref C.EnableFiresteelStrike);
        ImGui.Spacing();
        
        ImGui.TextDisabled("Colors");
        ImGui.Separator();
        ImGui.ColorEdit4("Balls of Fire", ref C.BallsOfFireColor, ImGuiColorEditFlags.NoInputs);
        ImGui.ColorEdit4("Arcane Fonts", ref C.ArcaneFontColor, ImGuiColorEditFlags.NoInputs);
        ImGui.ColorEdit4("Cast Shadow", ref C.CastShadowColor, ImGuiColorEditFlags.NoInputs);
        ImGui.ColorEdit4("Firesteel Strike", ref C.FiresteelStrikeColor, ImGuiColorEditFlags.NoInputs);
    }

    #endregion

    #region Private Method

    // Shows each brand layout only while that brand is active.
    private void Apply()
    {
        ApplyBrand1();
        ApplyBrand2();
        ApplyBrand3();
        ApplyBrand4();
        ApplyStrike();
    }

    // Fireball circles at the portal destination.
    private void ApplyBrand1()
    {
        var layout = FindLayout(Brand1Layout);
        if(layout == null) return;
        layout.Enabled = _brand == 1 && C.EnableBrand1;
        if(!layout.Enabled) return;

        for(var index = 0; index < BurnCount; index++)
        {
            if(index < _burns.Count)
            {
                ShowCircle(layout, $"Burn {index + 1}", _burns[index]);
                Tint(layout, $"Burn {index + 1}", C.BallsOfFireColor.ToUint());
            }
            else
                HideFixed(layout, $"Burn {index + 1}");
        }
    }

    // Lasers, the local player's two lasers, font lines, brand numbers, and cast shadow cones.
    private void ApplyBrand2()
    {
        var layout = FindLayout(Brand2Layout);
        if(layout == null) return;
        if(_brand != 2)
        {
            layout.Enabled = false;
            _fontWaveEastWest = null;
            _fontWaveHit = false;
            _shadowFirstHit = false;
            _shadowSecondHit = false;
            _sawFirstLasers = false;
            _firstHalfDone = false;
            return;
        }

        if(!C.EnableBrand2)
        {
            layout.Enabled = false;
            return;
        }

        layout.Enabled = true;
        Tint(layout, "Shadow 1", C.CastShadowColor.ToUint());
        Tint(layout, "Shadow 2", C.CastShadowColor.ToUint());
        var number = BrandNumber(BasePlayer);
        var red = new IBattleNpc?[5];
        var blue = new IBattleNpc?[5];
        IBattleNpc? correctEast = null;
        IBattleNpc? correctNorth = null;
        foreach(var npc in Svc.Objects.OfType<IBattleNpc>())
        {
            if(npc.DataId is not (LaserNorth or LaserSouth)) continue;
            if(!TryLaser(npc, out var order, out var eastWest)) continue;
            if(eastWest) blue[order] = npc;
            else red[order] = npc;
            if(order != number) continue;
            if(eastWest) correctEast = npc;
            else correctNorth = npc;
        }

        if(_fontWaveEastWest == null)
        {
            foreach(var font in Svc.Objects.OfType<IBattleNpc>())
            {
                if(font.NameId != FontNameId || !font.IsCharacterVisible()) continue;
                _fontWaveEastWest = EastWest(font.Rotation);
                break;
            }
        }

        if(_fontWaveEastWest != null && !_firstHalfDone)
        {
            var alive = false;
            for(var order = 1; order <= 4; order++)
            {
                if((_fontWaveEastWest.Value ? blue[order] : red[order]) != null)
                    alive = true;
            }

            if(alive) _sawFirstLasers = true;
            else if(_sawFirstLasers) _firstHalfDone = true;
        }

        DrawFonts(layout);
        var vulnerable = HasStatus(BasePlayer, 2941);
        var cutBlue = !vulnerable && _fontWaveEastWest != null && (_firstHalfDone ? !_fontWaveEastWest.Value : _fontWaveEastWest.Value);
        var cutRed = !vulnerable && _fontWaveEastWest != null && (_firstHalfDone ? _fontWaveEastWest.Value : !_fontWaveEastWest.Value);

        for(var order = 1; order <= 4; order++)
        {
            var showBlue = blue[order] != null && (C.ShowWrongLaser || ShowLaser(order, true, number, cutBlue, cutRed));
            var showRed = red[order] != null && (C.ShowWrongLaser || ShowLaser(order, false, number, cutBlue, cutRed));
            SetEnabled(layout, $"Laser Blue {order} N", showBlue);
            SetEnabled(layout, $"Laser Blue {order} S", showBlue);
            SetEnabled(layout, $"Laser Red {order} N", showRed);
            SetEnabled(layout, $"Laser Red {order} S", showRed);
        }

        if(cutBlue && correctEast != null && TryLaserLine(correctEast, out var eastStart, out var eastEnd))
            ShowFixed(layout, "Correct 1", eastStart, eastEnd);
        else
            HideFixed(layout, "Correct 1");
        if(cutRed && correctNorth != null && TryLaserLine(correctNorth, out var northStart, out var northEnd))
            ShowFixed(layout, "Correct 2", northStart, northEnd);
        else
            HideFixed(layout, "Correct 2");

        if(C.ShowLaserNumber)
            DrawLaserNumbers(layout, red, blue, number, cutBlue, cutRed);
        else
            HideLaserNumbers(layout);
        if(C.ShowStartPosition)
            DrawWaits(layout, number, red, blue);
        else
        {
            HideFixed(layout, "Wait 1");
            HideFixed(layout, "Wait 2");
        }
    }

    // Wall portal previews during Call of the Portal, then the local player's portal during Rite of Passage.
    private void ApplyBrand3()
    {
        var layout = FindLayout(Brand3Layout);
        if(layout == null) return;
        if(_brand != 3)
        {
            layout.Enabled = false;
            _portals.Clear();
            _playerPortalKnown = false;
            return;
        }

        if(!C.EnableBrand3)
        {
            layout.Enabled = false;
            return;
        }

        layout.Enabled = true;
        var shown = 0;
        var call = HasStatus(BasePlayer, StatusCallOfThePortal);
        var rite = HasStatus(BasePlayer, StatusRiteOfPassage);
        if(call)
        {
            foreach(var portal in _portals)
            {
                if(shown >= PortalCount) break;
                if(!C.ShowInvalidTeleporter && !InField(portal.Dest)) continue;
                DrawPortal(layout, shown, portal, true);
                shown++;
            }
        }
        else if(rite)
        {
            var playerFound = TryReadPlayerVfx(BasePlayer, out var playerNorth, out var playerTime);
            var portalFound = TryReadPlayerVfx(PortalNear(BasePlayer.Position), out var portalNorth, out var portalTime);
            if(playerFound || portalFound)
            {
                var usePortal = portalFound && (!playerFound || portalTime > playerTime);
                _playerNorth = usePortal ? portalNorth : playerNorth;
                _playerPortalKnown = true;
            }

            if(_playerPortalKnown)
            {
                var origin = BasePlayer.Position;
                DrawPortal(layout, shown, new Portal
                {
                    Origin = origin,
                    Dest = origin + new Vector3(0f, 0f, _playerNorth ? -PortalLength : PortalLength)
                }, false);
                shown++;
            }
        }

        for(var index = shown; index < PortalCount; index++)
        {
            HideFixed(layout, $"From {index + 1}");
            HideFixed(layout, $"Turn {index + 1}");
            HideFixed(layout, $"Line {index + 1}");
        }
    }

    // Mirror lines after a portal moves an arcane font.
    private void ApplyBrand4()
    {
        var layout = FindLayout(Brand4Layout);
        if(layout == null) return;
        if(_brand != 4)
        {
            layout.Enabled = false;
            return;
        }

        if(!C.EnableBrand4)
        {
            layout.Enabled = false;
            return;
        }

        layout.Enabled = true;
        var color = C.ArcaneFontColor.ToUint();
        var east = 0;
        var north = 0;
        foreach(var mirror in _mirrors)
        {
            var side = EastWest(mirror.Rotation);
            if(side && east < EastFontCount)
            {
                ShowFont(layout, $"East {east + 1}", mirror.Position, mirror.Rotation, MirrorLength, true, color);
                east++;
            }
            else if(!side && north < NorthFontCount)
            {
                ShowFont(layout, $"North {north + 1}", mirror.Position, mirror.Rotation, MirrorLength, true, color);
                north++;
            }
        }

        for(var index = east; index < EastFontCount; index++)
            HideFixed(layout, $"East {index + 1}");
        for(var index = north; index < NorthFontCount; index++)
            HideFixed(layout, $"North {index + 1}");
    }

    // Font lines on the brand 2 layout. The second wave waits until both shadow cones have landed.
    private void DrawFonts(Layout layout)
    {
        var color = C.ArcaneFontColor.ToUint();
        var east = 0;
        var north = 0;
        foreach(var font in Svc.Objects.OfType<IBattleNpc>())
        {
            if(font.NameId != FontNameId || !font.IsCharacterVisible()) continue;
            var side = EastWest(font.Rotation);
            if(_fontWaveEastWest == null || (side != _fontWaveEastWest && !(_shadowFirstHit && _shadowSecondHit))) continue;
            if(side && east < EastFontCount)
            {
                ShowFont(layout, $"East {east + 1}", font.Position, font.Rotation, FontLength, false, color);
                var eastLine = layout.GetElement($"East {east + 1}");
                if(eastLine != null)
                    eastLine.thicc = 0f;
                east++;
            }
            else if(!side && north < NorthFontCount)
            {
                ShowFont(layout, $"North {north + 1}", font.Position, font.Rotation, FontLength, false, color);
                var northLine = layout.GetElement($"North {north + 1}");
                if(northLine != null)
                    northLine.thicc = 0f;
                north++;
            }
        }

        for(var index = east; index < EastFontCount; index++)
            HideFixed(layout, $"East {index + 1}");
        for(var index = north; index < NorthFontCount; index++)
            HideFixed(layout, $"North {index + 1}");
    }

    // Blue labels are blue, red labels are red. The local laser to cut is green.
    private void DrawLaserNumbers(Layout layout, IBattleNpc?[] red, IBattleNpc?[] blue, int local, bool cutBlue, bool cutRed)
    {
        for(var order = 1; order <= 4; order++)
        {
            var blueColor = cutBlue && order == local ? ColorGreen : ColorBlue;
            var redColor = cutRed && order == local ? ColorGreen : ColorRed;
            if(C.ShowWrongLaser || ShowLaser(order, true, local, cutBlue, cutRed))
                DrawLaserLabels(layout, $"Blue {order}", blue[order], blueColor);
            else
                DrawLaserLabels(layout, $"Blue {order}", null, blueColor);
            if(C.ShowWrongLaser || ShowLaser(order, false, local, cutBlue, cutRed))
                DrawLaserLabels(layout, $"Red {order}", red[order], redColor);
            else
                DrawLaserLabels(layout, $"Red {order}", null, redColor);
        }
    }

    // Hides every laser number.
    private static void HideLaserNumbers(Layout layout)
    {
        for(var order = 1; order <= 4; order++)
        {
            HideFixed(layout, $"Blue {order} A");
            HideFixed(layout, $"Blue {order} B");
            HideFixed(layout, $"Red {order} A");
            HideFixed(layout, $"Red {order} B");
        }
    }

    // The local numbered laser. Before a cut color is known, both of that number stay visible.
    private static bool ShowLaser(int order, bool eastWest, int local, bool cutBlue, bool cutRed)
    {
        if(order != local) return false;
        if(!cutBlue && !cutRed) return true;
        return eastWest ? cutBlue : cutRed;
    }

    // Two numbers on one live laser. Hide both when that laser is gone.
    private static void DrawLaserLabels(Layout layout, string prefix, IBattleNpc? laser, uint color)
    {
        if(laser == null || !TryLaserLine(laser, out var start, out var end) || !ClipToField(start, end, out var visibleStart, out var visibleEnd))
        {
            HideFixed(layout, $"{prefix} A");
            HideFixed(layout, $"{prefix} B");
            return;
        }

        ShowLaserLabel(layout, $"{prefix} A", Vector3.Lerp(visibleStart, visibleEnd, 0.35f), color);
        ShowLaserLabel(layout, $"{prefix} B", Vector3.Lerp(visibleStart, visibleEnd, 0.65f), color);
    }

    // Places one laser number. Background stays transparent.
    private static void ShowLaserLabel(Layout layout, string name, Vector3 position, uint color)
    {
        ShowCircle(layout, name, position);
        var element = layout.GetElement(name);
        if(element == null) return;
        element.overlayBGColor = 0;
        element.overlayTextColor = color;
    }

    // Wait corners for the local brand, until the first font wave hits.
    private void DrawWaits(Layout layout, int number, IBattleNpc?[] red, IBattleNpc?[] blue)
    {
        if(_fontWaveHit || number == 0)
        {
            HideFixed(layout, "Wait 1");
            HideFixed(layout, "Wait 2");
            return;
        }

        var waits = new List<Vector3>();
        if(number == 1)
            AddWait(waits, red[1], blue[1]);
        else if(number == 2)
        {
            if(!AddWait(waits, red[2], blue[2]))
                AddWait(waits, red[1], blue[1]);
        }
        else if(number == 3)
        {
            if(!AddWait(waits, red[3], blue[3]) && !AddWait(waits, red[2], blue[2]))
                AddWait(waits, red[1], blue[1]);
        }
        else if(number == 4)
            AddWait(waits, red[1], blue[1]);

        for(var index = 0; index < 2; index++)
        {
            if(index < waits.Count)
            {
                ShowCircle(layout, $"Wait {index + 1}", waits[index]);
                var wait = layout.GetElement($"Wait {index + 1}");
                if(wait != null)
                {
                    wait.overlayFScale = 1.4f;
                    wait.overlayBGColor = 0xA0000000;
                }
            }
            else
                HideFixed(layout, $"Wait {index + 1}");
        }
    }

    // Adds the corner on the same side as both lasers. False when that corner is missing.
    private static bool AddWait(List<Vector3> waits, IBattleNpc? red, IBattleNpc? blue)
    {
        if(!TryWaitCorner(red, blue, out var corner)) return false;
        foreach(var wait in waits)
        {
            if(Flat(wait, corner) <= 0.01f) return true;
        }

        waits.Add(corner);
        return true;
    }

    // Corner at 5 from center, only when both lasers sit next to that corner.
    private static bool TryWaitCorner(IBattleNpc? red, IBattleNpc? blue, out Vector3 corner)
    {
        corner = default;
        if(red == null || blue == null) return false;
        var x = red.Position.X < FieldX ? FieldX - WaitOffset : FieldX + WaitOffset;
        var z = blue.Position.Z < FieldZ ? FieldZ - WaitOffset : FieldZ + WaitOffset;
        if(MathF.Abs(red.Position.X - x) > 2.5f || MathF.Abs(blue.Position.Z - z) > 2.5f) return false;
        corner = new Vector3(x, red.Position.Y, z);
        return true;
    }

    // Line from the laser along its facing. Length matches the layout laser.
    private static bool TryLaserLine(IBattleNpc laser, out Vector3 start, out Vector3 end)
    {
        var dir = Direction(laser.Rotation);
        var height = laser.Position.Y + 0.2f;
        start = new Vector3(laser.Position.X, height, laser.Position.Z);
        end = new Vector3(laser.Position.X + dir.X * LaserLength, height, laser.Position.Z + dir.Z * LaserLength);
        return true;
    }

    // Keeps the part of the laser that stays inside the field.
    private static bool ClipToField(Vector3 start, Vector3 end, out Vector3 clippedStart, out Vector3 clippedEnd)
    {
        clippedStart = start;
        clippedEnd = end;
        var dx = end.X - start.X;
        var dz = end.Z - start.Z;
        var t0 = 0f;
        var t1 = 1f;
        if(!ClipAxis(start.X, dx, FieldX - 15f, FieldX + 15f, ref t0, ref t1)) return false;
        if(!ClipAxis(start.Z, dz, FieldZ - 20f, FieldZ + 20f, ref t0, ref t1)) return false;
        clippedStart = new Vector3(start.X + dx * t0, start.Y, start.Z + dz * t0);
        clippedEnd = new Vector3(start.X + dx * t1, start.Y, start.Z + dz * t1);
        return true;
    }

    // Clips one axis of a segment to a range.
    private static bool ClipAxis(float origin, float delta, float min, float max, ref float t0, ref float t1)
    {
        if(MathF.Abs(delta) < 0.0001f)
            return origin >= min && origin <= max;

        var enter = (min - origin) / delta;
        var exit = (max - origin) / delta;
        if(enter > exit)
            (enter, exit) = (exit, enter);
        if(enter > t0) t0 = enter;
        if(exit < t1) t1 = exit;
        return t0 <= t1;
    }

    // Origin, destination, and the line between them. Only wall teleporters turn black outside the field.
    private static void DrawPortal(Layout layout, int index, Portal portal, bool invalidWhenOut)
    {
        var color = invalidWhenOut && !InField(portal.Dest) ? ColorBlack : ColorGreen;
        ShowCircle(layout, $"From {index + 1}", portal.Origin);
        ShowCircle(layout, $"Turn {index + 1}", portal.Dest);
        ShowFixed(layout, $"Line {index + 1}", portal.Origin, portal.Dest);
        Tint(layout, $"From {index + 1}", color);
        Tint(layout, $"Turn {index + 1}", color);
        Tint(layout, $"Line {index + 1}", color);
    }

    // Wall portals sit on the north or south edge.
    private static bool WallPortal(Vector3 position)
        => MathF.Abs(position.Z - FieldZ) >= 15f;

    // Newest of the four arrow VFX spawned on this object during brand 3.
    private bool TryReadPlayerVfx(IGameObject? obj, out bool north, out long spawnTime)
    {
        north = false;
        spawnTime = 0;
        if(obj == null || !obj.TryGetVfx(out var fx) || fx == null) return false;
        var found = false;
        foreach(var pair in fx)
        {
            if(pair.Value.SpawnTime < _brand3At || pair.Value.SpawnTime < spawnTime) continue;
            var side = pair.Key is "vfx/common/eff/m0058stlp8c0c.avfx" or "vfx/common/eff/m0058stlp7c0c.avfx";
            if(!side && pair.Key is not ("vfx/common/eff/m0058stlp11c0c.avfx" or "vfx/common/eff/m0058stlp12c0c.avfx")) continue;
            north = side;
            spawnTime = pair.Value.SpawnTime;
            found = true;
        }

        return found;
    }

    // In-field portal under the player. Wall portals are ignored.
    private static IGameObject? PortalNear(Vector3 position)
    {
        IGameObject? best = null;
        var bestDist = PortalNearRange;
        foreach(var obj in Svc.Objects)
        {
            if(obj.DataId != PortalId || WallPortal(obj.Position)) continue;
            var dist = Flat(obj.Position, position);
            if(dist > bestDist) continue;
            bestDist = dist;
            best = obj;
        }

        return best;
    }

    // True when the facing is east or west.
    private static bool EastWest(float rotation)
    {
        var dir = Direction(rotation);
        return MathF.Abs(dir.X) >= MathF.Abs(dir.Z);
    }

    // Straight line from a font. Mirrors extend both ways.
    private static void ShowFont(Layout layout, string name, Vector3 position, float rotation, float length, bool bothWays, uint color)
    {
        var dir = Direction(rotation);
        var height = position.Y + 0.2f;
        var start = bothWays
            ? new Vector3(position.X - dir.X * length, height, position.Z - dir.Z * length)
            : new Vector3(position.X, height, position.Z);
        var end = new Vector3(position.X + dir.X * length, height, position.Z + dir.Z * length);
        ShowFixed(layout, name, start, end);
        Tint(layout, name, color);
    }

    // Spread circles until both jumps land, then beacon lines until each cleave lands.
    private void ApplyStrike()
    {
        var layout = FindLayout(StrikeLayout);
        if(layout == null) return;
        if(!C.EnableFiresteelStrike || (!_strikeActive && !_beaconActive))
        {
            layout.Enabled = false;
            return;
        }

        layout.Enabled = true;
        var party = Controller.GetPartyMembers().Take(PartyCount).ToList();
        var strikeColor = C.FiresteelStrikeColor.ToUint();
        if(_strikeActive)
        {
            for(var index = 0; index < PartyCount; index++)
            {
                if(index < party.Count)
                {
                    ShowCircle(layout, $"Strike {index + 1}", party[index].Position);
                    Tint(layout, $"Strike {index + 1}", strikeColor);
                }
                else
                    HideFixed(layout, $"Strike {index + 1}");
            }
        }
        else
        {
            for(var index = 0; index < PartyCount; index++)
                HideFixed(layout, $"Strike {index + 1}");
        }

        var boss = Boss();
        for(var index = 0; index < JumpCount; index++)
        {
            if(!_beaconActive || index < _cleaves || boss == null || index >= _jumpTargets.Count || !TryPlayer(_jumpTargets[index], out var target))
            {
                HideFixed(layout, $"Beacon {index + 1}");
                continue;
            }

            var offset = target.Position - boss.Position;
            offset.Y = 0f;
            var length = offset.Length();
            if(length < 0.01f)
            {
                HideFixed(layout, $"Beacon {index + 1}");
                continue;
            }

            var end = boss.Position + offset / length * BeaconLength;
            ShowFixed(layout, $"Beacon {index + 1}", boss.Position, end);
            Tint(layout, $"Beacon {index + 1}", Intercepted(boss.Position, target.Position, party) ? ColorGreen : ColorRed);
        }
    }

    // Party member with this entity id.
    private bool TryPlayer(uint entityId, out IPlayerCharacter player)
    {
        foreach(var member in Controller.GetPartyMembers())
        {
            if(member.EntityId != entityId) continue;
            player = member;
            return true;
        }

        player = null!;
        return false;
    }

    // True when a player who was not jumped on stands between the boss and the target.
    private bool Intercepted(Vector3 boss, Vector3 target, List<IPlayerCharacter> party)
    {
        foreach(var member in party)
        {
            if(_jumpTargets.Contains(member.EntityId)) continue;
            if(Between(boss, target, member.Position))
                return true;
        }

        return false;
    }

    // True when the point is closer than the target and inside the beacon width.
    private static bool Between(Vector3 boss, Vector3 target, Vector3 point)
    {
        var toTarget = target - boss;
        var toPoint = point - boss;
        var length = MathF.Sqrt(toTarget.X * toTarget.X + toTarget.Z * toTarget.Z);
        if(length < 0.01f) return false;
        var dirX = toTarget.X / length;
        var dirZ = toTarget.Z / length;
        var along = toPoint.X * dirX + toPoint.Z * dirZ;
        if(along <= 0f || along >= length) return false;
        var side = MathF.Abs(toPoint.X * dirZ - toPoint.Z * dirX);
        return side <= BeaconHalfWidth;
    }

    // Shadowcaster boss for this duty.
    private static IBattleNpc? Boss()
    {
        foreach(var npc in Svc.Objects.OfType<IBattleNpc>())
        {
            if(npc.DataId is BossNorth or BossSouth)
                return npc;
        }

        return null;
    }

    // Returns one registered brand layout.
    private Layout? FindLayout(string name)
        => Controller.GetRegisteredLayouts().SafeSelect(name);

    // Places one fixed line.
    private static void ShowFixed(Layout layout, string name, Vector3 start, Vector3 end)
    {
        var line = layout.GetElement(name);
        if(line == null) return;
        line.SetRefPosition(start);
        line.SetOffPosition(end);
        line.Enabled = true;
    }

    // Places one fixed circle.
    private static void ShowCircle(Layout layout, string name, Vector3 position)
    {
        var circle = layout.GetElement(name);
        if(circle == null) return;
        circle.SetRefPosition(position);
        circle.Enabled = true;
    }

    // Sets one element color.
    private static void Tint(Layout layout, string name, uint color)
    {
        var element = layout.GetElement(name);
        if(element != null)
            element.color = color;
    }

    // Shows or hides one layout-drawn element.
    private static void SetEnabled(Layout layout, string name, bool enabled)
    {
        var element = layout.GetElement(name);
        if(element != null)
            element.Enabled = enabled;
    }

    // Hides one element.
    private static void HideFixed(Layout layout, string name)
    {
        var element = layout.GetElement(name);
        if(element != null)
            element.Enabled = false;
    }

    // True when the player has this status.
    private static bool HasStatus(IPlayerCharacter player, uint statusId)
    {
        foreach(var status in player.StatusList)
        {
            if(status != null && status.StatusId == statusId)
                return true;
        }

        return false;
    }

    // 1 through 4 from the local brand. Two status ids share one number.
    private static int BrandNumber(IPlayerCharacter player)
    {
        foreach(var status in player.StatusList)
        {
            if(status == null) continue;
            switch(status.StatusId)
            {
                case 3268 or 3272: return 1;
                case 3269 or 3273: return 2;
                case 3270 or 3274: return 3;
                case 3271 or 3275: return 4;
            }
        }

        return 0;
    }

    // Counter 2397. 1C2-1C5 are north-south lasers 1-4. 1C6-1C9 are east-west lasers 1-4.
    private static bool TryLaser(IBattleNpc npc, out int order, out bool horizontal)
    {
        order = 0;
        horizontal = false;
        foreach(var status in npc.StatusList)
        {
            if(status == null || status.StatusId != 2397) continue;
            switch(status.Param)
            {
                case 0x1C2: order = 1; return true;
                case 0x1C3: order = 2; return true;
                case 0x1C4: order = 3; return true;
                case 0x1C5: order = 4; return true;
                case 0x1C6: order = 1; horizontal = true; return true;
                case 0x1C7: order = 2; horizontal = true; return true;
                case 0x1C8: order = 3; horizontal = true; return true;
                case 0x1C9: order = 4; horizontal = true; return true;
            }
        }

        return false;
    }

    // Squared horizontal distance.
    private static float Flat(Vector3 origin, Vector3 target)
    {
        var dx = origin.X - target.X;
        var dz = origin.Z - target.Z;
        return dx * dx + dz * dz;
    }

    // Facing vector. Rotation 0 points south.
    private static Vector3 Direction(float rotation)
        => new(MathF.Sin(rotation), 0f, MathF.Cos(rotation));

    // Battle npc of either data id within 1m of the portal.
    private static IBattleNpc? ActorNear(Vector3 position, uint north, uint south)
    {
        foreach(var npc in Svc.Objects.OfType<IBattleNpc>())
        {
            if(npc.DataId != north && npc.DataId != south) continue;
            if(Flat(npc.Position, position) <= Near) return npc;
        }

        return null;
    }

    // Removes the stored point closest to the cast, within 1m.
    private static void RemoveNear(List<Vector3> points, Vector3 origin)
    {
        for(var index = 0; index < points.Count; index++)
        {
            if(Flat(points[index], origin) > Near) continue;
            points.RemoveAt(index);
            return;
        }
    }

    // Field is 15 east-west and 20 north-south from the center.
    private static bool InField(Vector3 position)
        => MathF.Abs(position.X - FieldX) <= 15f && MathF.Abs(position.Z - FieldZ) <= 20f;

    #endregion
}
