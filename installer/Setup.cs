// Similaun+ Setup. A small wizard that installs Similaun+ for the current Windows user (no administrator rights).
// Third-party programs and models are not contained: they are downloaded from their publishers, once.
// Switches: /quiet /dir=PATH /lang=en|de|it /template=gpu12|gpu8|gpu4|gpu2|cpu /model=1.5b|8b|14b /layers=N /threads=N /limit=N /context=N
//           /noseeing /nopictures /nodesktop /offline=PATH /stage (only write the patched sources) /uninstall
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Similaun+ Setup")]
[assembly: AssemblyProduct("Similaun+")]
[assembly: AssemblyCompany("Miggimoto-san")]
[assembly: AssemblyCopyright("(c) 2026 Miggimoto-san, MIT License")]
[assembly: AssemblyVersion("0.9.0.0")]

class Options
{
    public string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\SimilaunPlus");
    public string Model = "8b", Offline = "", Template = "gpu8";
    public int Layers = 34, Threads = 8, Limit = 80, Context = 12288, EyeLayers = 28, EyeLayersLong = 22;
    public bool Seeing = true, Pictures = true, Desktop = true, Quiet, Stage, Uninstall;
}

// The same templates as Settings > Performance in the app (Performance.cs).
class Template
{
    public string Id; public int Layers, Context, Eye, EyeLong; public bool Processor, Pictures;
    public static readonly Template[] All = {
        new Template { Id = "gpu12", Layers = 37, Context = 16384, Eye = 37, EyeLong = 30, Pictures = true },
        new Template { Id = "gpu8", Layers = 34, Context = 12288, Eye = 28, EyeLong = 22, Pictures = true },
        new Template { Id = "gpu4", Layers = 16, Context = 8192, Eye = 12, EyeLong = 9 },
        new Template { Id = "gpu2", Layers = 6, Context = 8192, Eye = 4, EyeLong = 3, Processor = true },
        new Template { Id = "cpu", Layers = 0, Context = 8192, Eye = 0, EyeLong = 0, Processor = true } };

    public void Apply(Options o, Hardware h)
    {
        int n = Environment.ProcessorCount;
        o.Template = Id; o.Layers = Layers; o.Context = Context; o.EyeLayers = Eye; o.EyeLayersLong = EyeLong; o.Limit = 80;
        o.Threads = Processor ? Math.Max(2, Math.Min(12, n - 2)) : Math.Max(2, Math.Min(8, n / 2));
        o.Model = Processor && h.RamGb > 0 && h.RamGb < 16 ? "1.5b" : "8b";
        o.Pictures = Pictures && h.Gpu != "";
        o.Seeing = !Processor && (h.RamGb >= 16 || h.VramMb >= 7500);
    }
}

class Hardware
{
    public string Gpu = ""; public int VramMb, RamGb;

    [StructLayout(LayoutKind.Sequential)]
    struct MemoryStatus { public uint Length, Load; public ulong Total, Free, a, b, c, d, e; }
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MemoryStatus m);

    public static Hardware Detect()
    {
        var h = new Hardware();
        try { var m = new MemoryStatus { Length = (uint)Marshal.SizeOf(typeof(MemoryStatus)) }; if (GlobalMemoryStatusEx(ref m)) h.RamGb = (int)Math.Round(m.Total / 1073741824.0); } catch { }
        try
        {
            string exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "nvidia-smi.exe");
            var p = Process.Start(new ProcessStartInfo(File.Exists(exe) ? exe : "nvidia-smi", "--query-gpu=name,memory.total --format=csv,noheader,nounits") { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true });
            string line = p.StandardOutput.ReadLine(); p.WaitForExit(5000);
            var parts = line.Split(','); h.Gpu = parts[0].Trim(); h.VramMb = int.Parse(parts[1].Trim());
        }
        catch { }
        return h;
    }

    public string Recommended()
    {
        return VramMb >= 11000 ? "gpu12" : VramMb >= 7000 ? "gpu8" : VramMb >= 3500 ? "gpu4" : VramMb >= 1500 ? "gpu2" : "cpu";
    }

    public void Recommend(Options o) { Template.All.First(t => t.Id == Recommended()).Apply(o, this); }
}

static class T
{
    public static int Lang; // 0 English, 1 German, 2 Italian
    static readonly Dictionary<string, string[]> S = new Dictionary<string, string[]>();
    static void A(string k, string en, string de, string it) { S[k] = new[] { en, de, it }; }
    public static string S_(string k) { return S[k][Lang]; }
    static T()
    {
        A("welcome", "Welcome to Similaun+", "Willkommen bei Similaun+", "Benvenuto in Similaun+");
        A("welcomeText", "Your own writing, translation and picture assistant. It runs on this computer.\r\n\r\nSetup checks your computer and downloads the parts once. After that, Similaun+ works without internet.",
            "Dein eigener Assistent zum Schreiben, Übersetzen und für Bilder. Er läuft auf diesem Computer.\r\n\r\nSetup prüft deinen Computer und lädt die Bausteine einmalig herunter. Danach funktioniert Similaun+ ohne Internet.",
            "Il tuo assistente per scrivere, tradurre e creare immagini. Gira su questo computer.\r\n\r\nSetup controlla il computer e scarica i componenti una volta sola. Poi Similaun+ funziona senza internet.");
        A("hobby", "Similaun+ is and will stay a spare-time project. There is no active support, but feedback for future updates is always welcome.",
            "Similaun+ ist und bleibt ein Freizeitprojekt. Es gibt keinen aktiven Support, aber Feedback für künftige Updates ist jederzeit willkommen.",
            "Similaun+ è e resterà un progetto del tempo libero. Non c'è supporto attivo, ma il feedback per i prossimi aggiornamenti è sempre benvenuto.");
        A("language", "Language", "Sprache", "Lingua");
        A("check", "Your computer", "Dein Computer", "Il tuo computer");
        A("ram", "Memory", "Arbeitsspeicher", "Memoria");
        A("gpu", "Graphics card", "Grafikkarte", "Scheda grafica");
        A("nogpu", "No NVIDIA card found. Text works, but slowly. Picture creation is switched off.", "Keine NVIDIA-Karte gefunden. Text funktioniert, aber langsam. Bilderzeugung ist ausgeschaltet.", "Nessuna scheda NVIDIA. Il testo funziona, ma lentamente. La creazione di immagini è disattivata.");
        A("present", "already installed", "bereits installiert", "già installato");
        A("willInstall", "will be installed", "wird installiert", "verrà installato");
        A("parts", "Choose your parts", "Bausteine wählen", "Scegli i componenti");
        A("core", "Writing and translating (always included)", "Schreiben und Übersetzen (immer dabei)", "Scrivere e tradurre (sempre incluso)");
        A("seeing", "Understanding pictures (6.2 GB)", "Bilder verstehen (6,2 GB)", "Capire le immagini (6,2 GB)");
        A("pictures", "Creating and editing pictures (about 8.2 GB, NVIDIA only)", "Bilder erzeugen und ändern (ca. 8,2 GB, nur NVIDIA)", "Creare e modificare immagini (circa 8,2 GB, solo NVIDIA)");
        A("desktop", "Desktop shortcut", "Desktop-Verknüpfung", "Collegamento sul desktop");
        A("google", "Web search and Google (Drive, Gmail, Photos) are built in and stay off until you allow them.", "Websuche und Google (Drive, Gmail, Fotos) sind eingebaut und bleiben aus, bis du sie erlaubst.", "Ricerca web e Google (Drive, Gmail, Foto) sono inclusi e restano spenti finché non li autorizzi.");
        A("perf", "Performance", "Leistung", "Prestazioni");
        A("perfText", "Choose the template that fits your computer. The recommended one is already selected.", "Wähle die Vorlage, die zu deinem Computer passt. Die empfohlene ist schon ausgewählt.", "Scegli il modello adatto al tuo computer. Quello consigliato è già selezionato.");
        A("t_gpu12", "NVIDIA, 12 GB or more", "NVIDIA mit 12 GB oder mehr", "NVIDIA con 12 GB o più");
        A("h_gpu12", "The whole model on the graphics card. Fastest.", "Das ganze Modell auf der Grafikkarte. Am schnellsten.", "Tutto il modello sulla scheda grafica. Il più veloce.");
        A("t_gpu8", "NVIDIA, 8 GB (for example RTX 4060 or 4070)", "NVIDIA mit 8 GB (z. B. RTX 4060 oder 4070)", "NVIDIA con 8 GB (ad es. RTX 4060 o 4070)");
        A("h_gpu8", "Most of the model on the graphics card.", "Der Großteil des Modells auf der Grafikkarte.", "Gran parte del modello sulla scheda grafica.");
        A("t_gpu4", "Graphics card with 4 to 6 GB", "Grafikkarte mit 4 bis 6 GB", "Scheda grafica da 4 a 6 GB");
        A("h_gpu4", "Part on the graphics card, the rest on the processor. No picture creation.", "Teils auf der Grafikkarte, der Rest auf dem Prozessor. Ohne Bilderzeugung.", "In parte sulla scheda grafica, il resto sul processore. Senza creazione di immagini.");
        A("t_gpu2", "Graphics card with 2 GB", "Grafikkarte mit 2 GB", "Scheda grafica da 2 GB");
        A("h_gpu2", "Mostly on the processor. Answers take longer.", "Vor allem auf dem Prozessor. Antworten dauern länger.", "Soprattutto sul processore. Le risposte richiedono più tempo.");
        A("t_cpu", "No graphics card of its own", "Ohne eigene Grafikkarte", "Senza scheda grafica dedicata");
        A("h_cpu", "Everything on the processor. Slow, but it works.", "Alles auf dem Prozessor. Langsam, aber es funktioniert.", "Tutto sul processore. Lento, ma funziona.");
        A("t_custom", "Your own settings", "Eigene Einstellungen", "Impostazioni personali");
        A("recommended", "recommended", "empfohlen", "consigliato");
        A("later", "You can change this later in Similaun+: Settings > Performance.", "Das kannst du später in Similaun+ ändern: Settings > Performance.", "Puoi cambiarlo più tardi in Similaun+: Settings > Performance.");
        A("details", "Fine-tuning", "Feineinstellungen", "Regolazioni fini");
        A("detailsNote", "Only change these if you know what they do. The template has already set them.", "Nur ändern, wenn du weißt, was sie bewirken. Die Vorlage hat sie schon gesetzt.", "Modificali solo se sai cosa fanno. Il modello li ha già impostati.");
        A("ok", "OK", "OK", "OK");
        A("s_prepare", "Preparing Similaun+", "Similaun+ wird vorbereitet", "Preparazione di Similaun+");
        A("s_google", "Installing Google Chrome", "Google Chrome wird installiert", "Installazione di Google Chrome");
        A("s_ollama", "Installing Ollama, the program that runs the model", "Ollama wird installiert, das Programm für das Modell", "Installazione di Ollama, il programma che esegue il modello");
        A("s_text", "Downloading the writing model. This is the longest step.", "Das Schreibmodell wird geladen. Das ist der längste Schritt.", "Download del modello di scrittura. È il passo più lungo.");
        A("s_seeing", "Downloading the model that understands pictures", "Das Modell zum Verstehen von Bildern wird geladen", "Download del modello che capisce le immagini");
        A("s_pictures", "Downloading the picture creator", "Der Bildgenerator wird geladen", "Download del generatore di immagini");
        A("s_finish", "Finishing: building the app and the shortcuts", "Fertigstellen: App und Verknüpfungen", "Completamento: app e collegamenti");
        A("keepOpen", "Please keep this window open. You can go on using your computer.", "Lass dieses Fenster bitte offen. Du kannst deinen Computer weiter benutzen.", "Lascia aperta questa finestra. Puoi continuare a usare il computer.");
        A("showLog", "Show details", "Details anzeigen", "Mostra dettagli");
        A("duration", "Depending on your internet connection, the installation takes about 15 to 35 minutes. You can go on using your computer meanwhile.",
            "Je nach Internetverbindung dauert die Installation etwa 15 bis 35 Minuten. Du kannst deinen Computer in der Zeit weiter benutzen.",
            "A seconda della connessione internet, l'installazione dura circa da 15 a 35 minuti. Nel frattempo puoi continuare a usare il computer.");
        A("overall", "Overall", "Gesamt", "Totale");
        A("eta_calc", "Working out the remaining time …", "Die Restzeit wird berechnet …", "Calcolo del tempo rimanente …");
        A("eta_min", "About {0} minutes left", "Noch etwa {0} Minuten", "Ancora circa {0} minuti");
        A("eta_one", "About one minute left", "Noch etwa eine Minute", "Ancora circa un minuto");
        A("eta_end", "Almost done", "Gleich geschafft", "Quasi fatto");
        A("tip", "Good to know", "Gut zu wissen", "Buono a sapersi");
        A("tip1", "The first answer after each start takes up to a minute: the model is loading. After that it is quicker.", "Die erste Antwort nach jedem Start dauert bis zu einer Minute, weil das Modell lädt. Danach geht es schneller.", "La prima risposta dopo ogni avvio richiede fino a un minuto, perché il modello si carica. Poi è più veloce.");
        A("tip2", "Web is off when you start: everything stays on your computer.", "Web ist beim Start aus: Alles bleibt auf deinem Computer.", "All'avvio il web è spento: tutto resta sul tuo computer.");
        A("tip3", "Similaun+ uses at most 80 % of your computer, so you can keep working while it writes.", "Similaun+ nutzt höchstens 80 % deines Computers. Du kannst also weiterarbeiten, während es schreibt.", "Similaun+ usa al massimo l'80 % del computer, così puoi continuare a lavorare mentre scrive.");
        A("tip4", "On the first start, a short tour shows you the seven most important places.", "Beim ersten Start zeigt dir eine kurze Tour die sieben wichtigsten Stellen.", "Al primo avvio un breve tour ti mostra i sette punti più importanti.");
        A("tip5", "Under \"About me\" you will find an example text. Fill it in, and Similaun+ writes more like you.", "Unter „About me“ findest du einen Beispieltext. Füll ihn aus, dann schreibt Similaun+ mehr wie du.", "In \"About me\" trovi un testo di esempio. Compilalo e Similaun+ scriverà più come te.");
        A("tip6", "Everything is downloaded once, from the original publishers. After that, Similaun+ works without internet.", "Alles wird einmalig von den ursprünglichen Herausgebern geladen. Danach läuft Similaun+ ohne Internet.", "Tutto viene scaricato una sola volta dagli editori originali. Poi Similaun+ funziona senza internet.");
        A("what_core", "Writing and translating", "Schreiben und Übersetzen", "Scrivere e tradurre");
        A("what_seeing", "understanding pictures", "Bilder verstehen", "capire le immagini");
        A("what_pictures", "creating pictures", "Bilder erzeugen", "creare immagini");
        A("alsoNeeded", "If missing, Setup also installs Google Chrome (the app's window) and Ollama (runs the model).", "Falls nötig, installiert Setup auch Google Chrome (das Fenster der App) und Ollama (führt das Modell aus).", "Se mancano, Setup installa anche Google Chrome (la finestra dell'app) e Ollama (esegue il modello).");
        A("folder", "Install folder", "Installationsordner", "Cartella di installazione");
        A("model", "Text model size", "Größe des Textmodells", "Dimensione del modello di testo");
        A("layers", "Model layers on the graphics card", "Modellschichten auf der Grafikkarte", "Strati del modello sulla scheda grafica");
        A("threads", "Processor threads", "Prozessor-Threads", "Thread del processore");
        A("limit", "Load limit in %", "Auslastungsgrenze in %", "Limite di carico in %");
        A("context", "Context size (tokens)", "Kontextgröße (Tokens)", "Dimensione del contesto (token)");
        A("offline", "Offline folder (optional)", "Offline-Ordner (optional)", "Cartella offline (facoltativa)");
        A("browse", "Browse", "Wählen", "Sfoglia");
        A("summary", "All set", "Alles bereit", "Tutto pronto");
        A("download", "Download about {0} GB, needed on disk about {1} GB. Free: {2} GB.", "Download ca. {0} GB, Platzbedarf ca. {1} GB. Frei: {2} GB.", "Download circa {0} GB, spazio necessario circa {1} GB. Liberi: {2} GB.");
        A("accept", "I accept the licences of the parts I chose (Chrome: Google Terms; Ollama, DeepSeek, Qwen, FLUX.2 klein: see THIRD-PARTY.md).", "Ich akzeptiere die Lizenzen der gewählten Bausteine (Chrome: Google-Bedingungen; Ollama, DeepSeek, Qwen, FLUX.2 klein: siehe THIRD-PARTY.md).", "Accetto le licenze dei componenti scelti (Chrome: termini di Google; Ollama, DeepSeek, Qwen, FLUX.2 klein: vedi THIRD-PARTY.md).");
        A("installing", "Installing", "Installation läuft", "Installazione in corso");
        A("done", "Similaun+ is ready", "Similaun+ ist bereit", "Similaun+ è pronto");
        A("doneText", "Start it with the Similaun+ shortcut. A short tour shows you around.\r\nThe first answer takes up to a minute, because the model is loading.\r\n\r\nYou can now switch off the internet. A little winter gift. Have fun!",
            "Starte es über die Similaun+ Verknüpfung. Eine kurze Tour zeigt dir alles.\r\nDie erste Antwort dauert bis zu einer Minute, weil das Modell lädt.\r\n\r\nDas Internet kannst du jetzt ausschalten. A little winter gift. Viel Freude!",
            "Avvialo dal collegamento Similaun+. Un breve tour ti mostra tutto.\r\nLa prima risposta richiede fino a un minuto, perché il modello si carica.\r\n\r\nOra puoi anche spegnere internet. A little winter gift. Buon divertimento!");
        A("failed", "The installation stopped. Run Setup again: finished downloads are kept.", "Die Installation wurde abgebrochen. Starte Setup erneut: fertige Downloads bleiben erhalten.", "Installazione interrotta. Avvia di nuovo Setup: i download completati vengono conservati.");
        A("start", "Start Similaun+ now", "Similaun+ jetzt starten", "Avvia Similaun+ ora");
        A("back", "Back", "Zurück", "Indietro");
        A("next", "Next", "Weiter", "Avanti");
        A("install", "Install", "Installieren", "Installa");
        A("cancel", "Cancel", "Abbrechen", "Annulla");
        A("close", "Close", "Schließen", "Chiudi");
        A("space", "Not enough free disk space.", "Nicht genug freier Speicherplatz.", "Spazio su disco insufficiente.");
        A("removeQ", "Remove Similaun+?", "Similaun+ entfernen?", "Rimuovere Similaun+?");
        A("removeData", "Also delete your chats, pictures and notes?", "Auch deine Chats, Bilder und Notizen löschen?", "Eliminare anche chat, immagini e note?");
        A("removed", "Similaun+ was removed. Ollama, Chrome and the Ollama models stay installed.", "Similaun+ wurde entfernt. Ollama, Chrome und die Ollama-Modelle bleiben installiert.", "Similaun+ è stato rimosso. Ollama, Chrome e i modelli Ollama restano installati.");
        A("found", "Found on this computer: {0} · {1} GB memory", "Gefunden: {0} · {1} GB Arbeitsspeicher", "Trovato: {0} · {1} GB di memoria");
        A("nogpuShort", "no NVIDIA graphics card", "keine NVIDIA-Grafikkarte", "nessuna scheda grafica NVIDIA");
        A("change", "Change", "Ändern", "Cambia");
        A("lbl_what", "Parts", "Bausteine", "Componenti");
        A("lbl_disk", "Download", "Download", "Download");
        A("level", "Level {0} of {1}", "Level {0} von {1}", "Livello {0} di {1}");
        A("lv_prepare", "Start", "Start", "Avvio"); A("lv_google", "Chrome", "Chrome", "Chrome"); A("lv_ollama", "Ollama", "Ollama", "Ollama");
        A("lv_text", "Writing", "Schreiben", "Scrittura"); A("lv_seeing", "Seeing", "Sehen", "Vista"); A("lv_pictures", "Pictures", "Bilder", "Immagini"); A("lv_finish", "Finish", "Fertig", "Fine");
        A("hf_hint", "While you wait: click the clown for a high five!", "Während du wartest: Klick den Clown für ein High-Five!", "Mentre aspetti: clicca il clown per un batti cinque!");
        A("hf_count", "{0} high fives. Keep going!", "{0} High-Fives. Weiter so!", "{0} batti cinque. Continua così!");
        A("hf_jippie", "Jippieh! {0} high fives!", "Jippieh! {0} High-Fives!", "Evviva! {0} batti cinque!");
        A("running", "Please close Similaun+ first.", "Bitte schließe zuerst Similaun+.", "Chiudi prima Similaun+.");
    }
}

class Installer
{
    public Options O; public Action<string> Log = delegate { }, Status = delegate { }; public Action<int> Progress = delegate { };
    public volatile bool Cancel;

    // The plan: every part with its approximate download size, so the wizard can show the overall progress and the time left.
    public class Part { public string Key; public double Gb; public bool Net, Multi; public volatile float Done; }
    public readonly List<Part> Plan = new List<Part>();
    public volatile Part Current;
    public long Received; // bytes downloaded so far, for the speed
    long phaseBytes;

    void Plan_(string key, double gb, bool net, bool multi = false) { Plan.Add(new Part { Key = key, Gb = gb, Net = net, Multi = multi }); }

    public void MakePlan()
    {
        Plan.Clear();
        Plan_("s_prepare", 0.05, false);
        if (!HasChrome()) Plan_("s_google", 0.15, true);
        if (!File.Exists(OllamaExe)) Plan_("s_ollama", 1.5, true);
        Plan_("s_text", O.Model == "1.5b" ? 1.1 : O.Model == "14b" ? 9.0 : 5.2, true);
        if (O.Seeing) Plan_("s_seeing", 6.2, true);
        if (O.Pictures) Plan_("s_pictures", 8.2, true, true);
        Plan_("s_finish", 0.4, false);
    }

    // A new step begins: everything before it counts as done (also parts that were already on this computer).
    void Phase(string key)
    {
        var p = Plan.FirstOrDefault(x => x.Key == key);
        if (p != null) { foreach (var x in Plan) { if (x == p) break; x.Done = 1; } Current = p; }
        phaseBytes = 0; Status(key);
    }

    void Got(long bytes) { Interlocked.Add(ref Received, bytes); phaseBytes += bytes; }

    // How far the current part is (0 to 1). Parts with several files count their bytes against the expected size.
    void Report(double fraction)
    {
        var p = Current; if (p == null) return;
        double f = p.Multi ? Math.Min(.99, phaseBytes / (p.Gb * 1073741824.0)) : fraction;
        p.Done = (float)Math.Max(p.Done, Math.Max(0, Math.Min(1, f)));
        Progress((int)(p.Done * 100));
    }

    static readonly string Local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    public static string OllamaExe { get { return Path.Combine(Local, @"Programs\Ollama\ollama.exe"); } }
    public static bool HasChrome()
    {
        return new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.LocalApplicationData }
            .Any(f => File.Exists(Path.Combine(Environment.GetFolderPath(f), @"Google\Chrome\Application\chrome.exe")));
    }

    const string EngineBase = "https://github.com/leejet/stable-diffusion.cpp/releases/download/master-1256-f2b804a/";
    const string SdCliHash = "99fc9c0b572f45ae4f2d1d0cb5a65372558637f4a81618742bdb3955680c70a0";
    static readonly string[][] ModelFiles = {
        new[] { "flux-2-klein-4b-Q8_0.gguf", "https://huggingface.co/leejet/FLUX.2-klein-4B-GGUF/resolve/main/flux-2-klein-4b-Q8_0.gguf", "0bba6951258ec8f92d51114a8fa13e66828297bfff58a738f52729b3ef66fa28" },
        new[] { "Qwen3-4B-Q4_K_M.gguf", "https://huggingface.co/unsloth/Qwen3-4B-GGUF/resolve/main/Qwen3-4B-Q4_K_M.gguf", "f6f851777709861056efcdad3af01da38b31223a3ba26e61a4f8bf3a2195813a" },
        new[] { "flux2-vae.safetensors", "https://huggingface.co/Comfy-Org/flux2-klein-4B/resolve/main/split_files/vae/flux2-vae.safetensors", "868fe7b343cc8f3a19dbcfcafbc3d5f888802be3f89bd81b65b3621a066ce8f3" } };

    public static double DownloadGb(Options o)
    {
        double g = o.Model == "1.5b" ? 1.1 : o.Model == "14b" ? 9.0 : 5.2;
        if (!Directory.Exists(Path.GetDirectoryName(OllamaExe))) g += 1.5;
        if (o.Seeing) g += 6.2;
        if (o.Pictures) g += 8.2;
        return Math.Round(g, 1);
    }

    void Step(string s) { if (Cancel) throw new OperationCanceledException(); Log(s); }

    // ---------- sources: copied out of this file, adjusted to the chosen settings ----------

    static void Unpack(string name, string target)
    {
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
        {
            if (s == null) throw new Exception("Missing inside Setup: " + name);
            using (var f = File.Create(target)) s.CopyTo(f);
        }
    }

    static void Patch(string file, string find, string replace)
    {
        string text = File.ReadAllText(file);
        if (!text.Contains(find)) throw new Exception("Setup does not match this source file: " + Path.GetFileName(file));
        File.WriteAllText(file, text.Replace(find, replace), new UTF8Encoding(false));
    }

    public void WriteSources()
    {
        string src = Path.Combine(O.Dir, "source"); Directory.CreateDirectory(src);
        foreach (var n in Assembly.GetExecutingAssembly().GetManifestResourceNames())
            if (n.StartsWith("src/")) Unpack(n, Path.Combine(src, n.Substring(4)));
        foreach (var n in new[] { "LICENSE", "THIRD-PARTY.md" }) Unpack(n, Path.Combine(O.Dir, n));

        // The app reads its performance settings from here; Settings > Performance changes them later.
        string data = Path.Combine(O.Dir, "data"); Directory.CreateDirectory(data);
        File.WriteAllText(Path.Combine(data, "performance.json"), "{\"template\":\"" + O.Template + "\",\"model\":\"" + O.Model + "\",\"layers\":" + O.Layers + ",\"threads\":" + O.Threads
            + ",\"limit\":" + O.Limit + ",\"context\":" + O.Context + ",\"eyeLayers\":" + O.EyeLayers + ",\"eyeLayersLong\":" + Math.Min(O.EyeLayersLong, O.EyeLayers) + "}", new UTF8Encoding(false));
        // The language chosen in Setup: the example text under "About me" is written in it.
        File.WriteAllText(Path.Combine(data, "language.txt"), new[] { "en", "de", "it" }[T.Lang], new UTF8Encoding(false));
        string mf = Path.Combine(src, "Modelfile");
        Patch(mf, "FROM deepseek-r1:8b", "FROM deepseek-r1:" + O.Model);
        Patch(mf, "num_ctx 12288", "num_ctx " + O.Context);
        Patch(mf, "num_gpu 34", "num_gpu " + O.Layers);
        Patch(mf, "num_thread 8", "num_thread " + O.Threads);
    }

    // ---------- downloads ----------

    static string Sha256(string file)
    {
        using (var sha = SHA256.Create()) using (var f = File.OpenRead(file))
            return BitConverter.ToString(sha.ComputeHash(f)).Replace("-", "").ToLowerInvariant();
    }

    string FromOffline(string name)
    {
        if (O.Offline == "") return null;
        string p = Path.Combine(O.Offline, name); return File.Exists(p) ? p : null;
    }

    // Keeps a ".part" file, so an interrupted download goes on where it stopped.
    void Download(string url, string target, string hash)
    {
        if (File.Exists(target) && (hash == null || Sha256(target) == hash)) { Log("  ok: " + Path.GetFileName(target)); return; }
        string local = FromOffline(Path.GetFileName(target));
        if (local != null) File.Copy(local, target, true);
        else
        {
            string part = target + ".part";
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    long have = File.Exists(part) ? new FileInfo(part).Length : 0;
                    var req = (HttpWebRequest)WebRequest.Create(url); req.UserAgent = "SimilaunPlusSetup/1.0"; req.ReadWriteTimeout = 120000;
                    if (have > 0) req.AddRange(have);
                    using (var res = (HttpWebResponse)req.GetResponse())
                    {
                        bool resumed = res.StatusCode == HttpStatusCode.PartialContent; if (!resumed) have = 0;
                        long total = res.ContentLength + have;
                        using (var i = res.GetResponseStream()) using (var o = new FileStream(part, resumed ? FileMode.Append : FileMode.Create))
                        {
                            var buf = new byte[1 << 20]; int n;
                            while ((n = i.Read(buf, 0, buf.Length)) > 0)
                            {
                                if (Cancel) throw new OperationCanceledException();
                                o.Write(buf, 0, n); have += n; Got(n); if (total > 0) Report((double)have / total);
                            }
                        }
                        if (total > 0 && have < total) throw new IOException("incomplete");
                    }
                    break;
                }
                catch (WebException e)
                {
                    var r = e.Response as HttpWebResponse;
                    if (r != null && (int)r.StatusCode == 416) break; // already complete
                    if (attempt == 5) throw; Thread.Sleep(3000);
                }
                catch (IOException) { if (attempt == 5) throw; Thread.Sleep(3000); }
            }
            if (File.Exists(target)) File.Delete(target);
            File.Move(part, target);
        }
        if (hash != null && Sha256(target) != hash) { File.Delete(target); throw new Exception("Checksum does not match: " + Path.GetFileName(target)); }
    }

    int Run(string exe, string args, bool mayFail = false, string workDir = null)
    {
        var si = new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        if (workDir != null) si.WorkingDirectory = workDir;
        using (var p = new Process { StartInfo = si })
        {
            DataReceivedEventHandler h = (s, e) => { if (e.Data != null) { var line = Regex.Replace(e.Data, @"\x1B\[[0-9;?]*[A-Za-z]|[^\x20-\uD7FF]", "").Trim(); if (line.Length > 2) Log("  " + line); } };
            p.OutputDataReceived += h; p.ErrorDataReceived += h;
            p.Start(); p.BeginOutputReadLine(); p.BeginErrorReadLine(); p.WaitForExit();
            if (p.ExitCode != 0 && !mayFail) throw new Exception(Path.GetFileName(exe) + " failed (code " + p.ExitCode + ")");
            return p.ExitCode;
        }
    }

    bool Winget(string id)
    {
        try { return Run("winget", "install --id " + id + " -e --silent --accept-package-agreements --accept-source-agreements --disable-interactivity", true) == 0; }
        catch (Win32Exception) { return false; }
    }

    // An installer is only started if Windows confirms its publisher's signature.
    void RunSigned(string file, string publisher, string args)
    {
        string q = file.Replace("'", "''");
        int code = Run("powershell", "-NoProfile -Command \"$s = Get-AuthenticodeSignature -LiteralPath '" + q + "'; if ($s.Status -ne 'Valid' -or $s.SignerCertificate.Subject -notmatch '" + publisher + "') { exit 1 }\"", true);
        if (code != 0) throw new Exception("The signature of " + Path.GetFileName(file) + " could not be confirmed.");
        Run(file, args);
    }

    // The publisher's own installer, downloaded directly (so the progress is visible) and started silently.
    // Only if that fails, Windows' winget is tried as a second way.
    void EnsureProgram(bool present, string name, string wingetId, string url, string fileName, string publisher, string args)
    {
        if (present) return;
        Phase("s_" + wingetId.Split('.')[0].ToLowerInvariant());
        Step(name + " ...");
        string f = FromOffline(fileName) ?? Path.Combine(Path.GetTempPath(), fileName);
        try
        {
            if (f.StartsWith(Path.GetTempPath())) Download(url, f, null);
            RunSigned(f, publisher, args);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception e)
        {
            Log("  direct installation failed, trying winget: " + e.Message);
            if (!Winget(wingetId)) throw;
        }
    }

    // Ollama runs completely in the background: no window, no account, no sign-in.
    // Its installer starts the Ollama app (a tray icon with a window that offers a sign-in) and puts it into autostart.
    // Similaun+ needs neither: it starts the local model service itself, without cloud features. So Setup closes that app
    // and removes its autostart entry, but only when this Setup run installed Ollama.
    void EnsureOllama()
    {
        if (File.Exists(OllamaExe)) return;
        DateTime since = DateTime.Now.AddSeconds(-2);
        EnsureProgram(false, "Ollama", "Ollama.Ollama", "https://ollama.com/download/OllamaSetup.exe", "OllamaSetup.exe", "Ollama", "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP-");
        for (int i = 0; i < 24; i++)
        {
            bool found = false;
            foreach (string n in new[] { "ollama app", "ollama" })
                foreach (var p in Process.GetProcessesByName(n))
                    try { if (p.StartTime >= since) { p.Kill(); found = true; Log("  closed " + n + " (started by its installer)"); } } catch { }
            if (found && i > 4) break;
            Thread.Sleep(500);
        }
        try
        {
            string auto = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Ollama.lnk");
            if (File.Exists(auto) && File.GetCreationTime(auto) >= since) { File.Delete(auto); Log("  removed Ollama from autostart"); }
        }
        catch { }
    }

    // ---------- Ollama ----------

    static bool OllamaUp()
    {
        try { var r = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:11434/api/version"); r.Proxy = null; r.Timeout = 2000; using (r.GetResponse()) return true; }
        catch { return false; }
    }

    void Pull(string model)
    {
        Step("ollama pull " + model);
        var r = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:11434/api/pull");
        r.Method = "POST"; r.Proxy = null; r.ContentType = "application/json"; r.Timeout = 600000; r.ReadWriteTimeout = 600000;
        var b = Encoding.UTF8.GetBytes("{\"model\":\"" + model + "\"}"); using (var s = r.GetRequestStream()) s.Write(b, 0, b.Length);
        bool ok = false; string error = null;
        var totals = new Dictionary<string, long>(); var dones = new Dictionary<string, long>();
        using (var res = r.GetResponse()) using (var rd = new StreamReader(res.GetResponseStream()))
            for (string line; (line = rd.ReadLine()) != null;)
            {
                if (Cancel) throw new OperationCanceledException();
                var total = Regex.Match(line, "\"total\":(\\d+)"); var done = Regex.Match(line, "\"completed\":(\\d+)"); var digest = Regex.Match(line, "\"digest\":\"([^\"]+)\"");
                if (total.Success && done.Success)
                {
                    // Ollama loads a model in several pieces: the progress counts all of them together.
                    string k = digest.Success ? digest.Groups[1].Value : "";
                    long d = long.Parse(done.Groups[1].Value), t = long.Parse(total.Groups[1].Value), before;
                    bool known = dones.TryGetValue(k, out before);
                    if (d > before && (known || d < t)) Got(d - before); // a piece that is already complete when first seen was not downloaded now
                    dones[k] = d; totals[k] = t;
                    Report((double)dones.Values.Sum() / Math.Max(1, totals.Values.Sum()));
                }
                if (line.Contains("\"status\":\"success\"")) ok = true;
                var e = Regex.Match(line, "\"error\":\"([^\"]*)\""); if (e.Success) error = e.Groups[1].Value;
            }
        if (!ok) throw new Exception("Model download failed: " + (error ?? model));
    }

    // Creates the model "similaun" through Ollama's local interface. The command line "ollama create -f Modelfile"
    // stays only as a fallback: newer Ollama versions on Windows read "FROM deepseek-r1:8b" as a file name and fail.
    void CreateModel(string name, string modelfile)
    {
        string text = File.ReadAllText(modelfile), error = null;
        var json = new StringBuilder("{\"model\":" + JsonText(name) + ",\"from\":" + JsonText(Regex.Match(text, @"^FROM\s+(\S+)", RegexOptions.Multiline).Groups[1].Value) + ",\"stream\":false,\"parameters\":{");
        bool first = true;
        foreach (Match p in Regex.Matches(text, @"^PARAMETER\s+(\S+)\s+(.+?)\s*$", RegexOptions.Multiline))
        {
            double n; string v = p.Groups[2].Value;
            json.Append((first ? "" : ",") + JsonText(p.Groups[1].Value) + ":" + (double.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out n) ? v : JsonText(v.Trim('"'))));
            first = false;
        }
        json.Append("}");
        var system = Regex.Match(text, "^SYSTEM\\s+\"\"\"([\\s\\S]*?)\"\"\"", RegexOptions.Multiline);
        if (system.Success) json.Append(",\"system\":" + JsonText(system.Groups[1].Value));
        json.Append("}");
        try
        {
            var r = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:11434/api/create");
            r.Method = "POST"; r.Proxy = null; r.ContentType = "application/json"; r.Timeout = 600000; r.ReadWriteTimeout = 600000;
            var b = Encoding.UTF8.GetBytes(json.ToString()); using (var s = r.GetRequestStream()) s.Write(b, 0, b.Length);
            using (var res = r.GetResponse()) using (var rd = new StreamReader(res.GetResponseStream()))
                if (rd.ReadToEnd().Contains("\"success\"")) { Step("  created through Ollama's local interface"); return; }
        }
        catch (WebException e)
        {
            try { using (var rd = new StreamReader(e.Response.GetResponseStream())) error = rd.ReadToEnd(); } catch { error = e.Message; }
        }
        Step("  local interface: " + (error ?? "no answer") + ", trying the command line");
        Run(OllamaExe, "create " + name + " -f Modelfile", false, Path.GetDirectoryName(modelfile));
    }

    static string JsonText(string s)
    {
        var sb = new StringBuilder("\"");
        foreach (char c in s)
            if (c == '"' || c == '\\') sb.Append('\\').Append(c);
            else if (c < ' ') sb.Append("\\u" + ((int)c).ToString("x4"));
            else sb.Append(c);
        return sb.Append('"').ToString();
    }

    // Models copied from another computer (the folder "models" of Ollama) make an installation possible without internet.
    static void CopyTree(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (var f in Directory.GetFiles(from)) { string t = Path.Combine(to, Path.GetFileName(f)); if (!File.Exists(t)) File.Copy(f, t); }
        foreach (var d in Directory.GetDirectories(from)) CopyTree(d, Path.Combine(to, Path.GetFileName(d)));
    }

    bool HasModel(string model)
    {
        return Run(OllamaExe, "show " + model, true) == 0;
    }

    // ---------- the installation ----------

    public void Install()
    {
        ServicePointManager.SecurityProtocol = (SecurityProtocolType)(3072 | 12288);
        if (Plan.Count == 0) MakePlan();
        if (Environment.GetEnvironmentVariable("SIMILAUN_SETUP_DEMO") == "1") { Demo(); return; }
        Directory.CreateDirectory(O.Dir);
        Phase("s_prepare"); Step("Similaun+ -> " + O.Dir); WriteSources();
        if (O.Stage) return;

        EnsureProgram(HasChrome(), "Google Chrome", "Google.Chrome", "https://dl.google.com/chrome/install/latest/chrome_installer.exe", "chrome_installer.exe", "Google", "/silent /install");
        EnsureOllama();
        if (!File.Exists(OllamaExe)) throw new Exception("Ollama was not found after its installation.");

        string offlineModels = O.Offline == "" ? "" : Path.Combine(O.Offline, "ollama-models");
        if (Directory.Exists(offlineModels))
        {
            Step("Copying models from the offline folder");
            CopyTree(offlineModels, Environment.GetEnvironmentVariable("OLLAMA_MODELS") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @".ollama\models"));
        }

        Process own = null;
        if (!OllamaUp())
        {
            var si = new ProcessStartInfo(OllamaExe, "serve") { UseShellExecute = false, CreateNoWindow = true };
            si.EnvironmentVariables["OLLAMA_HOST"] = "127.0.0.1:11434"; si.EnvironmentVariables["OLLAMA_NO_CLOUD"] = "1";
            own = Process.Start(si);
            for (int i = 0; i < 60 && !OllamaUp(); i++) Thread.Sleep(500);
        }
        try
        {
            if (!OllamaUp()) throw new Exception("Ollama did not start.");
            string baseModel = "deepseek-r1:" + O.Model;
            Phase("s_text");
            if (!HasModel(baseModel)) Pull(baseModel);
            Step("ollama create similaun");
            CreateModel("similaun", Path.Combine(O.Dir, @"source\Modelfile"));
            if (O.Seeing && !HasModel("qwen3-vl:8b-instruct")) { Phase("s_seeing"); Pull("qwen3-vl:8b-instruct"); }
        }
        finally { if (own != null) try { own.Kill(); } catch { } }

        if (O.Pictures)
        {
            Phase("s_pictures");
            string pics = Path.Combine(O.Dir, "pictures"), engine = Path.Combine(pics, "engine"); Directory.CreateDirectory(engine);
            string cli = Path.Combine(engine, "sd-cli.exe");
            if (!File.Exists(cli) || Sha256(cli) != SdCliHash)
                foreach (var zip in new[] { "sd-master-f2b804a-bin-win-cuda12-x64.zip", "cudart-sd-bin-win-cu12-x64.zip" })
                {
                    Step(zip);
                    string z = Path.Combine(pics, zip); Download(EngineBase + zip, z, null);
                    using (var a = ZipFile.OpenRead(z))
                        foreach (var e in a.Entries.Where(e => e.Name != "")) e.ExtractToFile(Path.Combine(engine, e.Name), true); // flat, names only
                    File.Delete(z);
                }
            if (!File.Exists(cli) || Sha256(cli) != SdCliHash) throw new Exception("The picture program is not the expected version.");
            foreach (var m in ModelFiles) { Step(m[0]); Download(m[1], Path.Combine(pics, m[0]), m[2]); }
        }

        Phase("s_finish"); Step("build.ps1");
        string exe = Path.Combine(O.Dir, "Similaun.exe");
        Run("powershell", "-NoProfile -ExecutionPolicy Bypass -File \"" + Path.Combine(O.Dir, @"source\build.ps1") + "\" -Out \"" + exe + "\" -Sealed");

        Step("Shortcuts");
        Shortcut(Environment.SpecialFolder.Programs, exe);
        if (O.Desktop) Shortcut(Environment.SpecialFolder.DesktopDirectory, exe);
        string setup = Path.Combine(O.Dir, "Uninstall.exe");
        File.Copy(Application.ExecutablePath, setup, true);
        using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\SimilaunPlus"))
        {
            k.SetValue("DisplayName", "Similaun+"); k.SetValue("DisplayVersion", "eternal-0.9"); k.SetValue("Publisher", "Miggimoto-san");
            k.SetValue("InstallLocation", O.Dir); k.SetValue("DisplayIcon", exe);
            k.SetValue("UninstallString", "\"" + setup + "\" /uninstall"); k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1);
        }
        foreach (var x in Plan) x.Done = 1; Progress(100);
    }

    // Only for screenshots and tests while building (SIMILAUN_SETUP_DEMO=1): plays the steps without downloading or writing anything.
    void Demo()
    {
        foreach (var p in Plan)
        {
            Phase(p.Key);
            for (int i = 1; i <= 50; i++) { if (Cancel) throw new OperationCanceledException(); Thread.Sleep(150); if (p.Net) Got((long)(12e6 * .15)); Report(i / 50.0); }
        }
        foreach (var x in Plan) x.Done = 1;
    }

    static void Shortcut(Environment.SpecialFolder where, string exe)
    {
        var type = Type.GetTypeFromProgID("WScript.Shell"); object shell = Activator.CreateInstance(type);
        object link = type.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { Path.Combine(Environment.GetFolderPath(where), "Similaun+.lnk") });
        var lt = link.GetType();
        lt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, link, new object[] { exe });
        lt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, link, new object[] { Path.GetDirectoryName(exe) });
        lt.InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
    }

    // Deletes only what Setup created, never the folder as a whole: it may have been chosen next to other files.
    public static void Uninstall()
    {
        bool first; using (var m = new Mutex(false, "Local\\SimilaunApp", out first)) if (!first) { MessageBox.Show(T.S_("running"), "Similaun+"); return; }
        if (MessageBox.Show(T.S_("removeQ"), "Similaun+", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        string dir = Path.GetDirectoryName(Application.ExecutablePath);
        if (!File.Exists(Path.Combine(dir, "Similaun.exe"))) return;
        bool data = MessageBox.Show(T.S_("removeData"), "Similaun+", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        var folders = new List<string> { "source", "pictures" }; if (data) folders.Add("data");
        foreach (var f in folders) try { Directory.Delete(Path.Combine(dir, f), true); } catch { }
        foreach (var f in new[] { "Similaun.exe", "LICENSE", "THIRD-PARTY.md" }) try { File.Delete(Path.Combine(dir, f)); } catch { }
        foreach (var w in new[] { Environment.SpecialFolder.Programs, Environment.SpecialFolder.DesktopDirectory }) try { File.Delete(Path.Combine(Environment.GetFolderPath(w), "Similaun+.lnk")); } catch { }
        Registry.CurrentUser.DeleteSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\SimilaunPlus", false);
        MessageBox.Show(T.S_("removed"), "Similaun+");
    }
}

// ---------- the clown: the same pixel jester as in the app (motion.js), drawn here for the wizard ----------
static class Clown
{
    static readonly Dictionary<char, Color> Pal = new Dictionary<char, Color> {
        { 'k', Color.FromArgb(0x1b, 0x10, 0x30) }, { 'w', Color.FromArgb(0xff, 0xf6, 0xea) }, { 'd', Color.FromArgb(0xd9, 0xc8, 0xb4) }, { 'r', Color.FromArgb(0xff, 0x3b, 0x47) },
        { 'o', Color.FromArgb(0xff, 0x9a, 0x1f) }, { 'y', Color.FromArgb(0xff, 0xe8, 0x1f) }, { 'g', Color.FromArgb(0x2b, 0xd4, 0x5a) }, { 'b', Color.FromArgb(0x3d, 0x8b, 0xff) },
        { 'v', Color.FromArgb(0xb4, 0x5c, 0xff) }, { 'p', Color.FromArgb(0xff, 0x8f, 0xb8) } };
    static readonly string[] Body = { "....yy..............yy....", "...yyyy............yyyy...", "....yyk............kyy....", ".....kvk..........kbk.....", ".....kvvk........kbbk.....", "......kvvk......kbbk......", "......kvvvk....kbbbk......", ".....kvvvvvkkkkbbbbbk.....", ".....kvvvvvvvbbbbbbbk.....",
        "....kkyykyykyykyykyykk....", ".....kwwwwwwwwwwwwwwk.....", ".....kwbwwwwwwwwwwbwk.....", ".....kbkbwwwwwwwwbkbk.....", ".....kwbwwwwrrwwwwbwk.....", ".....kppwwwrrrrwwwppk.....", ".....kppwwwwrrwwwwppk.....", ".....kwwwwwwwwwwwwwwk.....", ".....kwkwwwwwwwwwwkwk.....", ".....kwwkrrrrrrrrkwwk.....", ".....kwwwkrrrrrrkwwwk.....",
        "......kwwwkkkkkkwwwk......", ".......kkwwwwwwwwkk.......", "....kyyooggbbvvrryyook....", ".....krrrrrrrgggggggk.....", "....krrrrrrrrggggggggk....", "....krrryrrrrggggygggk....", "....krrrrrrrrggggggggk....", ".....krrrrrrrgggggggk.....", "......kkkkkkkkkkkkkk......",
        ".......kbbbk..kbbbk.......", ".......kbbbk..kbbbk.......", "......krrrrk..krrrrk......", ".....krrrrrk..krrrrrk....." };
    static readonly string[] Thumb = { ".kk.....", "kwwk....", "kwwk....", "kwwkkkk.", "kwwwwwwk", "kwwddddk", "kwwwwwwk", "kwwddddk", "kwwwwwwk", ".kkkkkk.", "..kook..", "...kook." };
    static readonly string[] Hand = { ".k.k.k.k.", "kwkwkwkwk", "kwkwkwkwk", "kwwwwwwwk", "kwwwwwwwk", ".kwwwwwk." };
    static readonly Dictionary<string, Bitmap> cache = new Dictionary<string, Bitmap>();

    static void Put(Bitmap b, string[] rows, int ox, int oy, bool flip)
    {
        for (int y = 0; y < rows.Length; y++)
            for (int i = 0; i < rows[y].Length; i++)
                if (rows[y][i] != '.') b.SetPixel(ox + (flip ? rows[y].Length - 1 - i : i), oy + y, Pal[rows[y][i]]);
    }

    // Poses: "thumbs" (both thumbs up), "wave" and "wave2" (the right hand waves, in two pictures)
    public static Bitmap Art(string pose)
    {
        Bitmap b;
        if (cache.TryGetValue(pose, out b)) return b;
        b = new Bitmap(33, 33);
        Put(b, Body, 3, 0, false); Put(b, Thumb, 0, 14, false);
        if (pose == "thumbs") Put(b, Thumb, 24, 14, true);
        else
        {
            var arm = Enumerable.Range(0, 16).Select(i => i < 6 ? "..kook.." : i < 11 ? ".kook..." : "kook....").ToArray();
            Put(b, arm, 24, 9, false); Put(b, Hand, pose == "wave2" ? 24 : 23, 3, false);
        }
        return cache[pose] = b;
    }

    public struct Pose { public float X, Y, Rot, Sx, Sy; public bool Mid; public string Art; }

    // Pop moves, each about 2.4 seconds: hop, moonwalk, robot, floss, disco point, pirouette, jump.
    public static Pose Dance(double t)
    {
        int move = (int)(t / 2.4) % 7; double u = t % 2.4; var p = new Pose { Sx = 1, Sy = 1, Art = "thumbs" };
        switch (move)
        {
            case 0: p.Y = -(float)Math.Abs(Math.Sin(u * 6)) * 10; p.Art = (int)(u * 4) % 2 == 0 ? "wave" : "wave2"; break;
            case 1: p.X = (float)(Math.Sin(u * 1.3) * 14); p.Sx = -1; p.Y = -(float)Math.Abs(Math.Sin(u * 6.3)) * 3; break;
            case 2: { int s = (int)(u * 4) % 4; p.Rot = new[] { 0, -12, 0, 12 }[s]; p.Y = s % 2 == 1 ? -3 : 0; p.Art = s % 2 == 1 ? "wave" : "thumbs"; break; }
            case 3: p.X = (float)(Math.Sin(u * 13) * 7); p.Rot = (float)(Math.Sin(u * 13 + 1.6) * 11); p.Art = Math.Sin(u * 13) > 0 ? "wave" : "thumbs"; break;
            case 4: { bool up = (int)(u * 2) % 2 == 0; p.Rot = up ? -16 : 10; p.Y = up ? -4 : 0; p.Sx = up ? 1 : -1; p.Art = up ? "wave2" : "thumbs"; break; }
            case 5: p.Sx = (float)Math.Cos(u * Math.PI * 2.4); if (Math.Abs(p.Sx) < .08f) p.Sx = .08f; p.Y = -(float)Math.Abs(Math.Sin(u * 3.1)) * 8; p.Art = "wave"; break;
            default: { double q = (u * 1.6) % 1, h = Math.Sin(q * Math.PI); p.Y = -(float)h * 18; p.Rot = (float)((q - .5) * 24); if (q > .92 || q < .08) { p.Sx = 1.12f; p.Sy = .86f; } p.Art = h > .5 ? "wave2" : "thumbs"; break; }
        }
        return p;
    }

    public static Pose Cheer(double t)
    {
        double q = (t * 1.4) % 1, h = Math.Sin(q * Math.PI);
        return new Pose { Y = -(float)h * 16, Sx = 1, Sy = q > .92 || q < .08 ? .9f : 1, Art = h > .4 ? "thumbs" : ((int)(t * 4) % 2 == 0 ? "wave" : "wave2") };
    }

    // Draws the clown with its feet at (x, floor), size = height in pixels.
    public static void Draw(Graphics g, Pose p, float x, float floor, float size)
    {
        var state = g.Save();
        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor; g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
        // Mid: the clown turns around his middle (for the flip), otherwise around his feet
        g.TranslateTransform(x + p.X, floor + p.Y - (p.Mid ? size / 2 : 0)); g.RotateTransform(p.Rot); g.ScaleTransform(p.Sx, p.Sy);
        g.DrawImage(Art(p.Art), -size / 2, p.Mid ? -size / 2 : -size, size, size);
        g.Restore(state);
    }
}

// ---------- the look: light, calm and rounded, closer to a phone than to an old Windows dialog ----------
static class Look
{
    public static readonly Color Ink = Color.FromArgb(29, 29, 31), Soft = Color.FromArgb(110, 110, 118), Line = Color.FromArgb(222, 222, 228),
        Fill = Color.FromArgb(242, 242, 247), Accent = Color.FromArgb(14, 150, 137), AccentDark = Color.FromArgb(10, 120, 110), Tint = Color.FromArgb(230, 246, 243), Bad = Color.FromArgb(196, 40, 52);
    public static readonly Color[] Rainbow = { Color.FromArgb(0xff, 0x3b, 0x47), Color.FromArgb(0xff, 0x9a, 0x1f), Color.FromArgb(0xff, 0xd4, 0x1f), Color.FromArgb(0x2b, 0xd4, 0x5a), Color.FromArgb(0x3d, 0x8b, 0xff), Color.FromArgb(0xb4, 0x5c, 0xff) };

    public static System.Drawing.Drawing2D.GraphicsPath Round(RectangleF r, float rad)
    {
        var p = new System.Drawing.Drawing2D.GraphicsPath(); rad = Math.Min(rad, Math.Min(r.Width, r.Height) / 2);
        if (rad < 1) { p.AddRectangle(r); return p; }
        float d = rad * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p;
    }
    public static Font Font(float size, bool bold) { return new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular); }
    public static Font Font(float size) { return Font(size, false); }
    public static Font Semi(float size)
    {
        try { var f = new Font("Segoe UI Semibold", size); if (f.Name == "Segoe UI Semibold") return f; f.Dispose(); } catch { }
        return Font(size, true);
    }
    public static System.Drawing.Drawing2D.LinearGradientBrush RainbowBrush(RectangleF r)
    {
        var b = new System.Drawing.Drawing2D.LinearGradientBrush(new RectangleF(r.X - 1, r.Y, r.Width + 2, Math.Max(1, r.Height)), Color.Red, Color.Violet, 0f);
        var blend = new System.Drawing.Drawing2D.ColorBlend(); blend.Colors = Rainbow; blend.Positions = new[] { 0f, .2f, .4f, .6f, .8f, 1f }; b.InterpolationColors = blend; return b;
    }
    public static void Smooth(Graphics g) { g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit; }
}

// Base for the hand-drawn controls.
class Drawn : Control
{
    protected bool Hover;
    public Drawn()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
    }
    protected override void OnMouseEnter(EventArgs e) { Hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { Hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
    protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }
}

// A round button: 0 = main (filled), 1 = quiet (grey), 2 = text only.
class Pill : Button
{
    public int Kind; bool hover, down;
    public Pill(int kind)
    {
        Kind = kind; SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0; Cursor = Cursors.Hand; Font = Look.Semi(10.5f);
    }
    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Parent != null ? Parent.BackColor : Color.White); Look.Smooth(g);
        var r = new RectangleF(.5f, .5f + (down ? 1 : 0), Width - 1.5f, Height - 2.5f);
        Color fill = Color.Empty, ink;
        if (Kind == 0) { fill = !Enabled ? Look.Line : hover ? Look.AccentDark : Look.Accent; ink = Enabled ? Color.White : Look.Soft; }
        else if (Kind == 1) { fill = hover ? Color.FromArgb(228, 228, 234) : Look.Fill; ink = Look.Ink; }
        else { if (hover) fill = Look.Fill; ink = Look.Soft; }
        if (fill != Color.Empty) using (var p = Look.Round(r, r.Height / 2)) using (var b = new SolidBrush(fill)) g.FillPath(b, p);
        TextRenderer.DrawText(g, Text, Font, Rectangle.Round(r), ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }
}

// A switch like on a phone, with its text to the right.
class Toggle : Drawn
{
    public bool On, Locked; public event Action<bool> Changed = delegate { };
    public Toggle(string text, bool on) { Text = text; On = on; Cursor = Cursors.Hand; Font = Look.Font(10.5f); TabStop = true; }
    protected override void OnClick(EventArgs e) { if (Enabled && !Locked) { On = !On; Invalidate(); Changed(On); } base.OnClick(e); }
    protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Space) OnClick(e); base.OnKeyDown(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; Look.Smooth(g); bool live = Enabled && !Locked;
        var track = new RectangleF(1, 3, 44, 26);
        Color c = !live ? (On ? Color.FromArgb(150, 208, 200) : Look.Line) : On ? Look.Accent : Color.FromArgb(214, 214, 222);
        using (var p = Look.Round(track, 13)) using (var b = new SolidBrush(c)) g.FillPath(b, p);
        var knob = new RectangleF(On ? 22 : 4, 6, 20, 20);
        using (var b = new SolidBrush(Color.FromArgb(45, 0, 0, 0))) g.FillEllipse(b, knob.X, knob.Y + 1.2f, knob.Width, knob.Height);
        using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, knob);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(58, 6, Width - 60, Height - 6), Enabled ? Look.Ink : Look.Soft, TextFormatFlags.WordBreak | TextFormatFlags.Left | TextFormatFlags.Top);
    }
}

// A card to choose: round frame, a dot, a title and a short line below.
class Card : Drawn
{
    public string Title = "", Hint = "", Badge = ""; public bool Selected;
    public Card() { Cursor = Cursors.Hand; }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; Look.Smooth(g);
        var r = new RectangleF(1, 1, Width - 3, Height - 3);
        using (var p = Look.Round(r, 12))
        {
            using (var b = new SolidBrush(Selected ? Look.Tint : Hover ? Color.FromArgb(249, 249, 251) : Color.White)) g.FillPath(b, p);
            using (var pen = new Pen(Selected ? Look.Accent : Look.Line, Selected ? 2f : 1f)) g.DrawPath(pen, p);
        }
        var dot = new RectangleF(16, Height / 2f - 9, 18, 18);
        using (var pen = new Pen(Selected ? Look.Accent : Color.FromArgb(188, 188, 196), 1.6f)) g.DrawEllipse(pen, dot);
        if (Selected) using (var b = new SolidBrush(Look.Accent)) g.FillEllipse(b, RectangleF.Inflate(dot, -4.5f, -4.5f));
        using (var f = Look.Semi(10.5f))
        {
            int ty = Hint == "" ? (Height - 20) / 2 : 6;
            TextRenderer.DrawText(g, Title, f, new Point(46, ty), Look.Ink);
            if (Badge != "")
            {
                int w = TextRenderer.MeasureText(g, Title, f, Size.Empty, TextFormatFlags.NoPadding).Width;
                using (var bf = Look.Font(8.5f, true))
                {
                    var bs = TextRenderer.MeasureText(g, Badge, bf, Size.Empty, TextFormatFlags.NoPadding);
                    var br = new RectangleF(46 + w + 12, ty + 3, bs.Width + 14, 19);
                    using (var p = Look.Round(br, 9.5f)) using (var b = new SolidBrush(Look.Accent)) g.FillPath(b, p);
                    TextRenderer.DrawText(g, Badge, bf, Rectangle.Round(br), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
            }
        }
        if (Hint != "") using (var f = Look.Font(9.5f)) TextRenderer.DrawText(g, Hint, f, new Point(46, 28), Look.Soft);
    }
}

// Two or three choices side by side (the language).
class Segmented : Drawn
{
    public string[] Items = new string[0]; public int Index; public event Action<int> Changed = delegate { };
    public Segmented() { Cursor = Cursors.Hand; Font = Look.Semi(10); }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        int i = Math.Max(0, Math.Min(Items.Length - 1, (int)(e.X / (Width / (float)Items.Length))));
        if (i != Index) { Index = i; Invalidate(); Changed(i); }
        base.OnMouseDown(e);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; Look.Smooth(g); var r = new RectangleF(.5f, .5f, Width - 1.5f, Height - 1.5f);
        using (var p = Look.Round(r, 11)) using (var b = new SolidBrush(Look.Fill)) g.FillPath(b, p);
        float w = r.Width / Items.Length;
        for (int i = 0; i < Items.Length; i++)
        {
            var s = new RectangleF(r.X + i * w + 3, r.Y + 3, w - 6, r.Height - 6);
            if (i == Index)
                using (var p = Look.Round(s, 9))
                {
                    using (var b = new SolidBrush(Color.FromArgb(30, 0, 0, 0))) { var sh = s; sh.Offset(0, 1); using (var ps = Look.Round(sh, 9)) g.FillPath(b, ps); }
                    using (var b = new SolidBrush(Color.White)) g.FillPath(b, p);
                }
            TextRenderer.DrawText(g, Items[i], Font, Rectangle.Round(s), i == Index ? Look.Ink : Look.Soft, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }
}

// A soft box for a hint, with an optional bold first line.
class Note : Drawn
{
    public string Title = ""; public Color Back = Look.Tint, Ink = Look.AccentDark;
    public Note() { Font = Look.Font(10); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; Look.Smooth(g);
        using (var p = Look.Round(new RectangleF(0, 0, Width - 1, Height - 1), 12)) using (var b = new SolidBrush(Back)) g.FillPath(b, p);
        int y = 10;
        if (Title != "") using (var f = Look.Semi(10)) { TextRenderer.DrawText(g, Title, f, new Point(16, y), Ink); y += 22; }
        TextRenderer.DrawText(g, Text, Font, new Rectangle(16, y, Width - 32, Height - y - 6), Title != "" ? Look.Ink : Ink, TextFormatFlags.WordBreak | TextFormatFlags.Left | TextFormatFlags.Top);
    }
}

// The thin bar of the current step.
class SlimBar : Drawn
{
    public double Value;
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; Look.Smooth(g); var r = new RectangleF(0, 0, Width - 1, Height - 1);
        using (var p = Look.Round(r, r.Height / 2)) using (var b = new SolidBrush(Look.Fill)) g.FillPath(b, p);
        float w = (float)(r.Width * Math.Max(0, Math.Min(1, Value)));
        if (w > 1) using (var p = Look.Round(new RectangleF(0, 0, Math.Max(r.Height, w), r.Height), r.Height / 2)) using (var b = new SolidBrush(Look.Accent)) g.FillPath(b, p);
    }
}

// The levels of the installation as small chips: done, now, still to come.
class LevelRow : Drawn
{
    public List<Installer.Part> Plan = new List<Installer.Part>(); public Installer.Part Current; public bool AllDone;
    public LevelRow() { Font = Look.Semi(9); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; Look.Smooth(g); int n = Plan.Count; if (n == 0) return;
        float gap = 6, w = (Width - 1 - gap * (n - 1)) / n, h = Height - 1;
        for (int i = 0; i < n; i++)
        {
            var part = Plan[i]; var r = new RectangleF(i * (w + gap), 0, w, h);
            bool done = AllDone || part.Done >= 1, now = !done && part == Current;
            string name = T.S_("lv_" + part.Key.Substring(2));
            using (var p = Look.Round(r, h / 2))
            {
                if (now) using (var b = Look.RainbowBrush(r)) g.FillPath(b, p);
                else using (var b = new SolidBrush(done ? Look.Tint : Color.White)) g.FillPath(b, p);
                if (!now) using (var pen = new Pen(done ? Color.FromArgb(170, 220, 212) : Look.Line)) g.DrawPath(pen, p);
            }
            TextRenderer.DrawText(g, (done ? "✓ " : "") + name, Font, Rectangle.Round(r), now ? Color.White : done ? Look.AccentDark : Look.Soft,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }
}

// A clown that dances on its own (welcome page) or cheers with confetti (end page).
class ClownView : Drawn
{
    public bool Cheering, Confetti;
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 33 };
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly Random rnd = new Random(7); float[][] bits;
    public ClownView() { timer.Tick += (s, e) => Invalidate(); timer.Start(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; double t = clock.Elapsed.TotalSeconds;
        if (Confetti)
        {
            if (bits == null) bits = Enumerable.Range(0, 70).Select(i => new[] { (float)rnd.NextDouble() * Width, (float)rnd.NextDouble() * 60 + 40, (float)rnd.NextDouble() * 400, (float)rnd.Next(6), (float)rnd.NextDouble() * 6 }).ToArray();
            Look.Smooth(g);
            foreach (var b in bits)
            {
                float y = (float)((t * b[1] + b[2]) % (Height + 20)) - 10, x = b[0] + (float)Math.Sin(t * 2 + b[4]) * 8;
                var st = g.Save(); g.TranslateTransform(x, y); g.RotateTransform((float)(t * 120 + b[4] * 60));
                using (var br = new SolidBrush(Look.Rainbow[(int)b[3]])) g.FillRectangle(br, -3, -5, 6, 10);
                g.Restore(st);
            }
        }
        float size = Math.Min(Width, Height) * .72f;
        Clown.Draw(g, Cheering ? Clown.Cheer(t) : Clown.Dance(t), Width / 2f, Height - 4, size);
    }
    protected override void Dispose(bool disposing) { if (disposing) timer.Dispose(); base.Dispose(disposing); }
}

// The overall progress: a rainbow bar with the clown dancing along on top of it. Click the clown for a high five: he flips.
class ClownBar : Drawn
{
    public double Value; // 0 to 1
    public int HighFives; public event Action Fived = delegate { };
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 33 };
    readonly Stopwatch clock = Stopwatch.StartNew();
    double flipAt = -9; RectangleF clownRect;
    public ClownBar() { timer.Tick += (s, e) => Invalidate(); timer.Start(); }
    protected override void OnMouseMove(MouseEventArgs e) { Cursor = clownRect.Contains(e.Location) ? Cursors.Hand : Cursors.Default; base.OnMouseMove(e); }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (clownRect.Contains(e.Location) && clock.Elapsed.TotalSeconds - flipAt > .35) { HighFives++; flipAt = clock.Elapsed.TotalSeconds; Fived(); }
        base.OnMouseDown(e);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; Look.Smooth(g);
        float barH = 22, top = Height - barH - 1, w = Width - 1; double v = Math.Max(0, Math.Min(1, Value));
        var track = new RectangleF(0, top, w, barH);
        using (var path = Look.Round(track, barH / 2)) using (var b = new SolidBrush(Look.Fill)) g.FillPath(b, path);
        float fill = (float)(w * v);
        if (fill > 2) using (var path = Look.Round(new RectangleF(0, top, Math.Max(barH, fill), barH), barH / 2)) using (var b = Look.RainbowBrush(track)) g.FillPath(b, path);
        string pct = ((int)Math.Floor(v * 100)) + " %";
        using (var f = Look.Semi(9.5f))
        {
            var sz = TextRenderer.MeasureText(g, pct, f); bool outside = fill + 8 + sz.Width < w;
            int tx = (int)(outside ? Math.Max(8, fill + 8) : fill - sz.Width - 8);
            TextRenderer.DrawText(g, pct, f, new Point(tx, (int)(top + (barH - sz.Height) / 2)), outside ? Look.Soft : Color.White);
        }
        double t = clock.Elapsed.TotalSeconds; float size = Math.Min(72, top - 30);
        float x = Math.Max(size / 2 + 2, Math.Min(w - size / 2 - 2, fill));
        var pose = v >= 1 ? Clown.Cheer(t) : Clown.Dance(t);
        double q = (t - flipAt) / .7;
        if (q >= 0 && q < 1) pose = new Clown.Pose { Sx = 1, Sy = 1, Mid = true, Art = "thumbs", Rot = (float)(q * 360 * (HighFives % 2 == 0 ? -1 : 1)), Y = -(float)Math.Sin(q * Math.PI) * 28 };
        clownRect = new RectangleF(x - size / 2 - 8, top - size - 6, size + 16, size + 10);
        Clown.Draw(g, pose, x, top + 2, size);
    }
    protected override void Dispose(bool disposing) { if (disposing) timer.Dispose(); base.Dispose(disposing); }
}

class Wizard : Form
{
    const int HeadH = 92, FootH = 70, W = 720;
    readonly Options o; readonly Hardware hw;
    int page; Installer installer; Thread worker; bool finished, failed;
    readonly Panel body = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
    readonly Panel head = new Panel { Dock = DockStyle.Top, Height = HeadH, BackColor = Color.White };
    readonly Label title = new Label { AutoSize = false, ForeColor = Look.Ink, TextAlign = ContentAlignment.MiddleLeft, BackColor = Color.White };
    readonly Pill back = new Pill(1), next = new Pill(0), cancel = new Pill(2);
    Toggle accept, startNow;
    static readonly int[] Steps = { 0, 2, 3, 4, 5 }; // page 1 (the hardware) now sits on the performance page

    public Wizard(Options options, Hardware hardware)
    {
        o = options; hw = hardware;
        Text = "Similaun+ Setup"; ClientSize = new Size(W, 580); FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen; Font = Look.Font(10.5f); BackColor = Color.White; ForeColor = Look.Ink;
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

        title.Font = Look.Semi(20); title.SetBounds(86, 20, 440, 52); head.Controls.Add(title);
        head.Paint += (s, e) =>
        {
            var g = e.Graphics; Look.Smooth(g);
            if (Icon != null) try { using (var ic = new Icon(Icon, 48, 48)) g.DrawIcon(ic, new Rectangle(28, 22, 46, 46)); } catch { }
            // the steps as dots: done, now (a little rainbow), to come
            int cur = finished ? Steps.Length : Array.IndexOf(Steps, page == 1 ? 2 : page);
            float x = W - 32 - (Steps.Length - 1) * 16 - 28;
            for (int i = 0; i < Steps.Length; i++)
            {
                if (i == cur) { var r = new RectangleF(x, 42, 28, 9); using (var p = Look.Round(r, 4.5f)) using (var b = Look.RainbowBrush(r)) g.FillPath(b, p); x += 28 + 8; }
                else { using (var b = new SolidBrush(i < cur ? Look.Accent : Look.Line)) g.FillEllipse(b, x, 42, 9, 9); x += 16; }
            }
        };
        var foot = new Panel { Dock = DockStyle.Bottom, Height = FootH, BackColor = Color.White };
        foot.Paint += (s, e) => { using (var pen = new Pen(Color.FromArgb(236, 236, 240))) e.Graphics.DrawLine(pen, 0, 0, W, 0); };
        next.SetBounds(W - 32 - 150, 16, 150, 40); back.SetBounds(W - 32 - 150 - 12 - 120, 16, 120, 40); cancel.SetBounds(18, 16, 120, 40);
        foot.Controls.AddRange(new Control[] { cancel, back, next });
        back.Click += (s, e) => { page = page <= 2 ? 0 : page - 1; Show_(); };
        next.Click += (s, e) => Forward();
        cancel.Click += (s, e) => Close();
        FormClosing += (s, e) =>
        {
            if (worker == null || !worker.IsAlive) return;
            installer.Cancel = true; e.Cancel = true; cancel.Enabled = false;
        };
        Controls.Add(body); Controls.Add(foot); Controls.Add(head);
        AcceptButton = next;
        Show_();
    }

    void Forward()
    {
        if (page == 5) { if (finished && !failed && startNow != null && startNow.On) Process.Start(new ProcessStartInfo(Path.Combine(o.Dir, "Similaun.exe")) { WorkingDirectory = o.Dir }); Close(); return; }
        page = page == 0 ? 2 : page + 1; Show_();
    }

    T1 Add<T1>(T1 c, int x, int y, int w, int h) where T1 : Control { c.SetBounds(x, y, w, h); body.Controls.Add(c); return c; }
    Label Say(string text, int y, int h) { return Add(new Label { Text = text, ForeColor = Look.Ink, BackColor = Color.White }, 32, y, W - 64, h); }
    Label Quiet(string text, int y, int h) { var l = Say(text, y, h); l.ForeColor = Look.Soft; l.Font = Look.Font(9.5f); return l; }
    LinkLabel Link(string text, int x, int y, int w, Action click)
    {
        var l = Add(new LinkLabel { Text = text, LinkColor = Look.Accent, ActiveLinkColor = Look.AccentDark, LinkBehavior = LinkBehavior.HoverUnderline, BackColor = Color.White, Font = Look.Semi(10) }, x, y, w, 24);
        l.LinkClicked += (s, e) => click(); return l;
    }
    Note Hint(string text, int y, int h) { return Add(new Note { Text = text }, 32, y, W - 64, h); }

    public void Show_()
    {
        if (page == 1) page = 2;
        body.Controls.Clear(); head.Invalidate();
        back.Text = T.S_("back"); next.Text = T.S_("next"); cancel.Text = T.S_("cancel");
        back.Visible = page > 0 && page < 5; next.Enabled = true; cancel.Visible = true;
        if (page == 0)
        {
            title.Text = T.S_("welcome");
            Say(T.S_("welcomeText"), 6, 128).Width = 480;
            Add(new ClownView(), 548, 0, 140, 150);
            Hint("⏱  " + T.S_("duration"), 150, 62);
            Quiet(T.S_("language"), 232, 22);
            var l = Add(new Segmented { Items = new[] { "English", "Deutsch", "Italiano" }, Index = T.Lang }, 32, 256, 360, 38);
            l.Changed += i => { T.Lang = i; Show_(); };
            Quiet(T.S_("hobby"), 320, 44);
        }
        else if (page == 2)
        {
            // One choice instead of many numbers: the template sets them.
            title.Text = T.S_("perf");
            string gpu = hw.Gpu == "" ? T.S_("nogpuShort") : hw.Gpu + " (" + (hw.VramMb / 1024.0).ToString("0") + " GB)";
            Say(string.Format(T.S_("found"), gpu, hw.RamGb), 0, 24).Font = Look.Semi(10.5f);
            Quiet(T.S_("perfText"), 26, 22);
            string best = hw.Recommended(); int y = 56; var cards = new List<Card>();
            foreach (var t in Template.All)
            {
                var tt = t;
                var c = Add(new Card { Title = T.S_("t_" + t.Id), Hint = T.S_("h_" + t.Id), Badge = t.Id == best ? T.S_("recommended") : "", Selected = o.Template == t.Id }, 32, y, W - 64, 52);
                cards.Add(c);
                c.Click += (s, e) => { foreach (var k in cards) { k.Selected = k == c; k.Invalidate(); } tt.Apply(o, hw); };
                y += 58;
            }
            if (hw.Gpu == "") Quiet(T.S_("nogpu"), y + 2, 20);
            Quiet(T.S_("later"), hw.Gpu == "" ? y + 24 : y + 4, 22);
        }
        else if (page == 3)
        {
            title.Text = T.S_("parts");
            Add(new Toggle(T.S_("core"), true) { Locked = true, Cursor = Cursors.Default }, 32, 0, W - 64, 34);
            var seeing = Add(new Toggle(T.S_("seeing"), o.Seeing), 32, 44, W - 64, 34); seeing.Changed += v => o.Seeing = v;
            var pics = Add(new Toggle(T.S_("pictures"), o.Pictures && hw.Gpu != "") { Enabled = hw.Gpu != "" }, 32, 88, W - 64, 34); pics.Changed += v => o.Pictures = v;
            var desk = Add(new Toggle(T.S_("desktop"), o.Desktop), 32, 132, W - 64, 34); desk.Changed += v => o.Desktop = v;
            Hint(T.S_("google"), 184, 56);
            var where = Add(new Label { Text = T.S_("folder") + ":  " + o.Dir, ForeColor = Look.Soft, BackColor = Color.White, AutoEllipsis = true, Font = Look.Font(9.5f) }, 32, 262, 520, 22);
            Link(T.S_("change"), 560, 260, 128, () => { using (var d = new FolderBrowserDialog()) if (d.ShowDialog(this) == DialogResult.OK) { o.Dir = Path.Combine(d.SelectedPath, "SimilaunPlus"); where.Text = T.S_("folder") + ":  " + o.Dir; } }).TextAlign = ContentAlignment.TopRight;
            Link(T.S_("details") + " …", 32, 294, 300, Details);
        }
        else if (page == 4)
        {
            title.Text = T.S_("summary");
            double gb = Installer.DownloadGb(o), need = Math.Ceiling(gb + (o.Pictures ? 2 : 1)), free = 0;
            try { free = Math.Floor(new DriveInfo(Path.GetPathRoot(Path.GetFullPath(o.Dir))).AvailableFreeSpace / 1073741824.0); } catch { }
            Action<string, string, int> row = (k, v, y) =>
            {
                Add(new Label { Text = k, ForeColor = Look.Soft, BackColor = Color.White }, 32, y, 170, 26);
                Add(new Label { Text = v, ForeColor = Look.Ink, BackColor = Color.White, AutoEllipsis = true, Font = Look.Semi(10.5f) }, 200, y, W - 232, 26);
            };
            row(T.S_("lbl_what"), T.S_("what_core") + (o.Seeing ? ", " + T.S_("what_seeing") : "") + (o.Pictures ? ", " + T.S_("what_pictures") : ""), 0);
            row(T.S_("perf"), T.S_("t_" + (Template.All.Any(t => t.Id == o.Template) ? o.Template : "custom")), 30);
            row(T.S_("lbl_disk"), string.Format(T.S_("download"), gb, need, free), 60);
            row(T.S_("folder"), o.Dir, 90);
            Hint("⏱  " + T.S_("duration"), 128, 62);
            if (!Installer.HasChrome() || !File.Exists(Installer.OllamaExe)) Quiet(T.S_("alsoNeeded"), 198, 40);
            accept = Add(new Toggle(T.S_("accept"), false), 32, 246, W - 64, 60);
            next.Text = T.S_("install"); next.Enabled = false;
            bool enough = free == 0 || free >= need;
            if (!enough) { var sp = Say(T.S_("space"), 312, 26); sp.ForeColor = Look.Bad; }
            accept.Changed += v => next.Enabled = v && enough;
        }
        else Install();
    }

    // Fine-tuning: the numbers behind the template, in a small window of their own.
    void Details()
    {
        using (var f = new Form { Text = T.S_("details"), ClientSize = new Size(560, 400), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterParent, Font = Look.Font(10), BackColor = Color.White, ShowInTaskbar = false })
        {
            Func<Control, int, int, int, int, Control> put = (c, x, y, w, h) => { c.SetBounds(x, y, w, h); f.Controls.Add(c); return c; };
            put(new Label { Text = T.S_("detailsNote"), ForeColor = Look.Soft }, 20, 14, 520, 40);
            int row = 62;
            Action<string, int, int, int, int, Action<int>> num = (label, value, min, max, step, set) =>
            {
                put(new Label { Text = label }, 20, row + 3, 320, 24);
                var n = (NumericUpDown)put(new NumericUpDown { Minimum = min, Maximum = max, Increment = step, Value = Math.Max(min, Math.Min(max, value)) }, 400, row, 120, 28);
                n.ValueChanged += (s, e) => { set((int)n.Value); o.Template = "custom"; };
                row += 36;
            };
            put(new Label { Text = T.S_("model") }, 20, row + 3, 320, 24);
            var m = (ComboBox)put(new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }, 400, row, 120, 28);
            m.Items.AddRange(new object[] { "1.5b", "8b", "14b" }); m.SelectedItem = o.Model; m.SelectedIndexChanged += (s, e) => o.Model = (string)m.SelectedItem;
            row += 36;
            num(T.S_("layers"), o.Layers, 0, 99, 1, v => o.Layers = v);
            num(T.S_("threads"), o.Threads, 1, 64, 1, v => o.Threads = v);
            num(T.S_("limit"), o.Limit, 50, 100, 5, v => o.Limit = v);
            num(T.S_("context"), o.Context, 8192, 16384, 1024, v => o.Context = v);
            put(new Label { Text = T.S_("offline") }, 20, row + 6, 520, 22);
            var off = put(new TextBox { Text = o.Offline }, 20, row + 30, 390, 28); off.TextChanged += (s, e) => o.Offline = off.Text.Trim();
            var b = put(new Pill(1) { Text = T.S_("browse") }, 420, row + 28, 100, 32);
            b.Click += (s, e) => { using (var d = new FolderBrowserDialog()) if (d.ShowDialog(f) == DialogResult.OK) off.Text = d.SelectedPath; };
            var ok = (Button)put(new Pill(0) { Text = T.S_("ok"), DialogResult = DialogResult.OK }, 420, 350, 120, 36);
            f.AcceptButton = ok;
            f.ShowDialog(this);
        }
    }

    void Install()
    {
        // Only plain steps are shown. The technical lines go to a log file that opens with "Show details" if something went wrong.
        // It should feel like a little game: levels to tick off, a clown that dances along the bar and flips when you click him.
        title.Text = T.S_("installing"); next.Enabled = false; back.Visible = false;
        var allLabel = Add(new Label { Text = T.S_("overall"), Font = Look.Semi(10.5f), BackColor = Color.White }, 32, 0, 300, 24);
        var eta = Add(new Label { Text = T.S_("eta_calc"), ForeColor = Look.Accent, BackColor = Color.White, TextAlign = ContentAlignment.TopRight, Font = Look.Semi(10.5f) }, 340, 0, W - 372, 24);
        var all = Add(new ClownBar(), 30, 22, W - 60, 128);
        var levels = Add(new LevelRow(), 32, 160, W - 64, 30);
        var step = Add(new Label { Font = Look.Semi(10), BackColor = Color.White, AutoEllipsis = true }, 32, 202, 560, 22);
        var stepPct = Add(new Label { TextAlign = ContentAlignment.TopRight, ForeColor = Look.Soft, BackColor = Color.White }, 600, 202, 88, 22);
        var bar = Add(new SlimBar(), 32, 228, W - 64, 8);
        var tip = Add(new Note { Title = T.S_("tip"), Text = T.S_("tip1") }, 32, 252, W - 64, 76);
        var five = Add(new Label { Text = "✋  " + T.S_("hf_hint"), ForeColor = Look.AccentDark, BackColor = Color.White, Font = Look.Semi(10) }, 32, 340, W - 64, 22);
        var hint = Quiet(T.S_("keepOpen"), 366, 22);
        all.Fived += () => five.Text = (all.HighFives % 15 == 0 ? "★  " + string.Format(T.S_("hf_jippie"), all.HighFives) : "✋  " + string.Format(T.S_("hf_count"), all.HighFives));
        var logFile = Path.Combine(Path.GetTempPath(), "SimilaunPlusSetup.log");
        try { File.AppendAllText(logFile, "---- " + DateTime.Now + "\r\n"); } catch { }
        installer = new Installer { O = o };
        installer.Log = s => { lock (logFile) try { File.AppendAllText(logFile, s + "\r\n"); } catch { } };
        installer.Status = k => Ui(() =>
        {
            int i = installer.Plan.FindIndex(p => p.Key == k);
            step.Text = (i >= 0 ? string.Format(T.S_("level"), i + 1, installer.Plan.Count) + "  ·  " : "") + T.S_(k);
        });
        installer.MakePlan(); levels.Plan = installer.Plan;

        // Once a second: both bars, the levels, the time left and every 10 seconds a new tip.
        var samples = new Queue<KeyValuePair<double, long>>(); var clock = Stopwatch.StartNew(); double speed = 0, shown = -1, lastAt = 0; long lastGot = 0; int ticks = 0, tipNo = 1;
        var tickTimer = new System.Windows.Forms.Timer { Interval = 1000 };
        tickTimer.Tick += (s, e) =>
        {
            if (installer == null) return;
            var plan = installer.Plan; double total = plan.Sum(p => p.Gb), done = plan.Sum(p => p.Gb * p.Done);
            all.Value = total > 0 ? done / total : 0;
            var cur = installer.Current; int cp = cur == null ? 0 : (int)(cur.Done * 100);
            bar.Value = Math.Max(0, Math.Min(100, cp)) / 100.0; bar.Invalidate(); stepPct.Text = cp + " %";
            levels.Current = cur; levels.Invalidate();

            double now = clock.Elapsed.TotalSeconds; long got = Interlocked.Read(ref installer.Received);
            // Only seconds in which something was downloaded count, so pauses (an installer running, the app being built) do not distort the speed.
            long delta = got - lastGot; if (delta > 0) samples.Enqueue(new KeyValuePair<double, long>(now - lastAt, delta)); lastGot = got; lastAt = now;
            while (samples.Count > 30) samples.Dequeue();
            double active = samples.Sum(x => x.Key); if (active >= 6) speed = samples.Sum(x => x.Value) / active;
            double netLeft = plan.Where(p => p.Net).Sum(p => p.Gb * (1 - p.Done)) * 1073741824.0;
            double fixedMin = plan.Where(p => !p.Net).Sum(p => 1 - p.Done) * .8 + (plan.Any(p => p.Key == "s_text" && p.Done < 1) ? .5 : 0);
            if (netLeft < 5e7) eta.Text = T.S_("eta_end");
            else if (speed > 30000)
            {
                double minutes = netLeft / speed / 60 + fixedMin; shown = shown < 0 ? minutes : shown * .7 + minutes * .3;
                int m = (int)Math.Ceiling(shown); eta.Text = m <= 1 ? T.S_("eta_one") : string.Format(T.S_("eta_min"), m);
            }
            if (++ticks % 10 == 0) { tipNo = tipNo % 6 + 1; tip.Text = T.S_("tip" + tipNo); }
        };
        tickTimer.Start();
        FormClosed += (s, e) => tickTimer.Dispose();
        worker = new Thread(() =>
        {
            try { installer.Install(); }
            catch (OperationCanceledException) { failed = true; installer.Log("Cancelled"); }
            catch (Exception e) { failed = true; installer.Log("ERROR: " + e); }
            Ui(() =>
            {
                finished = true; next.Enabled = true; next.Text = T.S_("close"); cancel.Visible = false; tickTimer.Stop();
                title.Text = failed ? "Similaun+" : T.S_("done"); head.Invalidate();
                foreach (Control c in new Control[] { allLabel, eta, all, levels, step, stepPct, bar, tip, five, hint }) { c.Visible = false; }
                if (!failed)
                {
                    Add(new ClownView { Cheering = true, Confetti = true }, 0, 0, W, 176);
                    Add(new Label { Text = T.S_("doneText"), TextAlign = ContentAlignment.TopCenter, BackColor = Color.White, Font = Look.Font(10.5f) }, 60, 184, W - 120, 120);
                    startNow = Add(new Toggle(T.S_("start"), true), (W - 300) / 2, 314, 300, 34);
                }
                else
                {
                    Say(T.S_("failed"), 10, 80);
                    Link(T.S_("showLog"), 32, 96, 300, () => { try { Process.Start("notepad.exe", "\"" + logFile + "\""); } catch { } });
                }
            });
        }) { IsBackground = true };
        worker.Start();
    }

    void Ui(Action a) { if (!IsDisposed && IsHandleCreated) BeginInvoke(a); }
}


static class Program
{
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    [STAThread]
    static int Main(string[] args)
    {
        try { SetProcessDPIAware(); } catch { }
        Application.EnableVisualStyles();
        var o = new Options(); var hw = Hardware.Detect(); hw.Recommend(o);
        string lang = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        var map = args.Where(a => a.StartsWith("/")).Select(a => a.Substring(1).Split(new[] { '=' }, 2)).ToDictionary(p => p[0].ToLowerInvariant(), p => p.Length > 1 ? p[1].Trim('"') : "");
        string v;
        if (map.TryGetValue("lang", out v)) lang = v;
        T.Lang = lang == "de" ? 1 : lang == "it" ? 2 : 0;
        if (map.ContainsKey("uninstall")) { Installer.Uninstall(); return 0; }
        if (map.TryGetValue("dir", out v)) o.Dir = v;
        if (map.TryGetValue("template", out v)) { var t = Template.All.FirstOrDefault(x => x.Id == v.ToLowerInvariant()); if (t != null) t.Apply(o, hw); }
        if (map.TryGetValue("model", out v) && (v == "1.5b" || v == "8b" || v == "14b")) o.Model = v;
        if (map.TryGetValue("offline", out v)) o.Offline = v;
        else
        {
            string beside = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "offline");
            if (Directory.Exists(beside)) o.Offline = beside;
        }
        int n;
        if (map.TryGetValue("layers", out v) && int.TryParse(v, out n)) o.Layers = Math.Max(0, Math.Min(99, n));
        if (map.TryGetValue("threads", out v) && int.TryParse(v, out n)) o.Threads = Math.Max(1, Math.Min(64, n));
        if (map.TryGetValue("limit", out v) && int.TryParse(v, out n)) o.Limit = Math.Max(50, Math.Min(100, n));
        if (map.TryGetValue("context", out v) && int.TryParse(v, out n)) o.Context = Math.Max(8192, Math.Min(16384, n));
        if (new[] { "layers", "threads", "context" }.Any(map.ContainsKey)) o.Template = "custom";
        if (map.ContainsKey("noseeing")) o.Seeing = false;
        if (map.ContainsKey("nopictures")) o.Pictures = false;
        if (map.ContainsKey("nodesktop")) o.Desktop = false;
        o.Stage = map.ContainsKey("stage"); o.Quiet = map.ContainsKey("quiet") || o.Stage;
        if (o.Quiet)
        {
            var i = new Installer { O = o, Log = s => { Console.WriteLine(s); try { File.AppendAllText(Path.Combine(Path.GetTempPath(), "SimilaunPlusSetup.log"), s + "\r\n"); } catch { } } };
            try { i.Install(); return 0; } catch (Exception e) { i.Log("ERROR: " + e.Message); return 1; }
        }
        var w = new Wizard(o, hw);
        string shots = Environment.GetEnvironmentVariable("SIMILAUN_SETUP_SHOTS");
        if (shots != null) Shots(w, shots); else Application.Run(w);
        return 0;
    }

    // Used while building: saves a picture of the first pages.
    static void Shots(Wizard w, string dir)
    {
        int n = 0; var timer = new System.Windows.Forms.Timer { Interval = 900 };
        var next = typeof(Wizard).GetField("next", BindingFlags.NonPublic | BindingFlags.Instance);
        var page = typeof(Wizard).GetField("page", BindingFlags.NonPublic | BindingFlags.Instance);
        timer.Tick += (s, e) =>
        {
            using (var p = Process.Start("import", "-window root " + dir + "/page" + n + ".png")) p.WaitForExit();
            if (++n > 4) { w.Close(); return; }
            page.SetValue(w, n); w.Show_();
        };
        w.Shown += (s, e) => timer.Start();
        Application.Run(w);
    }
}