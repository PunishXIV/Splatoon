using Dalamud.Game.ClientState.Objects.SubKinds;
using ECommons;
using ECommons.ExcelServices;
using ECommons.EzIpcManager;
using ECommons.GameFunctions;
using ECommons.GameHelpers;
using ECommons.ImGuiMethods;
using ECommons.Logging;
using Splatoon.SplatoonScripting;
using Splatoon.SplatoonScripting.Priority;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using ExternalActionUseRequest = (int RuleActionType, uint ActionOrItemId, string TextCommand, uint? TargetOverride, int ActionUseType);

namespace SplatoonScriptsOfficial.Duties.Shadowbringers.The_Epic_Of_Alexander;

#pragma warning disable RS0030
public class TEA_Auto_Dispel : SplatoonScript<TEA_Auto_Dispel.Config>
{
    public override Metadata Metadata => new(1, "NightmareXIV");
    public override HashSet<uint>? ValidTerritories => [887];

    EzIPCDisposalToken[]? Tokens = null;

    [EzIPCEvent]
    void OnActionUseDecision(List<ExternalActionUseRequest> requests)
    {
        if(Player.Job.IsHealer())
        {
            var players = C.DispelPriority.GetPlayers(x => x.IGameObject is IPlayerCharacter pc && pc.HasStatus(700));
            if(players != null && players.Count > 0)
            {
                PluginLog.Debug($"Processing request on {players[0].Name}");
                requests.Add(new()
                {
                    ActionOrItemId = 7568,
                    ActionUseType = (int)ActionUseType.Gcd,
                    TargetOverride = players[0].IGameObject.ObjectId,
                    RuleActionType = (int)RuleActionType.Regular_Action,
                });
            }
        }
    }

    public override void OnEnable()
    {
        Tokens = EzIPC.Init(this, "EasyMitigationPlanner");
    }

    public override void OnDisable()
    {
        Tokens?.Each(x => x.Dispose());
    }

    public override void OnSettingsDraw()
    {
        ImGuiEx.TextWrapped($"Configure dispel priority, top to bottom. Top players will be dispelled first.");
        C.DispelPriority.Draw();
    }

    public class Config
    {
        public PriorityData DispelPriority = new();
    }

    public enum RuleActionType
    {
        [Obfuscation] Regular_Action,
        [Obfuscation] Item,
    }
    public enum ActionUseType
    {
        [Obfuscation] Ogcd,
        [Obfuscation] Gcd,
        [Obfuscation] Anywhere
    }

}
