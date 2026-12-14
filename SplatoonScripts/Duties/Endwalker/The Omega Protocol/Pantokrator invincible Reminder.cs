using ECommons.Configuration;
using ECommons.ImGuiMethods;
using ECommons.Logging;
using ECommons.SplatoonAPI;
using ECommons.Throttlers;
using Dalamud.Bindings.ImGui;
using Splatoon.SplatoonScripting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Action = Lumina.Excel.Sheets.Action;
using Dalamud.Game.ClientState.Conditions;
using ECommons.Automation;
using ECommons.DalamudServices;
using ECommons.ExcelServices;
using ECommons.Hooks.ActionEffectTypes;
using FFXIVClientStructs.FFXIV.Client.Game;

using ECommons.DalamudServices.Legacy;

namespace SplatoonScriptsOfficial.Duties.Endwalker.The_Omega_Protocol;
internal class Pantokrator_invincible_Reminder : SplatoonScript
{
    public override HashSet<uint> ValidTerritories => [1122];
    public override Metadata? Metadata => new(2, "Redmoon, mirage");

    private const uint kPantokrator = 31499;
    private const uint kAtomicRay = 31480;
    private const uint kDiffuseWaveCannon = 31504;
    private const int ScenePantokrator = 2;

    private bool _phaseStart = false;
    private bool _mashAction = false;

    public override void OnSetup()
    {
        Controller.RegisterElementFromCode("invincible_count", "{\"Name\":\"Player dot\",\"type\":1,\"Enabled\":false,\"radius\":0.0,\"color\":3355508540,\"Filled\":false,\"fillIntensity\":0.5,\"overlayTextColor\":3355508496,\"overlayVOffset\":1.78,\"overlayFScale\":2.5,\"overlayText\":\"3\",\"refActorType\":1,\"refActorTetherTimeMin\":0.0,\"refActorTetherTimeMax\":0.0,\"mechanicType\":2,\"RenderEngineKind\":1}");
        var invincibleCountControllerElement = Controller.GetElementByName("invincible_count");
        if(invincibleCountControllerElement == null)
            return;
        invincibleCountControllerElement.overlayText = "4";
    }

    public override void OnStartingCast(uint source, uint castId)
    {
        var sourceObj = source.GetObject();
        if(sourceObj == null)
            return;
        if(sourceObj.DataId != 15708)
            return;

        if(castId == kPantokrator)
        {
            _phaseStart = true;
            _mashAction = false;
        }
        if(castId == kAtomicRay)
        {
            _phaseStart = false;
            _mashAction = false;
        }
    }

    public override void OnActionEffectEvent(ActionEffectSet set)
    {
        if(!_mashAction || set.Action == null) return;
        if(set.Action.Value.RowId != kDiffuseWaveCannon) return;
        _mashAction = false;
    }

    public override void OnVFXSpawn(uint target, string vfxPath)
    {
        var invincibleCountControllerElement = Controller.GetElementByName("invincible_count");
        if(invincibleCountControllerElement == null)
            return;
        if(!_phaseStart || invincibleCountControllerElement.Enabled)
            return;

        if(vfxPath == "vfx/lockon/eff/lockon5_t0h.avfx")
        {
            invincibleCountControllerElement.overlayText = "4";
            invincibleCountControllerElement.Enabled = true;
            _mashAction = false;
            EzThrottler.Throttle("NextElementTimer", C.NextElementTimer);
        }
    }

    public override void OnUpdate()
    {
        if(_mashAction)
            TryUseAction();

        var invincibleCountControllerElement = Controller.GetElementByName("invincible_count");
        if(invincibleCountControllerElement == null)
            return;
        if(!invincibleCountControllerElement.Enabled)
            return;

        if(EzThrottler.Check("NextElementTimer"))
        {
            PluginLog.Log("Pantokrator invincible reminder End");
            invincibleCountControllerElement.Enabled = false;
            var count = int.Parse(invincibleCountControllerElement.overlayText);
            count--;
            invincibleCountControllerElement.overlayText = count.ToString();
            if(count == 0)
            {
                _mashAction = true;
                TryUseAction();
            }
            if(count > -1)
            {
                invincibleCountControllerElement.Enabled = true;
                EzThrottler.Throttle("NextElementTimer", C.NextElementTimer);
            }
            else
            {
                invincibleCountControllerElement.overlayText = "4";
                EzThrottler.Reset("NextElementTimer");
                _phaseStart = false;
            }
        }
    }

    public override void OnReset()
    {
        EzThrottler.Reset("NextElementTimer");
        EzThrottler.Reset("PantokratorInvincibleAction");
        _phaseStart = false;
        _mashAction = false;
        var invincibleCountControllerElement = Controller.GetElementByName("invincible_count");
        if(invincibleCountControllerElement == null)
            return;
        invincibleCountControllerElement.Enabled = false;
        invincibleCountControllerElement.overlayText = "4";
    }

    private Config C => Controller.GetConfig<Config>();
    public override void OnSettingsDraw()
    {
        ImGui.InputInt("Count Interval", ref C.NextElementTimer);
        ImGuiEx.HelpMarker("The interval between each count down. Unit:[ms] default: 950[ms]");
        ImGui.Checkbox("Use action at count 0", ref C.UseAction);
        if(C.UseAction)
        {
            ImGui.Indent();
            var actions = Ref<Dictionary<uint, string>>.Get("PantokratorInvincibleAction",
                () => Svc.Data.GetExcelSheet<Action>()
                    .Where(x => x.IsPlayerAction && x.ClassJobCategory.RowId != 0 && x.ActionCategory.RowId == 4)
                    .ToDictionary(x => x.RowId, x => x.Name.ExtractText()));
            ImGuiEx.Combo("Select action", ref C.ActionId, actions.Keys, names: actions);
            ImGui.Unindent();
        }
        if(ImGui.CollapsingHeader("Debug"))
        {
            ImGui.Indent();
            var invincibleCountControllerElement = Controller.GetElementByName("invincible_count");
            if(invincibleCountControllerElement == null)
                return;
            ImGui.Text($"Phase Start: {_phaseStart}");
            ImGui.Text($"invincibleCountControllerElement: {invincibleCountControllerElement.Enabled}");
            ImGui.Text($"Invincible Count: {Controller.GetElementByName("invincible_count")?.overlayText}");
        }
    }

    public class Config : IEzConfig
    {
        public bool Debug = false;
        public int NextElementTimer = 950;
        public bool UseAction = false;
        public uint ActionId = 0;
    }

    private unsafe void TryUseAction()
    {
        if(!C.UseAction || C.ActionId == 0) return;
        if(Controller.Scene != ScenePantokrator) return;
        if(!EzThrottler.Throttle("PantokratorInvincibleAction", 200)) return;

        if(Svc.Condition[ConditionFlag.DutyRecorderPlayback])
        {
            DuoLog.Information($"Would use action {ExcelActionHelper.GetActionName(C.ActionId)}");
            return;
        }

        if(!Svc.Condition[ConditionFlag.InCombat]) return;
        if(ActionManager.Instance()->GetActionStatus(ActionType.Action, C.ActionId) != 0) return;
        Chat.ExecuteAction(C.ActionId);
    }
}
