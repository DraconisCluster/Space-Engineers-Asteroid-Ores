using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox.ModAPI;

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
                HeightVector = zone.HeightVector,
                AsteroidMinSize = zone.AsteroidMinSize,
                RemoveIceAsteroids = zone.RemoveIceAsteroids,
            }).ToList();
            
            return MyAPIGateway.Utilities.SerializeToBinary(zones);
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