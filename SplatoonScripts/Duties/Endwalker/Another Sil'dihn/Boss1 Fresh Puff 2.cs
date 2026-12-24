using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons;
using ECommons.DalamudServices;
using ECommons.GameFunctions;
using ECommons.Hooks.ActionEffectTypes;
using Splatoon.SplatoonScripting;
using Splatoon.Utility;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace SplatoonScriptsOfficial.Duties.Endwalker.Another_Sil_dihn;

public class Boss1_Fresh_Puff_2 : SplatoonScript
{
    #region Metadata

    public override Metadata? Metadata => new(1, "mirage");
    public override HashSet<uint>? ValidTerritories => [1075, 1076];

    #endregion

    #region Constants

    private const int PuffCount = 4;
    private const string GuideName = "Guide";
    private const string BaitGxByby = """~Lv2~{"Name":"Silkie=G/Type=X/Order=BYBY","Enabled":false,"ZoneLockH":[1075,1076],"ElementsL":[{"Name":"1","refX":-320.0,"refY":-165.0,"refZ":471.0,"fillIntensity":0.5,"overlayText":"1"},{"Name":"2","refX":-320.0,"refY":-140.0,"refZ":471.0,"fillIntensity":0.5,"overlayText":"2"},{"Name":"3","refX":-350.0,"refY":-145.0,"refZ":471.0,"fillIntensity":0.5,"overlayText":"3"},{"Name":"4","refX":-350.0,"refY":-170.0,"refZ":471.0,"fillIntensity":0.5,"overlayText":"4"},{"Name":"!! DO NOT CHANGE !! Silkie","refX":-335.0,"refY":-155.0,"refZ":471.0,"radius":3.0,"color":4278255360,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"},{"Name":"!! DO NOT CHANGE !! NE","refX":-325.0,"refY":-165.0,"refZ":471.0,"radius":3.0,"color":4294901760,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"},{"Name":"!! DO NOT CHANGE !! SE","refX":-325.0,"refY":-145.0,"refZ":471.0,"radius":3.0,"color":4278255615,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"},{"Name":"!! DO NOT CHANGE !! SW","refX":-345.0,"refY":-145.0,"refZ":471.0,"radius":3.0,"color":4294901760,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"},{"Name":"!! DO NOT CHANGE !! NW","refX":-345.0,"refY":-165.0,"refZ":471.0,"radius":3.0,"color":4278255615,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"}]}""";
    private const string BaitGxYbyb = """~Lv2~{"Name":"Silkie=G/Type=X/Order=YBYB","Enabled":false,"ZoneLockH":[1075,1076],"ElementsL":[{"Name":"1","refX":-320.0,"refY":-170.0,"refZ":471.0,"fillIntensity":0.5,"overlayText":"1"},{"Name":"2","refX":-320.0,"refY":-145.0,"refZ":471.0,"fillIntensity":0.5,"overlayText":"2"},{"Name":"3","refX":-350.0,"refY":-140.0,"refZ":471.0,"fillIntensity":0.5,"overlayText":"3"},{"Name":"4","refX":-350.0,"refY":-165.0,"refZ":471.0,"fillIntensity":0.5,"overlayText":"4"},{"Name":"!! DO NOT CHANGE !! Silkie","refX":-335.0,"refY":-155.0,"refZ":471.0,"radius":3.0,"color":4278255360,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"},{"Name":"!! DO NOT CHANGE !! NE","refX":-325.0,"refY":-165.0,"refZ":471.0,"radius":3.0,"color":4278255615,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"},{"Name":"!! DO NOT CHANGE !! SE","refX":-325.0,"refY":-145.0,"refZ":471.0,"radius":3.0,"color":4294901760,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"},{"Name":"!! DO NOT CHANGE !! SW","refX":-345.0,"refY":-145.0,"refZ":471.0,"radius":3.0,"color":4278255615,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"},{"Name":"!! DO NOT CHANGE !! NW","refX":-345.0,"refY":-165.0,"refZ":471.0,"radius":3.0,"color":4294901760,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"}]}""";
    private const string BaitGpByby = """~Lv2~{"Name":"Silkie=G/Type=+/Order=BYBY","Enabled":false,"ZoneLockH":[1075,1076],"ElementsL":[{"Name":"1","refX":-330.0,"refY":-165.0,"refZ":471.0,"fillIntensity":0.5,"overlayText":"1"},{"Name":"2","refX":-320.0,"refY":-155.0,"refZ":471.0,"fillIntensity":0.5,"overlayText":"2"},{"Name":"3","refX":-340.0,"refY":-145.0,"refZ":471.0,"fillIntensity":0.5,"overlayText":"3"},{"Name":"4","refX":-350.0,"refY":-155.0,"refZ":471.0,"fillIntensity":0.5,"overlayText":"4"},{"Name":"!! DO NOT CHANGE !! Silkie","refX":-335.0,"refY":-155.0,"refZ":471.0,"radius":3.0,"color":4278255360,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"},{"Name":"!! DO NOT CHANGE !! N","refX":-335.0,"refY":-165.0,"refZ":471.0,"radius":3.0,"color":4294901760,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"},{"Name":"!! DO NOT CHANGE !! E","refX":-325.0,"refY":-155.0,"refZ":471.0,"radius":3.0,"color":4278255615,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"},{"Name":"!! DO NOT CHANGE !! S","refX":-335.0,"refY":-145.0,"refZ":471.0,"radius":3.0,"color":4294901760,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"},{"Name":"!! DO NOT CHANGE !! W","refX":-345.0,"refY":-155.0,"refZ":471.0,"radius":3.0,"color":4278255615,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"}]}""";
    private const string BaitGpYbyb = """~Lv2~{"Name":"Silkie=G/Type=+/Order=YBYB","Enabled":false,"ZoneLockH":[1075,1076],"ElementsL":[{"Name":"1","refX":-335.0,"refY":-170.0,"refZ":471.0,"fillIntensity":0.5,"overlayText":"1"},{"Name":"2","refX":-325.0,"refY":-150.0,"refZ":471.0,"fillIntensity":0.5,"overlayText":"2"},{"Name":"3","refX":-335.0,"refY":-140.0,"refZ":471.0,"fillIntensity":0.5,"overlayText":"3"},{"Name":"4","refX":-345.0,"refY":-160.0,"refZ":471.0,"fillIntensity":0.5,"overlayText":"4"},{"Name":"!! DO NOT CHANGE !! Silkie","refX":-335.0,"refY":-155.0,"refZ":471.0,"radius":3.0,"color":4278255360,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"},{"Name":"!! DO NOT CHANGE !! N","refX":-335.0,"refY":-165.0,"refZ":471.0,"radius":3.0,"color":4278255615,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"},{"Name":"!! DO NOT CHANGE !! E","refX":-325.0,"refY":-155.0,"refZ":471.0,"radius":3.0,"color":4294901760,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"},{"Name":"!! DO NOT CHANGE !! S","refX":-335.0,"refY":-145.0,"refZ":471.0,"radius":3.0,"color":4278255615,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"},{"Name":"!! DO NOT CHANGE !! W","refX":-345.0,"refY":-155.0,"refZ":471.0,"radius":3.0,"color":4294901760,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"}]}""";
    private const string BaitBxByby = """~Lv2~{"Name":"Silkie=B/Type=X/Order=BYBY","Enabled":false,"ZoneLockH":[1075,1076],"ElementsL":[{"Name":"1","refX":-320.0,"refY":-170.0,"refZ":471.0,"fillIntensity":0.5,"overlayText":"1"},{"Name":"2","refX":-320.0,"refY":-140.0,"refZ":471.0,"fillIntensity":0.5,"overlayText":"2"},{"Name":"3","refX":-350.0,"refY":-140.0,"refZ":471.0,"fillIntensity":0.5,"overlayText":"3"},{"Name":"4","refX":-350.0,"refY":-170.0,"refZ":471.0,"fillIntensity":0.5,"overlayText":"4"},{"Name":"!! DO NOT CHANGE !! Silkie","refX":-335.0,"refY":-155.0,"refZ":471.0,"radius":3.0,"color":4294901760,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"},{"Name":"!! DO NOT CHANGE !! NE","refX":-325.0,"refY":-165.0,"refZ":471.0,"radius":3.0,"color":4294901760,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"},{"Name":"!! DO NOT CHANGE !! SE","refX":-325.0,"refY":-145.0,"refZ":471.0,"radius":3.0,"color":4278255615,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"},{"Name":"!! DO NOT CHANGE !! SW","refX":-345.0,"refY":-145.0,"refZ":471.0,"radius":3.0,"color":4294901760,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"},{"Name":"!! DO NOT CHANGE !! NW","refX":-345.0,"refY":-165.0,"refZ":471.0,"radius":3.0,"color":4278255615,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"}]}""";
    private const string BaitBxYbyb = """~Lv2~{"Name":"Silkie=B/Type=X/Order=YBYB","Enabled":false,"ZoneLockH":[1075,1076],"ElementsL":[{"Name":"1","refX":-320.0,"refY":-170.0,"refZ":471.0,"fillIntensity":0.5,"overlayText":"1"},{"Name":"2","refX":-320.0,"refY":-140.0,"refZ":471.0,"fillIntensity":0.5,"overlayText":"2"},{"Name":"3","refX":-350.0,"refY":-140.0,"refZ":471.0,"fillIntensity":0.5,"overlayText":"3"},{"Name":"4","refX":-350.0,"refY":-170.0,"refZ":471.0,"fillIntensity":0.5,"overlayText":"4"},{"Name":"!! DO NOT CHANGE !! Silkie","refX":-335.0,"refY":-155.0,"refZ":471.0,"radius":3.0,"color":4294901760,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"},{"Name":"!! DO NOT CHANGE !! NE","refX":-325.0,"refY":-165.0,"refZ":471.0,"radius":3.0,"color":4278255615,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"},{"Name":"!! DO NOT CHANGE !! SE","refX":-325.0,"refY":-145.0,"refZ":471.0,"radius":3.0,"color":4294901760,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"},{"Name":"!! DO NOT CHANGE !! SW","refX":-345.0,"refY":-145.0,"refZ":471.0,"radius":3.0,"color":4278255615,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"},{"Name":"!! DO NOT CHANGE !! NW","refX":-345.0,"refY":-165.0,"refZ":471.0,"radius":3.0,"color":4294901760,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"}]}""";
    private const string BaitBpByby = """~Lv2~{"Name":"Silkie=B/Type=+/Order=BYBY","Enabled":false,"ZoneLockH":[1075,1076],"ElementsL":[{"Name":"1","refX":-335.0,"refY":-170.0,"refZ":471.0,"fillIntensity":0.5,"overlayText":"1"},{"Name":"2","refX":-325.0,"refY":-150.0,"refZ":471.0,"fillIntensity":0.5,"overlayText":"2"},{"Name":"3","refX":-335.0,"refY":-140.0,"refZ":471.0,"fillIntensity":0.5,"overlayText":"3"},{"Name":"4","refX":-345.0,"refY":-160.0,"refZ":471.0,"fillIntensity":0.5,"overlayText":"4"},{"Name":"!! DO NOT CHANGE !! Silkie","refX":-335.0,"refY":-155.0,"refZ":471.0,"radius":3.0,"color":4294901760,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"},{"Name":"!! DO NOT CHANGE !! N","refX":-335.0,"refY":-165.0,"refZ":471.0,"radius":3.0,"color":4294901760,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"},{"Name":"!! DO NOT CHANGE !! E","refX":-325.0,"refY":-155.0,"refZ":471.0,"radius":3.0,"color":4278255615,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"},{"Name":"!! DO NOT CHANGE !! S","refX":-335.0,"refY":-145.0,"refZ":471.0,"radius":3.0,"color":4294901760,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"},{"Name":"!! DO NOT CHANGE !! W","refX":-345.0,"refY":-155.0,"refZ":471.0,"radius":3.0,"color":4278255615,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"}]}""";
    private const string BaitBpYbyb = """~Lv2~{"Name":"Silkie=B/Type=+/Order=YBYB","Enabled":false,"ZoneLockH":[1075,1076],"ElementsL":[{"Name":"1","refX":-330.0,"refY":-165.0,"refZ":471.0,"fillIntensity":0.5,"overlayText":"1"},{"Name":"2","refX":-320.0,"refY":-155.0,"refZ":471.0,"fillIntensity":0.5,"overlayText":"2"},{"Name":"3","refX":-340.0,"refY":-145.0,"refZ":471.0,"fillIntensity":0.5,"overlayText":"3"},{"Name":"4","refX":-350.0,"refY":-155.0,"refZ":471.0,"fillIntensity":0.5,"overlayText":"4"},{"Name":"!! DO NOT CHANGE !! Silkie","refX":-335.0,"refY":-155.0,"refZ":471.0,"radius":3.0,"color":4294901760,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"},{"Name":"!! DO NOT CHANGE !! N","refX":-335.0,"refY":-165.0,"refZ":471.0,"radius":3.0,"color":4278255615,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"},{"Name":"!! DO NOT CHANGE !! E","refX":-325.0,"refY":-155.0,"refZ":471.0,"radius":3.0,"color":4294901760,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"},{"Name":"!! DO NOT CHANGE !! S","refX":-335.0,"refY":-145.0,"refZ":471.0,"radius":3.0,"color":4278255615,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"},{"Name":"!! DO NOT CHANGE !! W","refX":-345.0,"refY":-155.0,"refZ":471.0,"radius":3.0,"color":4294901760,"fillIntensity":0.5,"thicc":1.0,"overlayText":"!! DO NOT CHANGE !!"}]}""";
    private static readonly Vector3 Center = new(-335f, 471f, -155f);

    #endregion

    #region Config

    private IPlayerCharacter BasePlayer => Controller.BasePlayer;

    #endregion

    #region State

    private bool _active;
    private bool _tetherSeen;
    private uint _ownPuffId;
    private GuideArrow[] _arrows = [];

    #endregion

    #region Types

    // No IEzConfig in this script.

    private readonly record struct Offset(int X, int Z);

    private readonly record struct GuideArrow(uint PuffId, Vector3 To);

    #endregion

    #region LifeCycle

    public override void OnSetup()
    {
        Controller.RegisterElementFromCode(GuideName, """{"Name":"Guide","Enabled":false,"refX":0.0,"refY":0.0,"refZ":0.0,"radius":1.0,"Filled":false,"fillIntensity":0.5,"thicc":6.0,"tether":true}""", overwrite: true);

        Controller.TryRegisterLayoutFromCode("Silkie=G/Type=X/Order=BYBY", BaitGxByby, out _, overwrite: false);
        Controller.TryRegisterLayoutFromCode("Silkie=G/Type=X/Order=YBYB", BaitGxYbyb, out _, overwrite: false);
        Controller.TryRegisterLayoutFromCode("Silkie=G/Type=+/Order=BYBY", BaitGpByby, out _, overwrite: false);
        Controller.TryRegisterLayoutFromCode("Silkie=G/Type=+/Order=YBYB", BaitGpYbyb, out _, overwrite: false);
        Controller.TryRegisterLayoutFromCode("Silkie=B/Type=X/Order=BYBY", BaitBxByby, out _, overwrite: false);
        Controller.TryRegisterLayoutFromCode("Silkie=B/Type=X/Order=YBYB", BaitBxYbyb, out _, overwrite: false);
        Controller.TryRegisterLayoutFromCode("Silkie=B/Type=+/Order=BYBY", BaitBpByby, out _, overwrite: false);
        Controller.TryRegisterLayoutFromCode("Silkie=B/Type=+/Order=YBYB", BaitBpYbyb, out _, overwrite: false);
    }

    public override void OnActionEffectEvent(ActionEffectSet set)
    {
        if(set.Header.ActionID is not (30566 or 30601)) return;
        _active = true;
        _tetherSeen = false;
        _ownPuffId = 0;
        _arrows = [];
    }

    public override void OnTetherCreate(uint source, uint target, uint data2, uint data3, uint data5)
    {
        if(!_active) return;
        var self = BasePlayer.EntityId;
        if(source != self && target != self) return;
        var other = source == self ? target : source;
        if(!other.TryGetObject(out var obj) || obj is not IBattleNpc npc || npc.NameId != 0x2C6A) return;
        _tetherSeen = true;
        _ownPuffId = npc.EntityId;
    }

    public override void OnTetherRemoval(uint source, uint data2, uint data3, uint data5)
    {
        if(!_active || !_tetherSeen) return;
        if(source != BasePlayer.EntityId && source != _ownPuffId) return;
        _active = false;
        _tetherSeen = false;
        _ownPuffId = 0;
        _arrows = [];
    }

    public override void OnUpdate()
    {
        if(!_active)
        {
            if(Controller.TryGetElementByName(GuideName, out var hide))
                hide.Enabled = false;
            return;
        }

        if(_arrows.Length == 0)
        {
            var silkie = Svc.Objects.OfType<IBattleNpc>().FirstOrDefault(x => x.NameId == 0x2C69 && x.IsCharacterVisible());
            if(silkie == null)
            {
                if(Controller.TryGetElementByName(GuideName, out var waitSilkie))
                    waitSilkie.Enabled = false;
                return;
            }

            var breeze = silkie.HasStatus(0xCE1);
            if(breeze == silkie.HasStatus(0xCE2))
            {
                if(Controller.TryGetElementByName(GuideName, out var waitBreeze))
                    waitBreeze.Enabled = false;
                return;
            }

            var solvePuffs = Svc.Objects.OfType<IBattleNpc>().Where(x => x.NameId == 0x2C6A && x.IsCharacterVisible()).ToList();
            if(solvePuffs.Count != PuffCount)
            {
                if(Controller.TryGetElementByName(GuideName, out var waitPuffs))
                    waitPuffs.Enabled = false;
                return;
            }

            var firstDx = solvePuffs[0].Position.X - Center.X;
            var firstDz = solvePuffs[0].Position.Z - Center.Z;
            var firstX = firstDx > 5f ? 1 : firstDx < -5f ? -1 : 0;
            var firstZ = firstDz > 5f ? 1 : firstDz < -5f ? -1 : 0;
            if(firstX == 0 && firstZ == 0)
            {
                if(Controller.TryGetElementByName(GuideName, out var waitCenter))
                    waitCenter.Enabled = false;
                return;
            }

            var diagonal = firstX != 0 && firstZ != 0;
            var solved = new List<GuideArrow>(PuffCount);
            foreach(var puff in solvePuffs)
            {
                var dx = puff.Position.X - Center.X;
                var dz = puff.Position.Z - Center.Z;
                var signX = dx > 5f ? 1 : dx < -5f ? -1 : 0;
                var signZ = dz > 5f ? 1 : dz < -5f ? -1 : 0;
                if(signX == 0 && signZ == 0)
                {
                    if(Controller.TryGetElementByName(GuideName, out var waitSign))
                        waitSign.Enabled = false;
                    return;
                }

                if((signX != 0 && signZ != 0) != diagonal)
                {
                    if(Controller.TryGetElementByName(GuideName, out var waitShape))
                        waitShape.Enabled = false;
                    return;
                }

                var spark = puff.HasStatus(0xCEB);
                if(spark == puff.HasStatus(0xCEA))
                {
                    if(Controller.TryGetElementByName(GuideName, out var waitColor))
                        waitColor.Enabled = false;
                    return;
                }

                var index = !diagonal
                    ? signZ < 0 ? 1 : signX > 0 ? 2 : signZ > 0 ? 3 : 4
                    : signX > 0 && signZ < 0 ? 1 : signX > 0 ? 2 : signZ > 0 ? 3 : 4;
                var firstSpark = index % 2 == 0 ? !spark : spark;
                var layoutName = $"Silkie={(breeze ? "G" : "B")}/Type={(diagonal ? "X" : "+")}/Order={(firstSpark ? "YBYB" : "BYBY")}";
                var element = Controller.GetRegisteredLayouts().SafeSelect(layoutName)?.GetElement(index.ToString());
                Vector3 destination;
                if(element != null)
                    destination = new Vector3(element.refX, puff.Position.Y, element.refY);
                else
                {
                    Offset step;
                    if(diagonal)
                        step = breeze && !spark ? new Offset(signX, 0) : new Offset(signX, signZ);
                    else
                    {
                        var clockwise = new Offset(-signZ, signX);
                        step = breeze ? (spark ? new Offset(signX, signZ) : clockwise) : (spark ? clockwise : new Offset(signX, signZ));
                    }

                    destination = new Vector3(
                        Center.X + (signX * 2 + step.X) * 5f,
                        puff.Position.Y,
                        Center.Z + (signZ * 2 + step.Z) * 5f);
                }

                solved.Add(new GuideArrow(puff.EntityId, destination));
            }

            _arrows = solved.ToArray();
        }

        var puffs = Svc.Objects.OfType<IBattleNpc>().Where(x => x.NameId == 0x2C6A && x.IsCharacterVisible()).ToList();
        var self = BasePlayer.EntityId;
        IBattleNpc? tethered = null;
        foreach(var puff in puffs)
        {
            if(puff.GetTethers().Any(tether => tether.PairId == self))
            {
                tethered = puff;
                break;
            }
        }

        if(tethered == null)
        {
            foreach(var tether in BasePlayer.GetTethers())
            {
                if(tether.Pair is IBattleNpc npc && npc.NameId == 0x2C6A)
                {
                    tethered = npc;
                    break;
                }
            }
        }

        if(tethered != null)
        {
            _tetherSeen = true;
            _ownPuffId = tethered.EntityId;
        }
        else if(_tetherSeen)
        {
            _active = false;
            _tetherSeen = false;
            _ownPuffId = 0;
            _arrows = [];
            if(Controller.TryGetElementByName(GuideName, out var endGuide))
                endGuide.Enabled = false;
            return;
        }
        else if(_ownPuffId == 0)
        {
            foreach(var puff in puffs)
            {
                if(puff.TargetObject?.EntityId != self) continue;
                _ownPuffId = puff.EntityId;
                break;
            }
        }

        var visible = false;
        foreach(var arrow in _arrows)
        {
            if(!Svc.Objects.OfType<IBattleNpc>().Any(x => x.EntityId == arrow.PuffId && x.NameId == 0x2C6A && x.IsCharacterVisible())) continue;
            visible = true;
            break;
        }

        if(!visible)
        {
            if(Controller.TryGetElementByName(GuideName, out var gone))
                gone.Enabled = false;
            return;
        }

        if(Controller.TryGetElementByName(GuideName, out var clear))
            clear.Enabled = false;
        foreach(var arrow in _arrows)
        {
            if(arrow.PuffId != _ownPuffId || _ownPuffId == 0) continue;
            if(!Controller.TryGetElementByName(GuideName, out var guide)) return;
            guide.SetRefPosition(arrow.To);
            guide.color = Controller.AttentionColor;
            guide.Enabled = true;
            break;
        }
    }

    public override void OnReset()
    {
        _active = false;
        _tetherSeen = false;
        _ownPuffId = 0;
        _arrows = [];
        if(Controller.TryGetElementByName(GuideName, out var guide))
            guide.Enabled = false;
    }

    #endregion

    #region Private Method

    #endregion
}
