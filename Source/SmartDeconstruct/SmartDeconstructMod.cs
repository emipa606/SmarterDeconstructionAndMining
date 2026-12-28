using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Mlie;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace SmartDeconstruct;

public class SmartDeconstructMod : Mod
{
    // Twice the vanilla support distance, to also cover mods that increase it up to that
    private const float MaxRoofDistance = 13.8f;

    private static readonly List<IntVec3> tempBuildRoofCells = [];

    private static readonly List<IntVec3> tempRoofCells = [];

    public static SmartDeconSettings Settings;
    private static string currentVersion;

    private readonly List<ResearchProjectDef> researches = [];

    private readonly QuickSearchWidget search = new();

    private Vector2 scrollPos;

    public SmartDeconstructMod(ModContentPack content)
        : base(content)
    {
        currentVersion = VersionFromManifest.GetVersionFromModMetaData(content.ModMetaData);
        var harmony = new Harmony("legodude17.smartdecon");
        Settings = GetSettings<SmartDeconSettings>();
        harmony.Patch(AccessTools.Method(typeof(JobDriver_RemoveBuilding), "MakeNewToils"), null,
            new HarmonyMethod(typeof(SmartDeconstructMod), nameof(CheckForRoofsBeforeJob)));
        harmony.Patch(AccessTools.Method(typeof(JobDriver_Mine), "MakeNewToils"), null,
            new HarmonyMethod(typeof(SmartDeconstructMod), nameof(CheckForRoofsBeforeJob)));
        LongEventHandler.ExecuteWhenFinished(delegate
        {
            researches.AddRange(DefDatabase<ResearchProjectDef>.AllDefs);
        });
    }

    public override string SettingsCategory()
    {
        return "SmartDeconstruct".Translate();
    }

    public override void DoSettingsWindowContents(Rect inRect)
    {
        base.DoSettingsWindowContents(inRect);
        var listingStandard = new Listing_Standard();
        listingStandard.Begin(inRect);
        listingStandard.CheckboxLabeled("SmartDeconstruct.Buildings.Label".Translate(), ref Settings.Buildings,
            "SmartDeconstruct.Buildings.Tooltip".Translate());
        listingStandard.CheckboxLabeled("SmartDeconstruct.Mining.Label".Translate(), ref Settings.Mining,
            "SmartDeconstruct.Mining.Tooltip".Translate());
        listingStandard.CheckboxLabeled("SmartDeconstruct.CancelThick.Label".Translate(), ref Settings.CancelThick,
            "SmartDeconstruct.CancelThick.Tooltip".Translate());
        listingStandard.CheckboxLabeled("SmartDeconstruct.NonColonists.Label".Translate(), ref Settings.NonColonists,
            "SmartDeconstruct.NonColonists.Tooltip".Translate());
        listingStandard.CheckboxLabeled("SmartDeconstruct.Animals.Label".Translate(), ref Settings.Animals,
            "SmartDeconstruct.Animals.Tooltip".Translate());
        listingStandard.CheckboxLabeled("SmartDeconstruct.Thick.Label".Translate(), ref Settings.Thick,
            "SmartDeconstruct.Thick.Tooltip".Translate());
        var rect = listingStandard.GetRect(inRect.height - listingStandard.CurHeight);
        var rect2 = rect.LeftHalf().TopPartPixels(Text.LineHeight + 6f).ContractedBy(0f, 3f);
        if (currentVersion != null)
        {
            var rect3 = rect.LeftHalf().TopPartPixels((Text.LineHeight * 2) + 6f).BottomHalf().ContractedBy(0f, 3f);
            GUI.contentColor = Color.gray;
            Widgets.Label(rect3, "SmartDeconstruct.CurrentModVersion.Label".Translate(currentVersion));
            GUI.contentColor = Color.white;
        }

        Widgets.Label(rect2, "SmartDeconstruct.ThickResearch.Label".Translate());
        Widgets.DrawHighlightIfMouseover(rect2);
        TooltipHandler.TipRegionByKey(rect2, "SmartDeconstruct.ThickResearch.Tooltip");
        rect = rect.RightHalf();
        search.OnGUI(rect.TopPartPixels(23f), delegate
        {
            researches.Clear();
            researches.AddRange(DefDatabase<ResearchProjectDef>.AllDefs.Where(def => search.filter.Matches(def.label)));
        });
        rect.yMin += 25f;
        var viewRect = new Rect(0f, 0f, rect.width - 20f, researches.Count * 32f);
        var curY = 0f;
        Widgets.BeginScrollView(rect, ref scrollPos, viewRect);
        if (Settings.ThickResearch != null)
        {
            if (Widgets.ButtonText(buttonFunction(), Settings.ThickResearch.LabelCap))
            {
                Settings.ThickResearch = null;
            }

            GUI.color = Color.yellow;
            Widgets.DrawBox(buttonFunction(), 2);
            GUI.color = Color.white;
            curY += 32f;
        }

        foreach (var item in researches.Except(Settings.ThickResearch).OrderBy(def => def?.label))
        {
            if (item != null && Widgets.ButtonText(buttonFunction(), item.LabelCap))
            {
                Settings.ThickResearch = item;
            }

            curY += 32f;
        }

        Widgets.EndScrollView();
        listingStandard.End();
        return;

        Rect buttonFunction()
        {
            return new Rect(1f, curY, viewRect.width - 2f, 30f);
        }
    }

    private static bool shouldApply(Pawn pawn, bool isDeconstruction, bool isMine)
    {
        if (isDeconstruction && !Settings.Buildings)
        {
            return false;
        }

        if (isMine && !Settings.Mining)
        {
            return false;
        }

        if (!pawn.IsColonist && !pawn.IsColonyMech && !Settings.NonColonists)
        {
            return false;
        }

        return !pawn.AnimalOrWildMan() || Settings.Animals;
    }

    public static IEnumerable<Toil> CheckForRoofsBeforeJob(IEnumerable<Toil> toils, JobDriver __instance)
    {
        var isDeconstruction = __instance is JobDriver_RemoveBuilding;
        var isMine = __instance is JobDriver_Mine;
        if (shouldApply(__instance.pawn, isDeconstruction, isMine))
        {
            yield return new Toil
            {
                initAction = delegate
                {
                    var pawn = __instance.pawn;
                    var map2 = pawn.Map;
                    var jobInfo = new JobInfo(__instance.job);
                    var thing2 = jobInfo.TargetA.Thing;
                    var designation = DesignationDefOf.Mine;
                    if (!isMine)
                    {
                        designation = isDeconstruction ? DesignationDefOf.Deconstruct : null;
                    }

                    if (!thing2.def.holdsRoof)
                    {
                        return;
                    }

                    var roofs = getRoofsHeldOnlyBy(thing2, designation, map2);
                    if (!roofs.Any())
                    {
                        return;
                    }

                    if (!Settings.CanThick && Settings.CancelThick && !jobInfo.PlayerForced &&
                        roofs.Any(roof => roof.GetRoof(map2).isThickRoof))
                    {
                        if (PawnUtility.ShouldSendNotificationAbout(pawn))
                        {
                            Messages.Message(
                                "SmartDeconstruct.StoppedByThickRoof".Translate(pawn, thing2,
                                    ("Designator" + designation?.defName).Translate().ToLower()),
                                new LookTargets(thing2, pawn), MessageTypeDefOf.NegativeEvent);
                        }

                        if (pawn.Faction is not { IsPlayer: true })
                        {
                            return;
                        }

                        var designation2 = getDesignation(thing2, designation, map2);
                        if (designation2 != null)
                        {
                            map2.designationManager.RemoveDesignation(designation2);
                        }

                        pawn.jobs?.EndCurrentJob(JobCondition.Ongoing | JobCondition.Succeeded);
                    }
                    else
                    {
                        roofs.RemoveAll(roof =>
                            roof.GetRoof(map2).isThickRoof && !Settings.CanThick ||
                            !pawn.CanReach(roof, PathEndMode.ClosestTouch, Danger.Some));
                        if (!roofs.Any())
                        {
                            return;
                        }

                        roofs.SortByDescending(c => c.DistanceTo(thing2.Position));
                        var list2 = (from roof in roofs
                            select JobMaker.MakeJob(JobDefOf.RemoveRoof, roof, roof)
                            into job1
                            where job1.TryMakePreToilReservations(pawn, false)
                            select job1).ToList();
                        if (!list2.Any())
                        {
                            return;
                        }

                        pawn.jobs.EndCurrentJob(JobCondition.Ongoing | JobCondition.Incompletable,
                            false);
                        foreach (var item in list2)
                        {
                            var cell = item.targetA.Cell;
                            if (!map2.areaManager.NoRoof[cell])
                            {
                                map2.areaManager.NoRoof[cell] = true;
                                tempRoofCells.Add(cell);
                            }

                            if (map2.areaManager.BuildRoof[cell])
                            {
                                map2.areaManager.BuildRoof[cell] = false;
                                if (!tempRoofCells.Contains(cell))
                                {
                                    tempRoofCells.Add(cell);
                                }

                                tempBuildRoofCells.Add(cell);
                            }

                            item.playerForced = jobInfo.PlayerForced;
                            pawn.jobs.TryTakeOrderedJob(item, JobTag.MiscWork, true);
                        }

                        var job2 = JobMaker.MakeJob(jobInfo.Def, jobInfo.TargetA, jobInfo.TargetB,
                            jobInfo.TargetC);
                        job2.playerForced = jobInfo.PlayerForced;
                        pawn.jobs.TryTakeOrderedJob(job2, JobTag.MiscWork, true);
                    }
                },
                defaultCompleteMode = ToilCompleteMode.Instant
            };
        }

        var list = toils.ToList();
        foreach (var toil in list)
        {
            if (shouldApply(__instance.pawn, isDeconstruction, isMine) && toil == list[^1])
            {
                toil.AddFinishAction(delegate
                {
                    var toRoof = new List<IntVec3>();
                    var toBuild = new List<IntVec3>();
                    var sawAdditional = false;
                    var thing = __instance.job.targetA.Thing;
                    var map = __instance.pawn.Map;
                    if (!thing.def.holdsRoof || !tempRoofCells.Any())
                    {
                        return;
                    }

                    map.floodFiller.FloodFill(thing.Position,
                        x => tempRoofCells.Contains(x) || thing.OccupiedRect().Contains(x), delegate(IntVec3 x)
                        {
                            if (!tempRoofCells.Contains(x))
                            {
                                return;
                            }

                            toRoof.Add(x);
                            if (!tempBuildRoofCells.Contains(x))
                            {
                                return;
                            }

                            toBuild.Add(x);
                            for (var i = 0; i < 5; i++)
                            {
                                var c2 = x + GenAdj.CardinalDirectionsAndInside[i];
                                if (!c2.InBounds(map))
                                {
                                    continue;
                                }

                                var edifice = c2.GetEdifice(map);
                                if (edifice == null || !edifice.def.holdsRoof || edifice == thing ||
                                    map.designationManager.DesignationOn(edifice,
                                        DesignationDefOf.Deconstruct) == null)
                                {
                                    continue;
                                }

                                sawAdditional = true;
                                break;
                            }
                        });
                    if (sawAdditional)
                    {
                        return;
                    }

                    foreach (var item2 in toRoof)
                    {
                        tempRoofCells.Remove(item2);
                        map.areaManager.NoRoof[item2] = false;
                    }

                    foreach (var item3 in toBuild)
                    {
                        tempBuildRoofCells.Remove(item3);
                        map.areaManager.BuildRoof[item3] = true;
                    }
                });
            }

            yield return toil;
        }
    }

    private static List<IntVec3> getRoofsHeldOnlyBy(Thing target, DesignationDef designation, Map map)
    {
        var edifices = map.edificeGrid.InnerArray;
        var removed = new List<(int index, Building edifice)>();
        // Assumes that mods do not extend the reach of rock, which keeps mining checks fast
        var roofDistance = designation == DesignationDefOf.Mine
            ? RoofCollapseUtility.RoofMaxSupportDistance
            : MaxRoofDistance;
        try
        {
            // The game can only check the real map, so hide everything that is about to be removed.
            // This is safe: everything is put back before the game continues, even after an error. The player never sees it.
            foreach (var cell in GenRadial.RadialCellsAround(target.Position, roofDistance + MaxRoofDistance, true))
            {
                if (!cell.InBounds(map))
                {
                    continue;
                }

                var edifice = cell.GetEdifice(map);
                if (edifice == null || !edifice.def.holdsRoof ||
                    edifice != target && getDesignation(edifice, designation, map) == null)
                {
                    continue;
                }

                var index = map.cellIndices.CellToIndex(cell);
                removed.Add((index, edifice));
                edifices[index] = null;
            }

            var roofs = GenRadial.RadialCellsAround(target.Position, roofDistance, true).Where(cell =>
                cell.InBounds(map) && cell.Roofed(map) &&
                !RoofCollapseUtility.WithinRangeOfRoofHolder(cell, map)).ToList();

            // Only keep the roofs that the target itself is holding up
            foreach (var (index, edifice) in removed.Where(tuple => tuple.edifice == target))
            {
                edifices[index] = edifice;
            }

            roofs.RemoveAll(cell => !RoofCollapseUtility.WithinRangeOfRoofHolder(cell, map));
            return roofs;
        }
        finally
        {
            foreach (var (index, edifice) in removed)
            {
                edifices[index] = edifice;
            }
        }
    }

    private static Designation getDesignation(Thing b, DesignationDef def, Map map)
    {
        return def.targetType switch
        {
            TargetType.Cell => map.designationManager.DesignationAt(b.Position, def),
            TargetType.Thing => map.designationManager.DesignationOn(b, def), _ => null
        };
    }
}