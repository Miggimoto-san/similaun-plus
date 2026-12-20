using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

// "About me": the notes Similaun+ reads when it writes for the user.
// After installation the notes start as a short, pre-structured example in the language chosen in Setup
// (data\language.txt, otherwise the Windows language). Parts in [square brackets] and lines starting with // are hints:
// they are never given to the model, so an untouched example changes nothing.
partial class Program
{
    static string LanguageFile { get { return Path.Combine(Data, "language.txt"); } }

    static string UiLanguage()
    {
        string l = "";
        try { l = File.ReadAllText(LanguageFile).Trim().ToLowerInvariant(); } catch { }
        if (l != "de" && l != "it" && l != "en") l = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return l == "de" || l == "it" ? l : "en";
    }

    // Writes the example only when there are no notes yet: existing notes are never touched.
    static void SeedMemory()
    {
        try
        {
            if (File.Exists(MemoryFile) && File.ReadAllText(MemoryFile, Encoding.UTF8).Trim().Length > 0) return;
            File.WriteAllText(MemoryFile, MemoryExample(UiLanguage()), new UTF8Encoding(false));
        }
        catch { }
    }

    static string MemoryExample(string lang)
    {
        if (lang == "de") return
@"// Über mich: Similaun+ liest diese Notizen, wenn es für dich schreibt.
// Ersetze die Teile in [eckigen Klammern] durch deine eigenen Worte oder lösche sie. Zeilen mit // sind nur Hinweise.

## Ich
Name: [Vor- und Nachname]
Beruf: [z. B. Marketingleiterin in einem Hotel in Meran]
Sprachen: [z. B. Deutsch und Italienisch, Englisch für die Arbeit]

## So schreibe ich
Ton: [z. B. freundlich und klar, kurze Sätze, kein Fachjargon]
Anrede: [z. B. per Du / per Sie]
Gruß: [z. B. Liebe Grüße, Anna]

## Was ich oft schreibe
- [z. B. E-Mails an Gäste und Partner]
- [z. B. Beiträge für Social Media]
- [z. B. kurze Berichte für mein Team]

## Bitte vermeiden
- [z. B. Ausrufezeichen, Modewörter]
";
        if (lang == "it") return
@"// Su di me: Similaun+ legge queste note quando scrive per te.
// Sostituisci le parti tra [parentesi quadre] con parole tue oppure cancellale. Le righe con // sono solo suggerimenti.

## Io
Nome: [Nome e cognome]
Lavoro: [ad es. responsabile marketing di un hotel a Merano]
Lingue: [ad es. italiano e tedesco, inglese per lavoro]

## Come scrivo
Tono: [ad es. cordiale e chiaro, frasi brevi, niente gergo]
Forma: [ad es. del tu / del Lei]
Saluto: [ad es. Cari saluti, Anna]

## Cosa scrivo spesso
- [ad es. e-mail a ospiti e partner]
- [ad es. post per i social]
- [ad es. brevi report per il mio team]

## Da evitare
- [ad es. punti esclamativi, parole di moda]
";
        return
@"// About me: Similaun+ reads these notes when it writes for you.
// Replace the parts in [square brackets] with your own words, or delete them. Lines starting with // are only hints.

## Me
Name: [Your first and last name]
Job: [e.g. marketing manager at a hotel in Merano]
Languages: [e.g. German and Italian, English for work]

## How I write
Tone: [e.g. friendly and clear, short sentences, no jargon]
Addressing people: [e.g. informal / formal]
Sign-off: [e.g. Kind regards, Anna]

## What I often write
- [e.g. emails to guests and partners]
- [e.g. social media posts]
- [e.g. short reports for my team]

## Please avoid
- [e.g. exclamation marks, buzzwords]
";
    }

    // The notes as the model sees them: hints, placeholders, empty fields and empty sections removed.
    static string MemoryNotes()
    {
        var kept = new List<string>();
        foreach (string raw in Clean(Memory()).Replace("\r", "").Split('\n'))
        {
            if (raw.TrimStart().StartsWith("//")) continue;
            string line = Regex.Replace(raw, @"\[[^\]\n]*\](?!\()", "").TrimEnd();
            string t = line.Trim();
            if (t == "-" || t == "*" || (t.EndsWith(":") && !t.StartsWith("#"))) continue;
            kept.Add(line);
        }
        var result = new List<string>();
        for (int i = 0; i < kept.Count; i++)
        {
            if (kept[i].TrimStart().StartsWith("#"))
            {
                int j = i + 1; while (j < kept.Count && kept[j].Trim().Length == 0) j++;
                if (j >= kept.Count || kept[j].TrimStart().StartsWith("#")) continue;
            }
            result.Add(kept[i]);
        }
        return Regex.Replace(string.Join("\n", result), @"\n{3,}", "\n\n").Trim();
    }
}
