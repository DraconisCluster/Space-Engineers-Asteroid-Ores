using HarmonyLib;
using NLog;
using Sandbox.Game.World.Generator;

namespace StalkR.AsteroidOres
{
    [HarmonyPatch(typeof(MyProceduralAsteroidCellGenerator), nameof(MyProceduralAsteroidCellGenerator.GenerateProceduralCell))]
    internal class Patch_GenerateProceduralCell
    {
        [HarmonyPrefix]
        static bool Prefix(ref Vector3I cellId, MyProceduralAsteroidCellGenerator __instance, ref MyProceduralCell __result)
        {
            var cellSize = __instance.CELL_SIZE;
            var bounds = new BoundingBoxD(cellId * cellSize, (cellId + 1) * cellSize);
            if (Check.ShouldGenerateCell(ref bounds)) return true;
            
            __result = new MyProceduralCell(cellId, cellSize);
            return false;
        }
    }
}
