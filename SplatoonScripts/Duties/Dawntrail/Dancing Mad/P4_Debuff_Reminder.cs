using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.Text;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Interface.Colors;
using ECommons;
using ECommons.Automation;
using ECommons.ChatMethods;
using ECommons.DalamudServices;
using ECommons.ExcelServices;
using ECommons.GameFunctions;
using ECommons.GameFunctions.VirtualTableClassifier;
using ECommons.GameHelpers;
using ECommons.Hooks.ActionEffectTypes;
using ECommons.ImGuiMethods;
using ECommons.Logging;
using ECommons.MathHelpers;
using FFXIVClientStructs.FFXIV.Client.Game;
using Lumina.Excel.Sheets;
using Newtonsoft.Json;
using Splatoon;
using Splatoon.Memory;
using Splatoon.SplatoonScripting;
using Splatoon.Utility;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Status = Lumina.Excel.Sheets.Status;
using UIColor = ECommons.ChatMethods.UIColor;

namespace SplatoonScriptsOfficial.Duties.Dawntrail.Dancing_Mad;

public class P4_Debuff_Reminder : SplatoonScript<P4_Debuff_Reminder.Config>
{
    public override Metadata Metadata { get; } = new(17, "NightmareXIV, mirage");
    public override HashSet<uint>? ValidTerritories { get; } = [1363];

    private List<string> VfxLie = ["vfx/common/eff/z3oy_stlp6_c0c.avfx", "vfx/common/eff/z3oy_stlp4_c0c.avfx"];
    private List<string> VfxTruth = ["vfx/common/eff/z3oy_stlp7_c0c.avfx", "vfx/common/eff/z3oy_stlp5_c0c.avfx"];
    private record struct StatusInfo(uint objectId, uint statusId);
    private List<StatusInfo> FakeStatuses = [];
    Dictionary<(string, UIColor), List<string>> OtherInfoQueue = [];
    private (bool StayIn, long ExpiresAt)? ServerChatFireDebuff;
    private (bool StayIn, long ExpiresAt)? ServerChatWaterDebuff;
    private readonly HashSet<uint> ServerChatBombPlayers = [];
    private readonly List<(string Name, bool IsShort, bool IsLie)> ServerChatBombQueue = [];
    bool PhaseActive => Svc.Objects.Any(x => x.DataId == 18475 && x.IsTargetable);

    public class Debuffs
    {
        /// <summary>
        /// becomes Move
        /// </summary>
        public static uint[] DebuffDontMove = [5546, 1072, 1384, 2657, 3793, 3802, 4144];
        /// <summary>
        /// becomes Look at person
        /// </summary>
        public static uint[] DebuffLookAway = [5543, 452];
        /// <summary>
        /// becomes Spread
        /// </summary>
        public static uint[] DebuffStack = [1023, 5545, 2142];
        /// <summary>
        /// becomes Stack
        /// </summary>
        public static uint[] DebuffSpread = [587, 3799, 5544];
        /// <summary>
        /// becomes Donut
        /// </summary>
        public static uint[] DebuffFireSpread = [1600, 5547];
        /// <summary>
        /// becomes Fire Spread
        /// </summary>
        public static uint[] DebuffDonut = [1601, 5548];
        /// <summary>
        /// must pass mechanics
        /// </summary>
        public static uint DebuffLive = 454;
        /// <summary>
        /// must fail mechanics
        /// </summary>
        public static uint[] DebuffDie = [1382, 5464];
        /// <summary>
        /// when with DebuffLive: must take black; with DebuffDie: white
        /// </summary>
        public static uint[] DebuffWhitewould = [4887, 5541];
        /// <summary>
        /// when with DebuffLive: must take white; withDebuffDie: black
        /// </summary>
        public static uint[] DebuffBlackwound = [4888, 5542];
    }

    private Dictionary<uint, bool> IsTruth = [];
    public List<uint> DebuffList
    {
        get
        {
            if(field == null)
            {
                field = [];
                foreach(var x in typeof(Debuffs).GetFields().Select(x => x.GetValue(null)!))
                {
                    if(x is uint u)
                    {
                        field.Add(u);
                    }
                    if(x is uint[] u2)
                    {
                        field.Add(u2);
                    }
                }
            }
            return field;
        }
    }

    public override void OnSetup()
    {
        Controller.RegisterElementFromCode("Black", """
            {"Name":"","type":3,"refY":40.0,"radius":10.5,"fillIntensity":0.6,"refActorNPCNameID":6055,"refActorRequireCast":true,"refActorCastId":[50069],"refActorComparisonType":6,"includeRotation":true}
            """);
        Controller.RegisterElementFromCode("White", """
            {"Name":"","type":3,"refY":40.0,"radius":10.5,"fillIntensity":0.6,"refActorNPCNameID":6055,"refActorRequireCast":true,"refActorCastId":[50068],"refActorComparisonType":6,"includeRotation":true}
            """);
        Controller.RegisterElementsFromMultilineCode("""
            {"Name":"LookAway","type":1,"radius":0.0,"fillIntensity":0.5,"overlayBGColor":2550136832,"overlayTextColor":4278190335,"thicc":3.0,"overlayText":"LOOK AWAY","refActorName":"*","refActorRequireBuff":true,"refActorBuffId":[5543],"refActorUseBuffTime":true,"refActorBuffTimeMax":15.0,"tether":true,"overlayVOffset":2.0}
            {"Name":"LookAt","type":1,"radius":0.0,"color":3355508521,"fillIntensity":0.5,"overlayBGColor":2550136832,"overlayTextColor":4278255376,"thicc":3.0,"overlayText":"LOOK AT","refActorName":"*","refActorRequireBuff":true,"refActorBuffId":[5543],"refActorUseBuffTime":true,"refActorBuffTimeMax":15.0,"tether":true,"overlayVOffset":2.0}
            {"Name":"EyeScope","type":4,"radius":15.0,"coneAngleMin":-45,"coneAngleMax":45,"color":3355506687,"fillIntensity":0.125,"thicc":3.0,"refActorType":1,"includeRotation":true,"FillStep":99.0,"RenderEngineKind":2}
            {"Name":"Hint","type":1,"radius":0.0,"Filled":false,"fillIntensity":0.5,"overlayTextColor":4292739327,"overlayVOffset":5.0,"thicc":0.0,"overlayText":"test","refActorType":1}
            {"Name":"StackSupport","refX":100.0,"refY":89.0,"radius":3.0,"Donut":0.5,"color":3355508521,"fillIntensity":0.5,"overlayBGColor":2650800128,"overlayTextColor":4280024832,"overlayVOffset":1.2,"thicc":4.0,"overlayText":"Stack support","tether":true}
            {"Name":"StackDPS","refX":100.0,"refY":111.0,"radius":3.0,"Donut":0.5,"color":3355508521,"fillIntensity":0.5,"overlayBGColor":2650800128,"overlayTextColor":4280024832,"overlayVOffset":1.2,"thicc":4.0,"overlayText":"stack dps","tether":true}
            {"Name":"SpreadSupport","refX":89.0,"refY":100.0,"radius":3.0,"Donut":0.5,"color":3355501823,"fillIntensity":0.5,"overlayBGColor":2650800128,"overlayTextColor":4278255605,"overlayVOffset":1.2,"thicc":4.0,"overlayText":"Spread support","tether":true}
            {"Name":"SpreadDPS","refX":111.0,"refY":100.0,"radius":3.0,"Donut":0.5,"color":3355501823,"fillIntensity":0.5,"overlayBGColor":2650800128,"overlayTextColor":4278255605,"overlayVOffset":1.2,"thicc":4.0,"overlayText":"Spread dps","tether":true}
            {"Name":"StackSupport_2","refX":100.0,"refY":89.0,"radius":3.0,"Donut":0.5,"color":3355508521,"fillIntensity":0.5,"overlayBGColor":2650800128,"overlayTextColor":4280024832,"overlayVOffset":1.2,"thicc":4.0,"overlayText":"Stack support","tether":true}
            {"Name":"StackDPS_2","refX":100.0,"refY":111.0,"radius":3.0,"Donut":0.5,"color":3355508521,"fillIntensity":0.5,"overlayBGColor":2650800128,"overlayTextColor":4280024832,"overlayVOffset":1.2,"thicc":4.0,"overlayText":"stack dps","tether":true}
            {"Name":"SpreadSupport_2","refX":89.0,"refY":100.0,"radius":3.0,"Donut":0.5,"color":3355501823,"fillIntensity":0.5,"overlayBGColor":2650800128,"overlayTextColor":4278255605,"overlayVOffset":1.2,"thicc":4.0,"overlayText":"Spread support","tether":true}
            {"Name":"SpreadDPS_2","refX":111.0,"refY":100.0,"radius":3.0,"Donut":0.5,"color":3355501823,"fillIntensity":0.5,"overlayBGColor":2650800128,"overlayTextColor":4278255605,"overlayVOffset":1.2,"thicc":4.0,"overlayText":"Spread dps","tether":true}
            {"Name":"MiddleGaze","refX":99.61274,"refY":99.88139,"refZ":-1.9073486E-06,"radius":4.0,"Donut":0.5,"fillIntensity":0.5,"overlayVOffset":1.2,"thicc":6.0,"tether":true}

            {"Name":"MiddleDrop","refX":99.61274,"refY":99.88139,"refZ":-1.9073486E-06,"radius":3.0,"Donut":0.5,"fillIntensity":0.5,"overlayTextColor":4278228223,"overlayVOffset":1.2,"thicc":6.0,"overlayText":"$ELEMENT","tether":true}
            
            """);
        Controller.RegisterLayoutFromCode("""
            ~Lv2~{"Enabled":false,"Name":"Language","ZoneLockH":[1363],"ElementsL":[{"Name":"LookAt","overlayText":"Look at in #","overlayTextIntl":{"Jp":"#秒後に視線"}},{"Name":"LookAway","overlayText":"Look AWAY in #","overlayTextIntl":{"Jp":"#秒後に視線外す"}},{"Name":"Spread","overlayText":"Spread in #","overlayTextIntl":{"Jp":"#秒後に散開"}},{"Name":"Stack","overlayText":"Stack in #","overlayTextIntl":{"Jp":"#秒後に頭割り"}},{"Name":"DontMove","overlayText":"Don't move in #","overlayTextIntl":{"Jp":"#秒後に動くな"}},{"Name":"Move","overlayText":"Move in #","overlayTextIntl":{"Jp":"#秒後に動け"}},{"Name":"DropDonut","overlayText":"Drop donut in #","overlayTextIntl":{"Jp":"#秒後にドーナツ"}},{"Name":"DropAOE","overlayText":"Drop AOE in #","overlayTextIntl":{"Jp":"#秒後に範囲"}}]}
            """);
        Controller.RegisterLayoutFromCode("""
            ~Lv2~{"Enabled":false,"Name":"Move","ZoneLockH":[1363],"ElementsL":[{"Name":"","type":3,"refX":-0.5,"refY":-0.5,"offX":-2.0,"offY":-2.0,"radius":0.0,"color":3357671168,"fillIntensity":0.345,"thicc":4.0,"refActorType":1,"LineEndB":1},{"Name":"","type":3,"refX":-0.5,"refY":0.5,"offX":-2.0,"offY":2.0,"radius":0.0,"color":3357671168,"fillIntensity":0.345,"thicc":4.0,"refActorType":1,"LineEndB":1},{"Name":"","type":3,"refX":0.5,"refY":0.5,"offX":2.0,"offY":2.0,"radius":0.0,"color":3357671168,"fillIntensity":0.345,"thicc":4.0,"refActorType":1,"LineEndB":1},{"Name":"","type":3,"refX":0.5,"refY":-0.5,"offX":2.0,"offY":-2.0,"radius":0.0,"color":3357671168,"fillIntensity":0.345,"thicc":4.0,"refActorType":1,"LineEndB":1}]}
            """);
        Controller.RegisterLayoutFromCode("""
            ~Lv2~{"Enabled":false,"Name":"DontMove","ZoneLockH":[1363],"ElementsL":[{"Name":"","type":3,"refX":-0.5,"refY":-0.5,"offX":-2.0,"offY":-2.0,"radius":0.0,"fillIntensity":0.345,"thicc":4.0,"refActorType":1,"LineEndA":1},{"Name":"","type":3,"refX":0.5,"refY":0.5,"offX":2.0,"offY":2.0,"radius":0.0,"fillIntensity":0.345,"thicc":4.0,"refActorType":1,"LineEndA":1},{"Name":"","type":3,"refX":0.5,"refY":-0.5,"offX":2.0,"offY":-2.0,"radius":0.0,"fillIntensity":0.345,"thicc":4.0,"refActorType":1,"LineEndA":1},{"Name":"","type":3,"refX":-0.5,"refY":0.5,"offX":-2.0,"offY":2.0,"radius":0.0,"fillIntensity":0.345,"thicc":5.0,"refActorType":1,"LineEndA":1}]}
            """);
    }

    private void ShowSpread(float timer)
    {
        if(Controller.TryGetElementByName($"Spread{(BasePlayer.Job.IsDps() ? "DPS" : "Support")}{(C.DifferentiateFirstSecondStackSpread && !IsFirstStackSpread() ? "_2" : "")}", out var e))
        {
            e.Enabled = true;
            e.color = Controller.AttentionColor;
            e.overlayText = Str_Spread($"{timer:F1}");
        }
    }

    private void ShowStack(float timer)
    {
        if(Controller.TryGetElementByName($"Stack{(BasePlayer.Job.IsDps() ? "DPS" : "Support")}{(C.DifferentiateFirstSecondStackSpread && !IsFirstStackSpread() ? "_2" : "")}", out var e))
        {
            e.Enabled = true;
            e.color = Controller.AttentionColor;
            e.overlayText = Str_Stack($"{timer:F1}");
        }
    }

    public override void OnUpdate()
    {
        Controller.Hide();
        if(!PhaseActive)
        {
            return;
        }

        if(OtherInfoQueue.Count > 0)
        {
            foreach(var x in OtherInfoQueue)
            {
                if(x.Value.Contains(BasePlayer.Name.ToString()))
                {
                    var index = x.Value.IndexOf(BasePlayer.Name.ToString());
                    x.Value.RemoveAt(index);
                    x.Value.Insert(0, $"[>[{BasePlayer.Name} (YOU)]<]");
                }
                this.Print(x.Key.Item2, x.Key.Item1.Replace("$", x.Value.Print()));
            }
            OtherInfoQueue.Clear();
        }

        if(ServerChatBombQueue.Count > 0)
        {
            SendServerChatBombs();
        }

        if(BasePlayer.HasStatus([.. Debuffs.DebuffWhitewould, .. Debuffs.DebuffBlackwound], out var status))
        {
            var showWhite = status[0].ID.EqualsAny(Debuffs.DebuffWhitewould);
            if(FakeStatuses.Contains(new(BasePlayer.ObjectId, status[0].ID)))
            {
                showWhite = !showWhite;
            }

            if(BasePlayer.HasStatus(Debuffs.DebuffDie) && !FakeStatuses.ContainsAny(Debuffs.DebuffDie.Select(x => new StatusInfo(BasePlayer.ObjectId, x))))
            {
                showWhite = !showWhite;
            }

            if(BasePlayer.HasStatus(Debuffs.DebuffLive) && FakeStatuses.Contains(new(BasePlayer.ObjectId, Debuffs.DebuffLive)))
            {
                showWhite = !showWhite;
            }

            Controller.GetElementByName(showWhite ? "White" : "Black")!.Enabled = true;
        }

        List<(string Text, float Time)> hints = [];

        foreach(var x in Controller.GetPartyMembers())
        {
            if(x.HasStatus(Debuffs.DebuffLookAway, out var time, lessThan: C.LookDontlookTH))
            {
                var f = FakeStatuses.ContainsAny(Debuffs.DebuffLookAway.Select(s => new StatusInfo(x.ObjectId, s)));
                var hint = (f ? Str_LookAt($"{time.SafeSelect(0).Time:F1}") : Str_LookAway($"{time.SafeSelect(0).Time:F1}"), time.SafeSelect(0).Time);
                var gaze = Controller.GetElementByName(f ? "LookAt" : "LookAway");
                gaze.Enabled = true;
                gaze.overlayText = hint.Item1;
                Controller.GetElementByName("EyeScope").Enabled = true;
                if(x.AddressEquals(BasePlayer))
                {
                    var ca = Controller.GetElementByName("MiddleGaze");
                    ca.Enabled = true;
                    ca.color = Controller.AttentionColor;
                    ca.tether = Vector2.Distance(BasePlayer.Position.ToVector2(), ca.RefPosition.ToVector2()) > ca.radius;
                }
            }
        }
        var spread = false;
        {
            if(BasePlayer.HasStatus(Debuffs.DebuffStack, out var time, lessThan: C.StackSpreadTH) && FakeStatuses.ContainsAny(Debuffs.DebuffStack.Select(s => new StatusInfo(BasePlayer.ObjectId, s))))
            {
                ShowSpread(time.SafeSelect(0).Time);
                spread = true;
            }
        }
        {
            if(BasePlayer.HasStatus(Debuffs.DebuffSpread, out var time, lessThan: C.StackSpreadTH) && !FakeStatuses.ContainsAny(Debuffs.DebuffSpread.Select(s => new StatusInfo(BasePlayer.ObjectId, s))))
            {
                ShowSpread(time.SafeSelect(0).Time);
                spread = true;
            }
        }
        if(!spread)
        {
            foreach(var x in Controller.GetPartyMembers())
            {
                {
                    if(x.HasStatus(Debuffs.DebuffStack, out var time, lessThan: C.StackSpreadTH) && !FakeStatuses.ContainsAny(Debuffs.DebuffStack.Select(s => new StatusInfo(x.ObjectId, s))))
                    {
                        ShowStack(time.SafeSelect(0).Time);
                        break;
                    }
                }
                {
                    if(x.HasStatus(Debuffs.DebuffSpread, out var time, lessThan: C.StackSpreadTH) && FakeStatuses.ContainsAny(Debuffs.DebuffSpread.Select(s => new StatusInfo(x.ObjectId, s))))
                    {
                        ShowStack(time.SafeSelect(0).Time);
                        break;
                    }
                }
            }
        }
        {
            if(BasePlayer.HasStatus(Debuffs.DebuffDontMove, out var time, lessThan: C.MoveDontmoveTH))
            {
                var isNoMove = !FakeStatuses.ContainsAny(Debuffs.DebuffDontMove.Select(s => new StatusInfo(BasePlayer.ObjectId, s)));
                hints.Add((isNoMove ? Str_DontMove($"{time.SafeSelect(0).Time:F1}") : Str_Move($"{time.SafeSelect(0).Time:F1}"), time.SafeSelect(0).Time));
                if(isNoMove)
                {
                    if(Controller.TryGetLayoutByName("DontMove", out var l))
                    {
                        l.Enabled = time.SafeSelect(0).Time > 3 ? Environment.TickCount64 % 500 > 250 : Environment.TickCount64 % 250 > 125;
                    }
                }
                else
                {
                    if(Controller.TryGetLayoutByName("Move", out var l))
                    {
                        l.Enabled = time.SafeSelect(0).Time > 3 ? Environment.TickCount64 % 500 > 250 : Environment.TickCount64 % 250 > 125;
                    }
                }
            }
        }
        {
            if(BasePlayer.HasStatus(Debuffs.DebuffDonut, out var time, lessThan: C.DonutAOETH))
            {
                var h = !FakeStatuses.ContainsAny(Debuffs.DebuffDonut.Select(s => new StatusInfo(BasePlayer.ObjectId, s))) ? Str_DropDonut($"{time.SafeSelect(0).Time:F1}") : Str_DropAOE($"{time.SafeSelect(0).Time:F1}");
                //hints.Add((h, time.SafeSelect(0).Time));
                DisplayMiddleDropIfNeeded(h);
            }
        }
        {
            if(BasePlayer.HasStatus(Debuffs.DebuffFireSpread, out var time, lessThan: C.DonutAOETH))
            {
                var h = !FakeStatuses.ContainsAny(Debuffs.DebuffFireSpread.Select(s => new StatusInfo(BasePlayer.ObjectId, s))) ? Str_DropAOE($"{time.SafeSelect(0).Time:F1}") : Str_DropDonut($"{time.SafeSelect(0).Time:F1}");
                //hints.Add((h, time.SafeSelect(0).Time));
                DisplayMiddleDropIfNeeded(h);
            }
        }
        if(Controller.TryGetElementByName("Hint", out var e))
        {
            e.Enabled = true;
            e.overlayText = hints.OrderByDescending(x => x.Time).ThenBy(x => x.Text).Select(x => x.Text).Print("\n");
        }
        ResolveFinalDebuff();
    }

    private void DisplayMiddleDropIfNeeded(string t)
    {
        if(Controller.GetPartyMembers().All(x => !x.HasStatus(Debuffs.DebuffLookAway, 6.5f)))
        {
            var el = Controller.GetElementByName("MiddleDrop");
            el.Enabled = true;
            el.color = Controller.AttentionColor;
            el.overlayText = t;
        }
    }

    private string StrGetAndReplace(string element, string s)
    {
        var e = Controller.GetRegisteredLayouts().SafeSelect("Language")?.GetElement(element);
        if(e == null)
        {
            return "Text could not be retrieved, reset script's settings";
        }

        return e.overlayTextIntl.Get(e.overlayText).Replace("#", s);
    }
    private string Str_LookAt(string s) => StrGetAndReplace("LookAt", s);
    private string Str_LookAway(string s) => StrGetAndReplace("LookAway", s);
    private string Str_Spread(string s) => StrGetAndReplace("Spread", s);
    private string Str_Stack(string s) => StrGetAndReplace("Stack", s);
    private string Str_DontMove(string s) => StrGetAndReplace("DontMove", s);
    private string Str_Move(string s) => StrGetAndReplace("Move", s);
    private string Str_DropDonut(string s) => StrGetAndReplace("DropDonut", s);
    private string Str_DropAOE(string s) => StrGetAndReplace("DropAOE", s);

    public override void OnReset()
    {
        IsTruth.Clear();
        FakeStatuses.Clear();
        OtherInfoQueue.Clear();
        ServerChatFireDebuff = null;
        ServerChatWaterDebuff = null;
        ServerChatBombPlayers.Clear();
        ServerChatBombQueue.Clear();
        IsFakeBlowout = null;
        IsFakeLightning = null;
        FalseAnnounced = false;
    }

    public override void OnVFXSpawn(uint target, string vfxPath)
    {
        if(target.GetObject()?.DataId.EqualsAny<uint>(19510, 19507) == true)
        {
            if(VfxTruth.Contains(vfxPath))
            {
                IsTruth[target] = true;
            }
            else if(VfxLie.Contains(vfxPath))
            {
                IsTruth[target] = false;
            }
        }
    }

    public bool IsLie = false;

    public override void OnActionEffectEvent(ActionEffectSet set)
    {
        if(set.Action != null && set.Source?.ObjectId.EqualsAny(IsTruth.Keys) == true)
        {
            IsLie = !IsTruth[set.Source.ObjectId];
        }
    }

    public override void OnGainBuffEffect(uint sourceId, FFXIVClientStructs.FFXIV.Client.Game.Status Status)
    {
        if(!PhaseActive) return;
        if(DebuffList.Contains(Status.StatusId) && sourceId.TryGetPlayer(out var pc))
        {
            if(IsLie)
            {
                FakeStatuses.Add(new(sourceId, Status.StatusId));
            }
            if(pc.AddressEquals(BasePlayer))
            {
                if(!C.ShowOthers)
                {
                    if((Debuffs.DebuffSpread.Contains(Status.StatusId) && !IsLie) || (Debuffs.DebuffStack.Contains(Status.StatusId) && IsLie))
                    {
                        if(Status.RemainingTime > 60f)
                        {
                            if(C.UseSelfmark && C.MarkingParamLongSpread != 0)
                            {
                                if(GenericHelpers.IsScreenReady() && EzThrottler.Throttle("Chat", 1000))
                                {
                                    var cmd = $"/marking {TextCommandParam.Get(C.MarkingParamLongSpread).Param.GetText()} <me>";
                                    UseCommand(cmd);
                                }
                            }
                            if(C.OutputInChat)
                            {
                                Print(UIColor.Orange, C.LongSpread.Get());
                            }
                        }
                        else
                        {
                            if(C.UseSelfmark && C.MarkingParamShortSpread != 0)
                            {
                                if(GenericHelpers.IsScreenReady() && EzThrottler.Throttle("Chat", 1000))
                                {
                                    var cmd = $"/marking {TextCommandParam.Get(C.MarkingParamShortSpread).Param.GetText()} <me>";
                                    UseCommand(cmd);
                                }
                            }
                            if(C.OutputInChat)
                            {
                                Print(UIColor.Orange, C.ShortSpread.Get());
                            }
                        }
                    }

                    if(Debuffs.DebuffLookAway.Contains(Status.StatusId))
                    {
                        if(Status.RemainingTime > 65f)
                        {
                            if(C.OutputInChat)
                            {
                                Print(!IsLie ? UIColor.Red : (UIColor)16, IsLie ? C.LongGazeInv.Get() : C.LongGaze.Get());
                            }
                        }
                        else
                        {
                            if(C.OutputInChat)
                            {
                                Print(!IsLie ? UIColor.Red : (UIColor)16, IsLie ? C.ShortGazeInv.Get() : C.ShortGaze.Get());
                            }
                        }
                    }

                    if(Debuffs.DebuffDontMove.Contains(Status.StatusId))
                    {
                        if(C.OutputInChat)
                        {
                            Print(!IsLie ? UIColor.Yellow : (UIColor)506, IsLie ? C.AccelerationBombInv.Get() : C.AccelerationBomb.Get());
                        }
                    }
                }

                if(Debuffs.DebuffFireSpread.Contains(Status.StatusId))
                {
                    if(C.OutputInChat)
                    {
                        Print(!IsLie ? (UIColor)557 : (UIColor)563, IsLie ? C.FireIsDonut.Get() : C.FireIsAOE.Get());
                    }
                    if(!ServerChatFireDebuff.HasValue)
                    {
                        ServerChatFireDebuff = (IsLie, Environment.TickCount64 + (long)(Status.RemainingTime * 1000f));
                        SendServerChatInOut();
                    }
                }

                if(Debuffs.DebuffDonut.Contains(Status.StatusId))
                {
                    if(C.OutputInChat)
                    {
                        Print(!IsLie ? (UIColor)553 : (UIColor)555, IsLie ? C.WaterIsAOE.Get() : C.WaterIsDonut.Get());
                    }
                    if(!ServerChatWaterDebuff.HasValue)
                    {
                        ServerChatWaterDebuff = (!IsLie, Environment.TickCount64 + (long)(Status.RemainingTime * 1000f));
                        SendServerChatInOut();
                    }
                }
            }
            var showOtherCallouts = C.ShowOthers && C.OutputInChat;
            if(showOtherCallouts || C.SendServerChat)
            {
                void enqueue(UIColor color, string text, string name)
                {
                    var list = this.OtherInfoQueue.GetOrCreate((text, color));
                    list.Add(name);
                    FrameThrottler.Throttle("InfoQueue", 4, true);
                }
                if((Debuffs.DebuffSpread.Contains(Status.StatusId) && !IsLie) || (Debuffs.DebuffStack.Contains(Status.StatusId) && IsLie))
                {
                    if(Status.RemainingTime > 60f)
                    {
                        if(showOtherCallouts)
                        {
                            enqueue(UIColor.Orange, C.Other_LongSpread.Get(), $"{pc.Name}");
                        }
                        if(C.SendServerChat)
                        {
                            var isSpread = Debuffs.DebuffSpread.Contains(Status.StatusId);
                            SendMessageAntiDuplicate($"{(isSpread ? C.ServerChat_LongSpreadTrue : C.ServerChat_LongStackFalse).Get()}");
                        }
                    }
                    else
                    {
                        if(showOtherCallouts)
                        {
                            enqueue(UIColor.Orange, C.Other_ShortSpread.Get(), $"{pc.Name}");
                        }
                        if(C.SendServerChat)
                        {
                            var isSpread = Debuffs.DebuffSpread.Contains(Status.StatusId);
                            SendMessageAntiDuplicate($"{(isSpread ? C.ServerChat_ShortSpreadTrue : C.ServerChat_ShortStackFalse).Get()}");
                        }
                    }
                }

                if(Debuffs.DebuffLookAway.Contains(Status.StatusId))
                {
                    if(Status.RemainingTime > 65f)
                    {
                        if(showOtherCallouts)
                        {
                            enqueue(!IsLie?UIColor.Red:(UIColor)16, (IsLie ? C.Other_LongGazeInv.Get() : C.Other_LongGaze.Get()), $"{pc.Name}");
                        }
                        if(C.SendServerChat)
                        {
                            SendMessageAntiDuplicate($"{(IsLie ? C.ServerChat_LongGazeInv.Get() : C.ServerChat_LongGaze.Get())}");
                        }
                    }
                    else
                    {
                        if(showOtherCallouts)
                        {
                            enqueue(!IsLie ? UIColor.Red : (UIColor)16, (IsLie ? C.Other_ShortGazeInv.Get() : C.Other_ShortGaze.Get()), $"{pc.Name}");
                        }
                        if(C.SendServerChat)
                        {
                            SendMessageAntiDuplicate($"{(IsLie ? C.ServerChat_ShortGazeInv.Get() : C.ServerChat_ShortGaze.Get())}");
                        }
                    }
                }

                if(Debuffs.DebuffDontMove.Contains(Status.StatusId))
                {
                    if(showOtherCallouts)
                    {
                        enqueue(!IsLie ? UIColor.Yellow : (UIColor)506, (IsLie ? C.Other_AccelerationBombInv.Get() : C.Other_AccelerationBomb.Get()), $"{pc.Name}");
                    }
                    if(C.SendServerChat && ServerChatBombPlayers.Add(sourceId))
                    {
                        ServerChatBombQueue.Add((pc.GetNameWithWorld(), Status.RemainingTime < 58f, IsLie));
                    }
                }
            }
        }
    }

    private void SendServerChatInOut()
    {
        if(C.SendServerChat && ServerChatFireDebuff.HasValue && ServerChatWaterDebuff.HasValue)
        {
            var fire = ServerChatFireDebuff.Value;
            var water = ServerChatWaterDebuff.Value;
            var (firstIn, secondIn) = fire.ExpiresAt <= water.ExpiresAt
                ? (fire.StayIn, water.StayIn)
                : (water.StayIn, fire.StayIn);
            var message = firstIn
                ? (secondIn ? C.ServerChat_InThenIn : C.ServerChat_InThenOut)
                : (secondIn ? C.ServerChat_OutThenIn : C.ServerChat_OutThenOut);
            SendMessageAntiDuplicate(message.Get());
        }
    }

    private void SendServerChatBombs()
    {
        if(C.SendServerChat && C.SendServerChatAccel)
        {
            foreach(var group in ServerChatBombQueue.GroupBy(x => (x.IsShort, x.IsLie)))
            {
                var (isShort, isLie) = group.Key;
                var message = isShort
                    ? (isLie ? C.ServerChat_ShortBombFalse : C.ServerChat_ShortBombTrue)
                    : (isLie ? C.ServerChat_LongBombFalse : C.ServerChat_LongBombTrue);
                var text = message.Get();
                if(!string.IsNullOrWhiteSpace(text))
                {
                    text = $"{text}: {string.Join(", ", group.Select(x => x.Name))}";
                }
                SendMessageAntiDuplicate(text);
            }
        }
        ServerChatBombQueue.Clear();
    }

    public void SendMessageAntiDuplicate(string message)
    {
        if(message.Trim().IsNullOrEmpty())
        {
            PluginLog.Warning($"[P4 debuff reminder] message was empty");
            return;
        }
        if(FrameThrottler.Throttle($"Send_{message}", 20))
        {
            Controller.DangerousEnqueueCommand($"/p {message}", C.SendServerChatTest);
        }
    }

    private void Print(UIColor color, string msg)
    {
        var entry = new XivChatEntry()
        {
            Message = new SeStringBuilder().AddUiForeground(msg, (ushort)color).Build()
        };
        if(C.OverrideChatType != XivChatType.None)
        {
            entry.Type = C.OverrideChatType;
        }

        Svc.Chat.Print(entry);
    }

    private void UseCommand(string cmd)
    {
        Controller.Schedule(() =>
        {
            if(Svc.Condition[ConditionFlag.DutyRecorderPlayback])
            {
                DuoLog.Warning($"Would use command: {cmd}");
            }
            else
            {
                Chat.ExecuteCommand(cmd);
            }
        }, 2000 + Random.Shared.Next(2000));
    }

    public bool IsFirstStackSpread()
    {
        return Controller.GetPartyMembers().Count(x => x.HasStatus([.. Debuffs.DebuffSpread, .. Debuffs.DebuffStack])) > 4;
    }

    public override void OnSettingsDraw()
    {
        ImGui.Checkbox("Different positions for first and second stack/spread", ref C.DifferentiateFirstSecondStackSpread);
        if(C.DifferentiateFirstSecondStackSpread)
        {
            ImGuiEx.TextWrapped(ImGuiColors.DalamudRed, "   Go to Registered elements and adjust positions of elements with \"_2\" prefix for second set of spreads/stacks!!!");
        }

        ImGui.Checkbox("Output your debuffs into local chat (for you only)", ref C.OutputInChat);
        if(C.OutputInChat)
        {
            ImGui.Indent();
            ImGui.SetNextItemWidth(200f);
            ImGuiEx.EnumCombo("Override chat channel (it will NOT send it to that channel, still local only, only affects visual)", ref C.OverrideChatType);
            ImGui.Checkbox("Also output other player debuffs for callouts (text still visible for you only)", ref C.ShowOthers);
            ImGui.Unindent();
        }
        ImGuiEx.Checkbox("Self-mark spreads (dangerous)", ref C.UseSelfmark, enabled: C.UseSelfmark || ImGuiEx.Ctrl);
        ImGuiEx.Tooltip("Hold CTRL and click to enable");
        if(C.UseSelfmark)
        {
            DrawMarkingParam("Short spread", ref C.MarkingParamShortSpread);
            DrawMarkingParam("Long spread", ref C.MarkingParamLongSpread);
        }

        ImGui.SetNextItemWidth(150f);
        ImGuiEx.SliderFloat($"Display stack/spread in advance, seconds", ref C.StackSpreadTH, 3, 20);
        ImGui.SetNextItemWidth(150f);
        ImGuiEx.SliderFloat($"Display move/don't move in advance, seconds", ref C.MoveDontmoveTH, 3, 20);
        ImGui.SetNextItemWidth(150f);
        ImGuiEx.SliderFloat($"Display look/don't look in advance, seconds", ref C.LookDontlookTH, 3, 20);
        ImGui.SetNextItemWidth(150f);
        ImGuiEx.SliderFloat($"Display donut/AOE placement in advance, seconds", ref C.LookDontlookTH, 3, 20);
        ImGui.Separator();
        ImGui.SetNextItemWidth(200f);
        C.AccelerationBomb.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Acceleration bomb, normal");

        ImGui.SetNextItemWidth(200f);
        C.AccelerationBombInv.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Acceleration bomb, inverted");

        ImGui.SetNextItemWidth(200f);
        C.LongGaze.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Long gaze (away)");

        ImGui.SetNextItemWidth(200f);
        C.LongGazeInv.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Long gaze (at)");

        ImGui.SetNextItemWidth(200f);
        C.ShortGaze.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Short gaze (away)");

        ImGui.SetNextItemWidth(200f);
        C.ShortGazeInv.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Short gaze (at)");

        ImGui.SetNextItemWidth(200f);
        C.LongSpread.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Long spread");

        ImGui.SetNextItemWidth(200f);
        C.ShortSpread.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Short spread");

        ImGui.SetNextItemWidth(200f);
        C.FireIsAOE.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Fire is AOE (real)");

        ImGui.SetNextItemWidth(200f);
        C.FireIsDonut.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Fire is Donut (fake)");

        ImGui.SetNextItemWidth(200f);
        C.WaterIsAOE.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Water is AOE (fake)");

        ImGui.SetNextItemWidth(200f);
        C.WaterIsDonut.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Water is Donut (real)");

        ImGui.SetNextItemWidth(200f);
        C.Other_AccelerationBomb.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Other: Acceleration bomb, normal");

        ImGui.SetNextItemWidth(200f);
        C.Other_AccelerationBombInv.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Other: Acceleration bomb, inverted");

        ImGui.SetNextItemWidth(200f);
        C.Other_LongGaze.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Other: Long gaze (away)");

        ImGui.SetNextItemWidth(200f);
        C.Other_LongGazeInv.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Other: Long gaze (at)");

        ImGui.SetNextItemWidth(200f);
        C.Other_ShortGaze.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Other: Short gaze (away)");

        ImGui.SetNextItemWidth(200f);
        C.Other_ShortGazeInv.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Other: Short gaze (at)");

        ImGui.SetNextItemWidth(200f);
        C.Other_LongSpread.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Other: Long spread");

        ImGui.SetNextItemWidth(200f);
        C.Other_ShortSpread.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Other: Short spread");

        ImGuiEx.TextWrapped(ImGuiColors.DalamudGrey, "'Other' messages are for callouts only; $ is replaced with the player name.");

        ImGui.Checkbox("Print final positions (beta)", ref C.FinalResolution);

        if(C.FinalResolution)
        {
            ImGui.SetNextItemWidth(200f);
            C.Final_InBoth.ImGuiEditNoDefault();
            ImGui.SameLine();
            ImGuiEx.Text("Final positions - in both attacks");

            ImGui.SetNextItemWidth(200f);
            C.Final_InCone.ImGuiEditNoDefault();
            ImGui.SameLine();
            ImGuiEx.Text("Final positions - in cone only");

            ImGui.SetNextItemWidth(200f);
            C.Final_InLightning.ImGuiEditNoDefault();
            ImGui.SameLine();
            ImGuiEx.Text("Final positions - in lightning strike only");

            ImGui.SetNextItemWidth(200f);
            C.Final_OutBoth.ImGuiEditNoDefault();
            ImGui.SameLine();
            ImGuiEx.Text("Final positions - outside both attacks");
        }

        ImGui.Separator();
        ImGuiEx.TextWrapped(EColor.RedBright, $"The following settings let you send messages to PARTY CHAT automatically. ONLY enable them with people you TRUST. This feature is in ALPHA TESTING and may be unstable yet.");

        ImGui.Checkbox("Send callouts to party chat", ref C.SendServerChat);
        ImGui.Checkbox("Send individual acceleration bomb callouts (WILL OUT YOU AS SPLATOON USER IMMEDIATELY)", ref C.SendServerChatAccel);
        ImGui.Checkbox("Test mode (don't actually send, only print)", ref C.SendServerChatTest);

        ImGuiEx.Text("Configure messages:");

        ImGui.SetNextItemWidth(200f);
        C.ServerChat_LongGaze.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Long gaze (away)");

        ImGui.SetNextItemWidth(200f);
        C.ServerChat_LongGazeInv.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Long gaze (at)");

        ImGui.SetNextItemWidth(200f);
        C.ServerChat_ShortGaze.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Short gaze (away)");

        ImGui.SetNextItemWidth(200f);
        C.ServerChat_ShortGazeInv.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Short gaze (at)");

        ImGui.SetNextItemWidth(200f);
        C.ServerChat_LongSpreadTrue.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Long spread/stack (true)");

        ImGui.SetNextItemWidth(200f);
        C.ServerChat_LongStackFalse.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Long spread/stack (false)");

        ImGui.SetNextItemWidth(200f);
        C.ServerChat_ShortSpreadTrue.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Short spread/stack (true)");

        ImGui.SetNextItemWidth(200f);
        C.ServerChat_ShortStackFalse.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Short spread/stack (false)");

        ImGui.SetNextItemWidth(200f);
        C.ServerChat_LongBombTrue.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Long acceleration bomb (don't move)");

        ImGui.SetNextItemWidth(200f);
        C.ServerChat_LongBombFalse.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Long acceleration bomb (move)");

        ImGui.SetNextItemWidth(200f);
        C.ServerChat_ShortBombTrue.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Short acceleration bomb (don't move)");

        ImGui.SetNextItemWidth(200f);
        C.ServerChat_ShortBombFalse.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Short acceleration bomb (move)");

        ImGui.SetNextItemWidth(200f);
        C.ServerChat_InThenOut.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Fire/water - in then out");

        ImGui.SetNextItemWidth(200f);
        C.ServerChat_OutThenIn.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Fire/water - out then in");

        ImGui.SetNextItemWidth(200f);
        C.ServerChat_InThenIn.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Fire/water - in then in");

        ImGui.SetNextItemWidth(200f);
        C.ServerChat_OutThenOut.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Fire/water - out then out");

        ImGui.SetNextItemWidth(200f);
        C.ServerChat_Final_InBoth.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Final positions - in both attacks");

        ImGui.SetNextItemWidth(200f);
        C.ServerChat_Final_InCone.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Final positions - in cone only");

        ImGui.SetNextItemWidth(200f);
        C.ServerChat_Final_InLightning.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Final positions - in lightning strike only");

        ImGui.SetNextItemWidth(200f);
        C.ServerChat_Final_OutBoth.ImGuiEditNoDefault();
        ImGui.SameLine();
        ImGuiEx.Text("Final positions - outside both attacks");

        if(ImGui.CollapsingHeader("Debug"))
        {
            ImGuiEx.Checkbox("IsFakeBlowout", ref this.IsFakeBlowout);
            ImGuiEx.Checkbox("IsFakeLightning", ref this.IsFakeLightning);
            ImGuiEx.Checkbox("FalseAnnounced", ref this.FalseAnnounced);
            if(ImGui.Button("Export"))
            {
                GenericHelpers.Copy(JsonConvert.SerializeObject(FakeStatuses));
            }

            if(ImGui.Button("Import"))
            {
                FakeStatuses = JsonConvert.DeserializeObject<List<StatusInfo>>(GenericHelpers.Paste()) ?? throw new NullReferenceException();
            }

            ImGui.Checkbox(nameof(IsLie), ref IsLie);
            ImGuiEx.Text($"List: {DebuffList.Print()}");
            ImGuiEx.Text($"Casters: {IsTruth.Select(x => $"{x.Key}: {x.Value}").Print("\n")}");
            ImGuiEx.Text($"Fakes: \n{FakeStatuses.Select(x => $"{x.objectId.GetObject()} / {x.statusId} ({Svc.Data.GetExcelSheet<Status>().GetRowOrDefault(x.statusId)?.Name})").Print("\n")}");
        }
    }

    public override unsafe void OnStartingCast(uint sourceId, PacketActorCast* packet)
    {
        if(packet->ActionType == (byte)ActionType.Action && packet->ActionID == 49884)
        {
            Controller.Reset();
        }
    }

    private void DrawMarkingParam(string name, ref uint param)
    {
        ImGui.PushID(name);
        ImGui.SetNextItemWidth(200f);
        if(ImGui.BeginCombo(name, param == 0 ? "Not set" : TextCommandParam.GetRef(param).ValueNullable?.Param.GetText(), ImGuiComboFlags.HeightLarge))
        {
            if(ImGui.Selectable("Not Set", param == 0))
            {
                param = 0;
            }

            foreach(var x in ValidTextParams)
            {
                if(ImGui.Selectable(TextCommandParam.Get(x).Param.GetText(), param == x))
                {
                    param = x;
                }
            }
            ImGui.EndCombo();
        }
        ImGui.PopID();
    }

    public class Config
    {
        public float StackSpreadTH = 8.5f;
        public float MoveDontmoveTH = 8f;
        public float LookDontlookTH = 10f;
        public float DonutAOETH = 10f;
        public bool DifferentiateFirstSecondStackSpread = false;
        public uint MarkingParamShortSpread;
        public uint MarkingParamLongSpread;
        public bool UseSelfmark = false;
        public bool OutputInChat = true;
        public bool FinalResolution = true;
        public XivChatType OverrideChatType = XivChatType.None;
        public InternationalString AccelerationBomb = new(en: "Acceleration bomb on YOU (DON'T MOVE)", jp: "加速度　とまる");
        public InternationalString AccelerationBombInv = new(en: "Inverted acceleration bomb on YOU (MOVE)", jp: "加速度　うごく");
        public InternationalString LongGaze = new(en: "LONG GAZE on YOU (Look Away)", jp: "遅　視線　みない");
        public InternationalString LongGazeInv = new(en: "LONG GAZE on YOU (Look At)", jp: "遅　視線　みる");
        public InternationalString ShortGaze = new(en: "SHORT GAZE on YOU (Look Away)", jp: "早　視線　みない");
        public InternationalString ShortGazeInv = new(en: "SHORT GAZE on YOU (Look At)", jp: "早　視線　みる");
        public InternationalString LongSpread = new(en:"LONG SPREAD on YOU", jp: "遅　散開");
        public InternationalString ShortSpread = new(en: "SHORT SPREAD on YOU", jp: "早　散開");
        public InternationalString FireIsAOE = new(en: "- Fire is AOE (real)", jp: "- 真　ほのお　AOE");
        public InternationalString FireIsDonut = new(en: "- Fire is Donut (fake)", jp: "- 嘘　ほのお　ドーナツ");
        public InternationalString WaterIsAOE = new(en: "- Water is AOE (fake)", jp: "- 嘘　つなみ　AOE");
        public InternationalString WaterIsDonut = new(en: "- Water is Donut (real)", jp: "- 真　つなみ　ドーナツ");


        public InternationalString Other_AccelerationBomb = new(en: "> Acceleration bomb on $ (DON'T MOVE)", jp: "> 加速度　とまる　対象： $");
        public InternationalString Other_AccelerationBombInv = new(en: "> Inverted acceleration bomb on $ (MOVE)", jp: "> 加速度　うごく　対象： $");
        public InternationalString Other_LongGaze = new(en: "> LONG GAZE on $ (Look Away)", jp: "> 遅　視線　みない　対象： $");
        public InternationalString Other_LongGazeInv = new(en: "> LONG GAZE on $ (Look At)", jp: "> 遅　視線　みる　対象： $");
        public InternationalString Other_ShortGaze = new(en: "> SHORT GAZE on $ (Look Away)", jp: "> 早　視線　みない　対象： $");
        public InternationalString Other_ShortGazeInv = new(en: "> SHORT GAZE on $ (Look At)", jp: "> 早　視線　みる　対象： $");
        public InternationalString Other_LongSpread = new(en: "> LONG SPREAD on $", jp: "> 遅　散開　対象: $");
        public InternationalString Other_ShortSpread = new(en: "> SHORT SPREAD on $", jp: "> 早　散開　対象: $");

        public InternationalString Final_InCone = new(en: "> STAND: IN CONE");
        public InternationalString Final_InLightning = new(en: "> STAND: IN LIGHTNING");
        public InternationalString Final_InBoth = new(en: "> STAND: IN BOTH");
        public InternationalString Final_OutBoth = new(en: "> STAND: OUT BOTH");

        public bool ShowOthers = false;
        public bool SendServerChat = false;
        public bool SendServerChatTest = false;

        public InternationalString ServerChat_LongGaze = new(en: "Long gaze is TRUE (Look Away)");
        public InternationalString ServerChat_LongGazeInv = new(en: "Long gaze is FALSE (Look At It)");
        public InternationalString ServerChat_ShortGaze = new(en: "Short gaze is TRUE (Look Away)");
        public InternationalString ServerChat_ShortGazeInv = new(en: "Short gaze is FALSE (Look At It)");


        public InternationalString ServerChat_LongSpreadTrue = new(en: "Long Spread/Stack are TRUE");
        public InternationalString ServerChat_LongStackFalse = new(en: "Long Spread/Stack are FALSE");
        public InternationalString ServerChat_ShortSpreadTrue = new(en: "Short Spread/Stack are TRUE");
        public InternationalString ServerChat_ShortStackFalse = new(en: "Short Spread/Stack are FALSE");

        public InternationalString ServerChat_LongBombTrue = new(en: "Long Acceleration bomb is TRUE (DON'T move)");
        public InternationalString ServerChat_LongBombFalse = new(en: "Long Acceleration bomb is FALSE (MOVE)");
        public InternationalString ServerChat_ShortBombTrue = new(en: "Short Acceleration bomb is TRUE (DON'T move)");
        public InternationalString ServerChat_ShortBombFalse = new(en: "Short Acceleration bomb is FALSE (MOVE)");

        public InternationalString ServerChat_InThenOut = new(en: "Final: In then Out");
        public InternationalString ServerChat_OutThenIn = new(en: "Final: Out then In");
        public InternationalString ServerChat_InThenIn = new(en: "Final: In then In");
        public InternationalString ServerChat_OutThenOut = new(en: "Final: Out then Out");

        public InternationalString ServerChat_Final_InCone = new(en: "IN CONE");
        public InternationalString ServerChat_Final_InLightning = new(en: "IN LIGHTNING");
        public InternationalString ServerChat_Final_InBoth = new(en: "IN BOTH");
        public InternationalString ServerChat_Final_OutBoth = new(en: "OUT BOTH");

        public bool SendServerChatAccel = false;
        //bomb timing > 58s = long

    }

    bool? IsFakeBlowout;
    bool? IsFakeLightning;
    bool FalseAnnounced = false;
    void ResolveFinalDebuff()
    {
        var obj = Svc.Objects.OfTypeIBattleNpc();
        var isFakeBlowout = obj.Count(x => x.IsCasting(47771)) == 2 && obj.Count(x => x.IsCasting(47774)) == 2;
        var isTrueBlowout = obj.Count(x => x.IsCasting(47768)) == 2;
        var isTrueLightning = obj.Count(x => x.IsCasting(47775)) == 2;
        var isFakeLightning = obj.Count(x => x.IsCasting(47777)) == 2 && obj.Count(x => x.IsCasting(47776)) == 2;
        if(Enumerable.Count([isFakeBlowout, isFakeLightning, isTrueBlowout, isTrueLightning], x => x) == 1)
        {
            if(isFakeBlowout) IsFakeBlowout = true;
            if(isFakeLightning) IsFakeLightning = true;
            if(isTrueBlowout) IsFakeBlowout = false;
            if(isTrueLightning) IsFakeLightning = false;
        }
        if(obj.Any(x => x.IsCasting(47781) && x.CurrentCastTime > 1 && !FalseAnnounced))
        {
            var kefka = obj.First(x => x.DataId == 18475 && x.IsTargetable);
            if(AttachedInfo.TryGetVfx(kefka, out var vfx))
            {
                FalseAnnounced = true;
                var orderedVfx = vfx.Where(x => x.Key.Contains("/lockon/")).OrderBy(x => x.Value.AgeF).Take(2);
                var isInvertLightning = orderedVfx.Any(x => x.Key == "vfx/lockon/eff/m0462trg_c05c.avfx");
                var isInvertBlowout = orderedVfx.Any(x => x.Key == "vfx/lockon/eff/m0462trg_c03c.avfx");
                if(isInvertLightning) IsFakeLightning = !IsFakeLightning;
                if(isInvertBlowout) IsFakeBlowout = !IsFakeBlowout;
                PluginLog.Information($"Inverted lightning: {isInvertLightning}, inverted blowout: {isInvertBlowout}, final resolution: IsFakeBlowout={IsFakeBlowout}, IsFakeLightning={IsFakeLightning}");
                var str = (IsFakeLightning, IsFakeBlowout) switch
                {
                    (true, true) => C.Final_InBoth,
                    (true, false) => C.Final_InLightning,
                    (false, true) => C.Final_InCone,
                    (false, false) => C.Final_OutBoth,
                };
                if(C.OutputInChat)
                {
                    Print(UIColor.Pink, str.Get()); 
                }
                if(C.SendServerChat)
                {
                    var str2 = (IsFakeLightning, IsFakeBlowout) switch
                    {
                        (true, true) => C.ServerChat_Final_InBoth,
                        (true, false) => C.ServerChat_Final_InLightning,
                        (false, true) => C.ServerChat_Final_InCone,
                        (false, false) => C.ServerChat_Final_OutBoth,
                    };
                    this.SendMessageAntiDuplicate(str2.Get());
                }
            }
        }
    }

    private uint[] ValidTextParams = [80, 82, 84, 86, 88, 90, 92, 94, 96, 98, 100, 102, 104, 476, 478, 480,];
}
