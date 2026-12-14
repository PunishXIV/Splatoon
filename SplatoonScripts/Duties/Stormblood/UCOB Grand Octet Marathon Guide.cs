using Dalamud.Game.ClientState.Objects.Types;
using ECommons;
using ECommons.DalamudServices;
using ECommons.GameFunctions;
using ECommons.Hooks.ActionEffectTypes;
using ECommons.MathHelpers;
using Splatoon.SplatoonScripting;
using Splatoon.Utility;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace SplatoonScriptsOfficial.Duties.Stormblood;

public class UCOB_Grand_Octet_Marathon_Guide : SplatoonScript
{
    #region Metadata

    public override Metadata? Metadata => new(1, "mirage");
    public override HashSet<uint>? ValidTerritories => [733];

    #endregion

    private bool SceneP3 => Controller.Scene == 3;

    #region Constants

    private const uint GrandOctetActionId = 9959;
    private const uint PrimeDataId = 0x1FE8;
    private const uint NaelDataId = 0x1FE1;
    private const float QuarterTurn = 45f;
    private const float DiagonalRange = 46f;
    private const float OppositeDistance = 40f;
    private const string HintName = "Hint";
    private const string PointerName = "Pointer";
    private const string TurnName = "Turn";
    private const string PrimeLineName = "Prime Line";
    private const string LayoutLanguage = "Language";

    #endregion

    #region Config

    // No IEzConfig in this script.

    #endregion

    #region State

    private bool _active;

    #endregion

    #region Types

    private readonly record struct Guide(bool Counterclockwise, Vector3 Destination, Vector3 Turn, Vector3 PrimeLineEnd);

    #endregion

    #region LifeCycle

    public override void OnSetup()
    {
        Controller.RegisterElementFromCode(HintName, """{"Name":"Hint","Enabled":false,"refX":0.0,"refY":0.0,"refZ":0.0,"radius":0.0,"Filled":false,"fillIntensity":0.5,"overlayBGColor":2516582400,"overlayTextColor":4294967295,"overlayVOffset":2.0,"overlayFScale":3.0,"thicc":0.0}""", overwrite: true);
        Controller.RegisterElementFromCode(PointerName, """{"Name":"Pointer","type":2,"Enabled":false,"radius":0.0,"color":3372219904,"fillIntensity":0.345,"thicc":10.0,"EnablePointerLine":true,"PointerLineStyle":{"Width":1.0}}""", overwrite: true);
        Controller.RegisterElementFromCode(TurnName, """{"Name":"Turn","type":2,"Enabled":false,"radius":0.0,"color":3372219904,"fillIntensity":0.345,"thicc":10.0,"EnablePointerLine":true,"PointerLineStyle":{"Width":1.0}}""", overwrite: true);
        Controller.RegisterElementFromCode(PrimeLineName, """{"Name":"Prime Line","type":2,"Enabled":false,"radius":0.0,"color":3372219904,"Filled":false,"fillIntensity":0.345,"thicc":4.0}""", overwrite: true);
        Controller.TryRegisterLayoutFromCode(LayoutLanguage, """
            ~Lv2~{"Name":"Language","ElementsL":[{"Name":"Clockwise","Enabled":false,"radius":0.0,"Filled":false,"fillIntensity":0.5,"thicc":0.0,"overlayText":"Clockwise","overlayTextIntl":{"Jp":"時計回り"}},{"Name":"Counterclockwise","Enabled":false,"radius":0.0,"Filled":false,"fillIntensity":0.5,"thicc":0.0,"overlayText":"Counterclockwise","overlayTextIntl":{"Jp":"反時計回り"}}]}
            """, out _, overwrite: true);
    }

    public override void OnActionEffectEvent(ActionEffectSet set)
    {
        if(!SceneP3 || set.Action == null) return;
        var actionId = set.Action.Value.RowId;
        if(actionId == GrandOctetActionId)
            _active = true;
        else if(actionId == 9953)
            ResetState();
    }

    public override void OnUpdate()
    {
        if(!SceneP3)
        {
            if(_active) ResetState();
            return;
        }

        if(!_active)
        {
            HideGuide();
            return;
        }

        var prime = FindNpc(PrimeDataId);
        var nael = FindNpc(NaelDataId);
        if(prime == null || nael == null || !TrySolve(prime.Position, nael.Position, out var guide))
        {
            HideGuide();
            return;
        }

        if(Controller.TryGetElementByName(HintName, out var hint))
        {
            hint.overlayText = DirectionText(guide.Counterclockwise);
            hint.Enabled = true;
        }

        ShowLine(PointerName, Vector3.Zero, guide.Destination);
        ShowLine(TurnName, guide.Destination, guide.Turn);
        ShowLine(PrimeLineName, prime.Position, guide.PrimeLineEnd);
    }

    public override void OnReset()
        => ResetState();

    #endregion

    #region Private Method

    // Hides the center hint, both pointers, and the Prime line.
    private void HideGuide()
    {
        if(Controller.TryGetElementByName(HintName, out var hint))
            hint.Enabled = false;
        if(Controller.TryGetElementByName(PointerName, out var pointer))
            pointer.Enabled = false;
        if(Controller.TryGetElementByName(TurnName, out var turn))
            turn.Enabled = false;
        if(Controller.TryGetElementByName(PrimeLineName, out var primeLine))
            primeLine.Enabled = false;
    }

    // Localized clockwise or counterclockwise label from the Language layout.
    private string DirectionText(bool counterclockwise)
    {
        var element = Controller.GetRegisteredLayouts().SafeSelect(LayoutLanguage)?.GetElement(counterclockwise ? "Counterclockwise" : "Clockwise");
        if(element == null) return "";
        return element.overlayTextIntl.Get(element.overlayText);
    }

    // Places a line element between two world positions.
    private void ShowLine(string name, Vector3 from, Vector3 to)
    {
        if(!Controller.TryGetElementByName(name, out var element)) return;
        element.SetRefPosition(from);
        element.SetOffPosition(to);
        element.Enabled = true;
    }

    // Clears the guide and hides its elements.
    private void ResetState()
    {
        _active = false;
        HideGuide();
    }

    // Visible battle NPC with this data id.
    private static IBattleNpc? FindNpc(uint dataId)
        => Svc.Objects.OfType<IBattleNpc>().FirstOrDefault(x => x.DataId == dataId && x.IsCharacterVisible());

    // Hint direction and pointer ends from Prime and Nael. False when Prime is on the center.
    private static bool TrySolve(Vector3 prime, Vector3 nael, out Guide guide)
    {
        guide = default;
        var span = FlatDistance(prime, Vector3.Zero);
        if(span < 1f) return false;

        var counterclockwise = RoundAngleByStep(AngleFromCenter(prime), QuarterTurn) % 90f == 0f;
        var shift = counterclockwise ? -QuarterTurn : QuarterTurn;
        var opposite = TravelAcross(prime, OppositeDistance, span, 0f);
        var separation = FlatDistance(prime, nael);
        var destination = opposite;
        if(separation >= DiagonalRange)
            destination = CalculatePointCircle(Vector3.Zero, FlatDistance(opposite, Vector3.Zero), AngleFromCenter(opposite) + shift);

        var turn = CalculatePointCircle(Vector3.Zero, FlatDistance(destination, Vector3.Zero), AngleFromCenter(destination) + shift);
        guide = new Guide(counterclockwise, destination, turn, TravelAcross(prime, DiagonalRange, span, prime.Y));
        return true;
    }

    // Point reached by walking from the origin through the center.
    private static Vector3 TravelAcross(Vector3 origin, float distance, float span, float height)
    {
        var reach = distance / span;
        return new Vector3(
            origin.X - origin.X * reach,
            height,
            origin.Z - origin.Z * reach);
    }

    // Horizontal distance, ignoring height.
    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        var dx = a.X - b.X;
        var dz = a.Z - b.Z;
        return MathF.Sqrt(dx * dx + dz * dz);
    }

    // Degrees clockwise from north, matching CalculatePointCircle.
    private static float AngleFromCenter(Vector3 point)
        => MathF.Atan2(point.X, -point.Z).RadToDeg();

    // Point on the circle. 0 degrees is north and the angle increases clockwise.
    private static Vector3 CalculatePointCircle(Vector3 center, float radius, float degree)
    {
        var radian = degree.DegToRad();
        var sin = MathF.Sin(radian);
        var cos = MathF.Cos(radian);
        return new Vector3(
            center.X + sin * radius,
            center.Y,
            center.Z - cos * radius
        );
    }

    // Wraps degrees into [0, 360).
    private static float NormalizeAngle(float degree)
        => (degree % 360f + 360f) % 360f;

    // Rounds degrees to the nearest step and wraps into [0, 360).
    private static float RoundAngleByStep(float degree, float step)
        => NormalizeAngle((float)Math.Round(degree / step) * step);

    #endregion
}
