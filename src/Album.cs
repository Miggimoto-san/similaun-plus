// Photos the user picked in Google Photos. Copies stay in Similaun+'s own folder on this computer,
// because Google does not let apps look through the photo library itself.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

static class Album
{
    public class Photo { public string id { get; set; } public string name { get; set; } public string created { get; set; } }

    static string dir; static readonly object gate = new object(); static List<Photo> photos = new List<Photo>();

    public static void Start(string folder)
    {
        dir = folder;
        try { photos = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Deserialize<List<Photo>>(File.ReadAllText(Path.Combine(dir, "photos.json"))) ?? photos; } catch { }
        photos.RemoveAll(p => p.id == null || !Regex.IsMatch(p.id, "^[0-9a-f]{24}$") || !File.Exists(Full(p.id)));
    }

    static string Full(string id) { return Path.Combine(dir, id + ".img"); }
    static string Small(string id) { return Path.Combine(dir, id + ".small.jpg"); }
    static void Save() { File.WriteAllText(Path.Combine(dir, "photos.json"), new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Serialize(photos)); }

    public static Photo[] List() { lock (gate) return photos.OrderByDescending(p => p.created, StringComparer.Ordinal).ToArray(); }
    public static string Id(string googleId) { using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(googleId)), 0, 12).Replace("-", "").ToLowerInvariant(); }
    public static bool Has(string id) { lock (gate) return photos.Any(p => p.id == id); }

    public static void Add(string id, string name, string created, byte[] data)
    {
        lock (gate)
        {
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Full(id), data);
            try
            {
                using (var m = new MemoryStream(data)) using (var big = Image.FromStream(m))
                {
                    double f = Math.Min(1, 480.0 / Math.Min(big.Width, big.Height));
                    using (var b = new Bitmap(Math.Max(1, (int)(big.Width * f)), Math.Max(1, (int)(big.Height * f))))
                    {
                        using (var g = Graphics.FromImage(b)) { g.Clear(Color.White); g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(big, 0, 0, b.Width, b.Height); }
                        b.Save(Small(id), ImageFormat.Jpeg);
                    }
                }
            }
            catch { } // without a small copy the full picture is shown
            photos.RemoveAll(p => p.id == id);
            photos.Add(new Photo { id = id, name = name, created = created ?? "" });
            Save();
        }
    }

    static Photo Find(string id) { lock (gate) { var p = photos.FirstOrDefault(x => x.id == id); if (p == null) throw new UserError("This photo is no longer in Similaun+."); return p; } }

    public static byte[] Data(string id, bool small) { Find(id); return File.ReadAllBytes(small && File.Exists(Small(id)) ? Small(id) : Full(id)); }

    public static string Type(byte[] b)
    {
        return b.Length > 3 && b[0] == 0x89 && b[1] == 0x50 ? "image/png" : b.Length > 3 && b[0] == 0x47 && b[1] == 0x49 ? "image/gif" : b.Length > 12 && b[0] == 0x52 && b[8] == 0x57 ? "image/webp" : "image/jpeg";
    }

    public static object Read(string id)
    {
        var p = Find(id); return Pictures.Attach(p.name, Data(id, false));
    }

    public static void Remove(string id)
    {
        Find(id);
        lock (gate) { photos.RemoveAll(p => p.id == id); Save(); File.Delete(Full(id)); File.Delete(Small(id)); }
    }
}
