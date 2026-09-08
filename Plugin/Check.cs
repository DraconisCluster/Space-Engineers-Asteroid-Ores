using NLog;
using Sandbox.Game.World.Generator;
using System;
using System.Collections.Generic;
using System.Reflection;
using VRage.Game;
using VRageMath;

namespace StalkR.AsteroidOres
{
    
    internal class Check
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        static HashSet<string> ores = new HashSet<string>();

        internal static bool ShouldGenerateCell(ref BoundingBoxD cellBounds)
        {
            foreach (var zone in Plugin.Config.Zones)
            {
                if (zone.Contains(ref cellBounds) && ZoneAllowsGeneration(zone)) return true;
            }
            
            return ZoneAllowsGeneration(Plugin.Config);
        }

        private static bool ZoneAllowsGeneration(IZone zone)
        {
            return zone.AllOres || zone.Ores.Count > 0;
        }
        
        internal static bool ShouldGenerateSeed(MyObjectSeed myObjectSeed)
        {
            if (myObjectSeed.Params.Generated || myObjectSeed.Params.Type != MyObjectSeedType.Asteroid) return false;
            
            var position = myObjectSeed.BoundingVolume.Center;

            foreach (var zone in Plugin.Config.Zones)
            {
                if (zone.Contains(position))
                {
                    return ZoneAllowsSeed(zone, myObjectSeed);
                }
            }
            
            return ZoneAllowsSeed(Plugin.Config, myObjectSeed);
        }

        private static bool ZoneAllowsSeed(IZone zone, MyObjectSeed myObjectSeed)
        {
            var position = myObjectSeed.BoundingVolume.Center;
            
            if (!ZoneAllowsGeneration(zone)) {
                if (Plugin.Config.Debug) LogDecision(position, zone, false, "disabled");
                return false;
            }
            
            // Bounding box is 2x the asteroid size - check against HalfExtents rather than size
            if (zone.AsteroidMinSize > 0 && myObjectSeed.BoundingVolume.HalfExtents.Max() < zone.AsteroidMinSize)
            {
                if (Plugin.Config.Debug) LogDecision(myObjectSeed.BoundingVolume.Center, zone, false, $"too small ({myObjectSeed.BoundingVolume.HalfExtents.Max()}m");
                return false;
            }

            return true;
        }

        internal static bool ShouldGenerateShape(MyObjectSeed myObjectSeed, object myCompositeShapeProvider)
        {
            var position = myObjectSeed.BoundingVolume.Center;

            foreach (var zone in Plugin.Config.Zones)
            {
                if (zone.Contains(position))
                {
                    return ZoneAllowsShape(zone, myObjectSeed, myCompositeShapeProvider);
                }
            }
            
            return ZoneAllowsShape(Plugin.Config, myObjectSeed, myCompositeShapeProvider);
        }

        private static bool ZoneAllowsShape(IZone zone, MyObjectSeed myObjectSeed, object myCompositeShapeProvider)
        {
            var position = myObjectSeed.BoundingVolume.Center;
            ListOres(myCompositeShapeProvider, out var isIceAsteroid);
            
            if (isIceAsteroid && zone.RemoveIceAsteroids)
            {
                if (Plugin.Config.Debug) LogDecision(position, zone, false, "is an ice asteroid");
                return false;
            }
                    
            if (zone.AllOres)
            {
                if (Plugin.Config.Debug) LogDecision(position, zone, true, "all ores");
                return true;
            }
            
            foreach (var ore in ores)
            {
                if (!zone.Ores.Contains(ore))
                {
                    if (Plugin.Config.Debug) LogDecision(position, zone, false, $"does not contain {ore}");
                    return false;
                }
            }
            
            if (Plugin.Config.Debug)
            {
                var zoneOresList = string.Join("/", zone.Ores);
                if (Plugin.Config.Debug) LogDecision(position, zone, true, $"contains desired ores {zoneOresList}");
            }
            return true;
        }

        private static void LogDecision(Vector3D position, IZone zone, bool keep, string reason)
        {
            var realZone = zone as Config.Zone;
            var oresList = string.Join("/", ores);  
            var zoneData = realZone != null ? $"contained in zone {realZone.Name ?? $"({realZone})"}" : "in space";
            var decision = keep ? "keep" : "remove";
            Log.Info($"Asteroid at X:{position.X} Y:{position.Y} Z:{position.Z} ({oresList}): {zoneData}, {reason}: {decision}");
        }

        private static void ListOres(object myCompositeShapeProvider, out bool isIceAsteroid)
        {
            var infoProvider = myCompositeShapeProvider.GetType().GetField("m_infoProvider", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(myCompositeShapeProvider);
            // can be either MyProceduralCompositeInfoProvider, or MyCombinedCompositeInfoProvider which inherits from it in which case we need the base type
            Type t = infoProvider.GetType();
            if (t.ToString() == "MyCombinedCompositeInfoProvider")
            {
                t = t.BaseType;
            }
            var defaultMaterial = t.GetField("m_defaultMaterial", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(infoProvider) as MyVoxelMaterialDefinition;

            ores.Clear();
            if (defaultMaterial.MinedOre != "Stone")
            {
                // in practice, that's just the 1% chance of ice asteroid
                isIceAsteroid = true;
                ores.Add(defaultMaterial.MinedOre);
            }
            else
            {
                isIceAsteroid = false;
            }

            var deposits = infoProvider.GetType().GetField("m_deposits", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(infoProvider);
            foreach (var e in deposits as object[])
            {
                var deposit = e.GetType().GetField("m_deposit", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(e); // MyCompositeShapeOreDeposit
                var material = deposit.GetType().GetField("m_material", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(deposit) as MyVoxelMaterialDefinition;
                ores.Add(material.MinedOre);
            }
        }
    }
}
