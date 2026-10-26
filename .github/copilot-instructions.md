# GitHub Copilot Instructions for Smarter Deconstruction and Mining (Continued)

## Mod Overview and Purpose

Smarter Deconstruction and Mining (Continued) is a RimWorld mod that updates the original mod created by legodude17. The primary purpose of this mod is to prevent pawns from collapsing roofs on themselves while deconstructing or mining. This is particularly useful for tearing down buildings all in one go, removing random structures without worrying about the roofs, mining mountains, and ensuring smooth gameplay without constant roof-related issues.

## Key Features and Systems

- **Toggleable Roof Checks:** Options to enable or disable roof checks during deconstruction and mining.
- **Mountain Roof Management:** Options to toggle cancelling orders on mountain roofs and removing mountain roofs, with research requirements for the latter.
- **Compatibility:** Works with most mods. Specifically compatible with Expanded Roofing and Raise the Roof, which automatically configures the mod settings.
- **Performance:** Designed to have no noticeable impact on game performance.

## Coding Patterns and Conventions

### C# Files

1. **Main.cs**
   - Contains the entry point of the mod.
   - `Main` class with essential initialization logic.

2. **JobInfo.cs**
   - Defines job-related information and properties.

3. **SmartDeconSettings.cs**
   - Manages mod settings.
   - Methods: `CanThick`, `ExposeData`, `SetDefaults`, `ThickResearch`.

4. **SmartDeconstructMod.cs**
   - Core mod logic.
   - Methods: `CheckForRoofsBeforeJob`, `DoSettingsWindowContents`, `getDesignation`, `SettingsCategory`, `shouldApply`, `SmartDeconstructMod`.

### XML Files

- **About.xml**
  - Contains mod metadata and dependencies.
  - Depends on `brrainz.harmony`.

## XML Integration

- The mod uses XML files to store metadata such as dependencies and mod information. The `About.xml` file is essential for declaring dependencies and providing mod details.

xml
<About>
  <Name>Smarter Deconstruction and Mining (Continued)</Name>
  <Author>legodude17</Author>
  <PackageId>Mlie.SmarterDeconstructionAndMining</PackageId>
  <Dependencies>
    <Dependency>brrainz.harmony</Dependency>
  </Dependencies>
</About>


## Harmony Patching

- **Harmony**: This mod uses Harmony for patching RimWorld code. The `brrainz.harmony` dependency is required for patching.
- **Patching Process**: Harmony patches are used to inject custom logic into existing RimWorld methods, such as checking for roof safety before deconstruction or mining jobs.

### Example Harmony Patch

csharp
using HarmonyLib;
using Verse;

public static class SmartDeconstructMod
{
    [HarmonyPatch(typeof(WorkGiver_Mine), nameof(WorkGiver_Mine.JobOnCell))]
    public static class Patch_WorkGiver_Mine_JobOnCell
    {
        public static void Postfix(Pawn pawn, IntVec3 c, ref Job __result)
        {
            if (SmartDeconSettings.CheckForRoofsBeforeJob)
            {
                // Custom logic to check for roof safety
                if (IsRoofSafe(pawn, c))
                {
                    // Continue with job
                }
                else
                {
                    // Cancel job
                    __result = null;
                }
            }
        }
    }

    private static bool IsRoofSafe(Pawn pawn, IntVec3 c)
    {
        // Implementation of roof safety check
        return true;
    }
}


## Suggestions for Copilot

- **C# Coding Patterns**: Copilot should suggest methods and classes that follow the established patterns in the mod, such as using `Harmony` for patching.
- **XML Structure**: Copilot should provide snippets for XML files, ensuring they adhere to the correct structure and dependencies.
- **Mod Settings**: Copilot should offer suggestions for managing mod settings, including methods for exposing data and setting defaults.
- **Error Handling**: Copilot should suggest best practices for error handling, especially when dealing with Harmony patches and XML configurations.

## Contributing and Support

- **Discord Support**: Use the Discord channel for error reporting and support.
- **Log Uploader**: Always post logs using the Log Uploader for better error analysis.
- **Mod Sorting**: Use RimSort to sort your mods for better compatibility and performance.
- **Problem Solutions**: If you have a solution for a problem, post it to the GitHub repository.

By following these guidelines, you can effectively use GitHub Copilot to enhance your modding experience and contribute to the Smarter Deconstruction and Mining (Continued) project.

## Project Solution Guidelines
- Relevant mod XML files are included as Solution Items under the solution folder named XML, these can be read and modified from within the solution.
- Use these in-solution XML files as the primary files for reference and modification.
- The `.github/copilot-instructions.md` file is included in the solution under the `.github` solution folder, so it should be read/modified from within the solution instead of using paths outside the solution. Update this file once only, as it and the parent-path solution reference point to the same file in this workspace.
- When making functional changes in this mod, ensure the documented features stay in sync with implementation; use the in-solution `.github` copy as the primary file.
- In the solution is also a project called Assembly-CSharp, containing a read-only version of the decompiled game source, for reference and debugging purposes.
- For any new documentation, update this copilot-instructions.md file rather than creating separate documentation files.


## Hard rules (must follow)
- Do NOT run commands that modify the repo (no git commit, git apply, dotnet format) unless explicitly asked.
- Prefer minimal reads: read only the smallest code region needed (around the suspicious lines).
- When mentioning SonarQube issues, automatically use the SonarQube MCP service to fetch and address issues instead of making inferred fixes without querying SonarQube first.
- When mentioning the rimworld log, automatically use the Rimworld MCP service to fetch the log.

