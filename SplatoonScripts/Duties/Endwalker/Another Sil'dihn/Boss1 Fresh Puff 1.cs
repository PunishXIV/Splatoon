using Dalamud.Game.ClientState.Objects.Types;
using ECommons.DalamudServices;
using ECommons.GameFunctions;
using ECommons.Hooks.ActionEffectTypes;
using Splatoon.SplatoonScripting;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace SplatoonScriptsOfficial.Duties.Endwalker.Another_Sil_dihn;

public class Boss1_Fresh_Puff_1 : SplatoonScript
{
    #region Metadata

    public override Metadata? Metadata => new(1, "mirage");
    public override HashSet<uint>? ValidTerritories => [1075, 1076];

    #endregion

    #region Constants

    private const int PuffCount = 3;
    private const string StackName = "StackBait";
    private const string FinalName = "FinalBait";
    private const string GuideCode = """{"Name":"","Enabled":false,"refX":0.0,"refY":0.0,"refZ":0.0,"radius":1.0,"Filled":false,"fillIntensity":0.5,"thicc":6.0,"tether":true}""";

    #endregion

    #region State

    private bool _active;
    private bool? _left;
    private bool _switched;
    private bool _solved;
    private Vector3 _stack;
    private Vector3 _final;

    #endregion

    #region Types

    // No IEzConfig in this script.

    #endregion

    #region LifeCycle

    public override void OnSetup()
    {
        Controller.RegisterElementFromCode(StackName, GuideCode, overwrite: true);
        Controller.RegisterElementFromCode(FinalName, GuideCode, overwrite: true);
    }

    public override void OnActionEffectEvent(ActionEffectSet set)
    {
        if(set.Header.ActionID is 30566 or 30601)
        {
            _active = true;
            _left = null;
            _switched = false;
            _solved = false;
            return;
        }

        if(!_active) return;
        if(set.Header.ActionID is 30550 or 30585)
            _left = true;
        else if(set.Header.ActionID is 30549 or 30584)
            _left = false;
        else if(set.Header.ActionID is 30558 or 30593)
            _switched = true;
        else if(set.Header.ActionID == 30602)
        {
            _active = false;
            _left = null;
            _switched = false;
            _solved = false;
        }
    }

    public override void OnUpdate()
    {
        if(!_active)
        {
            if(Controller.TryGetElementByName(StackName, out var hideStack))
                hideStack.Enabled = false;
            if(Controller.TryGetElementByName(FinalName, out var hideFinal))
                hideFinal.Enabled = false;
            return;
        }

        if(!_solved)
        {
            if(_left == null)
            {
                if(Controller.TryGetElementByName(StackName, out var waitStack))
                    waitStack.Enabled = false;
                if(Controller.TryGetElementByName(FinalName, out var waitFinal))
                    waitFinal.Enabled = false;
                return;
            }

            var puffs = Svc.Objects.OfType<IBattleNpc>().Where(x => x.NameId == 0x2C6A && x.IsCharacterVisible()).ToList();
            if(puffs.Count != PuffCount)
            {
                if(Controller.TryGetElementByName(StackName, out var countStack))
                    countStack.Enabled = false;
                if(Controller.TryGetElementByName(FinalName, out var countFinal))
                    countFinal.Enabled = false;
                return;
            }

            var north = puffs.MinBy(puff => puff.Position.Z);
            if(north == null)
            {
                if(Controller.TryGetElementByName(StackName, out var northStack))
                    northStack.Enabled = false;
                if(Controller.TryGetElementByName(FinalName, out var northFinal))
                    northFinal.Enabled = false;
                return;
            }

            var south = puffs.Where(puff => puff.EntityId != north.EntityId).OrderByDescending(puff => puff.Position.X).ToArray();
            if(south.Length != 2)
            {
                if(Controller.TryGetElementByName(StackName, out var southStack))
                    southStack.Enabled = false;
                if(Controller.TryGetElementByName(FinalName, out var southFinal))
                    southFinal.Enabled = false;
                return;
            }

            var check = _left.Value ? south[0] : south[1];
            var other = _left.Value ? south[1] : south[0];
            var thunder = check.HasStatus(3307);
            var water = check.HasStatus(3306);
            if(thunder == water)
            {
                if(Controller.TryGetElementByName(StackName, out var colorStack))
                    colorStack.Enabled = false;
                if(Controller.TryGetElementByName(FinalName, out var colorFinal))
                    colorFinal.Enabled = false;
                return;
            }

            _stack = thunder ? north.Position : other.Position;
            _final = thunder ? other.Position : north.Position;
            _solved = true;
        }

        if(Controller.TryGetElementByName(StackName, out var stack))
            stack.Enabled = false;
        if(Controller.TryGetElementByName(FinalName, out var final))
            final.Enabled = false;

        var name = _switched ? FinalName : StackName;
        var position = _switched ? _final : _stack;
        if(!Controller.TryGetElementByName(name, out var guide)) return;
        guide.SetRefPosition(position);
        guide.color = Controller.AttentionColor;
        guide.Enabled = true;
    }

    public override void OnReset()
    {
        _active = false;
        _left = null;
        _switched = false;
        _solved = false;
        if(Controller.TryGetElementByName(StackName, out var stack))
            stack.Enabled = false;
        if(Controller.TryGetElementByName(FinalName, out var final))
            final.Enabled = false;
    }

    #endregion

    #region Private Method

    #endregion
}
