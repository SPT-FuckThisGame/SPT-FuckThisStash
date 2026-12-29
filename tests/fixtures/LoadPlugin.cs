// Playmode fixture, main menu: starts the plugin the way BepInEx would, with its config under OUT.
// Once per Play session, because Harmony patches of a second copy would run next to the first one's.
const string key = "FuckThisStash.Plugin";
if (AppDomain.CurrentDomain.GetData(key) != null) return "already loaded";
Assembly.LoadFrom("@@SPT@@/BepInEx/core/0Harmony.dll");
var bepinex = Assembly.LoadFrom("@@SPT@@/BepInEx/core/BepInEx.dll");
const BindingFlags any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
var setPaths = bepinex.GetType("BepInEx.Paths", true).GetMethod("SetExecutablePath", any);
setPaths.Invoke(null, new object[] { "@@SPT@@/EscapeFromTarkov.exe", "@@OUT@@/BepInEx", null, null });

var plugin = Assembly.Load(System.IO.File.ReadAllBytes("@@BIN@@/FuckThisStash.dll"));
var log = Activator.CreateInstance(bepinex.GetType("BepInEx.Logging.ManualLogSource", true), "FuckThisStash");
var lines = new List<string>();
Action<object, EventArgs> write = (sender, args) => { lock (lines) lines.Add(args.ToString()); };
var logEvent = log.GetType().GetEvent("LogEvent");
logEvent.AddEventHandler(log, Delegate.CreateDelegate(logEvent.EventHandlerType, write.Target, write.Method));
plugin.GetType("FuckThisStash.Plugin", true).GetField("Log", any).SetValue(null, log);
var config = Activator.CreateInstance(bepinex.GetType("BepInEx.Configuration.ConfigFile", true), "@@OUT@@/BepInEx/config/plugin.cfg", true);
var settings = plugin.GetType("FuckThisStash.Settings", true);
settings.GetMethod("Bind", any).Invoke(null, new object[] { config });
var debug = settings.GetField("DebugLogging", any).GetValue(null);
debug.GetType().GetProperty("Value").SetValue(debug, true);
var harmony = Activator.CreateInstance(AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "0Harmony").GetType("HarmonyLib.Harmony", true), "fuckthisstash.fixture");
plugin.GetType("FuckThisStash.Plugin", true).GetMethod("StartFeatures", any).Invoke(null, new object[] { harmony });
AppDomain.CurrentDomain.SetData(key, plugin);
AppDomain.CurrentDomain.SetData("FuckThisStash.Log", lines);
lock (lines) return "loaded\n" + string.Join("\n", lines);
