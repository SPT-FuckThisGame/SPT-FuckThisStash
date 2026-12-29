// Playmode fixture, main menu: starts the installed SPT-FreeSpace next to this mod. Run it before LoadPlugin.cs.
// Skips FreeSpace's own start-up, which insists on running inside EscapeFromTarkov.exe.
Assembly.LoadFrom("@@SPT@@/BepInEx/core/0Harmony.dll");
var bepinex = Assembly.LoadFrom("@@SPT@@/BepInEx/core/BepInEx.dll");
const BindingFlags any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
bepinex.GetType("BepInEx.Paths", true).GetMethod("SetExecutablePath", any)
    .Invoke(null, new object[] { "@@SPT@@/EscapeFromTarkov.exe", "@@OUT@@/BepInEx", null, null });
var file = System.IO.Directory.GetFiles("@@SPT@@/BepInEx/plugins/SPT-FreeSpace", "*.dll")[0];
var assembly = Assembly.Load(System.IO.File.ReadAllBytes(file));
Type Get(string name) => assembly.GetType("SPTFreeSpace." + name, true);
var plugin = Get("Plugin");
var log = Activator.CreateInstance(bepinex.GetType("BepInEx.Logging.ManualLogSource", true), "SPT-FreeSpace");
plugin.GetProperty("Log", any).SetValue(null, log);
plugin.GetProperty("ThrottledLog", any).SetValue(null, Activator.CreateInstance(Get("Diagnostics.ThrottledLogger"), any, null, new[] { log }, null));
var config = Activator.CreateInstance(bepinex.GetType("BepInEx.Configuration.ConfigFile", true), "@@OUT@@/BepInEx/config/freespace.cfg", true);
var settings = Get("Configuration.FreeSpaceSettings").GetMethod("Bind", any).Invoke(null, new[] { config });
plugin.GetProperty("Settings", any).SetValue(null, settings);
var host = new GameObject("SPT-FreeSpace fixture");
UnityEngine.Object.DontDestroyOnLoad(host);
var service = host.AddComponent(Get("UI.FreeSpaceRefreshService"));
service.GetType().GetMethod("Initialize", any).Invoke(service, new[] { settings });
plugin.GetProperty("RefreshService", any).SetValue(null, service);
var harmony = Activator.CreateInstance(AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "0Harmony").GetType("HarmonyLib.Harmony", true), "freespace.fixture");
var patch = Get("Patches.GridItemViewBindPatch");
patch.GetMethod("Enable", any).Invoke(null, new[] { harmony, patch.GetMethod("ResolveTarget", any).Invoke(null, null) });
var infos = (System.Collections.IDictionary)bepinex.GetType("BepInEx.Bootstrap.Chainloader", true).GetProperty("PluginInfos", any).GetValue(null);
infos["com.rootdarkarchon.spt-freespace"] = null;
return "FreeSpace " + assembly.GetName().Version;
