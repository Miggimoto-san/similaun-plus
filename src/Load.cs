// Measures the computer every two seconds and remembers the last 60 minutes.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

static class Load
{
    const int StepMs = 2000, SaveEvery = 30, Columns = 7;
    const long KeepMs = 3600000;

    // { ms since 1970 (UTC), CPU %, GPU %, RAM %, VRAM %, (unused), GPU degrees C }; -1 means no reading.
    static readonly List<long[]> samples = new List<long[]>();

    // ---------- keeping the model below 80 % ----------
    // With 34 of the model's 37 layers on the graphics card it runs at about 70 %; the rest runs on 8 processor threads.
    // These are the values for 8 GB; Performance.cs replaces them with the ones the user chose.
    public static int Limit = 80, FullLayers = 34, Threads = 8;
    public static int Active; // answers being written right now
    // Pictures: the model that looks at them, and the average load at which making one is paused and goes on.
    public static int EyeLayers = 28, EyeLayersLong = 22;
    public const int PaintPause = 58, PaintGoOn = 44;
    static Gpu second; public static long GpuNow() { if (second == null) second = new Gpu(); return second.Load(); }
    public static int Painting;
    static int layers = FullLayers;
    static double idleGpu;
    static readonly Queue<long> busy = new Queue<long>();

    // Called before each answer. Other programs on the graphics card mean more work for the processor.
    public static int Layers()
    {
        lock (busy)
        {
            if (idleGpu >= 40) layers = Math.Min(layers, 24);
            else if (idleGpu < 20) layers = FullLayers;
            return Math.Min(layers, FullLayers);
        }
    }

    // After a change in the settings: start again from the chosen number of layers.
    public static void Reset() { lock (busy) { layers = FullLayers; busy.Clear(); } }
    public static string GpuName() { if (second == null) second = new Gpu(); return second.Name(); }
    public static long VramMb() { if (second == null) second = new Gpu(); return second.TotalMb(); }
    public static int RamGb()
    {
        var m = new MemoryStatus { Length = (uint)Marshal.SizeOf(typeof(MemoryStatus)) };
        return GlobalMemoryStatusEx(ref m) ? (int)Math.Round(m.Total / 1073741824.0) : 0;
    }

    static void Watch(long gpu)
    {
        if (gpu < 0 || Thread.VolatileRead(ref Painting) == 1) return;
        lock (busy)
        {
            if (Thread.VolatileRead(ref Active) == 0) { idleGpu = idleGpu * 0.8 + gpu * 0.2; busy.Clear(); return; }
            busy.Enqueue(gpu);
            if (busy.Count > 5) busy.Dequeue();
            if (busy.Count == 5 && busy.Average() > Limit) { layers = Math.Max(Math.Min(18, FullLayers), layers - 4); busy.Clear(); }
        }
    }

    // ---------- measuring ----------

    public static void Start(string file)
    {
        try
        {
            long now = Now();
            foreach (var line in File.ReadAllLines(file))
            {
                var p = line.Split(' ').Select(x => long.Parse(x, CultureInfo.InvariantCulture)).ToList();
                while (p.Count < Columns) p.Add(-1);
                if (p[0] > now - KeepMs && p[0] <= now) samples.Add(p.Take(Columns).ToArray());
            }
        }
        catch { } // no history yet
        new Thread(() => Run(file)) { IsBackground = true }.Start();
    }

    public static List<long[]> Since(long t) { lock (samples) return samples.Where(s => s[0] > t).ToList(); }

    public static object Disks()
    {
        return DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed && d.IsReady)
            .Select(d => new { name = d.Name.TrimEnd('\\'), total = d.TotalSize, free = d.TotalFreeSpace }).ToArray();
    }

    static long Now() { return (DateTime.UtcNow.Ticks - new DateTime(1970, 1, 1).Ticks) / 10000; }

    static void Run(string file)
    {
        var cpu = new Cpu(); var gpu = new Gpu();
        for (int n = 1; ; n++)
        {
            Thread.Sleep(StepMs);
            long now = Now(), load = gpu.Load();
            Watch(load);
            var s = new long[] { now, cpu.Read(), load, Ram(), gpu.Memory(), -1, gpu.Temperature() };
            string[] lines = null;
            lock (samples)
            {
                samples.Add(s);
                samples.RemoveAll(x => x[0] <= now - KeepMs || x[0] > now);
                if (n % SaveEvery == 0) lines = samples.Select(x => string.Join(" ", x)).ToArray();
            }
            if (lines != null) try { File.WriteAllLines(file, lines); } catch { }
        }
    }

    static long Percent(double v) { return (long)Math.Round(Math.Max(0, Math.Min(100, v))); }

    [StructLayout(LayoutKind.Sequential)]
    struct MemoryStatus { public uint Length, Load; public ulong Total, Free, a, b, c, d, e; }
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MemoryStatus m);
    static long Ram()
    {
        var m = new MemoryStatus { Length = (uint)Marshal.SizeOf(typeof(MemoryStatus)) };
        return GlobalMemoryStatusEx(ref m) ? (long)m.Load : -1;
    }

    // The counter behind Task Manager's CPU figure.
    class Cpu
    {
        [StructLayout(LayoutKind.Explicit, Size = 16)]
        struct Value { [FieldOffset(0)] public uint Status; [FieldOffset(8)] public double Number; }
        [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern uint PdhOpenQueryW(string source, IntPtr user, out IntPtr query);
        [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern uint PdhAddEnglishCounterW(IntPtr query, string path, IntPtr user, out IntPtr counter);
        [DllImport("pdh.dll")] static extern uint PdhCollectQueryData(IntPtr query);
        [DllImport("pdh.dll")] static extern uint PdhGetFormattedCounterValue(IntPtr counter, uint format, IntPtr type, out Value value);

        readonly IntPtr query, counter;
        readonly bool ok;

        public Cpu()
        {
            ok = PdhOpenQueryW(null, IntPtr.Zero, out query) == 0
                && PdhAddEnglishCounterW(query, @"\Processor Information(_Total)\% Processor Utility", IntPtr.Zero, out counter) == 0
                && PdhCollectQueryData(query) == 0;
        }

        public long Read()
        {
            Value v;
            if (!ok || PdhCollectQueryData(query) != 0 || PdhGetFormattedCounterValue(counter, 0x200, IntPtr.Zero, out v) != 0 || v.Status > 1) return -1;
            return Percent(v.Number);
        }
    }

    // NVIDIA's management library, installed with the graphics driver.
    class Gpu
    {
        struct Rates { public uint Gpu, Memory; }
        struct MemoryInfo { public ulong Total, Free, Used; }
        const CallingConvention C = CallingConvention.Cdecl;
        [DllImport("nvml.dll", CallingConvention = C)] static extern int nvmlInit_v2();
        [DllImport("nvml.dll", CallingConvention = C)] static extern int nvmlDeviceGetHandleByIndex_v2(uint index, out IntPtr device);
        [DllImport("nvml.dll", CallingConvention = C)] static extern int nvmlDeviceGetUtilizationRates(IntPtr device, out Rates rates);
        [DllImport("nvml.dll", CallingConvention = C)] static extern int nvmlDeviceGetMemoryInfo(IntPtr device, out MemoryInfo info);
        [DllImport("nvml.dll", CallingConvention = C)] static extern int nvmlDeviceGetTemperature(IntPtr device, int sensor, out uint degrees);

        readonly IntPtr device;
        readonly bool ok;

        public Gpu() { try { ok = nvmlInit_v2() == 0 && nvmlDeviceGetHandleByIndex_v2(0, out device) == 0; } catch { } }

        public long Load() { Rates r; return ok && nvmlDeviceGetUtilizationRates(device, out r) == 0 ? Percent(r.Gpu) : -1; }
        public long Memory() { MemoryInfo m; return ok && nvmlDeviceGetMemoryInfo(device, out m) == 0 && m.Total > 0 ? Percent(100.0 * m.Used / m.Total) : -1; }
        public long Temperature() { uint t; return ok && nvmlDeviceGetTemperature(device, 0, out t) == 0 ? (long)t : -1; }
        [DllImport("nvml.dll", CallingConvention = C, CharSet = CharSet.Ansi)] static extern int nvmlDeviceGetName(IntPtr device, System.Text.StringBuilder name, uint length);
        public string Name() { var b = new System.Text.StringBuilder(96); try { return ok && nvmlDeviceGetName(device, b, 96) == 0 ? b.ToString() : ""; } catch { return ""; } }
        public long TotalMb() { MemoryInfo m; return ok && nvmlDeviceGetMemoryInfo(device, out m) == 0 ? (long)(m.Total / 1048576) : 0; }
    }
}

// A Windows job that keeps everything Similaun+ starts (Ollama and the model) at or below 80 % of the processor.
static class CpuCap
{
    [StructLayout(LayoutKind.Sequential)] struct Rate { public uint Flags, Value; }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateJobObjectW(IntPtr security, string name);
    [DllImport("kernel32.dll")] static extern bool SetInformationJobObject(IntPtr job, int kind, ref Rate info, int length);
    [DllImport("kernel32.dll")] static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);

    [StructLayout(LayoutKind.Sequential)]
    struct Limits { public long a, b; public uint Flags; public UIntPtr c, d; public uint e; public UIntPtr f; public uint g, h; public ulong i, j, k, l, m, n; public UIntPtr o, q, r, s; }
    [DllImport("kernel32.dll")] static extern bool SetInformationJobObject(IntPtr job, int kind, ref Limits info, int length);

    public static bool Apply(Process p, bool endWithApp = false)
    {
        IntPtr job = CreateJobObjectW(IntPtr.Zero, null);
        if (endWithApp) { var k = new Limits { Flags = 0x2000 }; SetInformationJobObject(job, 9, ref k, Marshal.SizeOf(typeof(Limits))); }
        var r = new Rate { Flags = 1 | 4, Value = (uint)(Load.Limit * 100) }; // enabled, hard cap
        return job != IntPtr.Zero && SetInformationJobObject(job, 15, ref r, Marshal.SizeOf(typeof(Rate))) && AssignProcessToJobObject(job, p.Handle);
    }
}
