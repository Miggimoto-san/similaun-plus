// Gmail, over the same Google sign-in: finding and reading mail, opening attachments, starring, archiving, marking as read,
// moving to the trash, and saving an answer as a draft. Similaun+ never sends mail and never deletes it for good: it has no
// function for that. Mail is shown as plain text, so hidden
// pictures in it cannot report back to the sender.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

static partial class Google
{
    const string Mail = "https://gmail.googleapis.com/gmail/v1/users/me/";
    static bool MailAllowed { get { return (Get("scopes") ?? "").Contains("gmail.readonly"); } }
    static bool MailEdit { get { return MailAllowed && Get("scopes").Contains("gmail.modify"); } }

    static void MailReady()
    {
        Ready();
        if (!MailAllowed) throw new UserError("Google has not allowed Similaun+ to read your mail yet. Please sign in again and tick the Gmail boxes.");
    }

    static Dictionary<string, object>[] Items(Dictionary<string, object> d, string key) { return (Field(d, key) as object[] ?? new object[0]).OfType<Dictionary<string, object>>().ToArray(); }
    static Dictionary<string, object> Sub(Dictionary<string, object> d, string key) { return Field(d, key) as Dictionary<string, object> ?? new Dictionary<string, object>(); }
    static void CheckId(string id) { if (!Regex.IsMatch(id ?? "", "^[A-Za-z0-9_-]{1,2000}$")) throw new UserError("Unknown mail."); }

    static string Header(Dictionary<string, object> message, string name)
    {
        var h = Items(Sub(message, "payload"), "headers").FirstOrDefault(x => string.Equals(x["name"] as string, name, StringComparison.OrdinalIgnoreCase));
        return h == null ? "" : Regex.Replace(h["value"] as string ?? "", @"\s+", " ").Trim();
    }
    static string Person(string from) { string n = Regex.Replace(from, @"\s*<[^>]*>\s*$", "").Trim(' ', '"'); return n == "" ? Address(from) : n; }
    static string Address(string from) { var m = Regex.Match(from, @"[^\s<>,;""]+@[^\s<>,;""]+"); return m.Success ? m.Value : ""; }
    static string When(Dictionary<string, object> message) { long ms; long.TryParse(Field(message, "internalDate") as string, out ms); return new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMilliseconds(ms).ToString("o"); }

    static object[] Labels(Dictionary<string, object> m) { return Field(m, "labelIds") as object[] ?? new object[0]; }

    // Google slows down many quick calls; a short wait helps.
    static Dictionary<string, object> Ask(Permit p, string path)
    {
        for (int attempt = 1; ; attempt++)
            try { return Parse(Call(p, "GET", Mail + path, null, null)); }
            catch (UserError ex) { if (attempt == 3 || !Regex.IsMatch(ex.Message, @"\((429|403|5\d\d)\b")) throw; System.Threading.Thread.Sleep(attempt * 900); }
    }

    static void Change(Permit p, string path, object body)
    {
        for (int attempt = 1; ; attempt++)
            try { Call(p, "POST", Mail + path, "application/json", Encoding.UTF8.GetBytes(Json().Serialize(body))); return; }
            catch (UserError ex) { if (attempt == 3 || !Regex.IsMatch(ex.Message, @"\((429|403|5\d\d)\b")) throw; System.Threading.Thread.Sleep(attempt * 900); }
    }

    // The buttons of the mail window. Every change can be taken back; nothing is deleted for good.
    public static void MailChange(Action<string, object> emit, string act, object[] mails)
    {
        MailReady(); if (!MailEdit) throw new UserError("Google has not allowed this yet. Please sign in again and tick all the boxes.");
        var names = new Dictionary<string, string> { { "star", "starred" }, { "unstar", "star removed" }, { "read", "marked as read" }, { "unread", "marked as unread" }, { "archive", "archived" }, { "inbox", "moved to the inbox" }, { "trash", "moved to the trash" }, { "restore", "taken out of the trash" } };
        if (!names.ContainsKey(act) || mails.Length == 0 || mails.Length > 50) throw new UserError("Unknown action.");
        var list = mails.Cast<Dictionary<string, object>>().ToArray(); foreach (var m in list) { CheckId(m["id"] as string); CheckId(m["last"] as string); }
        var p = Permit.Consent.Click("Gmail, " + names[act] + ": " + list.Length + (list.Length == 1 ? " mail" : " mails")); var done = new List<string>(); string error = ""; var none = new string[0];
        Parallel.ForEach(list, new ParallelOptions { MaxDegreeOfParallelism = 4 }, m =>
        {
            string id = (string)m["id"], thread = "threads/" + id, last = "messages/" + m["last"];
            try
            {
                switch (act)
                {
                    case "star": Change(p, last + "/modify", new { addLabelIds = new[] { "STARRED" }, removeLabelIds = none }); break; // like gmail.com: the newest mail gets the mark
                    case "unread": Change(p, last + "/modify", new { addLabelIds = new[] { "UNREAD" }, removeLabelIds = none }); break;
                    case "unstar": Change(p, thread + "/modify", new { addLabelIds = none, removeLabelIds = new[] { "STARRED" } }); break;
                    case "read": Change(p, thread + "/modify", new { addLabelIds = none, removeLabelIds = new[] { "UNREAD" } }); break;
                    case "archive": Change(p, thread + "/modify", new { addLabelIds = none, removeLabelIds = new[] { "INBOX" } }); break;
                    case "inbox": Change(p, thread + "/modify", new { addLabelIds = new[] { "INBOX" }, removeLabelIds = new[] { "SPAM" } }); break;
                    case "trash": Change(p, thread + "/trash", new { }); break;
                    case "restore":
                        Change(p, thread + "/untrash", new { });
                        var back = ((object[])m["back"]).OfType<string>().Where(l => l == "INBOX" || l == "SPAM").Take(1).ToArray(); if (back.Length > 0) Change(p, thread + "/modify", new { addLabelIds = back, removeLabelIds = none }); break;
                }
                lock (done) done.Add(id);
            }
            catch (UserError ex) { lock (done) error = ex.Message; }
        });
        if (done.Count == 0) throw new UserError(error);
        emit("changed", new { done = done, error = error });
    }

    // The folders, tabs and labels of gmail.com with their counts.
    public static void MailLabels(Action<string, object> emit)
    {
        MailReady(); var p = Permit.Consent.Click("Gmail, names and counts of the folders");
        var all = Items(Ask(p, "labels"), "labels"); var counts = new Dictionary<string, object>(); var tabs = new Dictionary<string, object>();
        var ask = all.Where(l => Field(l, "type") as string == "user" || Regex.IsMatch((string)l["id"], "^(INBOX|STARRED|IMPORTANT|SENT|DRAFT|SPAM|TRASH)$")).Take(100).ToArray(); var full = new Dictionary<string, object>[ask.Length];
        string[] kinds = { "primary", "promotions", "social", "updates", "forums" }; var news = new int[kinds.Length]; var few = new ParallelOptions { MaxDegreeOfParallelism = 5 };
        Parallel.For(0, ask.Length, few, i => { try { full[i] = Ask(p, "labels/" + Uri.EscapeDataString((string)ask[i]["id"])); } catch (UserError) { full[i] = ask[i]; } });
        Parallel.For(0, kinds.Length, few, i => { try { news[i] = Items(Ask(p, "threads?maxResults=100&fields=threads(id)&" + Form("q", "in:inbox is:unread category:" + kinds[i])), "threads").Length; } catch (UserError) { } });
        for (int i = 0; i < kinds.Length; i++) tabs[kinds[i]] = news[i];
        foreach (var l in full.Where(l => Field(l, "type") as string != "user")) counts[(string)l["id"]] = new { unread = Field(l, "threadsUnread") ?? 0, total = Field(l, "threadsTotal") ?? 0 };
        var own = full.Where(l => Field(l, "type") as string == "user").OrderBy(l => (string)l["name"], StringComparer.CurrentCultureIgnoreCase).Select(l =>
        {
            string back = Field(Sub(l, "color"), "backgroundColor") as string, ink = Field(Sub(l, "color"), "textColor") as string, show = Field(l, "labelListVisibility") as string; int unread = Convert.ToInt32(Field(l, "threadsUnread") ?? 0);
            if (!Regex.IsMatch(back ?? "", "^#[0-9a-fA-F]{6}$") || !Regex.IsMatch(ink ?? "", "^#[0-9a-fA-F]{6}$")) back = ink = null;
            return new { id = l["id"], name = l["name"], unread = unread, total = Field(l, "threadsTotal") ?? 0, back = back, ink = ink, show = show != "labelHide" && (show != "labelShowIfUnread" || unread > 0) };
        }).ToArray();
        emit("labels", new { labels = own, counts = counts, tabs = tabs });
    }

    // Conversations, newest first. The words may use Gmail's own search language, such as from:anna or has:attachment.
    public static void MailList(Action<string, object> emit, string words, string place, string page)
    {
        MailReady(); words = (words ?? "").Trim(); place = place ?? "";
        var p = Permit.Consent.Click("Gmail, list of mails" + (words == "" ? "" : ": " + words)); string q;
        if (words != "") q = "&" + Form("q", words);
        else if (place == "all") q = "";
        else if (place == "snoozed" || place == "scheduled") q = "&" + Form("q", "in:" + place);
        else if (place == "purchases") q = "&" + Form("q", "category:purchases");
        else if (Regex.IsMatch(place, "^tab:(primary|promotions|social|updates|forums)$")) q = "&" + Form("q", "in:inbox category:" + place.Substring(4));
        else { CheckId(place); q = "&" + Form("labelIds", place) + (place == "SPAM" || place == "TRASH" ? "&includeSpamTrash=true" : ""); }
        var d = Ask(p, "threads?maxResults=25" + q + (string.IsNullOrEmpty(page) ? "" : "&" + Form("pageToken", page)));
        var ids = Items(d, "threads").Select(t => (string)t["id"]).ToArray(); var rows = new object[ids.Length];
        string me = Get("account") ?? ""; bool toward = words == "" && (place == "SENT" || place == "scheduled");
        Parallel.For(0, ids.Length, new ParallelOptions { MaxDegreeOfParallelism = 6 }, i =>
        {
            Dictionary<string, object>[] all;
            try { all = Items(Ask(p, "threads/" + ids[i] + "?format=metadata&metadataHeaders=From&metadataHeaders=To&metadataHeaders=Subject&metadataHeaders=Content-Type"), "messages"); } catch (UserError) { return; }
            if (all.Length == 0) return;
            var real = all.Where(m => !Labels(m).Contains("DRAFT")).ToArray(); var last = all[all.Length - 1]; string subject = Header(all[0], "Subject");
            var people = real.Select(m => Header(m, "From")).Select(f => string.Equals(Address(f), me, StringComparison.OrdinalIgnoreCase) ? "me" : Person(f)).Distinct().ToArray();
            rows[i] = new { id = ids[i], last = (string)(real.Length > 0 ? real[real.Length - 1] : last)["id"], name = subject == "" ? "(no subject)" : subject, from = toward ? "To: " + Person(Header(last, "To")) : string.Join(", ", people), snippet = System.Net.WebUtility.HtmlDecode(Field(last, "snippet") as string ?? ""), modified = When(last), count = all.Length,
                unread = all.Any(m => Labels(m).Contains("UNREAD")), starred = all.Any(m => Labels(m).Contains("STARRED")), draft = real.Length < all.Length,
                files = all.Any(m => Header(m, "Content-Type").StartsWith("multipart/mixed", StringComparison.OrdinalIgnoreCase)), labels = all.SelectMany(Labels).Distinct().ToArray() };
        });
        if (ids.Length > 0 && rows.All(r => r == null)) throw new UserError("Gmail did not answer. Please try again.");
        emit("docs", new { files = rows.Where(r => r != null).ToArray(), next = Field(d, "nextPageToken"), missing = rows.Count(r => r == null) });
    }

    static byte[] Unbase(string s) { s = s.Replace('-', '+').Replace('_', '/'); return Convert.FromBase64String(s.PadRight((s.Length + 3) / 4 * 4, '=')); }

    static IEnumerable<Dictionary<string, object>> Parts(Dictionary<string, object> part) { yield return part; foreach (var c in Items(part, "parts")) foreach (var x in Parts(c)) yield return x; }

    static string PartText(Dictionary<string, object> part)
    {
        string data = Field(Sub(part, "body"), "data") as string; if (data == null) return "";
        byte[] b = Unbase(data);
        try { return new UTF8Encoding(false, true).GetString(b); } catch (ArgumentException) { }
        var type = Items(part, "headers").FirstOrDefault(h => string.Equals(h["name"] as string, "Content-Type", StringComparison.OrdinalIgnoreCase));
        var cs = Regex.Match(type == null ? "" : type["value"] as string ?? "", @"charset=""?([\w-]+)", RegexOptions.IgnoreCase);
        try { return Encoding.GetEncoding(cs.Success ? cs.Groups[1].Value : "windows-1252").GetString(b); } catch (ArgumentException) { return Encoding.GetEncoding(1252).GetString(b); }
    }

    static string MailText(Dictionary<string, object> message, bool cutQuotes)
    {
        var parts = Parts(Sub(message, "payload")).Where(x => string.IsNullOrEmpty(Field(x, "filename") as string)).ToList();
        string text = string.Join("\n\n", parts.Where(x => (Field(x, "mimeType") as string) == "text/plain").Select(PartText)).Trim();
        if (text == "") text = Program.HtmlText(string.Join("\n", parts.Where(x => (Field(x, "mimeType") as string) == "text/html").Select(PartText)));
        text = Regex.Replace(text.Replace("\r", ""), @"[\u200b-\u200f\u034f\u00ad\ufeff]", "");
        if (cutQuotes) // the earlier mails of the conversation are shown themselves
        {
            var m = Regex.Match(text, @"^\s*(On [^\n]{5,200}\n?[^\n]{0,120}wrote:|Am [^\n]{5,200}\n?[^\n]{0,120}schrieb[^\n]{0,120}:|Il [^\n]{5,200}\n?[^\n]{0,120}ha scritto:|Le [^\n]{5,200}\n?[^\n]{0,120}a .crit\s?:|-{3,} ?(Original|Urspr|Messaggio)[^\n]*)\s*$", RegexOptions.Multiline);
            if (m.Success && m.Index > 0) text = text.Substring(0, m.Index);
            text = Regex.Replace(text, @"(^>.*\n?)+", "", RegexOptions.Multiline);
        }
        return Regex.Replace(text, @"\n\s*\n\s*(\n\s*)+", "\n\n").Trim();
    }

    public class MailFile { public string mail, part, name; public object size; }
    static MailFile[] Attached(Dictionary<string, object> m)
    {
        return Parts(Sub(m, "payload")).Where(x => !string.IsNullOrEmpty(Field(x, "filename") as string) && Field(Sub(x, "body"), "attachmentId") != null)
            .Select(x => new MailFile { mail = (string)m["id"], part = Field(x, "partId") as string, name = (string)x["filename"], size = Field(Sub(x, "body"), "size") }).ToArray();
    }

    // The whole conversation as text, oldest mail first, with what a reply needs.
    public static void MailRead(Action<string, object> emit, string id)
    {
        MailReady(); CheckId(id);
        var p = Permit.Consent.Click("Gmail, opened a mail");
        var every = Items(Ask(p, "threads/" + id + "?format=full"), "messages"); if (every.Length == 0) throw new UserError("This mail is empty.");
        string subject = Header(every[0], "Subject"), me = Get("account") ?? ""; if (subject == "") subject = "(no subject)";
        int room = 3000000; // characters of designed mail the window gets at most
        var shownMails = every.Select((m, i) =>
        {
            string html = string.Join("\n", Parts(Sub(m, "payload")).Where(x => string.IsNullOrEmpty(Field(x, "filename") as string) && Field(x, "mimeType") as string == "text/html").Select(PartText)); if (html.Length > room) html = ""; room -= html.Length;
            return new { name = string.Equals(Address(Header(m, "From")), me, StringComparison.OrdinalIgnoreCase) ? "me" : Person(Header(m, "From")), address = Address(Header(m, "From")), to = Header(m, "To"), cc = Header(m, "Cc"), date = When(m), text = MailText(m, i > 0), html = html,
                draft = Labels(m).Contains("DRAFT"), unread = Labels(m).Contains("UNREAD"), attached = Attached(m) };
        }).ToArray();
        var all = every.Where(m => !Labels(m).Contains("DRAFT")).ToArray(); // a draft is not part of what others wrote
        if (all.Length == 0) { emit("mail", new { messages = shownMails }); return; }
        var sb = new StringBuilder("Subject: " + subject + "\n");
        for (int i = 0; i < all.Length; i++)
        {
            var m = all[i]; DateTime when = DateTime.Parse(When(m), null, DateTimeStyles.RoundtripKind).ToLocalTime(); string body = MailText(m, i > 0);
            sb.Append("\nFrom: " + (me != "" && string.Equals(Address(Header(m, "From")), me, StringComparison.OrdinalIgnoreCase) ? "the user (me)" : Header(m, "From")) + "\nTo: " + Header(m, "To") + (Header(m, "Cc") == "" ? "" : "\nCc: " + Header(m, "Cc")) + "\nDate: " + when.ToString("dddd, d MMMM yyyy, HH:mm", CultureInfo.InvariantCulture) + "\n\n" + (body == "" ? "(no text)" : body) + "\n");
            foreach (var f in Attached(m)) sb.Append("Attachment: " + f.name + "\n");
            if (i < all.Length - 1) sb.Append("\n----------\n");
        }
        // Long conversations: the newest mails matter most, and the model has to see them in one piece.
        string shown = sb.ToString().Trim(), note = all.Length == 1 ? "From Gmail" : all.Length + " mails from Gmail"; const int Most = 12000;
        if (shown.Length > Most)
        {
            var mails = Regex.Split(shown, @"\n----------\n"); string kept = mails[mails.Length - 1]; int used = 1;
            if (kept.Length > Most) kept = kept.Substring(0, Most) + "\n[The rest of this mail was left out]";
            while (used < mails.Length && kept.Length + mails[mails.Length - 1 - used].Length < Most) kept = mails[mails.Length - 1 - used++] + "\n----------\n" + kept;
            shown = (used < mails.Length ? "Subject: " + subject + "\n[The " + (mails.Length - used) + " oldest mails were left out]\n" : "") + kept.Trim(); note += ", only the newest part";
        }
        // A reply goes to the last person who wrote, or to the same people again if that was the user.
        var other = all.LastOrDefault(m => !string.Equals(Address(Header(m, "From")), me, StringComparison.OrdinalIgnoreCase)); var end = all[all.Length - 1];
        string to = other == null ? Address(Header(end, "To")) : Address(Header(other, "Reply-To") != "" ? Header(other, "Reply-To") : Header(other, "From"));
        string last = Header(end, "Message-ID"), refs = (Header(end, "References") + " " + last).Trim();
        emit("mail", new { name = "Mail: " + subject, text = shown, note = note, messages = shownMails, mail = new { thread = id, who = other == null ? Person(Header(end, "To")) : Person(Header(other, "From")), to = to, subject = subject, last = last, refs = refs } });
    }

    static byte[] Attachment(string mail, string part, string name)
    {
        MailReady(); CheckId(mail);
        var p = Permit.Consent.Click("Gmail, opened an attachment");
        // Google gives attachments a new number on every call, so it is looked up freshly.
        var x = Parts(Sub(Parse(Call(p, "GET", Mail + "messages/" + mail + "?format=full", null, null)), "payload")).FirstOrDefault(y => Field(y, "partId") as string == part && Field(y, "filename") as string == name);
        string id = x == null ? null : Field(Sub(x, "body"), "attachmentId") as string; if (id == null) throw new UserError("This attachment is no longer there.");
        return Unbase((string)Parse(Call(p, "GET", Mail + "messages/" + mail + "/attachments/" + id, null, null))["data"]);
    }

    public static void MailAttachment(Action<string, object> emit, string mail, string part, string name)
    {
        byte[] b = Attachment(mail, part, name); string note;
        if (Pictures.Is(name)) { emit("file", Pictures.Attach(name, b)); return; }
        string text = Files.Read(name, b, out note); emit("file", new { name = name, text = text, note = note == "" ? "From Gmail" : note });
    }

    public static byte[] MailDownload(string mail, string part, string name, out string saveAs) { byte[] b = Attachment(mail, part, name); saveAs = Safe(name); if (saveAs == "") saveAs = "Attachment"; return b; }

    // ---------- drafts ----------

    static string Encoded(string s)
    {
        if (Regex.IsMatch(s, @"^[\x20-\x7e]*$") && !s.Contains("=?")) return s;
        var words = new List<string>(); var part = new StringBuilder(); // mail headers only allow short encoded pieces
        var e = StringInfo.GetTextElementEnumerator(s);
        while (e.MoveNext()) { if (Encoding.UTF8.GetByteCount(part.ToString() + e.GetTextElement()) > 42) { words.Add(part.ToString()); part.Clear(); } part.Append(e.GetTextElement()); }
        words.Add(part.ToString());
        return string.Join("\r\n ", words.Select(w => "=?UTF-8?B?" + Convert.ToBase64String(Encoding.UTF8.GetBytes(w)) + "?="));
    }
    static string Line(string s) { return Regex.Replace(s ?? "", @"[\x00-\x1f\x7f]+", " ").Trim(); }

    public static void MailDraft(Action<string, object> emit, string text, string title, Dictionary<string, object> reply, bool compose, string wanted)
    {
        MailReady(); text = text.Trim();
        string to = "", subject = Line(title), last = "", refs = "", thread = null;
        var own = Regex.Match(text, @"^\W{0,4}(Subject|Betreff|Oggetto|Objet)\W{0,3}:\W{0,3}([^\n]+)\n+", RegexOptions.IgnoreCase); // the model often starts with a subject line
        if (own.Success && !compose) { subject = Line(own.Groups[2].Value.Trim(' ', '*')); text = text.Substring(own.Length).Trim(); }
        if (reply != null)
        {
            thread = reply["thread"] as string; CheckId(thread); to = Address(Line(reply["to"] as string)); last = Line(reply["last"] as string); refs = Line(reply["refs"] as string);
            subject = Line(reply["subject"] as string); if (!Regex.IsMatch(subject, @"^(re|aw|antw|r)\s*:", RegexOptions.IgnoreCase)) subject = "Re: " + subject; // Gmail needs the same subject to keep the conversation together
            if (!Regex.IsMatch(last, @"^<[^<>\s]+>$")) last = refs = "";
        }
        if (compose) // written by the user in the mail window, who can see and change the receiver
        {
            wanted = Line(wanted); to = string.Join(", ", Regex.Matches(wanted, @"[^\s<>,;:""]+@[^\s<>,;:""]+\.[^\s<>,;:""]+").Cast<Match>().Select(m => m.Value));
            if (to == "" && wanted != "") throw new UserError("Please write a complete email address in the field \"To\", or leave it empty.");
        }
        else text = Regex.Replace(Regex.Replace(text, @"^#{1,6}\s+", "", RegexOptions.Multiline), @"\*\*([^*]+)\*\*", "$1"); // mail is plain text
        var p = compose ? Permit.Consent.Click("Gmail, saved a draft") : Permit.Consent.Ask(emit, reply == null ? "Save this text as a draft in your Gmail?" : "Save this as a draft reply in your Gmail?", "Gmail, drafts folder",
            "The text (" + text.Length.ToString("N0") + " characters) is sent to Google and stored as a draft. No mail is sent: you check it in Gmail and send it yourself.", new[] { "To: " + (to == "" ? "(you fill this in later)" : to), "Subject: " + subject }, false);
        string mime = (to == "" ? "" : "To: " + to + "\r\n") + "Subject: " + Encoded(subject) + "\r\n" + (last == "" ? "" : "In-Reply-To: " + last + "\r\nReferences: " + refs.Replace("> <", ">\r\n <") + "\r\n")
            + "MIME-Version: 1.0\r\nContent-Type: text/plain; charset=UTF-8\r\nContent-Transfer-Encoding: base64\r\n\r\n" + Convert.ToBase64String(Encoding.UTF8.GetBytes(Regex.Replace(text, "\r?\n", "\r\n")), Base64FormattingOptions.InsertLineBreaks) + "\r\n";
        var message = new Dictionary<string, object> { { "raw", Url64(Encoding.ASCII.GetBytes(mime)) } }; if (thread != null) message["threadId"] = thread;
        Call(p, "POST", Mail + "drafts", "application/json", Encoding.UTF8.GetBytes(Json().Serialize(new { message = message })));
        emit("saved", "https://mail.google.com/mail/#drafts");
    }
}
