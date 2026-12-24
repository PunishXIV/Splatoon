using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons.DalamudServices;
using ECommons.GameFunctions;
using ECommons.Hooks.ActionEffectTypes;
using Splatoon.SplatoonScripting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace SplatoonScriptsOfficial.Duties.Endwalker.Another_Sil_dihn;

public class Boss2_Visage : SplatoonScript
{
    #region Metadata

    public override Metadata? Metadata => new(1, "mirage");
    public override HashSet<uint>? ValidTerritories => [1075, 1076];

    #endregion

    #region Constants

    private const int SafeCount = 4;
    private const string SafeCode = """{"Name":"","type":2,"Enabled":false,"refX":-30.0,"refY":-271.0,"refZ":521.004,"offX":-30.0,"offY":-261.0,"offZ":521.004,"radius":5.0,"color":3355508480,"Filled":false,"fillIntensity":0.345,"thicc":10.0}""";

    #endregion

    #region Config

    private IPlayerCharacter BasePlayer => Controller.BasePlayer;

    #endregion

    #region State

    private bool _active;
    private bool _soak;
    private bool _needKnown;
    private Need _need;

    // Columns 0-3 are west to east. Rows 4-7 are north to south.
    private readonly Flame[] _flames = new Flame[8];

    #endregion

    #region Types

    // No IEzConfig in this script.

    private enum Need
    {
        Avoid,
        Mixed,
        TwoSilver,
        TwoGold,
    }

    // Rotation 0 is south, then east, north, west.
    private enum Facing
    {
        South,
        East,
        North,
        West,
    }

    private struct Flame
    {
        public bool Known;
        public bool Gold;
        public Facing Facing;
    }

    #endregion

    #region LifeCycle

    public override void OnSetup()
    {
        for(var index = 0; index < SafeCount; index++)
            Controller.RegisterElementFromCode($"Safe {index + 1}", SafeCode, overwrite: true);
    }

    public override void OnStartingCast(uint source, uint castId)
    {
        var gold = castId switch
        {
            30319 or 30641 => true,
            30320 or 30642 => false,
            _ => (bool?)null,
        };
        if(gold == null) return;
        if(Svc.Objects.FirstOrDefault(x => x.EntityId == source) is not IBattleNpc statue) return;
        if(statue.NameId != 0x2C7D || !statue.IsCharacterVisible()) return;

        var dx = statue.Position.X + 35f;
        var dz = statue.Position.Z + 271f;
        var ax = MathF.Abs(dx);
        var az = MathF.Abs(dz);
        var onColumn = ax >= az;
        var along = onColumn ? ax : az;
        var across = onColumn ? az : ax;
        if(across > 3f || along is < 2f or > 18f) return;

        var outer = along > 10f;
        int slot;
        if(onColumn)
            slot = dx > 0f ? (outer ? 3 : 2) : (outer ? 0 : 1);
        else
        {
            var row = dz < 0f ? (outer ? 0 : 1) : (outer ? 3 : 2);
            slot = 4 + row;
        }

        if(_flames[slot].Known) return;

        var rotation = statue.Rotation;
        if(gold == false)
            rotation += MathF.PI;
        var deg = (rotation * (180f / MathF.PI) % 360f + 360f) % 360f;
        var facing = ((int)MathF.Round(deg / 90f) % 4) switch
        {
            1 => Facing.East,
            2 => Facing.North,
            3 => Facing.West,
            _ => Facing.South,
        };
        _flames[slot] = new Flame
        {
            Known = true,
            Gold = gold.Value,
            Facing = facing,
        };
    }

    public override void OnActionEffectEvent(ActionEffectSet set)
    {
        if(set.Header.ActionID is 30318 or 30640 or 30349 or 30654)
        {
            _active = true;
            _soak = set.Header.ActionID is 30349 or 30654;
            _needKnown = false;
            for(var index = 0; index < _flames.Length; index++)
                _flames[index] = default;

            foreach(var statue in Svc.Objects.OfType<IBattleNpc>())
            {
                if(statue.NameId != 0x2C7D || !statue.IsCharacterVisible()) continue;
                OnStartingCast(statue.EntityId, statue.CastActionId);
            }

            return;
        }

        if(set.Header.ActionID is 30347 or 30653)
        {
            _active = false;
            _soak = false;
            _needKnown = false;
            for(var index = 0; index < _flames.Length; index++)
                _flames[index] = default;
        }
    }

    public override void OnUpdate()
    {
        if(!_active)
        {
            for(var index = 0; index < SafeCount; index++)
            {
                if(Controller.TryGetElementByName($"Safe {index + 1}", out var square))
                    square.Enabled = false;
            }

            return;
        }

        foreach(var statue in Svc.Objects.OfType<IBattleNpc>())
        {
            if(statue.NameId != 0x2C7D || !statue.IsCharacterVisible()) continue;
            OnStartingCast(statue.EntityId, statue.CastActionId);
        }

        if(!_needKnown)
        {
            if(!_soak)
            {
                _need = Need.Avoid;
                _needKnown = true;
            }
            else if(BasePlayer.StatusList.Any(status => status != null && status.StatusId == 0xCDF && status.Param == 1)
                && BasePlayer.StatusList.Any(status => status != null && status.StatusId == 0xCE0 && status.Param == 1))
            {
                _need = Need.Mixed;
                _needKnown = true;
            }
            else if(BasePlayer.StatusList.Any(status => status != null && status.StatusId == 0xCDF && status.Param == 2))
            {
                _need = Need.TwoSilver;
                _needKnown = true;
            }
            else if(BasePlayer.StatusList.Any(status => status != null && status.StatusId == 0xCE0 && status.Param == 2))
            {
                _need = Need.TwoGold;
                _needKnown = true;
            }
        }

        if(!_flames.All(flame => flame.Known) || !_needKnown)
        {
            for(var index = 0; index < SafeCount; index++)
            {
                if(Controller.TryGetElementByName($"Safe {index + 1}", out var square))
                    square.Enabled = false;
            }

            return;
        }

        for(var index = 0; index < SafeCount; index++)
        {
            if(Controller.TryGetElementByName($"Safe {index + 1}", out var square))
                square.Enabled = false;
        }

        var shown = 0;
        for(var column = 0; column < 4; column++)
        {
            for(var row = 0; row < 4; row++)
            {
                if(shown >= SafeCount) continue;

                var gold = 0;
                var silver = 0;
                for(var slot = 0; slot < _flames.Length; slot++)
                {
                    var flame = _flames[slot];
                    if(!flame.Known) continue;
                    var covers = slot < 4
                        ? column == slot && (flame.Facing == Facing.North ? row < 2 : flame.Facing == Facing.South && row >= 2)
                        : row == slot - 4 && (flame.Facing == Facing.East ? column >= 2 : flame.Facing == Facing.West && column < 2);
                    if(!covers) continue;
                    if(flame.Gold)
                        gold++;
                    else
                        silver++;
                }

                var safe = _need == Need.Avoid ? gold == 0 && silver == 0
                    : _need == Need.Mixed ? gold == 1 && silver == 1
                    : _need == Need.TwoSilver ? gold == 0 && silver == 2
                    : gold == 2 && silver == 0;
                if(!safe) continue;
                if(!Controller.TryGetElementByName($"Safe {shown + 1}", out var square)) continue;
                var x = -50f + column * 10f;
                var z = -286f + row * 10f;
                square.SetRefPosition(new Vector3(x, 521.004f, z - 5f));
                square.SetOffPosition(new Vector3(x, 521.004f, z + 5f));
                square.Enabled = true;
                shown++;
            }
        }
    }

    public override void OnReset()
    {
        _active = false;
        _soak = false;
        _needKnown = false;
        for(var index = 0; index < _flames.Length; index++)
            _flames[index] = default;
        for(var index = 0; index < SafeCount; index++)
        {
            if(Controller.TryGetElementByName($"Safe {index + 1}", out var square))
                square.Enabled = false;
        }
    }

    #endregion

    #region Private Method

    #endregion
}
