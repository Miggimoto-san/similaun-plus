// Pictures in the chat: keeping them, looking at them, making and changing them, and saving them in other formats.
// Everything here runs on this computer. Looking: Qwen3-VL in Ollama. Making: FLUX.2 klein in stable-diffusion.cpp.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

static partial class Files
{
    // Windows' own reader also understands HEIC and WebP and turns photos the right way up.
    public static Bitmap Decode(byte[] data)
    {
        try
        {
            using (var s = Memory(data))
            {
                var d = Wait(Windows.Graphics.Imaging.BitmapDecoder.CreateAsync(s));
                int w = (int)d.OrientedPixelWidth, h = (int)d.OrientedPixelHeight;
                if ((long)w * h > 80000000) throw new UserError("This picture is too large (more than 80 megapixels).");
                byte[] px = Wait(d.GetPixelDataAsync(Windows.Graphics.Imaging.BitmapPixelFormat.Bgra8, Windows.Graphics.Imaging.BitmapAlphaMode.Straight, new Windows.Graphics.Imaging.BitmapTransform(),
                    Windows.Graphics.Imaging.ExifOrientationMode.RespectExifOrientation, Windows.Graphics.Imaging.ColorManagementMode.ColorManageToSRgb)).DetachPixelData();
                var b = new Bitmap(w, h, PixelFormat.Format32bppArgb);
                var l = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                try { Marshal.Copy(px, 0, l.Scan0, Math.Min(px.Length, l.Stride * h)); } finally { b.UnlockBits(l); }
                return b;
            }
        }
        catch (UserError) { throw; }
        catch (Exception) { throw new UserError("This picture cannot be opened. It may be damaged, or Windows does not know its format."); }
    }
}

static class Pictures
{
    static string dir, chats; public static string Engine;

    public static void Start(string data, string engine)
    {
        dir = Path.Combine(data, "pictures"); chats = Path.Combine(data, "chats"); Engine = engine;
        Directory.CreateDirectory(dir);
        try { Tidy(); } catch { }
    }

    // Pictures that no saved chat uses any more are deleted.
    static void Tidy()
    {
        var used = new HashSet<string>();
        foreach (string f in Directory.GetFiles(chats, "*.json")) foreach (Match m in Regex.Matches(File.ReadAllText(f, Encoding.UTF8), "\"pic\":\"([0-9a-f]{32})\"")) used.Add(m.Groups[1].Value);
        foreach (string f in Directory.GetFiles(dir)) if (!used.Contains(Path.GetFileName(f).Split('.')[0]) && File.GetLastWriteTimeUtc(f) < DateTime.UtcNow.AddDays(-1)) File.Delete(f);
    }

    public static void Forget(string chatFile)
    {
        try { foreach (Match m in Regex.Matches(File.ReadAllText(chatFile, Encoding.UTF8), "\"pic\":\"([0-9a-f]{32})\"")) foreach (string f in Directory.GetFiles(dir, m.Groups[1].Value + ".*")) File.Delete(f); } catch { }
    }

    public static bool Is(string name) { return Regex.IsMatch(name ?? "", @"\.(png|jpe?g|jfif|bmp|tiff?|gif|webp|heic|heif|avif)$", RegexOptions.IgnoreCase); }

    static string Full(string id)
    {
        if (id == null || !Regex.IsMatch(id, "^[0-9a-f]{32}$") || !File.Exists(Path.Combine(dir, id + ".img"))) throw new UserError("This picture is no longer in Similaun+.");
        return Path.Combine(dir, id + ".img");
    }

    static ImageCodecInfo Codec(ImageFormat f) { return ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == f.Guid); }
    static Bitmap Flat(Image b)
    {
        var flat = new Bitmap(b.Width, b.Height, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(flat)) { g.Clear(Color.White); g.DrawImage(b, new Rectangle(0, 0, b.Width, b.Height)); }
        return flat;
    }
    static byte[] Jpeg(Image b, long quality)
    {
        using (var flat = Flat(b)) using (var m = new MemoryStream()) using (var p = new EncoderParameters(1))
        {
            p.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, quality);
            flat.Save(m, Codec(ImageFormat.Jpeg), p); return m.ToArray();
        }
    }
    static byte[] Png(Image b) { using (var m = new MemoryStream()) { b.Save(m, ImageFormat.Png); return m.ToArray(); } }

    static Bitmap Scale(Image b, int w, int h)
    {
        var r = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(r)) using (var a = new ImageAttributes())
        {
            a.SetWrapMode(WrapMode.TileFlipXY); // no pale edges
            g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.CompositingMode = CompositingMode.SourceCopy;
            g.DrawImage(b, new Rectangle(0, 0, w, h), 0, 0, b.Width, b.Height, GraphicsUnit.Pixel, a);
        }
        return r;
    }
    static Bitmap Within(Image b, int side) { double f = Math.Min(1, (double)side / Math.Max(b.Width, b.Height)); return Scale(b, Math.Max(1, (int)Math.Round(b.Width * f)), Math.Max(1, (int)Math.Round(b.Height * f))); }

    static Bitmap Open(string id) { using (var m = new MemoryStream(File.ReadAllBytes(Full(id)))) using (var i = Image.FromStream(m)) return new Bitmap(i); }

    public class Kept { public string pic; public int w, h; }

    public static Kept Keep(Bitmap b, bool photo)
    {
        string id = Guid.NewGuid().ToString("N");
        File.WriteAllBytes(Path.Combine(dir, id + ".img"), photo ? Jpeg(b, 95) : Png(b));
        using (var s = Within(b, 720)) File.WriteAllBytes(Path.Combine(dir, id + ".small.jpg"), Jpeg(s, 85));
        return new Kept { pic = id, w = b.Width, h = b.Height };
    }

    // A picture for the next message. Windows' text recognition helps with small print the model may not see.
    public static object Attach(string name, byte[] data)
    {
        using (var b = Files.Decode(data))
        {
            bool photo = data.Length > 12 && (data[0] == 0xFF && data[1] == 0xD8 || Encoding.ASCII.GetString(data, 4, 4) == "ftyp");
            var k = Keep(b, photo); string text = "", note;
            try { text = Files.Read("picture.png", Png(b), out note); } catch (UserError) { }
            if (Regex.Matches(text, @"\p{L}{3,}").Count < 4) text = "";
            return new { name = name, text = text, note = "", pic = k.pic, w = k.w, h = k.h };
        }
    }

    public static byte[] Data(string id, bool small) { string f = Full(id); string s = f.Substring(0, f.Length - 4) + ".small.jpg"; return File.ReadAllBytes(small && File.Exists(s) ? s : f); }

    public static byte[] Export(string id, string kind, out string type)
    {
        using (var b = Open(id)) using (var m = new MemoryStream())
            switch (kind)
            {
                case "jpg": type = "image/jpeg"; return Jpeg(b, 93);
                case "png": type = "image/png"; return Png(b);
                case "bmp": type = "image/bmp"; using (var flat = Flat(b)) flat.Save(m, ImageFormat.Bmp); return m.ToArray();
                case "gif": type = "image/gif"; b.Save(m, ImageFormat.Gif); return m.ToArray();
                case "tif": type = "image/tiff";
                    using (var p = new EncoderParameters(1)) { p.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Compression, (long)EncoderValue.CompressionLZW); b.Save(m, Codec(ImageFormat.Tiff), p); }
                    return m.ToArray();
                default: throw new UserError("Unknown picture format.");
            }
    }

    public static string ForModel(string id) { using (var b = Open(id)) using (var s = Within(b, 1536)) return Convert.ToBase64String(Jpeg(s, 90)); }

    // ---------- making and changing ----------

    [DllImport("ntdll.dll")] static extern int NtSuspendProcess(IntPtr p);
    [DllImport("ntdll.dll")] static extern int NtResumeProcess(IntPtr p);

    static string Quote(string s) { return "\"" + Regex.Replace(Regex.Replace(s, @"(\\*)""", "$1$1\\\""), @"(\\+)$", "$1$1") + "\""; }

    // The size asked for, or the shape that fits. The model works best with about one megapixel.
    static Size Wanted(string request, Size source, out Size final)
    {
        final = Size.Empty; double ratio = 1;
        var m = Regex.Match(request, @"\b(\d{2,4})\s*(?:px|pixels?)?\s*[x*\u00d7]\s*(\d{2,4})\b");
        int w = 0, h = 0;
        if (m.Success) { w = int.Parse(m.Groups[1].Value); h = int.Parse(m.Groups[2].Value); }
        if (w >= 64 && h >= 64 && w <= 4096 && h <= 4096) { final = new Size(w, h); ratio = (double)w / h; }
        else if (!source.IsEmpty) ratio = (double)source.Width / source.Height;
        else if (Regex.IsMatch(request, @"\b(16:9|landscape format|widescreen|wide|banner|panorama\w*|querformat|breitbild|desktop (wallpaper|background))\b", RegexOptions.IgnoreCase)) ratio = 16.0 / 9;
        else if (Regex.IsMatch(request, @"\b(9:16|portrait format|vertical|hochformat|phone (wallpaper|background)|handy\w*)\b", RegexOptions.IgnoreCase)) ratio = 9.0 / 16;
        else if (Regex.IsMatch(request, @"\b(poster|plakat|flyer|book cover|buchcover|2:3|3:4)\b", RegexOptions.IgnoreCase)) ratio = 2.0 / 3;
        else if (Regex.IsMatch(request, @"\b(3:2|4:3)\b")) ratio = 1.5;
        ratio = Math.Max(0.4, Math.Min(2.5, ratio));
        Func<double, int> step = v => Math.Max(256, (int)Math.Round(v / 16) * 16);
        return new Size(step(1024 * Math.Sqrt(ratio)), step(1024 / Math.Sqrt(ratio)));
    }

    // Setup installs the picture maker only where the computer can run it (an NVIDIA graphics card).
    public const string TooWeak = "This computer is not powerful enough to make pictures in Similaun+. Everything else works as usual.";
    static string[] Parts() { return new[] { Path.Combine(Engine, "engine", "sd-cli.exe"), Path.Combine(Engine, "flux-2-klein-4b-Q8_0.gguf"), Path.Combine(Engine, "Qwen3-4B-Q4_K_M.gguf"), Path.Combine(Engine, "flux2-vae.safetensors") }; }
    public static bool CanMake { get { return Engine != null && Parts().All(File.Exists); } }

    public static Kept Make(string prompt, string request, string from, Action<string, object> emit)
    {
        string exe = Path.Combine(Engine, "engine", "sd-cli.exe"), work = Path.Combine(dir, "work-" + Guid.NewGuid().ToString("N")), result = work + "-out.png", input = work + "-in.png", words = work + ".txt";
        string[] parts = Parts();
        if (!parts.All(File.Exists)) throw new UserError(TooWeak);
        Size source = Size.Empty, final;
        try
        {
            if (from != null) using (var b = Open(from)) using (var s = Within(b, 1280)) { source = b.Size; File.WriteAllBytes(input, Png(s)); }
            File.WriteAllText(words, prompt, new UTF8Encoding(false));
            Size size = Wanted(request, source, out final);
            if (final.IsEmpty && from != null && source.Width <= 2048 && source.Height <= 2048 && Math.Max(source.Width, source.Height) >= 512) final = source;
            string args = "--diffusion-model " + Quote(parts[1]) + " --llm " + Quote(parts[2]) + " --vae " + Quote(parts[3]) + (from != null ? " -r " + Quote(input) : "")
                + " --prompt-file " + Quote(words) + " --cfg-scale 1.0 --steps 4 -W " + size.Width + " -H " + size.Height + " -s " + new Random().Next(1, int.MaxValue) + " --offload-to-cpu --attn-type off,diffusion=flash -t " + Load.Threads + " -o " + Quote(result);
            Run(exe, args, emit);
            if (!File.Exists(result)) throw new UserError("The picture could not be made. Please try again with other words.");
            using (var m = new MemoryStream(File.ReadAllBytes(result))) using (var i = Image.FromStream(m)) using (var b = final.IsEmpty ? new Bitmap(i) : Fill(i, final.Width, final.Height)) return Keep(b, false);
        }
        finally { foreach (string f in new[] { input, result, words }) try { File.Delete(f); } catch { } }
    }

    // Exactly the wanted size, without distortion: what sticks out is cut off.
    static Bitmap Fill(Image i, int w, int h)
    {
        double f = Math.Max((double)w / i.Width, (double)h / i.Height);
        using (var s = Scale(i, Math.Max(w, (int)Math.Round(i.Width * f)), Math.Max(h, (int)Math.Round(i.Height * f)))) return s.Clone(new Rectangle((s.Width - w) / 2, (s.Height - h) / 2, w, h), PixelFormat.Format32bppArgb);
    }

    static void Run(string exe, string args, Action<string, object> emit)
    {
        var start = new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8, WorkingDirectory = Path.GetDirectoryName(exe) };
        var log = new StringBuilder(); Process p = null; int done = 0; bool over = false;
        Thread.VolatileWrite(ref Load.Painting, 1);
        try
        {
            p = Process.Start(start); IntPtr handle = p.Handle; CpuCap.Apply(p, true);
            Action<StreamReader> read = r => new Thread(() =>
            {
                var buf = new char[512]; int n;
                try { while ((n = r.Read(buf, 0, buf.Length)) > 0) lock (log) { log.Append(buf, 0, n); if (log.Length > 60000) log.Remove(0, 30000); } } catch { }
            }) { IsBackground = true }.Start();
            read(p.StandardOutput); read(p.StandardError);
            // The program would drive the graphics card to 100 %. It is paused whenever the average load gets near the limit.
            var slow = new Thread(() =>
            {
                double load = 45; bool paused = false;
                try
                {
                    while (!over)
                    {
                        Thread.Sleep(80); long now = Load.GpuNow(); if (now < 0) continue;
                        load += (now - load) * 0.09;
                        if (!paused && load > Load.PaintPause) { NtSuspendProcess(handle); paused = true; }
                        else if (paused && load < Load.PaintGoOn) { NtResumeProcess(handle); paused = false; }
                    }
                }
                catch { }
                if (paused) NtResumeProcess(handle);
            }) { IsBackground = true };
            slow.Start();
            var time = Stopwatch.StartNew();
            while (!p.WaitForExit(400))
            {
                emit("wait", null); // fails when the user has pressed Stop, which ends the work
                int step = 0; lock (log) { var m = Regex.Matches(log.ToString(), @"\b(\d)/4 - "); if (m.Count > 0) step = int.Parse(m[m.Count - 1].Groups[1].Value); }
                if (step != done) { done = step; emit("status", step < 4 ? "Making the picture, step " + (step + 1) + " of 4" : "Finishing the picture"); }
                if (time.Elapsed.TotalMinutes > 10) throw new UserError("Making the picture took too long, so Similaun+ stopped it.");
            }
            over = true;
            if (p.ExitCode != 0)
            {
                string all; lock (log) all = log.ToString();
                try { File.WriteAllText(Path.Combine(dir, "last-error.txt"), all); } catch { }
                throw new UserError(Regex.IsMatch(all, "out of memory|alloc", RegexOptions.IgnoreCase) ? "The graphics card does not have enough free memory. Please close other programs that use it, such as games, and try again." : "The picture could not be made. Please try again.");
            }
        }
        finally
        {
            over = true; Thread.VolatileWrite(ref Load.Painting, 0);
            if (p != null) { try { if (!p.HasExited) { p.Kill(); p.WaitForExit(5000); } } catch { } }
        }
    }
}

static partial class Program
{
    const string Eyes = "qwen3-vl:8b-instruct";
    static string inUse = Model; static readonly object swap = new object();

    // The graphics card only has room for one model at a time.
    static void Use(string model)
    {
        lock (swap)
        {
            if (inUse == model) return;
            if (inUse != null) try { using (OllamaPost(new { model = inUse, keep_alive = 0 }).GetResponse()) { } Thread.Sleep(600); } catch (WebException) { }
            inUse = model;
        }
    }

    static IEnumerable<Dictionary<string, object>> List(Dictionary<string, object> m, string key) { object v; return m.TryGetValue(key, out v) && v is object[] ? ((object[])v).OfType<Dictionary<string, object>>() : new Dictionary<string, object>[0]; }
    static string Text(Dictionary<string, object> m, string key) { object v; return m.TryGetValue(key, out v) ? v as string : null; }
    static List<string> PicsOf(Dictionary<string, object> m) { return List(m, "files").Concat(List(m, "pics")).Select(f => Text(f, "pic")).Where(p => p != null).ToList(); }

    // Pictures in the last three questions and answers are still what the talk is about.
    static bool HasPictures(List<Dictionary<string, object>> raw) { return raw.Skip(Math.Max(0, raw.Count - 5)).Any(m => PicsOf(m).Count > 0); }

    static void Look(List<Dictionary<string, object>> raw, string request, Action<string, object> emit)
    {
        emit("status", "Looking at the picture");
        EnsureOllama(); Use(Eyes);
        var last = raw.Skip(Math.Max(0, raw.Count - 7)).ToList(); while (last.Count > 1 && Text(last[0], "role") != "user") last.RemoveAt(0);
        var show = new HashSet<string>(Enumerable.Reverse(last.SelectMany(PicsOf).ToList()).Distinct().Take(4));
        string system = SystemPrompt(request, false) + " You can see the pictures in this chat. Say only what is really visible, and say so when something is unclear or unreadable. You cannot recognise who a person is.";
        var msgs = new List<object> { new { role = "system", content = system } }; int used = Tokens(system);
        foreach (var m in last)
        {
            string text = WithFiles(m); used += Tokens(text);
            var pics = PicsOf(m).Where(show.Remove).Select(Pictures.ForModel).ToArray(); used += pics.Length * 2100;
            // The model only accepts pictures from the user, so one it made itself is shown as such.
            msgs.Add(new { role = pics.Length > 0 ? "user" : Text(m, "role"), content = text == "" ? "(no text)" : text, images = pics });
        }
        if (used > 13500) throw new UserError("This is too much for one message together with the pictures. Please add fewer pictures or a shorter text, or start a new chat.");
        Interlocked.Increment(ref Load.Active); HttpWebRequest req = null;
        try
        {
            var options = new Dictionary<string, object> { { "num_ctx", used < 5500 ? 8192 : 16384 }, { "num_gpu", used < 5500 ? Load.EyeLayers : Load.EyeLayersLong }, { "num_thread", Load.Threads }, { "num_predict", used < 5500 ? 2500 : 2500 }, { "temperature", 0.3 } };
            req = OllamaPost(new { model = Eyes, messages = msgs, stream = true, keep_alive = "10m", options = options }, "/api/chat");
            string reason = null; bool first = true; var loop = new Repetition();
            using (var resp = req.GetResponse()) using (var rd = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                for (string line; reason == null && (line = rd.ReadLine()) != null;)
                {
                    if (line.Length == 0) continue;
                    var d = Parse(line); object v;
                    if (d.TryGetValue("error", out v)) throw new UserError("The model reported an error: " + v);
                    var msg = d.TryGetValue("message", out v) ? v as Dictionary<string, object> : null; string t = msg == null ? null : Text(msg, "content");
                    if (!string.IsNullOrEmpty(t)) { if (first) { emit("status", "Writing"); first = false; } emit("text", t); if (loop.Add(t)) { req.Abort(); reason = "loop"; } }
                    if (d.TryGetValue("done", out v) && true.Equals(v)) reason = Text(d, "done_reason") ?? "stop";
                }
            if (reason == null) throw new UserError("The model stopped unexpectedly.");
            emit("done", reason);
        }
        catch { if (req != null) req.Abort(); throw; }
        finally { Interlocked.Decrement(ref Load.Active); }
    }

    // For a web search the picture is put into words first, because only text can be searched.
    static void Describe(Dictionary<string, object> m, string request, Action<string, object> emit)
    {
        foreach (var f in List(m, "files").Where(f => Text(f, "pic") != null).Take(3))
        {
            var sb = new StringBuilder();
            var ask = new Dictionary<string, object> { { "role", "user" }, { "content", "Describe this picture in 3 to 6 sentences, with every name, word and number that can be read in it. It belongs to this request: " + Short(request, 300) }, { "files", new object[] { f } } };
            Look(new List<Dictionary<string, object>> { ask }, request, (type, value) => { if (type == "text") sb.Append(value); else if (type != "done") emit(type, value); });
            f["text"] = "What the picture shows: " + sb;
        }
    }

    static void MakePicture(List<Dictionary<string, object>> raw, string request, string how, Action<string, object> emit)
    {
        var last = raw[raw.Count - 1]; string from = null, before = null;
        foreach (var m in Enumerable.Reverse(raw)) { if (before == null) before = Text(m, "prompt"); if (from == null) from = PicsOf(m).LastOrDefault(); }
        var kind = Regex.Match(request, @"\b(jpe?g|png|webp|gif|bmp|tiff?)\b", RegexOptions.IgnoreCase); string format = kind.Success ? kind.Value.ToLowerInvariant().Replace("jpeg", "jpg").Replace("tiff", "tif") : "jpg";
        string name = Regex.Replace(Regex.Replace(request, @"[^\p{L}\p{N} -]+", " "), @"\s+", " ").Trim(); name = Regex.Replace(name, @"^((please|can you|could you|bitte|kannst du|me|mir|create|make|draw|generate|paint|design|erstell\w*|mach\w*|zeichne\w*|male?|generier\w*|gestalte\w*|entwirf|give|gib|show|zeig\w*|an?|the|it|this|that|das|dies\w*|es|in|als|as|verwandle|turn|change|into|eine?[nrms]?|das|image|picture|photo|illustration|jpe?g|png|bild|foto|of|from|von|with|mit)\s+)+", "", RegexOptions.IgnoreCase);
        if (name.Length > 45) name = Regex.Replace(name.Substring(0, 45), @"\s+\S*$", ""); if (name != "") name = char.ToUpper(name[0]) + name.Substring(1); if (name == "") name = "Picture";
        if (how == "convert" && from != null)
        {
            string type; using (var b = new MemoryStream(Pictures.Export(from, "png", out type))) using (var i = Image.FromStream(b)) emit("picture", new { pic = from, w = i.Width, h = i.Height, name = raw.SelectMany(m => List(m, "files").Concat(List(m, "pics"))).Where(f => Text(f, "pic") == from).Select(f => Text(f, "name")).FirstOrDefault() ?? "Picture", format = format });
            emit("done", "stop"); return;
        }
        if (how != "edit") from = null;
        if (request.Length > 3000) throw new UserError("This description is too long for a picture. Please keep it under 3,000 characters.");

        emit("status", "Reading your request");
        EnsureOllama();
        string rules = from != null
            ? "You write instructions for an image editing program. Turn the user's request into one or two short English sentences that say what to change in the picture. Say only what the user asked for, then add: Keep everything else unchanged."
            : "You write descriptions for an image generator. Turn the user's request into an English description of one to three sentences: first the main subject, then setting, style and light. Keep every wish of the user, with exact numbers and colours, and add only fitting details.";
        rules += " Words that should be readable in the picture stay in double quotes, in their original language and spelling. If no such words are wished for, do not mention any. Leave out file formats, pixel sizes and politeness. Output only the " + (from != null ? "instruction." : "description.");
        var text = new StringBuilder();
        Generate(TagBegin + rules + TagUser + (before != null ? "The last picture in this chat showed: " + Short(Clean(before), 600) + "\n\n" : "") + "Request: " + Clean(request) + TagAssistant + "<think>\n\n</think>\n\n", 350, 0.3, t => { text.Append(t); emit("wait", null); }, null);
        string prompt = Regex.Replace(text.ToString().Replace("**", ""), @"\s+", " ").Trim(); prompt = Regex.Replace(prompt, @"^(description|instruction|image description)\s*:\s*", "", RegexOptions.IgnoreCase);
        if (prompt.Length < 4) prompt = request;

        emit("status", "Getting the picture model ready");
        Use(null);
        Interlocked.Increment(ref Load.Active);
        try
        {
            var k = Pictures.Make(prompt, request, from, emit);
            emit("picture", new { pic = k.pic, w = k.w, h = k.h, name = name, format = format });
            emit("prompt", prompt);
            emit("done", "stop");
        }
        finally { Interlocked.Decrement(ref Load.Active); }
    }
}
