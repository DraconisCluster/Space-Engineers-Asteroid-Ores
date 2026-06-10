using HarmonyLib;
using NLog;
using Torch;
using Torch.API;
using System.IO;
using StalkR.AsteroidOres.Api;
using Torch.API.Managers;
using Torch.API.Session;
using Torch.Session;

namespace StalkR.AsteroidOres
{
    public class Plugin : TorchPluginBase
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private static Harmony harmony;
        private static Persistent<Config> _config;
        public static Config Config => _config?.Data;
        private ApiBackend _apiBackend = new ApiBackend();
        
        private TorchSessionManager _sessionManager;

        public override void Init(ITorchBase torch)
        {
            base.Init(torch);

            harmony = new Harmony(typeof(Plugin).Namespace);
            harmony.PatchAll();

            var path = Path.Combine(StoragePath, "AsteroidOres.cfg");
            _config = Persistent<Config>.Load(path);
            Log.Info($"config loaded: {path}");
            
            _config.Save();
            
            _sessionManager = Torch.Managers.GetManager<TorchSessionManager>();
            if (_sessionManager != null)
            {
                _sessionManager.SessionStateChanged += SessionChanged;
            }
        }

        private void SessionChanged(ITorchSession session, TorchSessionState state)
        {
            switch (state)
            {
                case TorchSessionState.Loading:
                    _apiBackend.Load();
                    break;
                case TorchSessionState.Unloading:
                    _apiBackend.Unload();
                    break;
            }
        }

        public override void Dispose()
        {
            _config.Save();
            if (_sessionManager != null)
            {
                _sessionManager.SessionStateChanged -= SessionChanged;
            }
            harmony.UnpatchAll(typeof(Plugin).Namespace);
        }
    }
}