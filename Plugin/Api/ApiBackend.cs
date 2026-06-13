using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox.ModAPI;
using VRageMath;

namespace StalkR.AsteroidOres.Api
{
    public class ApiBackend
    {
        private const long Channel = 3037359638;
        
        private bool _registered;

        private readonly Dictionary<string, Delegate> _endpoints = new Dictionary<string, Delegate>()
        {
            ["GetZones"] = new Func<byte[]>(GetZones)
        };

        private static byte[] GetZones()
        {
            var zones = Plugin.Config.Zones.Select(zone => new AsteroidZone
            {
                Name = zone.Name,
                Tag = zone.Tag,
                AllOres = zone.AllOres,
                Ores = zone.Ores,
                Center = zone.Center,
                MinRadius = zone.MinRadius,
                MaxRadius = zone.MaxRadius,
                Height = zone.Height,
                HeightPlane = zone.HeightPlane,
                HeightVector = zone.HeightVector == Vector3D.Zero ? PlaneToVector(zone.HeightPlane) : zone.HeightVector,
                AsteroidMinSize = zone.AsteroidMinSize,
                RemoveIceAsteroids = zone.RemoveIceAsteroids,
            }).ToList();
            
            return MyAPIGateway.Utilities.SerializeToBinary(zones);
        }

        private static Vector3D PlaneToVector(string plane)
        {
            switch (plane)
            {
                case "X": return Vector3D.UnitX;
                case "Y": return Vector3D.UnitY;
                case "Z": return Vector3D.UnitZ;
                default: return Vector3D.Zero;
            }
        }

        public void Load()
        {
            if (_registered) return;
            _registered = true;
            MyAPIGateway.Utilities.RegisterMessageHandler(Channel, HandleMessage);
            MyAPIGateway.Utilities.SendModMessage(Channel, _endpoints);
        }

        public void Unload()
        {
            if (!_registered) return;
            _registered = false;
            MyAPIGateway.Utilities.UnregisterMessageHandler(Channel, HandleMessage);
        }

        private void HandleMessage(object obj)
        {
            if ((obj as string) != "init") return;
            
            MyAPIGateway.Utilities.SendModMessage(Channel, _endpoints);
        }
    }
}