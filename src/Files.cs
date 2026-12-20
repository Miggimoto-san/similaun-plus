// Reads local files and writes Word and PDF documents. Everything here works offline.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Windows.Data.Pdf;
using Windows.Foundation;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;

static partial class Files
{
    public const string Supported = "Word (.docx), Excel (.xlsx), PowerPoint (.pptx), PDF, text (.txt, .md, .csv, .rtf, .odt, .html) and pictures (.jpg, .png, .webp, .gif, .heic, .bmp, .tif)";
    const int MaxOcrPages = 60;

    // ---------- reading ----------

    public static string Read(string name, byte[] data, out string note)
    {
        note = "";
        string ext = Path.GetExtension(name ?? "").ToLowerInvariant(), text;
        try
        {
            switch (ext)
            {
                case ".docx": text = Zipped(data, "word/document.xml", "w:p", "w:tab", "w:br"); break;
                case ".pptx": case ".pptm": text = Presentation(data); break;
                case ".xlsx": case ".xlsm": text = Workbook(data); break;
                case ".odt": text = Zipped(data, "content.xml", "text:(?:p|h)", "text:tab", "text:line-break"); break;
                case ".pdf": text = Pdf(data, out note); break;
                case ".rtf": using (var box = new System.Windows.Forms.RichTextBox()) { box.Rtf = Encoding.Default.GetString(data); text = box.Text; } break;
                case ".html": case ".htm": text = Program.HtmlText(Plain(data)); break;
                case ".txt": case ".md": case ".csv": case ".tsv": case ".json": case ".xml": case ".srt": case ".log": text = Plain(data); break;
                case ".png": case ".jpg": case ".jpeg": case ".bmp": case ".tif": case ".tiff": case ".gif":
                    text = Picture(data); note = "Text read from the picture"; break;
                default: throw new UserError("Similaun+ cannot read " + (ext == "" ? "this kind of file" : ext + " files") + ". It can read " + Supported + ".");
            }
        }
        catch (UserError) { throw; }
        catch (Exception ex) { throw new UserError("\"" + name + "\" could not be read. It may be damaged or protected. (" + ex.Message + ")"); }
        text = Regex.Replace(Regex.Replace((text ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Replace("\0", ""), @"[ \t]+\n", "\n"), @"\n{3,}", "\n\n").Trim();
        if (text.Length == 0) throw new UserError("No text was found in \"" + name + "\".");
        return text;
    }

    static string Plain(byte[] b)
    {
        if (b.Length > 2 && b[0] == 0xFF && b[1] == 0xFE) return Encoding.Unicode.GetString(b, 2, b.Length - 2);
        if (b.Length > 2 && b[0] == 0xFE && b[1] == 0xFF) return Encoding.BigEndianUnicode.GetString(b, 2, b.Length - 2);
        try { return new UTF8Encoding(false, true).GetString(b).TrimStart('\uFEFF'); }
        catch (DecoderFallbackException) { return Encoding.GetEncoding(1252).GetString(b); }
    }

    static string Zipped(byte[] data, string entry, string paragraph, string tab, string br)
    {
        using (var zip = new ZipArchive(new MemoryStream(data)))
        {
            var e = zip.GetEntry(entry);
            if (e == null) throw new Exception("no document inside");
            if (e.Length > 100000000) throw new Exception("too large");
            string xml;
            using (var r = new StreamReader(e.Open(), Encoding.UTF8)) xml = r.ReadToEnd();
            xml = Regex.Replace(xml, @"<w:(instrText|delText)\b[^>]*>.*?</w:\1>", "", RegexOptions.Singleline);
            xml = Regex.Replace(xml, @">\s*\n\s*<", "><");
            xml = Regex.Replace(xml, "<" + tab + @"\b[^>]*/>", "\t");
            xml = Regex.Replace(xml, "<" + br + @"\b[^>]*/>", "\n");
            xml = Regex.Replace(xml, "</" + paragraph + ">", "\n");
            return WebUtility.HtmlDecode(Regex.Replace(xml, "<[^>]+>", ""));
        }
    }

    static InMemoryRandomAccessStream Memory(byte[] data)
    {
        var s = new InMemoryRandomAccessStream();
        using (var w = new DataWriter(s.GetOutputStreamAt(0))) { w.WriteBytes(data); Wait(w.StoreAsync()); w.DetachStream(); }
        s.Seek(0);
        return s;
    }

    static T Wait<T>(IAsyncOperation<T> op) { while (op.Status == AsyncStatus.Started) System.Threading.Thread.Sleep(5); return op.GetResults(); }

    static string Picture(byte[] data) { using (var s = Memory(data)) return Ocr(s); }

    // Text recognition that is built into Windows.
    static string Ocr(IRandomAccessStream s)
    {
        var engine = OcrEngine.TryCreateFromUserProfileLanguages();
        if (engine == null) throw new UserError("Windows text recognition is not available for your language.");
        var decoder = Wait(BitmapDecoder.CreateAsync(s));
        double scale = Math.Min(1, (double)OcrEngine.MaxImageDimension / Math.Max(decoder.PixelWidth, decoder.PixelHeight));
        var t = new BitmapTransform { ScaledWidth = (uint)(decoder.PixelWidth * scale), ScaledHeight = (uint)(decoder.PixelHeight * scale) };
        using (var bmp = Wait(decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied, t, ExifOrientationMode.RespectExifOrientation, ColorManagementMode.DoNotColorManage)))
            return Reflow(string.Join("\n", Wait(engine.RecognizeAsync(bmp)).Lines.Select(l => l.Text)));
    }

    static string OcrPage(PdfDocument doc, uint i)
    {
        using (var page = doc.GetPage(i))
        using (var s = new InMemoryRandomAccessStream())
        {
            var op = page.RenderToStreamAsync(s, new PdfPageRenderOptions { DestinationWidth = (uint)Math.Min(4000, page.Size.Width * 2.8) });
            while (op.Status == AsyncStatus.Started) System.Threading.Thread.Sleep(5);
            op.GetResults();
            s.Seek(0);
            return Ocr(s);
        }
    }

    static string Pdf(byte[] data, out string note)
    {
        List<string> pages = null;
        try { pages = new PdfText(data).Pages(); } catch { }
        using (var s = Memory(data))
        {
            var doc = Wait(PdfDocument.LoadFromStreamAsync(s));
            // Take the embedded text only if it agrees with what is visible on the page.
            if (pages != null && pages.Count == doc.PageCount)
            {
                int i = pages.FindIndex(p => Words(p).Count >= 5);
                if (i >= 0)
                {
                    var seen = new HashSet<string>(Words(OcrPage(doc, (uint)i)));
                    var own = Words(pages[i]);
                    if (own.Count(seen.Contains) >= own.Count * 0.6 && pages.Count(p => Words(p).Count < 3) <= pages.Count / 3)
                    { note = pages.Count + (pages.Count == 1 ? " page" : " pages"); return string.Join("\n\n", pages.Select(Reflow)); }
                }
            }
            uint n = Math.Min(doc.PageCount, MaxOcrPages);
            note = "Read as a picture, please check numbers" + (n < doc.PageCount ? ". Only the first " + n + " of " + doc.PageCount + " pages" : "");
            return string.Join("\n\n", Enumerable.Range(0, (int)n).Select(i => OcrPage(doc, (uint)i)));
        }
    }

    static List<string> Words(string t) { return Regex.Matches(t.ToLowerInvariant(), @"\p{L}{4,}").Cast<Match>().Select(m => m.Value).ToList(); }

    // Joins lines that were only broken because the page ended there.
    static string Reflow(string t)
    {
        t = Regex.Replace(t, @"(\p{Ll})-\n(\p{Ll})", "$1$2");
        return Regex.Replace(t, @"([^\n.:;!?]{25,})\n(?=[\p{Ll}(])", "$1 ");
    }

    // ---------- writing ----------

    class Block { public string Kind, Text; }
    class Run { public string Text; public bool Bold, Italic, Code; }

    static List<Block> Blocks(string md)
    {
        var list = new List<Block>(); bool code = false, join = false;
        foreach (string raw in md.Replace("\r\n", "\n").Trim().Split('\n'))
        {
            if (Regex.IsMatch(raw, @"^\s*```")) { code = !code; join = false; continue; }
            if (code) { list.Add(new Block { Kind = "code", Text = raw }); continue; }
            if (raw.Trim().Length == 0) { join = false; continue; }
            if (Regex.IsMatch(raw, @"^\s*(-{3,}|\*{3,})\s*$")) { join = false; continue; }
            Match m;
            if ((m = Regex.Match(raw, @"^(#{1,6})\s+(.*)")).Success) { list.Add(new Block { Kind = "h" + Math.Min(3, m.Groups[1].Length), Text = m.Groups[2].Value }); join = false; }
            else if ((m = Regex.Match(raw, @"^\s*[-*\u2022]\s+(.*)")).Success) { list.Add(new Block { Kind = "li", Text = "\u2022\t" + m.Groups[1].Value }); join = false; }
            else if ((m = Regex.Match(raw, @"^\s*(\d+[.)])\s+(.*)")).Success) { list.Add(new Block { Kind = "li", Text = m.Groups[1].Value + "\t" + m.Groups[2].Value }); join = false; }
            else if (join) list[list.Count - 1].Text += "\n" + raw.Trim();
            else { list.Add(new Block { Kind = "p", Text = raw.Trim() }); join = true; }
        }
        return list;
    }

    static List<Run> Runs(string text)
    {
        text = Regex.Replace(text, @"\[([^\]]+)\]\((https?://[^\s)]+)\)", "$1 ($2)");
        var list = new List<Run>(); int at = 0;
        foreach (Match m in Regex.Matches(text, @"\*\*(.+?)\*\*|`([^`]+)`|(?<![\w*])\*([^*\s][^*]*)\*(?!\w)"))
        {
            if (m.Index > at) list.Add(new Run { Text = text.Substring(at, m.Index - at) });
            list.Add(m.Groups[1].Success ? new Run { Text = m.Groups[1].Value, Bold = true } : m.Groups[2].Success ? new Run { Text = m.Groups[2].Value, Code = true } : new Run { Text = m.Groups[3].Value, Italic = true });
            at = m.Index + m.Length;
        }
        if (at < text.Length) list.Add(new Run { Text = text.Substring(at) });
        return list;
    }

    static string X(string s) { return System.Security.SecurityElement.Escape(Regex.Replace(s, @"[\x00-\x08\x0B\x0C\x0E-\x1F\uFFFE\uFFFF]", "")); }

    public static byte[] Docx(string md)
    {
        const string ns = "xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"", head = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>";
        var b = new StringBuilder(head + "<w:document " + ns + "><w:body>");
        foreach (var block in Blocks(md))
        {
            string style = block.Kind[0] == 'h' ? "Heading" + block.Kind[1] : block.Kind == "li" ? "ListParagraph" : block.Kind == "code" ? "Code" : "Normal";
            b.Append("<w:p><w:pPr><w:pStyle w:val=\"" + style + "\"/></w:pPr>");
            foreach (var r in block.Kind == "code" ? new List<Run> { new Run { Text = block.Text } } : Runs(block.Text))
            {
                b.Append("<w:r><w:rPr>" + (r.Code ? "<w:rFonts w:ascii=\"Consolas\" w:hAnsi=\"Consolas\"/>" : "") + (r.Bold ? "<w:b/>" : "") + (r.Italic ? "<w:i/>" : "") + "</w:rPr>");
                foreach (string part in Regex.Split(r.Text, @"(\n|\t)"))
                    b.Append(part == "\n" ? "<w:br/>" : part == "\t" ? "<w:tab/>" : part == "" ? "" : "<w:t xml:space=\"preserve\">" + X(part) + "</w:t>");
                b.Append("</w:r>");
            }
            b.Append("</w:p>");
        }
        b.Append("<w:sectPr><w:pgSz w:w=\"11906\" w:h=\"16838\"/><w:pgMar w:top=\"1417\" w:right=\"1417\" w:bottom=\"1134\" w:left=\"1417\" w:header=\"708\" w:footer=\"708\" w:gutter=\"0\"/></w:sectPr></w:body></w:document>");

        Func<string, string, int, string> heading = (n, size, before) => "<w:style w:type=\"paragraph\" w:styleId=\"Heading" + n + "\"><w:name w:val=\"heading " + n + "\"/><w:basedOn w:val=\"Normal\"/><w:next w:val=\"Normal\"/><w:qFormat/><w:pPr><w:keepNext/><w:spacing w:before=\"" + before + "\" w:after=\"80\"/><w:outlineLvl w:val=\"" + (int.Parse(n) - 1) + "\"/></w:pPr><w:rPr><w:b/><w:sz w:val=\"" + size + "\"/></w:rPr></w:style>";
        string styles = head + "<w:styles " + ns + "><w:docDefaults><w:rPrDefault><w:rPr><w:rFonts w:ascii=\"Calibri\" w:hAnsi=\"Calibri\" w:cs=\"Calibri\"/><w:sz w:val=\"22\"/></w:rPr></w:rPrDefault><w:pPrDefault><w:pPr><w:spacing w:after=\"140\" w:line=\"276\" w:lineRule=\"auto\"/></w:pPr></w:pPrDefault></w:docDefaults>"
            + "<w:style w:type=\"paragraph\" w:default=\"1\" w:styleId=\"Normal\"><w:name w:val=\"Normal\"/><w:qFormat/></w:style>" + heading("1", "34", 280) + heading("2", "28", 240) + heading("3", "24", 200)
            + "<w:style w:type=\"paragraph\" w:styleId=\"ListParagraph\"><w:name w:val=\"List Paragraph\"/><w:basedOn w:val=\"Normal\"/><w:pPr><w:tabs><w:tab w:val=\"left\" w:pos=\"567\"/></w:tabs><w:spacing w:after=\"60\"/><w:ind w:left=\"567\" w:hanging=\"340\"/></w:pPr></w:style>"
            + "<w:style w:type=\"paragraph\" w:styleId=\"Code\"><w:name w:val=\"Code\"/><w:basedOn w:val=\"Normal\"/><w:pPr><w:spacing w:after=\"0\"/></w:pPr><w:rPr><w:rFonts w:ascii=\"Consolas\" w:hAnsi=\"Consolas\"/><w:sz w:val=\"19\"/></w:rPr></w:style></w:styles>";
        const string rel = "http://schemas.openxmlformats.org/package/2006/relationships", office = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        var files = new Dictionary<string, string> {
            { "[Content_Types].xml", head + "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/><Override PartName=\"/word/document.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml\"/><Override PartName=\"/word/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml\"/></Types>" },
            { "_rels/.rels", head + "<Relationships xmlns=\"" + rel + "\"><Relationship Id=\"rId1\" Type=\"" + office + "/officeDocument\" Target=\"word/document.xml\"/></Relationships>" },
            { "word/_rels/document.xml.rels", head + "<Relationships xmlns=\"" + rel + "\"><Relationship Id=\"rId1\" Type=\"" + office + "/styles\" Target=\"styles.xml\"/></Relationships>" },
            { "word/styles.xml", styles }, { "word/document.xml", b.ToString() } };
        using (var m = new MemoryStream())
        {
            using (var zip = new ZipArchive(m, ZipArchiveMode.Create, true))
                foreach (var f in files) using (var w = new StreamWriter(zip.CreateEntry(f.Key).Open(), new UTF8Encoding(false))) w.Write(f.Value);
            return m.ToArray();
        }
    }

    // One self-contained page: no scripts and nothing loaded from the internet.
    public static byte[] HtmlFile(string title, string md)
    {
        var b = new StringBuilder("<!DOCTYPE html>\n<html>\n<head>\n<meta charset=\"utf-8\">\n<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">\n<title>" + X(title) + "</title>\n<style>\nbody{font:17px/1.6 Calibri,'Segoe UI',system-ui,sans-serif;max-width:44em;margin:0 auto;padding:2.5em 1.25em;color:#1a1a1a;background:#fff;overflow-wrap:break-word}\nh1{font-size:1.7em}h2{font-size:1.35em}h3{font-size:1.12em}\nh1,h2,h3{line-height:1.25;margin:1.4em 0 .4em}\nbody>:first-child{margin-top:0}\np,ul,ol,pre{margin:0 0 1em}\nli{margin:.25em 0}\na{color:#0b6b68}\ncode,pre{font-family:Consolas,monospace;font-size:.92em}\npre{background:#f3f5f5;padding:.9em 1em;white-space:pre-wrap}\n@media print{body{padding:0;max-width:none;font-size:11pt}}\n</style>\n</head>\n<body>\n");
        string open = "";
        foreach (var block in Blocks(md))
        {
            string text = block.Text, number = "", group = block.Kind == "code" ? "pre" : "";
            if (block.Kind == "li")
            {
                int tab = text.IndexOf('\t'); number = Regex.Match(text.Substring(0, tab), @"\d+").Value; text = text.Substring(tab + 1);
                group = number == "" ? "ul" : "ol";
            }
            if (group != open) { if (open != "") b.Append("</" + open + ">\n"); if (group != "") b.Append("<" + group + ">" + (group == "pre" ? "" : "\n")); open = group; }
            if (group == "pre") { b.Append(X(text) + "\n"); continue; }
            string tag = block.Kind;
            b.Append("<" + tag + (number == "" ? ">" : " value=\"" + number + "\">"));
            foreach (var r in Runs(text))
            {
                string t = X(r.Text).Replace("\n", "<br>\n");
                if (!r.Code) t = Regex.Replace(t, @"https?://(?:(?!&(?:quot|lt|gt|apos);)[^\s<>()])+(?<![.,;:!?])", m => "<a href=\"" + m.Value + "\">" + m.Value + "</a>");
                b.Append(r.Bold ? "<strong>" + t + "</strong>" : r.Italic ? "<em>" + t + "</em>" : r.Code ? "<code>" + t + "</code>" : t);
            }
            b.Append("</" + tag + ">\n");
        }
        if (open != "") b.Append("</" + open + ">\n");
        return new UTF8Encoding(false).GetBytes(b.Append("</body>\n</html>\n").ToString());
    }

    // Chrome prints the page in the background, cut off from the internet.
    public static byte[] PdfFile(string title, string md)
    {
        var b = new StringBuilder("<!DOCTYPE html><meta charset=utf-8><title>" + X(title) + "</title><style>@page{size:A4;margin:25mm 22mm}body{font:11pt/1.5 Calibri,'Segoe UI',sans-serif;margin:0;color:#000}h1{font-size:17pt}h2{font-size:14pt}h3{font-size:12pt}h1,h2,h3{line-height:1.25;margin:1.1em 0 .35em;break-after:avoid}p{margin:0 0 .75em;orphans:3;widows:3}.li{margin:0 0 .3em 7mm;text-indent:-5mm}.li i.t{display:inline-block;width:5mm}pre{font:9.5pt/1.4 Consolas,monospace;margin:0;white-space:pre-wrap}code{font-family:Consolas,monospace}</style>");
        foreach (var block in Blocks(md))
        {
            if (block.Kind == "code") { b.Append("<pre>" + X(block.Text) + "\n</pre>"); continue; }
            string tag = block.Kind[0] == 'h' ? block.Kind : "p";
            b.Append("<" + tag + (block.Kind == "li" ? " class=li>" : ">"));
            foreach (var r in Runs(block.Text))
            {
                string t = X(r.Text).Replace("\n", "<br>").Replace("\t", "<i class=t></i>");
                b.Append(r.Bold ? "<b>" + t + "</b>" : r.Italic ? "<em>" + t + "</em>" : r.Code ? "<code>" + t + "</code>" : t);
            }
            b.Append("</" + tag + ">");
        }
        string dir = Path.Combine(Path.GetTempPath(), "Similaun-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            string html = Path.Combine(dir, "page.html"), pdf = Path.Combine(dir, "page.pdf");
            File.WriteAllText(html, b.ToString(), Encoding.UTF8);
            using (var p = Process.Start(new ProcessStartInfo(Program.Browser(), "--headless --disable-gpu --no-first-run " + Program.Offline + " --no-pdf-header-footer --user-data-dir=\"" + Path.Combine(dir, "profile") + "\" --print-to-pdf=\"" + pdf + "\" \"" + new Uri(html).AbsoluteUri + "\"") { UseShellExecute = false, CreateNoWindow = true }))
                if (!p.WaitForExit(40000)) { try { p.Kill(); } catch { } }
            for (int i = 0; i < 20 && !File.Exists(pdf); i++) System.Threading.Thread.Sleep(250);
            if (!File.Exists(pdf)) throw new UserError("The PDF could not be created. Please try Word instead.");
            return File.ReadAllBytes(pdf);
        }
        finally { for (int i = 0; i < 5; i++) try { Directory.Delete(dir, true); break; } catch { System.Threading.Thread.Sleep(300); } }
    }
}

// Gets the embedded text out of a PDF. Covers common files; Files.Pdf checks the result against the visible page.
class PdfText
{
    class Obj { public string Dict; public int Start = -1, Length; public byte[] Data; }
    class Font { public bool Wide; public Dictionary<int, string> Map; }

    readonly byte[] bytes; readonly string raw;
    readonly Dictionary<int, Obj> objs = new Dictionary<int, Obj>();
    static readonly Encoding Latin = Encoding.GetEncoding(28591), Win = Encoding.GetEncoding(1252);

    public PdfText(byte[] data)
    {
        bytes = data; raw = Latin.GetString(data);
        if (raw.Contains("/Encrypt")) throw new Exception("protected");
        int at = 0; var rx = new Regex(@"(?<!\d)(\d+)\s+\d+\s+obj\b");
        for (Match m; (m = rx.Match(raw, at)).Success; )
        {
            int start = m.Index + m.Length, end = raw.IndexOf("endobj", start, StringComparison.Ordinal);
            if (end < 0) end = raw.Length;
            var o = new Obj(); int st = raw.IndexOf("stream", start, end - start, StringComparison.Ordinal);
            if (st > 0)
            {
                o.Dict = raw.Substring(start, st - start); o.Start = st + 6;
                if (raw[o.Start] == '\r') o.Start++;
                if (raw[o.Start] == '\n') o.Start++;
                var len = Regex.Match(o.Dict, @"/Length\s+(\d+)(?!\s+\d+\s+R)");
                int stop = len.Success ? o.Start + int.Parse(len.Groups[1].Value) : -1;
                if (stop < 0 || stop > raw.Length || raw.IndexOf("endstream", stop, Math.Min(20, raw.Length - stop), StringComparison.Ordinal) < 0)
                    stop = raw.IndexOf("endstream", o.Start, StringComparison.Ordinal);
                o.Length = stop - o.Start;
                end = raw.IndexOf("endobj", stop, StringComparison.Ordinal); if (end < 0) end = raw.Length;
            }
            else o.Dict = raw.Substring(start, end - start);
            objs[int.Parse(m.Groups[1].Value)] = o;
            at = end;
        }
        foreach (var s in objs.Values.Where(o => o.Start >= 0 && Regex.IsMatch(o.Dict, @"/Type\s*/ObjStm")).ToList())
        {
            string t = Latin.GetString(Data(s));
            int n = int.Parse(Regex.Match(s.Dict, @"/N\s+(\d+)").Groups[1].Value), first = int.Parse(Regex.Match(s.Dict, @"/First\s+(\d+)").Groups[1].Value);
            var h = Regex.Matches(t.Substring(0, first), @"\d+").Cast<Match>().Select(x => int.Parse(x.Value)).ToArray();
            for (int i = 0; i < n; i++)
            {
                int from = first + h[2 * i + 1], to = i + 1 < n ? first + h[2 * i + 3] : t.Length;
                objs[h[2 * i]] = new Obj { Dict = t.Substring(from, to - from) };
            }
        }
    }

    byte[] Data(Obj o)
    {
        if (o.Data != null) return o.Data;
        var part = new byte[o.Length]; System.Buffer.BlockCopy(bytes, o.Start, part, 0, o.Length);
        string f = Value(o.Dict, "Filter") ?? "";
        if (f.Trim('[', ']', ' ', '\r', '\n') == "") return o.Data = part;
        if (f.Trim('[', ']', ' ', '\r', '\n') != "/FlateDecode") throw new Exception("filter");
        using (var z = new DeflateStream(new MemoryStream(part, 2, part.Length - 2), CompressionMode.Decompress))
        using (var m = new MemoryStream()) { z.CopyTo(m); return o.Data = m.ToArray(); }
    }

    // The value of a key, following references.
    string Value(string dict, string key)
    {
        if (dict == null) return null;
        var m = Regex.Match(dict, "/" + key + @"(?![A-Za-z0-9])\s*");
        if (!m.Success) return null;
        int i = m.Index + m.Length;
        var r = Regex.Match(dict.Substring(i, Math.Min(30, dict.Length - i)), @"^(\d+)\s+\d+\s+R");
        if (r.Success) { Obj o; return objs.TryGetValue(int.Parse(r.Groups[1].Value), out o) ? o.Dict.Trim() : null; }
        if (i < dict.Length && (dict[i] == '[' || dict[i] == '<'))
        {
            int depth = 0, j = i;
            for (; j < dict.Length; j++) { if (dict[j] == '[' || dict[j] == '<') depth++; else if ((dict[j] == ']' || dict[j] == '>') && --depth == 0) break; }
            return dict.Substring(i, Math.Min(dict.Length, j + 1) - i);
        }
        return Regex.Match(dict.Substring(i), @"^/?[^\s/<>\[\]()]+").Value;
    }

    static IEnumerable<int> Refs(string s) { return Regex.Matches(s ?? "", @"(\d+)\s+\d+\s+R").Cast<Match>().Select(m => int.Parse(m.Groups[1].Value)); }

    public List<string> Pages()
    {
        var list = new List<string>();
        var root = objs.Values.Last(o => Regex.IsMatch(o.Dict, @"/Type\s*/Catalog"));
        Walk(Value(root.Dict, "Pages"), null, list, 0);
        return list;
    }

    void Walk(string node, string resources, List<string> list, int depth)
    {
        if (node == null || depth > 40) return;
        resources = Value(node, "Resources") ?? resources;
        string kids = Value(node, "Kids");
        if (kids != null) { foreach (int k in Refs(kids)) if (objs.ContainsKey(k)) Walk(objs[k].Dict, resources, list, depth + 1); return; }
        var fonts = new Dictionary<string, Font>();
        foreach (Match m in Regex.Matches(Value(resources, "Font") ?? "", @"/([^\s/<>\[\]()]+)\s+(\d+)\s+\d+\s+R"))
        {
            Obj f; if (!objs.TryGetValue(int.Parse(m.Groups[2].Value), out f)) continue;
            var font = new Font { Wide = Regex.IsMatch(f.Dict, @"/Subtype\s*/Type0") };
            var u = Regex.Match(f.Dict, @"/ToUnicode\s+(\d+)"); Obj cm;
            if (u.Success && objs.TryGetValue(int.Parse(u.Groups[1].Value), out cm) && cm.Start >= 0) font.Map = CMap(Latin.GetString(Data(cm)));
            fonts[m.Groups[1].Value] = font;
        }
        var content = new StringBuilder();
        var cr = Regex.Match(node, @"/Contents\s*(\d+\s+\d+\s+R|\[[^\]]*\])");
        foreach (int c in Refs(cr.Groups[1].Value))
        {
            Obj o; if (!objs.TryGetValue(c, out o)) continue;
            if (o.Start >= 0) content.Append(Latin.GetString(Data(o))).Append('\n');
            else foreach (int d in Refs(o.Dict)) content.Append(Latin.GetString(Data(objs[d]))).Append('\n');
        }
        list.Add(Text(content.ToString(), fonts));
    }

    static string Uni(string hex)
    {
        var b = Hex(hex); return b.Length == 1 ? ((char)b[0]).ToString() : Encoding.BigEndianUnicode.GetString(b);
    }
    static byte[] Hex(string h)
    {
        h = Regex.Replace(h, @"\s", ""); if (h.Length % 2 == 1) h += "0";
        return Enumerable.Range(0, h.Length / 2).Select(i => byte.Parse(h.Substring(i * 2, 2), NumberStyles.HexNumber)).ToArray();
    }

    static Dictionary<int, string> CMap(string t)
    {
        var map = new Dictionary<int, string>();
        foreach (Match s in Regex.Matches(t, @"beginbfchar(.*?)endbfchar", RegexOptions.Singleline))
            foreach (Match m in Regex.Matches(s.Groups[1].Value, @"<([0-9A-Fa-f\s]+)>\s*<([0-9A-Fa-f\s]*)>")) map[Convert.ToInt32(m.Groups[1].Value, 16)] = Uni(m.Groups[2].Value);
        foreach (Match s in Regex.Matches(t, @"beginbfrange(.*?)endbfrange", RegexOptions.Singleline))
            foreach (Match m in Regex.Matches(s.Groups[1].Value, @"<([0-9A-Fa-f]+)>\s*<([0-9A-Fa-f]+)>\s*(?:<([0-9A-Fa-f]+)>|\[([^\]]*)\])"))
            {
                int a = Convert.ToInt32(m.Groups[1].Value, 16), b = Math.Min(a + 65535, Convert.ToInt32(m.Groups[2].Value, 16));
                if (m.Groups[4].Success) { int i = a; foreach (Match x in Regex.Matches(m.Groups[4].Value, @"<([0-9A-Fa-f]+)>")) map[i++] = Uni(x.Groups[1].Value); }
                else { string u = Uni(m.Groups[3].Value); for (int i = a; i <= b && u.Length > 0; i++) map[i] = u.Substring(0, u.Length - 1) + (char)(u[u.Length - 1] + i - a); }
            }
        return map;
    }

    static string Decode(byte[] b, Font f)
    {
        if (f == null || (f.Map == null && !f.Wide)) return Win.GetString(b);
        if (f.Map == null) throw new Exception("unknown characters");
        var sb = new StringBuilder(); string u;
        for (int i = 0; i + (f.Wide ? 1 : 0) < b.Length; i += f.Wide ? 2 : 1)
        {
            int code = f.Wide ? b[i] << 8 | b[i + 1] : b[i];
            sb.Append(f.Map.TryGetValue(code, out u) ? u : f.Wide ? "" : Win.GetString(b, i, 1));
        }
        return sb.ToString();
    }

    static string Text(string s, Dictionary<string, Font> fonts)
    {
        var sb = new StringBuilder(); var args = new List<object>(); Font font = null; double lastY = double.NaN; int i = 0;
        Action space = () => { if (sb.Length > 0 && !char.IsWhiteSpace(sb[sb.Length - 1])) sb.Append(' '); };
        // A sideways move may be a gap between words or, in PDFs made by browsers, just the next letter. Decided at the end.
        Action move = () => { if (sb.Length > 0) sb.Append('\x01'); };
        Action line = () => { if (sb.Length > 0 && sb[sb.Length - 1] != '\n') sb.Append('\n'); };
        Func<int, double> num = k => args.Count >= k && args[args.Count - k] is double ? (double)args[args.Count - k] : 0;
        while (i < s.Length)
        {
            char c = s[i];
            if (char.IsWhiteSpace(c) || c == '\0' || c == '[' || c == ']' || c == '{' || c == '}') { if (c == '[') args.Clear(); i++; }
            else if (c == '%') { while (i < s.Length && s[i] != '\n' && s[i] != '\r') i++; }
            else if (c == '(')
            {
                var b = new List<byte>(); int depth = 1; i++;
                for (; i < s.Length; i++)
                {
                    c = s[i];
                    if (c == '\\' && i + 1 < s.Length)
                    {
                        c = s[++i]; int at = "nrtbf".IndexOf(c);
                        if (at >= 0) b.Add((byte)"\n\r\t\b\f"[at]);
                        else if (c >= '0' && c <= '7') { int v = 0, n = 0; while (n < 3 && i < s.Length && s[i] >= '0' && s[i] <= '7') { v = v * 8 + s[i++] - '0'; n++; } i--; b.Add((byte)v); }
                        else if (c == '\r') { if (i + 1 < s.Length && s[i + 1] == '\n') i++; }
                        else if (c != '\n') b.Add((byte)c);
                        continue;
                    }
                    if (c == '(') depth++; else if (c == ')' && --depth == 0) { i++; break; }
                    b.Add((byte)c);
                }
                args.Add(b.ToArray());
            }
            else if (c == '<' && i + 1 < s.Length && s[i + 1] != '<') { int e = s.IndexOf('>', i); if (e < 0) break; args.Add(Hex(s.Substring(i + 1, e - i - 1))); i = e + 1; }
            else if (c == '<' || c == '>') i += 2;
            else if (c == '/') { int e = i + 1; while (e < s.Length && " \r\n\t/<>[]()%".IndexOf(s[e]) < 0) e++; args.Add(s.Substring(i + 1, e - i - 1)); i = e; }
            else
            {
                int e = i; while (e < s.Length && " \r\n\t/<>[]()%\0".IndexOf(s[e]) < 0) e++;
                if (e == i) { i++; continue; }
                string w = s.Substring(i, e - i); i = e; double d;
                if (double.TryParse(w, NumberStyles.Float, CultureInfo.InvariantCulture, out d)) { args.Add(d); continue; }
                switch (w)
                {
                    case "Tf": { var name = args.OfType<string>().LastOrDefault(); if (name == null || !fonts.TryGetValue(name, out font)) font = null; } break;
                    case "Tj": case "TJ": case "'": case "\"":
                        if (w == "'" || w == "\"") line();
                        foreach (var a in args) { if (a is byte[]) sb.Append(Decode((byte[])a, font)); else if (a is double && w == "TJ" && (double)a < -180) space(); }
                        break;
                    case "Td": case "TD": if (Math.Abs(num(1)) > 1) line(); else move(); break;
                    case "T*": line(); break;
                    case "Tm": if (double.IsNaN(lastY) || Math.Abs(num(1) - lastY) > 2) line(); else move(); lastY = num(1); break;
                    case "ET": lastY = double.NaN; break;
                    case "BI": { int x = s.IndexOf("EI", i, StringComparison.Ordinal); i = x < 0 ? s.Length : x + 2; } break;
                }
                args.Clear();
            }
        }
        string t = sb.ToString();
        bool letters = t.Count(x => x == ' ') > 0 && t.Count(x => x == '\x01') > 2 * t.Count(x => x == ' ');
        return Regex.Replace(t.Replace("\x01", letters ? "" : " "), " {2,}", " ");
    }
}
