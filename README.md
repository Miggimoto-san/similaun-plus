# Similaun+

**Your own AI assistant for writing, translating and pictures. On your computer.**

![Similaun+ demo](docs/demo.gif)

Similaun+ is a small Windows app around local, open-weight models. It is free, open source (MIT) and needs no account or subscription. After installation it works without internet, and it asks before it goes online.

## ⬇️ Download
**[Download Similaun-Plus-Setup.exe](https://github.com/Miggimoto-san/similaun-plus/raw/main/download/Similaun-Plus-Setup.exe)** (Windows 10/11, 64 bit, about 0.9 MB; the models are fetched during setup) · checksum: [download/SHA256.txt](download/SHA256.txt) · also in the [latest release](../../releases/latest)

[Deutsch](#deutsch) · [Italiano](#italiano) · [Installation guide](INSTALL.md)

## Features
- **Write and translate** with DeepSeek-R1, running in Ollama. Long texts are processed in parts; numbers and dates in translations are cross-checked.
- **Files**: reads Word, Excel, PowerPoint, PDF, scans and text files. Exports to Word, PDF, HTML and PowerPoint.
- **Pictures**: describes them (Qwen3-VL), creates and edits them (FLUX.2 klein).
- **Web search** with sources, only after your OK.
- **Google Drive, Gmail drafts and Photos** (optional, with your own Google Cloud project). Similaun+ has no function to send mail.
- **Privacy by design**: local server with a new key at every start, a window without internet access, a permission question and an internet log.
- **System Dashy**: CPU, GPU, memory and temperature at a glance, with a configurable load limit.

The interface is in English; the models answer in the language you write in.

## Requirements
| | Minimum (text only) | Recommended (everything) |
|---|---|---|
| System | Windows 10/11, 64 bit | Windows 11 |
| Memory | 8 GB (small model) | 16–32 GB |
| Graphics | none (slow) | NVIDIA, 8 GB VRAM |
| Download | about 3 GB | about 22 GB |

Developed on one laptop (RTX 4070 Laptop 8 GB, Ryzen 9, 32 GB RAM) and tested on a few other Windows PCs. Reports from other hardware are welcome.

## Install in 7 steps
**About 15 to 35 minutes, depending on your internet connection. No account.** The models (3–22 GB) are downloaded once.

![Install Similaun+ in 7 steps](docs/install-guide-en.png)

1. **Download** [`Similaun-Plus-Setup.exe`](https://github.com/Miggimoto-san/similaun-plus/raw/main/download/Similaun-Plus-Setup.exe) (in the folder [download](download/) or the [latest release](../../releases/latest)).
2. **Open** it with a double-click. The file is not signed: if Windows warns, click **More info → Run anyway**. No admin rights needed.
3. **Pick your language:** English, Deutsch or Italiano. Setup tells you right away how long it takes.
4. **Performance:** Setup recognises your computer and preselects the right template. Just click Next.
5. **Parts:** switch on what you need. Web and Google stay off until you allow them.
6. **Install:** accept the licences, click Install. Two progress bars and the time left keep you posted. While you wait, click the clown for high fives.
7. **Start:** Similaun+ opens with a short tour. The first answer takes up to a minute while the model loads. After that you can switch the internet off.

Details: [INSTALL.md](INSTALL.md).

## Build it yourself
`powershell -ExecutionPolicy Bypass -File installer\build-setup.ps1` creates the Setup with the C# compiler that comes with Windows.

## Pitch deck
What Similaun+ is, how to install it and how it works, in 4 slides: [English (PDF)](pitch-deck/Similaun-Plus-Pitch-EN.pdf) · [Deutsch (PDF)](pitch-deck/Similaun-Plus-Pitch-DE.pdf)

## About
A side project from South Tyrol, built together with an AI coding assistant (Claude). A little winter gift to anyone who is curious.

**Follow along and send feedback:** [GitHub](https://github.com/Miggimoto-san) · [YouTube](https://www.youtube.com/@SimilaunPlus) · [Reddit](https://www.reddit.com/user/New-Advisor-8001/)

**A spare-time project.** Similaun+ is and will stay a spare-time project. I don't offer active support, but I'm always happy to get feedback for future updates: open an [issue](../../issues).

Licences of downloaded parts: [THIRD-PARTY.md](THIRD-PARTY.md). Provided as is, without warranty. Check important translations and facts yourself.

## Deutsch
Similaun+ ist eine kleine Windows-App zum Schreiben, Übersetzen und für Bilder, mit lokalen KI-Modellen. Kostenlos, Open Source, nach der Installation ohne Internet nutzbar. Online geht sie nur mit deinem OK. Die Installation dauert je nach Internetverbindung etwa 15 bis 35 Minuten. [Anleitung](INSTALL.md#deutsch) · [7 Schritte als Bild](docs/install-guide-de.png)

Similaun+ ist und bleibt ein Freizeitprojekt. Aktiven Support biete ich nicht an, über Feedback für künftige Updates freue ich mich aber jederzeit.

## Italiano
Similaun+ è una piccola app per Windows per scrivere, tradurre e creare immagini con modelli di IA locali. Gratuita, open source, dopo l'installazione funziona senza internet. Va online solo con il tuo OK. L'installazione dura circa da 15 a 35 minuti, a seconda della connessione. [Guida](INSTALL.md#italiano) · [7 passi in un'immagine](docs/install-guide-it.png)

Similaun+ è e resterà un progetto del tempo libero. Non offro supporto attivo, ma ogni feedback per i prossimi aggiornamenti è sempre benvenuto.

## The name

The Similaun is a peak on the border between South Tyrol and Austria. Near it the Iceman, Oetzi, was found with all his gear: everything he needed, he carried with him. That is the idea behind Similaun+.
