// How much of the work goes to the graphics card and how much to the processor.
// Setup writes data\performance.json; Settings > Performance in the app changes it.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

static partial class Program
{
    // One template per kind of computer: layers of the text model on the graphics card, context, layers of the picture reader.
    class Template { public string id, label, hint; public int layers, context, eye, eyeLong; public bool processor; }
    static readonly Template[] Templates = {
        new Template { id = "gpu12", label = "NVIDIA, 12 GB or more", hint = "The whole model on the graphics card. Fastest, and longer texts at once.", layers = 37, context = 16384, eye = 37, eyeLong = 30 },
        new Template { id = "gpu8", label = "NVIDIA, 8 GB", hint = "For example an RTX 4060 or 4070. Most of the model on the graphics card.", layers = 34, context = 12288, eye = 28, eyeLong = 22 },
        new Template { id = "gpu4", label = "Graphics card with 4 to 6 GB", hint = "Part on the graphics card, the rest on the processor.", layers = 16, context = 8192, eye = 12, eyeLong = 9 },
        new Template { id = "gpu2", label = "Graphics card with 2 GB", hint = "Mostly on the processor. Answers take longer.", layers = 6, context = 8192, eye = 4, eyeLong = 3, processor = true },
        new Template { id = "cpu", label = "No graphics card of its own", hint = "Everything on the processor. Slow, but it works.", layers = 0, context = 8192, eye = 0, eyeLong = 0, processor = true } };

    static string PerfFile { get { return Path.Combine(Data, "performance.json"); } }
    static string PerfTemplate = "", TextModel = "";

    static int AutoThreads(bool processor) { int n = Environment.ProcessorCount; return processor ? Math.Max(2, Math.Min(12, n - 2)) : Math.Max(2, Math.Min(8, n / 2)); }

    static string Recommended()
    {
        long v = Load.VramMb();
        return v >= 11000 ? "gpu12" : v >= 7000 ? "gpu8" : v >= 3500 ? "gpu4" : v >= 1500 ? "gpu2" : "cpu";
    }

    // The model Setup installed: written in performance.json, otherwise in the Modelfile next to the program.
    static string InstalledModel()
    {
        try { var m = Regex.Match(File.ReadAllText(Path.Combine(Root, @"source\Modelfile")), @"^FROM deepseek-r1:(\S+)", RegexOptions.Multiline); if (m.Success) return m.Groups[1].Value; } catch { }
        return "8b";
    }

    static void LoadPerformance()
    {
        TextModel = InstalledModel();
        try
        {
            var p = Json().Deserialize<Dictionary<string, object>>(File.ReadAllText(PerfFile));
            ApplyPerformance(p, false);
        }
        catch { PerfTemplate = Matching(); } // no file yet: the values built into the program
    }

    static int Get(Dictionary<string, object> p, string key, int now, int min, int max)
    {
        object v; int n;
        if (!p.TryGetValue(key, out v) || v == null || !int.TryParse(Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture), out n)) return now;
        return Math.Max(min, Math.Min(max, n));
    }

    static string Matching()
    {
        var t = Templates.FirstOrDefault(x => x.layers == Load.FullLayers && x.context == ContextTokens && x.eye == Load.EyeLayers);
        return t == null ? "custom" : t.id;
    }

    static void ApplyPerformance(Dictionary<string, object> p, bool save)
    {
        Load.FullLayers = Get(p, "layers", Load.FullLayers, 0, 99);
        Load.Threads = Get(p, "threads", Load.Threads, 1, 64);
        Load.Limit = Get(p, "limit", Load.Limit, 50, 100);
        ContextTokens = Get(p, "context", ContextTokens, 8192, 16384);
        Load.EyeLayers = Get(p, "eyeLayers", Load.EyeLayers, 0, 99);
        Load.EyeLayersLong = Get(p, "eyeLayersLong", Math.Min(Load.EyeLayersLong, Load.EyeLayers), 0, 99);
        object m; if (p.TryGetValue("model", out m) && m is string && Regex.IsMatch((string)m, @"^(1\.5b|8b|14b)$")) TextModel = (string)m;
        object t; PerfTemplate = p.TryGetValue("template", out t) && t is string && Templates.Any(x => x.id == (string)t) ? (string)t : Matching();
        Load.Reset();
        if (save)
            File.WriteAllText(PerfFile, Json().Serialize(new Dictionary<string, object> {
                { "template", PerfTemplate }, { "model", TextModel }, { "layers", Load.FullLayers }, { "threads", Load.Threads }, { "limit", Load.Limit },
                { "context", ContextTokens }, { "eyeLayers", Load.EyeLayers }, { "eyeLayersLong", Load.EyeLayersLong } }), new UTF8Encoding(false));
    }

    // The DeepSeek sizes Ollama already has on this computer. Nothing is downloaded here.
    static string[] LocalModels()
    {
        try
        {
            var r = (HttpWebRequest)WebRequest.Create(Ollama + "/api/tags"); r.Proxy = null; r.Timeout = 3000;
            using (var res = r.GetResponse()) using (var rd = new StreamReader(res.GetResponseStream()))
                return Regex.Matches(rd.ReadToEnd(), "\"name\":\"deepseek-r1:(1\\.5b|8b|14b)\"").Cast<Match>().Select(x => x.Groups[1].Value).Distinct().ToArray();
        }
        catch { return new[] { TextModel }; }
    }

    // True when the text model is already in memory (Ollama /api/ps), so the next answer starts at once.
    static bool ModelWarm()
    {
        try
        {
            var r = (HttpWebRequest)WebRequest.Create(Ollama + "/api/ps"); r.Proxy = null; r.Timeout = 2000;
            using (var res = r.GetResponse()) using (var rd = new StreamReader(res.GetResponseStream()))
                return rd.ReadToEnd().Contains("\"similaun");
        }
        catch { return true; }
    }
    static object PerformanceInfo()
    {
        string gpu = Load.GpuName(); long vram = Load.VramMb();
        return new
        {
            template = PerfTemplate, recommended = Recommended(), model = TextModel, models = LocalModels(),
            layers = Load.FullLayers, threads = Load.Threads, limit = Load.Limit, context = ContextTokens, eyeLayers = Load.EyeLayers, eyeLayersLong = Load.EyeLayersLong,
            gpu = gpu, vramGb = Math.Round(vram / 1024.0), ramGb = Load.RamGb(), cores = Environment.ProcessorCount,
            templates = Templates.Select(t => new { t.id, t.label, t.hint, t.layers, t.context, t.eye, t.eyeLong, threads = AutoThreads(t.processor) }).ToArray()
        };
    }

    // Saves the settings. A different text model is made from the DeepSeek size already on this computer.
    static object SavePerformance(string body)
    {
        var p = Json().Deserialize<Dictionary<string, object>>(body);
        object m; string model = p.TryGetValue("model", out m) ? m as string : null;
        bool newModel = model != null && model != TextModel;
        if (newModel)
        {
            if (!Regex.IsMatch(model, @"^(1\.5b|8b|14b)$")) throw new UserError("Unknown model size.");
            if (Thread.VolatileRead(ref Load.Active) > 0) throw new UserError("Similaun+ is still working. Please wait for the answer first.");
            EnsureOllama();
            if (!LocalModels().Contains(model)) throw new UserError("DeepSeek-R1 " + model + " is not on this computer yet. Run Setup again to download it.");
        }
        int limit = Load.Limit;
        p.Remove("model"); // set only once the new model exists
        ApplyPerformance(p, false);
        if (newModel) { MakeModel(model); TextModel = model; }
        ApplyPerformance(new Dictionary<string, object> { { "template", PerfTemplate } }, true);
        try { Use(null); } catch { } // the next message loads the model with the new values
        return new { ok = true, restart = limit != Load.Limit, model = TextModel };
    }

    static void MakeModel(string size)
    {
        string source = Path.Combine(Root, @"source\Modelfile");
        if (!File.Exists(source)) throw new UserError("The Modelfile was not found next to Similaun+. Run Setup again to change the text model.");
        string text = File.ReadAllText(source);
        text = Regex.Replace(text, @"^FROM .*$", "FROM deepseek-r1:" + size, RegexOptions.Multiline);
        text = Regex.Replace(text, @"num_ctx \d+", "num_ctx " + ContextTokens);
        text = Regex.Replace(text, @"num_gpu \d+", "num_gpu " + Load.FullLayers);
        text = Regex.Replace(text, @"num_thread \d+", "num_thread " + Load.Threads);
        try { Use(null); } catch { }
        // Through Ollama's local interface first: newer Ollama versions on Windows read "FROM deepseek-r1:8b" in a Modelfile as a file name and fail.
        try { using (var res = OllamaPost(ModelRequest(Model, text), "/api/create").GetResponse()) { } return; }
        catch { }
        string file = Path.Combine(Data, "Modelfile.new"); File.WriteAllText(file, text, new UTF8Encoding(false));
        string exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\Ollama\ollama.exe");
        var si = new ProcessStartInfo(exe, "create " + Model + " -f \"" + file + "\"") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        using (var pr = Process.Start(si))
        {
            pr.OutputDataReceived += (s, e) => { }; pr.ErrorDataReceived += (s, e) => { };
            pr.BeginOutputReadLine(); pr.BeginErrorReadLine();
            if (!pr.WaitForExit(300000) || pr.ExitCode != 0) throw new UserError("The text model could not be changed. The previous one stays in use.");
        }
        try { File.Delete(file); } catch { }
    }

    // The Modelfile as a request for /api/create: base model, parameters and system text.
    static Dictionary<string, object> ModelRequest(string name, string modelfile)
    {
        var parameters = new Dictionary<string, object>();
        foreach (Match p in Regex.Matches(modelfile, @"^PARAMETER\s+(\S+)\s+(.+?)\s*$", RegexOptions.Multiline))
        {
            double n; string v = p.Groups[2].Value;
            parameters[p.Groups[1].Value] = double.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out n) ? (object)n : v.Trim('"');
        }
        var request = new Dictionary<string, object> { { "model", name }, { "from", Regex.Match(modelfile, @"^FROM\s+(\S+)", RegexOptions.Multiline).Groups[1].Value }, { "parameters", parameters }, { "stream", false } };
        var system = Regex.Match(modelfile, "^SYSTEM\\s+\"\"\"([\\s\\S]*?)\"\"\"", RegexOptions.Multiline);
        if (system.Success) request["system"] = system.Groups[1].Value;
        return request;
    }
}
