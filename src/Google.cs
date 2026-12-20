// Optional connection to the user's own Google account (Drive/Docs, Photos and, in Gmail.cs, mail).
// Uses Google's official sign-in in the normal browser; Similaun+ never sees the password.
// Every call needs a Permit, and nothing runs while the switch is off. Finding and opening files needs no
// question while it is on; Similaun+ still asks before it sends anything to Google.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

static partial class Google
{
    const string Scopes = "https://www.googleapis.com/auth/drive.readonly https://www.googleapis.com/auth/drive.file "
        + "https://www.googleapis.com/auth/photospicker.mediaitems.readonly https://www.googleapis.com/auth/photoslibrary.appendonly "
        + "https://www.googleapis.com/auth/gmail.readonly https://www.googleapis.com/auth/gmail.compose https://www.googleapis.com/auth/gmail.modify";
    const string Apps = "application/vnd.google-apps.", DocType = Apps + "document", Office = "application/vnd.openxmlformats-officedocument.";
    static readonly string[] Setup = {
        "https://console.cloud.google.com/projectcreate",
        "https://console.cloud.google.com/flows/enableapi?apiid=drive.googleapis.com,photospicker.googleapis.com,photoslibrary.googleapis.com,gmail.googleapis.com",
        "https://console.cloud.google.com/auth/overview", "https://console.cloud.google.com/auth/clients", "https://console.cloud.google.com/auth/audience",
        "https://console.cloud.google.com/flows/enableapi?apiid=gmail.googleapis.com" };

    static string file; static readonly object gate = new object();
    static Dictionary<string, object> state = new Dictionary<string, object>(); // client_id, secret, refresh (both encrypted), enabled
    static string access; static DateTime accessUntil; static readonly object renew = new object();
    static string redirect, waitState, gotCode; static readonly ManualResetEvent codeReady = new ManualResetEvent(false);
    public static string TestHost; // automated tests send every call to a stand-in server on this computer

    static JavaScriptSerializer Json() { return new JavaScriptSerializer { MaxJsonLength = int.MaxValue }; }
    static string Get(string k) { object v; return state.TryGetValue(k, out v) ? v as string : null; }
    static bool Enabled { get { object v; return state.TryGetValue("enabled", out v) && true.Equals(v); } }
    static string Lock(string s) { return Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(s), null, DataProtectionScope.CurrentUser)); }
    static string Unlock(string s) { return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(s), null, DataProtectionScope.CurrentUser)); }
    static void Save() { File.WriteAllText(file, Json().Serialize(state)); }

    public static void Start(string path, int port)
    {
        file = path; redirect = "http://localhost:" + port + "/google/callback";
        try { state = (Dictionary<string, object>)Json().DeserializeObject(File.ReadAllText(path)); } catch { }
    }

    public static object State() { lock (gate) return new { configured = Get("client_id") != null, connected = Get("refresh") != null, enabled = Enabled, mail = MailAllowed, mailEdit = MailEdit, account = Get("account"), until = Get("until") }; }

    public static void OpenSetup(int step)
    {
        Permit.Consent.Click("Google setup page: " + Setup[step]);
        if (TestHost == null) Process.Start(new ProcessStartInfo(Setup[step]) { UseShellExecute = true });
    }

    // Takes the newest access file from the Downloads folder, so nobody has to look for it.
    public static void FindFile()
    {
        string folder = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Shell Folders", "{374DE290-123F-4565-9164-39C4925E467B}", null) as string
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        if (TestHost != null) folder = Path.GetDirectoryName(file);
        var found = Directory.Exists(folder) ? new DirectoryInfo(folder).GetFiles("client_secret*.json").OrderByDescending(f => f.LastWriteTimeUtc).FirstOrDefault() : null;
        if (found == null) throw new UserError("No access file was found in your Downloads folder. Please do step 4 first and press \"Download JSON\" there.");
        Configure(File.ReadAllText(found.FullName));
    }

    public static void Configure(string json)
    {
        try
        {
            var d = (Dictionary<string, object>)Json().DeserializeObject(json); object inner;
            if (!d.TryGetValue("installed", out inner)) throw new Exception();
            var c = (Dictionary<string, object>)inner;
            string id = (string)c["client_id"], secret = (string)c["client_secret"];
            if (!id.EndsWith(".apps.googleusercontent.com")) throw new Exception();
            lock (gate) { state = new Dictionary<string, object> { { "client_id", id }, { "secret", Lock(secret) }, { "enabled", false } }; access = null; Save(); }
        }
        catch { throw new UserError("This is not the right file. Please choose the JSON file that Google offers after you create an OAuth client of type \"Desktop app\"."); }
    }

    public static void Switch(bool on) { lock (gate) { if (Get("refresh") == null) throw new UserError("Google is not connected yet."); state["enabled"] = on; access = null; Save(); } }

    // ---------- signing in ----------

    static string Url64(byte[] b) { return Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_'); }
    static string Random() { var b = new byte[32]; using (var r = RandomNumberGenerator.Create()) r.GetBytes(b); return Url64(b); }
    static string Form(params string[] kv) { return string.Join("&", Enumerable.Range(0, kv.Length / 2).Select(i => kv[2 * i] + "=" + Uri.EscapeDataString(kv[2 * i + 1]))); }

    public static void Connect(Action<string, object> emit)
    {
        if (Get("client_id") == null) throw new UserError("Please add your Google access file first.");
        var p = Permit.Consent.Click("Google sign-in (accounts.google.com)");
        string verifier = Random(), st = Random(), challenge;
        using (var sha = SHA256.Create()) challenge = Url64(sha.ComputeHash(Encoding.ASCII.GetBytes(verifier)));
        gotCode = null; codeReady.Reset(); waitState = st;
        string url = "https://accounts.google.com/o/oauth2/v2/auth?" + Form("client_id", Get("client_id"), "redirect_uri", redirect, "response_type", "code", "scope", Scopes, "code_challenge", challenge, "code_challenge_method", "S256", "state", st, "access_type", "offline", "prompt", "consent");
        if (TestHost == null) Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); else emit("testurl", url);
        emit("status", "Waiting for you to sign in in your browser");
        for (int i = 0; !codeReady.WaitOne(2000); i++) { if (i > 150) { waitState = null; throw new UserError("The Google sign-in was not finished in time."); } emit("wait", null); }
        waitState = null;
        if (gotCode == null) throw new UserError("Google sign-in was cancelled.");
        var d = Token(p, Form("code", gotCode, "client_id", Get("client_id"), "client_secret", Unlock(Get("secret")), "redirect_uri", redirect, "grant_type", "authorization_code", "code_verifier", verifier));
        object refresh; if (!d.TryGetValue("refresh_token", out refresh)) throw new UserError("Google did not allow a lasting connection. Please try again.");
        object granted; if (d.TryGetValue("scope", out granted) && !((string)granted).Contains("drive.readonly")) throw new UserError("Google was not allowed to show your files. Please connect again and tick all the boxes on Google's page.");
        object seconds; d.TryGetValue("refresh_token_expires_in", out seconds);
        lock (gate)
        {
            state["refresh"] = Lock((string)refresh); state["enabled"] = true; state["since"] = DateTime.UtcNow.ToString("o"); state["scopes"] = granted as string ?? Scopes; state.Remove("account");
            if (seconds == null) state.Remove("until"); else state["until"] = DateTime.UtcNow.AddSeconds(Convert.ToDouble(seconds)).ToString("o");
            Save();
        }
        // The first real call also shows whether the Google services are switched on.
        object user; if (!Parse(Call(p, "GET", "https://www.googleapis.com/drive/v3/about?fields=user(emailAddress)", null, null)).TryGetValue("user", out user)) return;
        lock (gate) { state["account"] = ((Dictionary<string, object>)user)["emailAddress"]; Save(); }
    }

    public static string Callback(System.Collections.Specialized.NameValueCollection q)
    {
        if (waitState == null || q["state"] != waitState) return "This sign-in is no longer valid. Please start again in Similaun+.";
        gotCode = q["code"]; codeReady.Set();
        return gotCode != null ? "Similaun+ is connected. You can close this tab." : "The sign-in was cancelled. You can close this tab.";
    }

    public static void Disconnect(Action<string, object> emit)
    {
        string refresh = null;
        lock (gate) { if (Get("refresh") != null) refresh = Unlock(Get("refresh")); state.Remove("refresh"); state.Remove("account"); state.Remove("until"); state.Remove("scopes"); state["enabled"] = false; access = null; Save(); }
        if (refresh == null) return;
        emit("status", "Disconnected on this computer");
        var p = Permit.Consent.Ask(emit, "Also tell Google to cancel the access?", "Google (oauth2.googleapis.com)", "Similaun+ has already deleted its access from this computer. This step also cancels it at Google.", new[] { "Cancel Similaun+'s access" }, false);
        Http(p, "POST", "https://oauth2.googleapis.com/revoke", "application/x-www-form-urlencoded", Encoding.ASCII.GetBytes(Form("token", refresh)), null, null);
    }

    static Dictionary<string, object> Token(Permit p, string form)
    {
        var d = Parse(Http(p, "POST", "https://oauth2.googleapis.com/token", "application/x-www-form-urlencoded", Encoding.ASCII.GetBytes(form), null, null));
        lock (gate) { access = (string)d["access_token"]; accessUntil = DateTime.UtcNow.AddSeconds(Convert.ToInt32(d["expires_in"]) - 60); }
        return d;
    }

    // ---------- calls ----------

    static Dictionary<string, object> Parse(byte[] b) { return (Dictionary<string, object>)Json().DeserializeObject(Encoding.UTF8.GetString(b)); }

    static void Ready()
    {
        if (Get("refresh") == null) throw new UserError("Google is not connected yet.");
        if (!Enabled) throw new UserError("Google is switched off. Switch it on first.");
    }

    static byte[] Call(Permit p, string method, string url, string type, byte[] body, params string[] headers)
    {
        Ready(); // checked before every single call, so the switch works at once
        lock (renew) if (access == null || DateTime.UtcNow > accessUntil)
            Token(p, Form("refresh_token", Unlock(Get("refresh")), "client_id", Get("client_id"), "client_secret", Unlock(Get("secret")), "grant_type", "refresh_token"));
        return Http(p, method, url, type, body, access, headers);
    }

    static byte[] Http(Permit p, string method, string url, string type, byte[] body, string bearer, string[] headers)
    {
        if (p == null) throw new InvalidOperationException("No permission");
        var u = new Uri(url);
        if (u.Scheme != "https" || !Regex.IsMatch(u.Host, @"(^|\.)(googleapis\.com|googleusercontent\.com)$")) throw new Exception("Not a Google address");
        var r = (HttpWebRequest)WebRequest.Create(TestHost == null ? url : TestHost + "/" + u.Host + u.PathAndQuery);
        r.Method = method; r.Timeout = 60000; r.ReadWriteTimeout = 60000; r.AllowAutoRedirect = false; r.UserAgent = "Similaun+/0.9";
        if (bearer != null) r.Headers["Authorization"] = "Bearer " + bearer;
        for (int i = 0; headers != null && i + 1 < headers.Length; i += 2) r.Headers[headers[i]] = headers[i + 1];
        try
        {
            if (body != null) { r.ContentType = type; r.ContentLength = body.Length; using (var s = r.GetRequestStream()) s.Write(body, 0, body.Length); }
            else if (method == "POST") r.ContentLength = 0;
            using (var resp = r.GetResponse()) using (var s = resp.GetResponseStream()) using (var m = new MemoryStream()) { s.CopyTo(m); return m.ToArray(); }
        }
        catch (WebException ex)
        {
            var h = ex.Response as HttpWebResponse;
            if (h == null) throw new UserError("Google could not be reached. Check your internet connection.");
            string text; using (var rd = new StreamReader(h.GetResponseStream())) text = rd.ReadToEnd();
            if (text.Contains("invalid_grant")) { lock (gate) { state.Remove("refresh"); state["enabled"] = false; access = null; Save(); }
                DateTime since; bool testing = DateTime.TryParse(Get("since"), null, System.Globalization.DateTimeStyles.RoundtripKind, out since) && Math.Abs((DateTime.UtcNow - since).TotalDays - 7.5) < 1;
                throw new UserError(testing ? "Google ended the connection after seven days. That happens while your access is set to \"Testing\": press \"Publish app\" on Google's Audience page, then connect again." : "Google has ended the connection. Please connect again.");
            }
            if (Regex.IsMatch(text, "SERVICE_DISABLED|accessNotConfigured")) throw new UserError("One of the Google services is still switched off. Open step 2 of the setup, switch the services on, wait a few minutes and try again.");
            if (text.Contains("ACCESS_TOKEN_SCOPE_INSUFFICIENT")) throw new UserError("Google has not allowed this yet. Please sign in again and tick all the boxes.");
            var m = Regex.Match(text, @"""(?:message|error_description)""\s*:\s*""([^""]+)""");
            throw new UserError("Google refused this (" + (int)h.StatusCode + (m.Success ? ": " + m.Groups[1].Value : "") + ").");
        }
    }

    static readonly Dictionary<string, string> Kinds = new Dictionary<string, string> {
        { "docs", DocType + "|" + Office + "wordprocessingml.document|application/vnd.oasis.opendocument.text|application/rtf|text/plain|text/markdown" },
        { "sheets", Apps + "spreadsheet|" + Office + "spreadsheetml.sheet|text/csv" },
        { "slides", Apps + "presentation|" + Office + "presentationml.presentation" }, { "pdf", "application/pdf" } };

    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> thumbs = new System.Collections.Concurrent.ConcurrentDictionary<string, string>();
    static Permit viewing; // the last click that showed a list also covers the small previews in it

    static object Field(Dictionary<string, object> d, string k) { object v; return d.TryGetValue(k, out v) ? v : null; }

    // place: "root" or the id of a folder, "recent", "shared" or "starred". With search words, all of Drive is searched.
    public static void List(Action<string, object> emit, string words, string kind, string page, string place, string sort)
    {
        Ready(); words = (words ?? "").Trim(); string types, folder = "mimeType='" + Apps + "folder'", order = null;
        var p = Permit.Consent.Click("Google Drive, list of files with previews" + (words == "" ? "" : ": " + words)); viewing = p;
        string only = kind == "images" ? "mimeType contains 'image/'" : kind != null && Kinds.TryGetValue(kind, out types) ? "(" + string.Join(" or ", types.Split('|').Select(t => "mimeType='" + t + "'")) + ")" : null;
        string q = "trashed=false", safe = words.Replace("\\", "\\\\").Replace("'", "\\'");
        if (words != "") q += " and (name contains '" + safe + "' or fullText contains '" + safe + "')" + (only == null ? "" : " and " + only); // Google does not sort a full-text search
        else if (place == "recent") { q += " and " + (only ?? "not " + folder); order = "recency desc"; }
        else
        {
            if (place == "shared") q += " and sharedWithMe=true";
            else if (place == "starred") q += " and starred=true";
            else { if (!Regex.IsMatch(place ?? "", "^[A-Za-z0-9_-]+$")) throw new UserError("Unknown folder."); q += " and '" + place + "' in parents"; }
            if (only != null) q += " and (" + folder + " or " + only + ")";
            order = sort == "date" ? "folder,modifiedTime desc" : "folder,name_natural";
        }
        var d = Parse(Call(p, "GET", "https://www.googleapis.com/drive/v3/files?" + Form("q", q, "pageSize", "60", "fields", "nextPageToken,files(id,name,mimeType,modifiedTime,size,thumbnailLink,shortcutDetails(targetId,targetMimeType))")
            + (order == null ? "" : "&" + Form("orderBy", order)) + (string.IsNullOrEmpty(page) ? "" : "&" + Form("pageToken", page)), null, null));
        var files = new List<object>();
        foreach (Dictionary<string, object> f in Field(d, "files") as object[] ?? new object[0])
        {
            string id = (string)f["id"], mime = (string)f["mimeType"], link = Field(f, "thumbnailLink") as string; var to = Field(f, "shortcutDetails") as Dictionary<string, object>;
            if (to != null && Field(to, "targetId") != null) { id = (string)to["targetId"]; mime = Field(to, "targetMimeType") as string ?? mime; }
            bool thumb = link != null && Regex.IsMatch(link, @"^https://[a-z0-9.-]+\.googleusercontent\.com/");
            if (thumb) thumbs[id] = link;
            files.Add(new { id = id, name = f["name"], mime = mime, modified = Field(f, "modifiedTime"), size = Field(f, "size"), thumb = thumb });
        }
        emit("docs", new { files = files, next = Field(d, "nextPageToken") });
    }

    public static byte[] Thumb(string id, bool big)
    {
        string link; if (id == null || viewing == null || !thumbs.TryGetValue(id, out link)) return null;
        return Call(viewing, "GET", Regex.Replace(link, @"=s\d+$", big ? "=s1600" : "=s400"), null, null);
    }

    // Google's own formats have no file of their own: they are fetched as Word, Excel, PowerPoint or a picture.
    static byte[] Fetch(Permit p, string id, string mime, ref string ext, bool text)
    {
        if (!Regex.IsMatch(id ?? "", "^[A-Za-z0-9_-]+$")) throw new UserError("Unknown file.");
        string url = "https://www.googleapis.com/drive/v3/files/" + id, type = null;
        if (mime.StartsWith(Apps))
        {
            switch (mime.Substring(Apps.Length))
            {
                case "document": ext = text ? ".txt" : ".docx"; type = text ? "text/plain" : Office + "wordprocessingml.document"; break;
                case "spreadsheet": ext = ".xlsx"; type = Office + "spreadsheetml.sheet"; break;
                case "presentation": ext = text ? ".txt" : ".pptx"; type = text ? "text/plain" : Office + "presentationml.presentation"; break;
                case "drawing": ext = ".png"; type = "image/png"; break;
                default: throw new UserError("Google does not let other programs open this kind of file.");
            }
        }
        return Call(p, "GET", url + (type == null ? "?alt=media" : "/export?mimeType=" + Uri.EscapeDataString(type)), null, null);
    }

    public static void Read(Action<string, object> emit, string id, string name, string mime)
    {
        Ready(); string ext = Path.GetExtension(Safe(name)).ToLowerInvariant(), note, text;
        if (mime.StartsWith("video/") || mime.StartsWith("audio/")) throw new UserError("Similaun+ cannot read films or sound.");
        if (!mime.StartsWith(Apps))
        {
            string known = mime == "application/pdf" ? ".pdf" : mime == "text/csv" ? ".csv" : mime == "text/html" ? ".html" : mime.StartsWith("text/") ? ".txt" : mime == "application/rtf" ? ".rtf" : mime == "application/vnd.oasis.opendocument.text" ? ".odt" : mime == "image/png" ? ".png" : mime.StartsWith("image/") ? ".jpg"
                : mime == Office + "wordprocessingml.document" ? ".docx" : mime == Office + "spreadsheetml.sheet" ? ".xlsx" : mime == Office + "presentationml.presentation" ? ".pptx" : null;
            if (known != null) ext = known;
            else if (ext == "") throw new UserError("Similaun+ cannot read this kind of file, but you can download it.");
        }
        emit("status", "Opening " + name);
        byte[] b = Fetch(Permit.Consent.Click("Google Drive, opened: " + name), id, mime, ref ext, true);
        if (Pictures.Is("file" + ext)) { emit("file", Pictures.Attach(name, b)); return; }
        text = Files.Read("file" + ext, b, out note);
        emit("file", new { name = name, text = text, note = note == "" ? "From Google Drive" : note });
    }

    static string Safe(string name) { return Regex.Replace(name ?? "", "[\\\\/:*?\"<>|\\x00-\\x1f]+", " ").Trim().TrimEnd('.'); }

    public static byte[] Download(string id, string name, string mime, out string saveAs)
    {
        Ready(); string ext = "";
        byte[] b = Fetch(Permit.Consent.Click("Google Drive, downloaded: " + name), id, mime, ref ext, false);
        saveAs = Safe(name); if (saveAs == "") saveAs = "Google file";
        if (!saveAs.EndsWith(ext, StringComparison.OrdinalIgnoreCase)) saveAs += ext;
        return b;
    }

    public static void SaveDoc(Action<string, object> emit, string title, string md)
    {
        Ready();
        var p = Permit.Consent.Ask(emit, "Save this text to your Google Docs?", "Google Drive", "The full text of this answer (" + md.Length.ToString("N0") + " characters) is sent to Google as a new document.", new[] { title }, true);
        string mark = "similaun" + Guid.NewGuid().ToString("N");
        using (var m = new MemoryStream())
        {
            Action<string> w = s => { var b = Encoding.UTF8.GetBytes(s); m.Write(b, 0, b.Length); };
            w("--" + mark + "\r\nContent-Type: application/json; charset=UTF-8\r\n\r\n" + Json().Serialize(new { name = p.Items[0], mimeType = DocType }) + "\r\n--" + mark + "\r\nContent-Type: application/vnd.openxmlformats-officedocument.wordprocessingml.document\r\n\r\n");
            var docx = Files.Docx(md); m.Write(docx, 0, docx.Length); w("\r\n--" + mark + "--");
            var d = Parse(Call(p, "POST", "https://www.googleapis.com/upload/drive/v3/files?uploadType=multipart&fields=id,webViewLink", "multipart/related; boundary=" + mark, m.ToArray()));
            emit("saved", d["webViewLink"]);
        }
    }

    // Google only lets apps read photos that the user picks on Google's own page. Similaun+ keeps copies of them in its album.
    public static void PickPhotos(Action<string, object> emit)
    {
        Ready();
        var p = Permit.Consent.Click("Google Photos, pick pictures");
        const string api = "https://photospicker.googleapis.com/v1/";
        var s = Parse(Call(p, "POST", api + "sessions", "application/json", Encoding.ASCII.GetBytes("{\"pickingConfig\":{\"maxItemCount\":\"200\"}}")));
        string id = (string)s["id"], uri = (string)s["pickerUri"]; object done;
        if (!uri.StartsWith("https://photos.google.com/")) throw new UserError("Google sent an unexpected address.");
        if (TestHost == null) Process.Start(new ProcessStartInfo(uri.TrimEnd('/') + "/autoclose") { UseShellExecute = true });
        emit("status", "Choose your photos on the Google page in your browser, then press Done there");
        for (int i = 0; ; i++)
        {
            Thread.Sleep(TestHost == null ? 3000 : 200); emit("wait", null);
            s = Parse(Call(p, "GET", api + "sessions/" + id, null, null));
            if (s.TryGetValue("mediaItemsSet", out done) && true.Equals(done)) break;
            if (i > 400) throw new UserError("No photos were chosen within 20 minutes.");
        }
        var items = new List<Dictionary<string, object>>(); string page = null;
        do
        {
            var d = Parse(Call(p, "GET", api + "mediaItems?" + Form("pageSize", "100", "sessionId", id) + (page == null ? "" : "&" + Form("pageToken", page)), null, null));
            items.AddRange((Field(d, "mediaItems") as object[] ?? new object[0]).Cast<Dictionary<string, object>>());
            page = Field(d, "nextPageToken") as string;
        } while (!string.IsNullOrEmpty(page) && items.Count < 400);
        int n = 0, added = 0, films = 0, failed = 0;
        foreach (var it in items)
        {
            var f = (Dictionary<string, object>)it["mediaFile"]; n++; string own = Album.Id((string)it["id"]);
            if (!((string)f["mimeType"]).StartsWith("image/")) { films++; continue; }
            emit("status", "Copying photo " + n + " of " + items.Count);
            if (Album.Has(own)) { added++; continue; }
            try { Album.Add(own, Field(f, "filename") as string ?? "Photo", Field(it, "createTime") as string, Call(p, "GET", f["baseUrl"] + "=w3000-h3000", null, null)); added++; }
            catch (UserError) { failed++; }
        }
        try { Call(p, "DELETE", api + "sessions/" + id, null, null); } catch (UserError) { }
        emit("picked", added);
        emit("note", (films > 0 ? films + (films == 1 ? " film was" : " films were") + " left out, because Similaun+ only handles pictures. " : "") + (failed > 0 ? failed + " could not be copied." : ""));
    }

    // One question for the whole set. The ticket is only good for exactly these pictures.
    static string ticket; static Permit sending; static List<string> allowed = new List<string>();

    public static void AskPhotos(Action<string, object> emit, string[] names, long size)
    {
        Ready(); if (names.Length == 0) throw new UserError("No pictures were chosen.");
        var p = Permit.Consent.Ask(emit, names.Length == 1 ? "Send this picture to your Google Photos?" : "Send these " + names.Length + " pictures to your Google Photos?", "Google Photos",
            Math.Max(1, size / 1024).ToString("N0") + " KB are sent to Google. The originals stay on this computer.", names, false);
        lock (gate) { ticket = Guid.NewGuid().ToString("N"); sending = p; allowed = names.ToList(); emit("ticket", ticket); }
    }

    public static void AddPhoto(Action<string, object> emit, string pass, string name, byte[] data)
    {
        Ready(); Permit p;
        lock (gate) { if (ticket == null || pass != ticket || !allowed.Remove(name)) throw new UserError("This picture was not allowed."); p = sending; }
        string ext = Path.GetExtension(name).ToLowerInvariant(), mime = ext == ".png" ? "image/png" : ext == ".gif" ? "image/gif" : ext == ".webp" ? "image/webp" : ext == ".heic" ? "image/heic" : "image/jpeg";
        string token = Encoding.UTF8.GetString(Call(p, "POST", "https://photoslibrary.googleapis.com/v1/uploads", "application/octet-stream", data, "X-Goog-Upload-Content-Type", mime, "X-Goog-Upload-Protocol", "raw"));
        var d = Parse(Call(p, "POST", "https://photoslibrary.googleapis.com/v1/mediaItems:batchCreate", "application/json", Encoding.UTF8.GetBytes(Json().Serialize(new { newMediaItems = new[] { new { simpleMediaItem = new { uploadToken = token, fileName = name } } } }))));
        // Google answers "OK" even when it did not take a picture; the real result is inside.
        var r = (Field(d, "newMediaItemResults") as object[] ?? new object[0]).OfType<Dictionary<string, object>>().FirstOrDefault();
        var status = r == null ? null : Field(r, "status") as Dictionary<string, object>;
        if (r == null || Field(r, "mediaItem") == null) throw new UserError("Google did not accept it" + (status != null && Field(status, "message") != null ? " (" + Field(status, "message") + ")" : ""));
        emit("saved", "https://photos.google.com/");
    }
}
