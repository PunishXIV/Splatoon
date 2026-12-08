using ECommons.CSExtensions;
using ECommons.Hooks;
using ECommons.Numeric;
using FFXIVClientStructs.FFXIV.Client.Game.Event;
using FFXIVClientStructs.FFXIV.Client.Game.InstanceContent;
using FFXIVClientStructs.Interop;
using Lumina.Excel.Sheets;
using Splatoon.Memory;
using Splatoon.Modules;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TerraFX.Interop.Windows;

namespace Splatoon.Gui.Tabs;

internal static unsafe class TabMapEffect
{
    public class SavedEffectList
    {
        public string Name = "";
        public ContentDirector.MapEffectItem[] List;
    }
    public static SavedEffectList SelectedList = null;

    public static List<SavedEffectList> SavedEffects = [];
    public static void Draw()
    {
        var cd = EventFramework.Instance()->GetContentDirector();
        if(cd == null || cd->MapEffects == null)
        {
            ImGuiEx.Text($"Content director is not available");
        }
        else
        {
            ImGuiEx.InputWithRightButtonsArea(() =>
            {
                if(ImGui.BeginCombo("##SavedEffects", "Select saved list", ImGuiComboFlags.HeightLarge))
                {
                    if(ImGui.Selectable("Unselect")) SelectedList = null;
                    foreach(var x in SavedEffects)
                    {
                        if(ImGui.Selectable($"{x.Name}"))
                        {
                            SelectedList = x;
                        }
                    }
                    ImGui.EndCombo();
                }
            }, () =>
            {
                if(ImGuiEx.IconButton(FontAwesomeIcon.Save))
                {
                    SavedEffects.Add(new()
                    {
                        Name = $"List {SavedEffects.Count + 1}",
                        List = cd->MapEffects->Items.ToArray()
                    });
                }
                ImGui.SameLine();
                if(ImGuiEx.IconButton(FontAwesomeIcon.Trash))
                {
                    SavedEffects.Clear();
                }
            });
            var tt = TerritoryType.GetRef(Player.Territory).ValueNullable?.Bg.ToString() ?? "";
            var effects = MapEffectResolver.GetZoneSlots(Player.Territory); ;
            if(ImGuiEx.BeginDefaultTable("Effects", ["Effect ID", "State", "Last call", "Call"]))
            {
                for(var i = 0; i < cd->MapEffects->Items.Length; i++)
                {
                    var eff = cd->MapEffects->Items[i];
                    if(eff.State == 0) continue;
                    ImGui.PushID($"Item{i}");
                    ImGui.TableNextRow();
                    ImGui.TableNextColumn();
                    ImGuiEx.TextV($"{i}");
                    ImGui.TableNextColumn();
                    ImGuiEx.TextV($"{eff.State}");
                    ImGui.TableNextColumn();
                    if(MapEffectProcessor.History.TryGetValue((uint)i, out var ret))
                    {
                        ImGuiEx.TextV($"{ret.Param1} / {ret.Param2}");
                    }

                    ImGui.TableNextColumn();

                    ref var inp1 = ref Ref<uint>.Get($"EffectEdit1{i}");
                    ImGui.SetNextItemWidth(100f);
                    ImGuiEx.InputHex($"##eff1{i}", ref inp1);
                    ImGuiEx.DragDropRepopulate("Eff1R", inp1, ref inp1);
                    ImGui.SameLine();

                    ref var inp2 = ref Ref<uint>.Get($"EffectEdit2{i}");
                    ImGui.SetNextItemWidth(100f);
                    ImGuiEx.InputHex($"##eff2{i}", ref inp2);
                    ImGuiEx.DragDropRepopulate("Eff2R", inp2, ref inp2);
                    ImGui.SameLine();
                    if(ImGuiEx.IconButton(FontAwesomeIcon.Check, "Apply2", enabled:inp1 != 0 && inp2  != 0))
                    {
                        MapEffect.Delegate((ContentDirector*)cd, (uint)i, (ushort)inp1, (ushort)((ushort)inp2));
                    }
                    if(tt != "")
                    {
                        ImGui.SameLine();
                        var dict = P.Config.MapEffectNames.GetOrCreate(tt);
                        var name = dict.SafeSelect((uint)i, "");
                        ImGui.SetNextItemWidth(200f);
                        if(ImGui.InputTextWithHint("##NameEff", $"Name effect {i}", ref name))
                        {
                            dict[(uint)i] = name;
                        }
                        ImGui.SameLine();
                        ImGuiEx.TextV($"{effects.SafeSelect(i)?.SgbName}");
                    }

                    ImGui.PopID();
                }
                ImGui.EndTable();
            }
            if(ImGuiEx.IconButtonWithText(FontAwesomeIcon.FileExport, "Generate enum"))
            {
                StringBuilder sb = new();
                sb.AppendLine($$"""
                    public static partial class MapEffects
                    {
                        [MapEffectNames("{{tt}}")]
                        public enum ??? : uint
                        {
                    """);
                foreach(var x in P.Config.MapEffectNames.GetOrCreate(tt).OrderBy(x => x.Key))
                {
                    if(x.Value == "") continue;
                    sb.AppendLine($"""        {x.Value} = {x.Key},""");
                }
                sb.AppendLine($$"""
                        }
                    }
                    """);
                Copy(sb.ToString());
            }
        }
    }
}
