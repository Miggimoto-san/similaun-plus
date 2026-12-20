// Reads Excel and PowerPoint files and writes PowerPoint presentations. Everything here works offline.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

static partial class Files
{
    // ---------- reading ----------

    static XDocument Part(ZipArchive zip, string name)
    {
        var e = zip.GetEntry(name.TrimStart('/'));
        if (e == null) return null;
        if (e.Length > 100000000) throw new Exception("too large");
        using (var s = e.Open()) using (var r = XmlReader.Create(s)) return XDocument.Load(r, LoadOptions.PreserveWhitespace);
    }
    static IEnumerable<XElement> All(XContainer x, string name) { return x == null ? Enumerable.Empty<XElement>() : x.Descendants().Where(e => e.Name.LocalName == name); }
    static string Attr(XElement e, string name) { var a = e.Attributes().FirstOrDefault(x => x.Name.LocalName == name && x.Name.NamespaceName == ""); return a == null ? "" : a.Value; }

    // The parts a document refers to, in their order: the link id of every element and the file it stands for.
    static List<KeyValuePair<XElement, string>> Linked(ZipArchive zip, string folder, string main, string element)
    {
        var files = All(Part(zip, folder + "/_rels/" + main + ".rels"), "Relationship").ToDictionary(r => Attr(r, "Id"), r => Attr(r, "Target"));
        return All(Part(zip, folder + "/" + main), element).Select(e =>
        {
            var id = e.Attributes().FirstOrDefault(a => a.Name.LocalName == "id" && a.Name.NamespaceName != ""); string target;
            if (id == null || !files.TryGetValue(id.Value, out target)) return new KeyValuePair<XElement, string>(e, null);
            return new KeyValuePair<XElement, string>(e, target.StartsWith("/") ? target : folder + "/" + target);
        }).Where(x => x.Value != null).ToList();
    }

    static string Presentation(byte[] data)
    {
        using (var zip = new ZipArchive(new MemoryStream(data)))
        {
            var sb = new StringBuilder(); int n = 0;
            foreach (var slide in Linked(zip, "ppt", "presentation.xml", "sldId"))
            {
                n++;
                var lines = All(Part(zip, slide.Value), "p").Where(p => p.Name.NamespaceName.EndsWith("/drawingml/2006/main"))
                    .Select(p => string.Concat(p.Descendants().Select(t => t.Name.LocalName == "t" ? t.Value : t.Name.LocalName == "br" ? "\n" : ""))).Where(t => t.Trim() != "").ToList();
                if (lines.Count > 0) sb.Append("Slide " + n + "\n" + string.Join("\n", lines) + "\n\n");
            }
            return sb.ToString();
        }
    }

    static string Workbook(byte[] data)
    {
        using (var zip = new ZipArchive(new MemoryStream(data)))
        {
            var book = Part(zip, "xl/workbook.xml"); if (book == null) throw new Exception("no table inside");
            bool from1904 = All(book, "workbookPr").Any(e => Attr(e, "date1904") == "1" || Attr(e, "date1904") == "true");
            var shared = All(Part(zip, "xl/sharedStrings.xml"), "si").Select(Words).ToList();
            var styles = Part(zip, "xl/styles.xml");
            var custom = All(styles, "numFmt").GroupBy(e => Attr(e, "numFmtId")).ToDictionary(g => g.Key, g => Attr(g.First(), "formatCode"));
            var formats = All(styles, "cellXfs").SelectMany(x => All(x, "xf")).Select(x => Attr(x, "numFmtId")).ToList();
            var sheets = Linked(zip, "xl", "workbook.xml", "sheet"); var sb = new StringBuilder();
            foreach (var sheet in sheets)
            {
                var rows = new List<string>();
                foreach (var row in All(Part(zip, sheet.Value), "row"))
                {
                    var cells = new List<string>();
                    foreach (var c in row.Elements().Where(e => e.Name.LocalName == "c"))
                    {
                        int col = 0; foreach (char ch in Attr(c, "r").TakeWhile(char.IsLetter)) col = col * 26 + ch - 'A' + 1;
                        while (cells.Count < col - 1 && cells.Count < 1000) cells.Add("");
                        cells.Add(Cell(c, shared, formats, custom, from1904).Replace("\n", " ").Trim());
                    }
                    while (cells.Count > 0 && cells[cells.Count - 1] == "") cells.RemoveAt(cells.Count - 1);
                    if (cells.Count > 0) rows.Add(string.Join(" | ", cells));
                }
                if (rows.Count > 0) sb.Append((sheets.Count > 1 ? "Sheet: " + Attr(sheet.Key, "name") + "\n" : "") + string.Join("\n", rows) + "\n\n");
            }
            return sb.ToString();
        }
    }
    static string Words(XElement si) { return string.Concat(All(si, "t").Where(t => t.Parent.Name.LocalName != "rPh").Select(t => t.Value)); }

    static string Cell(XElement c, List<string> shared, List<string> formats, Dictionary<string, string> custom, bool from1904)
    {
        string type = Attr(c, "t"); var ve = c.Elements().FirstOrDefault(e => e.Name.LocalName == "v"); string v = ve == null ? "" : ve.Value; int i; double d;
        if (type == "inlineStr") return Words(c);
        if (type == "s") return int.TryParse(v, out i) && i < shared.Count ? shared[i] : "";
        if (type == "b") return v == "1" ? "TRUE" : "FALSE";
        if (type == "str" || type == "e" || !double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out d)) return v;
        string id = int.TryParse(Attr(c, "s"), out i) && i < formats.Count ? formats[i] : "0", code; int n; int.TryParse(id, out n);
        if (!custom.TryGetValue(id, out code)) code = (n >= 14 && n <= 22) || (n >= 45 && n <= 47) ? "d" : n == 9 || n == 10 ? "%" : "";
        code = Regex.Replace(code, "\"[^\"]*\"|\\\\.|\\[[^\\]]*\\]|General|Standard", "", RegexOptions.IgnoreCase); // quoted text, colours and currencies are no date codes
        if (Regex.IsMatch(code, "[dmyhs]", RegexOptions.IgnoreCase) && d >= 0 && d < 2900000)
        {
            var t = DateTime.FromOADate(d + (from1904 ? 1462 : 0)).AddMilliseconds(500);
            return t.ToString(d < 1 ? "HH:mm" : d % 1 == 0 ? "yyyy-MM-dd" : "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        }
        return code.Contains("%") ? Math.Round(d * 100, 4).ToString(CultureInfo.InvariantCulture) + " %" : d.ToString("G15", CultureInfo.InvariantCulture);
    }

    // ---------- writing ----------

    class Slide { public string Title; public List<Block> Body = new List<Block>(); }

    // Every heading starts a slide. What does not fit continues on the next one.
    static List<Slide> Slides(string title, string md)
    {
        const double room = 12; const int width = 85;
        Func<Block, double> lines = b => b.Text.Split('\n').Sum(l => Math.Max(1, Math.Ceiling(l.Length / (double)width))) + (b.Kind == "code" ? 0 : 0.35);
        var list = new List<Slide>(); Slide now = null; double used = 0; int part = 1; string heading = title;
        foreach (var block in Blocks(md))
        {
            if (block.Kind[0] == 'h') { heading = string.Concat(Runs(block.Text).Select(r => r.Text)); now = new Slide { Title = heading }; list.Add(now); used = 0; part = 1; continue; }
            var pieces = new List<Block>();
            if (lines(block) <= room) pieces.Add(block);
            else
            {
                string text = ""; // a very long paragraph is divided between sentences
                foreach (string s in Regex.Split(block.Text, @"(?<=[.!?;:])\s+|\n"))
                {
                    if (text != "" && text.Length + s.Length > width * 5) { pieces.Add(new Block { Kind = block.Kind, Text = text }); text = ""; }
                    text += (text == "" ? "" : " ") + s;
                }
                if (text != "") pieces.Add(new Block { Kind = block.Kind == "li" && pieces.Count > 0 ? "p" : block.Kind, Text = text });
            }
            foreach (var p in pieces)
            {
                if (now == null || (used > 0 && used + lines(p) > room))
                {
                    if (now != null) part++;
                    now = new Slide { Title = heading + (part > 1 ? " (" + part + ")" : "") }; list.Add(now); used = 0;
                }
                now.Body.Add(p); used += lines(p);
            }
        }
        if (list.Count == 0) list.Add(new Slide { Title = title });
        return list;
    }

    public static byte[] Pptx(string title, string md)
    {
        const string head = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>", office = "http://schemas.openxmlformats.org/officeDocument/2006/relationships", pack = "http://schemas.openxmlformats.org/package/2006/";
        const string ns = "xmlns:a=\"http://schemas.openxmlformats.org/drawingml/2006/main\" xmlns:r=\"" + office + "\" xmlns:p=\"http://schemas.openxmlformats.org/presentationml/2006/main\"";
        const string top = "<p:nvGrpSpPr><p:cNvPr id=\"1\" name=\"\"/><p:cNvGrpSpPr/><p:nvPr/></p:nvGrpSpPr><p:grpSpPr><a:xfrm><a:off x=\"0\" y=\"0\"/><a:ext cx=\"0\" cy=\"0\"/><a:chOff x=\"0\" y=\"0\"/><a:chExt cx=\"0\" cy=\"0\"/></a:xfrm></p:grpSpPr>";
        Func<int, string, string, string, string, string> shape = (id, name, holder, place, text) => "<p:sp><p:nvSpPr><p:cNvPr id=\"" + id + "\" name=\"" + name + "\"/><p:cNvSpPr><a:spLocks noGrp=\"1\"/></p:cNvSpPr><p:nvPr><p:ph " + holder + "/></p:nvPr></p:nvSpPr><p:spPr>" + place + "</p:spPr>" + text + "</p:sp>";
        Func<int, int, int, int, string> at = (x, y, w, h) => "<a:xfrm><a:off x=\"" + x + "\" y=\"" + y + "\"/><a:ext cx=\"" + w + "\" cy=\"" + h + "\"/></a:xfrm>";
        Func<string, string> rels = inner => head + "<Relationships xmlns=\"" + pack + "relationships\">" + inner + "</Relationships>";
        Func<string, string, string, string> rel = (id, type, target) => "<Relationship Id=\"" + id + "\" Type=\"" + office + "/" + type + "\" Target=\"" + target + "\"/>";
        const string sample = "<p:txBody><a:bodyPr/><a:lstStyle/><a:p><a:r><a:rPr lang=\"en-US\"/><a:t>Text</a:t></a:r></a:p></p:txBody>", map = "<p:clrMapOvr><a:masterClrMapping/></p:clrMapOvr>";
        string titlePlace = at(685800, 457200, 10820400, 914400), bodyPlace = at(685800, 1554480, 10820400, 4572000);

        var files = new Dictionary<string, string>(); var slides = Slides(title, md);
        var types = new StringBuilder(); var ids = new StringBuilder(); var links = new StringBuilder(rel("rId1", "slideMaster", "slideMasters/slideMaster1.xml") + rel("rId2", "theme", "theme/theme1.xml"));
        for (int n = 1; n <= slides.Count; n++)
        {
            var s = slides[n - 1]; bool cover = s.Body.Count == 0;
            string body = "";
            foreach (var b in s.Body)
            {
                string text = b.Text, kind = "<a:pPr marL=\"0\" indent=\"0\"><a:buNone/></a:pPr>";
                if (b.Kind == "code") kind = "<a:pPr marL=\"0\" indent=\"0\"><a:spcBef><a:spcPts val=\"0\"/></a:spcBef><a:buNone/></a:pPr>";
                int tab = b.Kind == "li" ? text.IndexOf('\t') : -1;
                if (tab >= 0)
                {
                    string mark = text.Substring(0, tab); int start; text = text.Substring(tab + 1);
                    kind = int.TryParse(mark.TrimEnd('.', ')'), out start) && start > 0 && start < 32768
                        ? "<a:pPr marL=\"457200\" indent=\"-457200\"><a:buFont typeface=\"+mj-lt\"/><a:buAutoNum type=\"" + (mark.EndsWith(")") ? "arabicParenR" : "arabicPeriod") + "\"" + (start > 1 ? " startAt=\"" + start + "\"" : "") + "/></a:pPr>"
                        : "<a:pPr marL=\"342900\" indent=\"-342900\"><a:buFont typeface=\"Arial\"/><a:buChar char=\"&#8226;\"/></a:pPr>";
                }
                body += "<a:p>" + kind;
                foreach (var r in b.Kind == "code" ? new List<Run> { new Run { Text = text, Code = true } } : Runs(text))
                {
                    string look = "<a:rPr" + (b.Kind == "code" ? " sz=\"1600\"" : "") + (r.Bold ? " b=\"1\"" : "") + (r.Italic ? " i=\"1\"" : "") + (r.Code ? "><a:latin typeface=\"Consolas\"/></a:rPr>" : "/>");
                    foreach (string piece in Regex.Split(r.Text, "(\n)")) if (piece != "") body += piece == "\n" ? "<a:br/>" : "<a:r>" + look + "<a:t>" + X(piece) + "</a:t></a:r>";
                }
                body += "</a:p>";
            }
            files["ppt/slides/slide" + n + ".xml"] = head + "<p:sld " + ns + "><p:cSld><p:spTree>" + top
                + shape(2, "Title", cover ? "type=\"ctrTitle\"" : "type=\"title\"", "", "<p:txBody><a:bodyPr/><a:lstStyle/><a:p><a:r><a:rPr/><a:t>" + X(s.Title) + "</a:t></a:r></a:p></p:txBody>")
                + (cover ? "" : shape(3, "Content", "idx=\"1\"", "", "<p:txBody><a:bodyPr><a:normAutofit/></a:bodyPr><a:lstStyle/>" + body + "</p:txBody>")) + "</p:spTree></p:cSld>" + map + "</p:sld>";
            files["ppt/slides/_rels/slide" + n + ".xml.rels"] = rels(rel("rId1", "slideLayout", "../slideLayouts/slideLayout" + (cover ? 1 : 2) + ".xml"));
            types.Append("<Override PartName=\"/ppt/slides/slide" + n + ".xml\" ContentType=\"application/vnd.openxmlformats-officedocument.presentationml.slide+xml\"/>");
            ids.Append("<p:sldId id=\"" + (255 + n) + "\" r:id=\"rId" + (n + 2) + "\"/>"); links.Append(rel("rId" + (n + 2), "slide", "slides/slide" + n + ".xml"));
        }

        files["ppt/presentation.xml"] = head + "<p:presentation " + ns + "><p:sldMasterIdLst><p:sldMasterId id=\"2147483648\" r:id=\"rId1\"/></p:sldMasterIdLst><p:sldIdLst>" + ids + "</p:sldIdLst><p:sldSz cx=\"12192000\" cy=\"6858000\"/><p:notesSz cx=\"6858000\" cy=\"9144000\"/></p:presentation>";
        files["ppt/_rels/presentation.xml.rels"] = rels(links.ToString());
        files["_rels/.rels"] = rels(rel("rId1", "officeDocument", "ppt/presentation.xml"));
        string line = "<p:cxnSp><p:nvCxnSpPr><p:cNvPr id=\"9\" name=\"Line\"/><p:cNvCxnSpPr/><p:nvPr userDrawn=\"1\"/></p:nvCxnSpPr><p:spPr>{0}<a:prstGeom prst=\"line\"><a:avLst/></a:prstGeom><a:ln w=\"28575\"><a:solidFill><a:schemeClr val=\"accent1\"/></a:solidFill></a:ln></p:spPr></p:cxnSp>";
        files["ppt/slideLayouts/slideLayout1.xml"] = head + "<p:sldLayout " + ns + " type=\"title\" preserve=\"1\"><p:cSld name=\"Title\"><p:spTree>" + top
            + shape(2, "Title", "type=\"ctrTitle\"", at(685800, 1828800, 10820400, 2286000), "<p:txBody><a:bodyPr anchor=\"b\"><a:normAutofit/></a:bodyPr><a:lstStyle><a:lvl1pPr><a:defRPr sz=\"4400\" b=\"1\"/></a:lvl1pPr></a:lstStyle><a:p><a:r><a:rPr lang=\"en-US\"/><a:t>Title</a:t></a:r></a:p></p:txBody>")
            + string.Format(line, at(777240, 4297680, 1828800, 0)) + "</p:spTree></p:cSld>" + map + "</p:sldLayout>";
        files["ppt/slideLayouts/slideLayout2.xml"] = head + "<p:sldLayout " + ns + " type=\"obj\" preserve=\"1\"><p:cSld name=\"Title and content\"><p:spTree>" + top
            + shape(2, "Title", "type=\"title\"", "", sample) + shape(3, "Content", "idx=\"1\"", "", sample) + string.Format(line, at(777240, 1417320, 914400, 0)) + "</p:spTree></p:cSld>" + map + "</p:sldLayout>";
        for (int i = 1; i <= 2; i++) files["ppt/slideLayouts/_rels/slideLayout" + i + ".xml.rels"] = rels(rel("rId1", "slideMaster", "../slideMasters/slideMaster1.xml"));
        const string ink = "<a:solidFill><a:schemeClr val=\"tx1\"/></a:solidFill><a:latin typeface=\"+mn-lt\"/><a:ea typeface=\"+mn-ea\"/><a:cs typeface=\"+mn-cs\"/>";
        files["ppt/slideMasters/slideMaster1.xml"] = head + "<p:sldMaster " + ns + "><p:cSld><p:bg><p:bgRef idx=\"1001\"><a:schemeClr val=\"bg1\"/></p:bgRef></p:bg><p:spTree>" + top
            + shape(2, "Title", "type=\"title\"", titlePlace + "<a:prstGeom prst=\"rect\"><a:avLst/></a:prstGeom>", sample.Replace("<a:bodyPr/>", "<a:bodyPr anchor=\"b\"><a:normAutofit/></a:bodyPr>"))
            + shape(3, "Content", "type=\"body\" idx=\"1\"", bodyPlace + "<a:prstGeom prst=\"rect\"><a:avLst/></a:prstGeom>", sample.Replace("<a:bodyPr/>", "<a:bodyPr><a:normAutofit/></a:bodyPr>"))
            + "</p:spTree></p:cSld><p:clrMap bg1=\"lt1\" tx1=\"dk1\" bg2=\"lt2\" tx2=\"dk2\" accent1=\"accent1\" accent2=\"accent2\" accent3=\"accent3\" accent4=\"accent4\" accent5=\"accent5\" accent6=\"accent6\" hlink=\"hlink\" folHlink=\"folHlink\"/>"
            + "<p:sldLayoutIdLst><p:sldLayoutId id=\"2147483649\" r:id=\"rId1\"/><p:sldLayoutId id=\"2147483650\" r:id=\"rId2\"/></p:sldLayoutIdLst><p:txStyles><p:titleStyle><a:lvl1pPr algn=\"l\"><a:lnSpc><a:spcPct val=\"95000\"/></a:lnSpc><a:buNone/><a:defRPr sz=\"3000\" b=\"1\" kern=\"1200\">" + ink + "</a:defRPr></a:lvl1pPr></p:titleStyle>"
            + "<p:bodyStyle><a:lvl1pPr marL=\"0\" indent=\"0\" algn=\"l\"><a:lnSpc><a:spcPct val=\"100000\"/></a:lnSpc><a:spcBef><a:spcPts val=\"800\"/></a:spcBef><a:buNone/><a:defRPr sz=\"2000\" kern=\"1200\">" + ink + "</a:defRPr></a:lvl1pPr></p:bodyStyle><p:otherStyle><a:lvl1pPr algn=\"l\"><a:defRPr sz=\"1800\" kern=\"1200\">" + ink + "</a:defRPr></a:lvl1pPr></p:otherStyle></p:txStyles></p:sldMaster>";
        files["ppt/slideMasters/_rels/slideMaster1.xml.rels"] = rels(rel("rId1", "slideLayout", "../slideLayouts/slideLayout1.xml") + rel("rId2", "slideLayout", "../slideLayouts/slideLayout2.xml") + rel("rId3", "theme", "../theme/theme1.xml"));
        var colors = new[] { "dk1:16292B", "lt1:FFFFFF", "dk2:0B4F4B", "lt2:EEF3F3", "accent1:0B6E69", "accent2:E8590C", "accent3:2F9E44", "accent4:1C7ED6", "accent5:9C36B5", "accent6:E03131", "hlink:0B6E69", "folHlink:556A6C" };
        string font = "<a:latin typeface=\"Calibri\"/><a:ea typeface=\"\"/><a:cs typeface=\"\"/>", fill = "<a:solidFill><a:schemeClr val=\"phClr\"/></a:solidFill>", ln = "<a:ln w=\"9525\">" + fill + "</a:ln>", fx = "<a:effectStyle><a:effectLst/></a:effectStyle>";
        files["ppt/theme/theme1.xml"] = head + "<a:theme xmlns:a=\"http://schemas.openxmlformats.org/drawingml/2006/main\" name=\"Similaun+\"><a:themeElements><a:clrScheme name=\"Similaun+\">" + string.Concat(colors.Select(c => "<a:" + c.Split(':')[0] + "><a:srgbClr val=\"" + c.Split(':')[1] + "\"/></a:" + c.Split(':')[0] + ">"))
            + "</a:clrScheme><a:fontScheme name=\"Similaun+\"><a:majorFont>" + font + "</a:majorFont><a:minorFont>" + font + "</a:minorFont></a:fontScheme><a:fmtScheme name=\"Similaun+\"><a:fillStyleLst>" + fill + fill + fill + "</a:fillStyleLst><a:lnStyleLst>" + ln + ln + ln + "</a:lnStyleLst><a:effectStyleLst>" + fx + fx + fx + "</a:effectStyleLst><a:bgFillStyleLst>" + fill + fill + fill + "</a:bgFillStyleLst></a:fmtScheme></a:themeElements></a:theme>";
        const string ct = "application/vnd.openxmlformats-officedocument.";
        var all = new Dictionary<string, string> { { "[Content_Types].xml", head + "<Types xmlns=\"" + pack + "content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/><Override PartName=\"/ppt/presentation.xml\" ContentType=\"" + ct + "presentationml.presentation.main+xml\"/><Override PartName=\"/ppt/slideMasters/slideMaster1.xml\" ContentType=\"" + ct + "presentationml.slideMaster+xml\"/><Override PartName=\"/ppt/slideLayouts/slideLayout1.xml\" ContentType=\"" + ct + "presentationml.slideLayout+xml\"/><Override PartName=\"/ppt/slideLayouts/slideLayout2.xml\" ContentType=\"" + ct + "presentationml.slideLayout+xml\"/><Override PartName=\"/ppt/theme/theme1.xml\" ContentType=\"" + ct + "theme+xml\"/>" + types + "</Types>" } };
        foreach (var f in files) all[f.Key] = f.Value;
        using (var m = new MemoryStream())
        {
            using (var zip = new ZipArchive(m, ZipArchiveMode.Create, true))
                foreach (var f in all) using (var w = new StreamWriter(zip.CreateEntry(f.Key).Open(), new UTF8Encoding(false))) w.Write(f.Value);
            return m.ToArray();
        }
    }
}
