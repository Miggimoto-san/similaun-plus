// The gate to the internet. Every function that goes online needs a Permit,
// and only this file can create one: after the user clicked "Allow", for a message sent with the Web button switched on, or for a button press.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

class UserError : Exception { public UserError(string m) : base(m) { } }

class Permit
{
    public readonly string[] Items;
    Permit(string[] items) { Items = items; }

    class Ticket { public readonly ManualResetEvent Done = new ManualResetEvent(false); public bool Allow; public string[] Items; }

    public static class Consent
    {
        static readonly ConcurrentDictionary<string, Ticket> open = new ConcurrentDictionary<string, Ticket>();
        static readonly object logLock = new object();
        public static string LogFile;

        // The user switched the Web button on: that is the permission for a web search, without further questions.
        public static Permit WebButton() { return new Permit(new string[0]); }

        // The user pressed a button in Similaun+ that does exactly this.
        public static Permit Click(string log) { Log("CLICKED  " + log); return new Permit(new string[0]); }

        // Shows the question and waits. Closing the window, pressing Stop or ten minutes without an answer all mean no.
        public static Permit Ask(Action<string, object> emit, string title, string to, string note, string[] items, bool editable)
        {
            string id = Guid.NewGuid().ToString("N");
            var t = new Ticket { Items = items };
            open[id] = t;
            try
            {
                emit("consent", new { id = id, title = title, to = to, note = note, items = items, editable = editable });
                for (int i = 0; !t.Done.WaitOne(3000); i++)
                {
                    if (i >= 200) throw new UserError("No answer to the permission question, so nothing was sent.");
                    emit("wait", null); // fails when the window is gone
                }
            }
            finally { Ticket x; open.TryRemove(id, out x); }
            var final = editable ? (t.Items ?? new string[0]).Select(s => (s ?? "").Trim()).Where(s => s.Length > 0).Take(items.Length).ToArray() : items;
            bool ok = t.Allow && (final.Length > 0 || !editable);
            Log((ok ? "ALLOWED  " : "DECLINED ") + to + ": " + string.Join(" | ", final));
            if (!ok) throw new UserError("You did not allow it, so nothing was sent.");
            return new Permit(final);
        }

        public static void Answer(string id, bool allow, string[] items)
        {
            Ticket t;
            if (id == null || !open.TryGetValue(id, out t)) return;
            t.Allow = allow; if (items != null) t.Items = items;
            t.Done.Set();
        }

        public static void Log(string line)
        {
            lock (logLock) try { File.AppendAllText(LogFile, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss  ") + line.Replace('\n', ' ').Replace('\r', ' ') + "\r\n", Encoding.UTF8); } catch { }
        }

        public static string[] ReadLog()
        {
            lock (logLock) try { return File.ReadAllLines(LogFile, Encoding.UTF8).Reverse().Take(200).ToArray(); } catch { return new string[0]; }
        }
    }
}
