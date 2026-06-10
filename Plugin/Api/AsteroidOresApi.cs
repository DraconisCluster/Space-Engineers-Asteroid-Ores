using System;
using System.Collections.Generic;
using ProtoBuf;
using Sandbox.ModAPI;
using VRage.Utils;
using VRageMath;

namespace StalkR.AsteroidOres.Api
{
    public class AsteroidOresApi
    {
        public bool Ready { get; private set; }

        private const long Channel = 3037359638;
        private bool _registered;
        private Action _readyCallback;

        private Func<byte[]> _getZones;

        /// <summary>
        /// Get all configured asteroid zones
        /// </summary>
        /// <returns>List of asteroid zones configured on this server</returns>
        public List<AsteroidZone> GetZones()
        {
            var data = _getZones?.Invoke();
            try
            {
                var zones = MyAPIGateway.Utilities.SerializeFromBinary<List<AsteroidZone>>(data);
                return zones;
            }
            catch (Exception ex)
            {
                MyLog.Default.Log(MyLogSeverity.Warning, $"AsteroidOres: Could not deserialize zone list: {ex.Message}");
                return null;
            }
        }
        
        public void Load(Action readyCallback = null)
        {
            if (_registered) return;
            
            _registered = true;
            _readyCallback = readyCallback;
            MyAPIGateway.Utilities.RegisterMessageHandler(Channel, InitializeApi);
            MyAPIGateway.Utilities.SendModMessage(Channel, "init");
        }

        private void InitializeApi(object obj)
        {
            if (Ready || obj is string) return;
            
            var endpoints = obj as Dictionary<string, Delegate>;
            if (endpoints == null) return;

            AssignEndpoint(endpoints["GetZones"], ref _getZones);

            Ready = true;
            _readyCallback?.Invoke();
        }

        private static void AssignEndpoint<T>(Delegate endpoint, ref T field) where T : class
        {
            field = endpoint as T;
        }

        public void Unload()
        {
            if (!_registered) return;
            MyAPIGateway.Utilities.UnregisterMessageHandler(Channel, InitializeApi);
            
            _registered = false;
            Ready = false;
        }
    }

    [ProtoContract]
    public class AsteroidZone {
        [ProtoMember(1)] public string Name;
        [ProtoMember(12)] public string Tag;
        
        [ProtoMember(2)] public bool AllOres;
        [ProtoMember(3)] public HashSet<string> Ores;
        
        [ProtoMember(4)] public Vector3D Center;
        [ProtoMember(5)] public double MaxRadius;
        [ProtoMember(6)] public double MinRadius;
        [ProtoMember(7)] public double Height;
        [ProtoMember(8)] public string HeightPlane;
        [ProtoMember(9)] public Vector3D HeightVector;

        [ProtoMember(10)] public double AsteroidMinSize;
        [ProtoMember(11)] public bool RemoveIceAsteroids;
    }
}