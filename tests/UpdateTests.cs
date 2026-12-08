// The updater against a small fake GitHub on this PC that can also lie, stall, drip and hang up. Nothing here goes online.
using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ElectronicTools;

/// <summary>Answers each path with whatever the test wants to send.</summary>
sealed class FakeGitHub : IDisposable
{
    readonly TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
    public readonly Dictionary<string, Action<Stream>> Pages = new Dictionary<string, Action<Stream>>();
    public readonly List<string> Requests = new List<string>();
    public volatile string LastHeaders = "";

    public FakeGitHub()
    {
        listener.Start();
        new Thread(Listen) { IsBackground = true }.Start();
    }

    public string Address { get { return "http://127.0.0.1:" + ((IPEndPoint)listener.LocalEndpoint).Port + "/releases/"; } }
    public int Count { get { lock (Requests) return Requests.Count; } }

    void Listen()
    {
        try
        {
            while (true)
            {
                var client = listener.AcceptTcpClient();
                Task.Run(delegate
                {
                    try
                    {
                        using (client)
                        using (var s = client.GetStream())
                        {
                            var head = new StringBuilder();
                            while (!head.ToString().EndsWith("\r\n\r\n", StringComparison.Ordinal)) { var b = s.ReadByte(); if (b < 0) return; head.Append((char)b); }
                            LastHeaders = head.ToString();
                            var path = LastHeaders.Split(' ')[1].Replace("/releases/", "");
                            lock (Requests) Requests.Add(path);
                            Action<Stream> page;
                            if (Pages.TryGetValue(path, out page)) page(s); else Status(404)(s);
                        }
                    }
                    catch (IOException) { }   // the updater hung up, which some tests want
                    catch (ObjectDisposedException) { }
                });
            }
        }
        catch (SocketException) { }
    }

    public static Action<Stream> Status(int code, string more = "") { return s => Send(s, "HTTP/1.1 " + code + " x\r\n" + more + "Content-Length: 0\r\nConnection: close\r\n\r\n"); }
    public static Action<Stream> Page(string text) { return Page(Encoding.UTF8.GetBytes(text)); }
    public static Action<Stream> Page(byte[] data, int send = -1) { return s => { Send(s, "HTTP/1.1 200 OK\r\nContent-Length: " + data.Length + "\r\nConnection: close\r\n\r\n"); s.Write(data, 0, send < 0 ? data.Length : send); }; }
    public static void Send(Stream s, string text) { var b = Encoding.ASCII.GetBytes(text); s.Write(b, 0, b.Length); }
    public void Dispose() { listener.Stop(); }
}

static partial class Tests
{
    static FakeGitHub github;
    static RSACryptoServiceProvider releaseKey, recoveryKey;

    static string Sha(byte[] data) { using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(data)).Replace("-", ""); }

    static string Sign(string version, byte[] exe, RSACryptoServiceProvider key = null)
    {
        var text = "ElectronicTools update\nversion " + version + "\nsize " + exe.Length + "\nsha256 " + Sha(exe) + "\n";
        return text + "signature " + Convert.ToBase64String((key ?? releaseKey).SignData(Encoding.ASCII.GetBytes(text), "SHA256")) + "\n";
    }

    /// <summary>A tiny real program, for everything that has to be started.</summary>
    static byte[] Compile(string body)
    {
        var file = Path.Combine(tmp, Guid.NewGuid().ToString("N") + ".exe");
        using (var csc = new Microsoft.CSharp.CSharpCodeProvider())
        {
            var made = csc.CompileAssemblyFromSource(new CompilerParameters { GenerateExecutable = true, OutputAssembly = file, CompilerOptions = "/target:winexe" },
                "using System; class P { static int Main(string[] a) { " + body + " } }");
            if (made.Errors.HasErrors) throw new InvalidOperationException(made.Errors[0].ToString());
        }
        return File.ReadAllBytes(file);
    }

    static string Fails(Action a) { try { a(); return ""; } catch (UpdateError e) { return e.Kind.ToString(); } catch (OperationCanceledException) { return "cancelled"; } }

    static UpdateConfig UpdateSettings(string folder, byte[] program, string current)
    {
        var dir = Path.Combine(tmp, folder);
        Directory.CreateDirectory(dir);
        var exe = Path.Combine(dir, "ElectronicTools.exe");
        File.WriteAllBytes(exe, program);
        return new UpdateConfig
        {
            Releases = github.Address, Keys = new[] { releaseKey.ToXmlString(false), recoveryKey.ToXmlString(false) }, Program = exe, Current = new Version(current),
            Trials = Path.Combine(dir, "trial-"), Locked = false, Quiet = 1500, Stalled = 1500, CheckLimit = 4000, DownloadLimit = 4000, TrialLimit = 4000, BusyLimit = 1200
        };
    }

    static void TestUpdater()
    {
        github = new FakeGitHub();
        releaseKey = new RSACryptoServiceProvider(3072) { PersistKeyInCsp = false };
        recoveryKey = new RSACryptoServiceProvider(3072) { PersistKeyInCsp = false };
        byte[] good = Compile("return a.Length == 1 && a[0] == \"--check\" ? 0 : 2;"), bad = Compile("return 1;"), hangs = Compile("System.Threading.Thread.Sleep(30000); return 0;"), running = Compile("System.Threading.Thread.Sleep(20000); return 0;");
        var cfg = UpdateSettings("update", running, "2.9.0.0");
        var up = new Updater(cfg);
        Func<string, string> check = text => { github.Pages["latest/download/update.txt"] = FakeGitHub.Page(text); Update u = null; var e = Fails(delegate { u = up.Check(CancellationToken.None); }); return e != "" ? e : u == null ? "newest" : u.Version; };

        Check("same version: nothing to do", check(Sign("2.9", good)) == "newest");
        Check("older version is never offered", check(Sign("2.8", good)) == "newest" && check(Sign("1.99.99", good)) == "newest");
        Check("2.10 is newer than 2.9", check(Sign("2.10", good)) == "2.10" && check(Sign("2.9.1", good)) == "2.9.1");
        Check("sends nothing about the user", github.LastHeaders.Contains("\r\nUser-Agent: ElectronicTools\r\n") && github.LastHeaders.Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries).Skip(1).All(h => "User-Agent Host Cache-Control Pragma Connection".Split(' ').Contains(h.Split(':')[0])));
        Check("the recovery key counts too", check(Sign("3.0", good, recoveryKey)) == "3.0");
        var real = Sign("3.0", good);
        using (var foreign = new RSACryptoServiceProvider(3072) { PersistKeyInCsp = false }) Check("a foreign signature is refused", check(Sign("3.0", good, foreign)) == "Strange");
        Check("one changed character is refused", check(real.Replace("version 3.0", "version 3.1")) == "Strange" && check(System.Text.RegularExpressions.Regex.Replace(real, "sha256 .", m => m.Value == "sha256 A" ? "sha256 B" : "sha256 A")) == "Strange");
        Check("extra text, Windows line ends or a BOM are refused", check(real + "\n") == "Strange" && check(" " + real) == "Strange" && check(real.Replace("\n", "\r\n")) == "Strange" && check("﻿" + real) == "Strange");
        Check("a sign-in page from public Wi-Fi is refused", check("<html><body>Welcome to our hotel</body></html>") == "Strange" && check("") == "Strange");
        Check("an endless answer is refused", check(new string('x', 5000)) == "Strange");

        Func<Action<Stream>, string> answer = page => { github.Pages["latest/download/update.txt"] = page; return Fails(delegate { up.Check(CancellationToken.None); }); };
        Check("an error from GitHub is named", new[] { 403, 429, 500, 503 }.All(c => answer(FakeGitHub.Status(c)) == "Trouble") && answer(FakeGitHub.Status(404)) == "Missing");
        Check("a proxy that wants a sign-in gets none", answer(FakeGitHub.Status(407, "Proxy-Authenticate: NTLM\r\n")) == "Insecure" && !github.LastHeaders.Contains("Proxy-Authorization"));
        github.Pages["real.txt"] = FakeGitHub.Page(real);
        github.Pages["latest/download/update.txt"] = FakeGitHub.Status(302, "Location: " + github.Address + "real.txt\r\n");
        Check("follows GitHub's redirects", up.Check(CancellationToken.None).Version == "3.0");
        Check("gives up on a redirect loop", answer(FakeGitHub.Status(302, "Location: " + github.Address + "latest/download/update.txt\r\n")) == "Trouble");
        var clock = Stopwatch.StartNew();
        Check("gives up when nothing comes", answer(s => Thread.Sleep(6000)) == "Offline" && clock.ElapsedMilliseconds < 3500);
        clock.Restart();
        Check("gives up when it only drips in", answer(s => { FakeGitHub.Send(s, "HTTP/1.1 200 OK\r\nContent-Length: 1000\r\n\r\n"); for (var i = 0; i < 100; i++) { FakeGitHub.Send(s, "x"); Thread.Sleep(200); } }) == "Offline" && clock.ElapsedMilliseconds < 6500);
        Check("notices when it is cut off", answer(FakeGitHub.Page(Encoding.ASCII.GetBytes(real), 100)) == "Offline");
        var nobody = UpdateSettings("offline", running, "2.9.0.0");
        var free = new TcpListener(IPAddress.Loopback, 0);
        free.Start();
        nobody.Releases = "http://127.0.0.1:" + ((IPEndPoint)free.LocalEndpoint).Port + "/";
        free.Stop();
        Check("no server at all", Fails(delegate { new Updater(nobody).Check(CancellationToken.None); }) == "Offline");
        nobody.Releases = "http://electronictools.invalid/";
        Check("no internet (the address can't be found)", Fails(delegate { new Updater(nobody).Check(CancellationToken.None); }) == "Offline");
        nobody.Releases = github.Address.Replace("http:", "https:");
        Check("a server that can't do secure connections", Fails(delegate { new Updater(nobody).Check(CancellationToken.None); }) != "");

        // Spam: many checks at once send one request.
        github.Pages["latest/download/update.txt"] = s => { Thread.Sleep(400); FakeGitHub.Page(real)(s); };
        var before = github.Count;
        Task.WaitAll(Enumerable.Range(0, 30).Select(i => Task.Run(delegate { Fails(delegate { up.Check(CancellationToken.None); }); })).ToArray());
        Check("thirty checks at once are one request", github.Count == before + 1);

        // Downloading
        var v3 = Updater.Read(real, cfg.Keys);
        Func<Action<Stream>, string> download = page => { github.Pages["download/v3.0/ElectronicTools.exe"] = page; return Fails(delegate { up.Download(v3, p => { }, CancellationToken.None); }); };
        double last = 0;
        github.Pages["download/v3.0/ElectronicTools.exe"] = FakeGitHub.Page(good);
        Check("downloads the version that was signed", up.Download(v3, p => last = p, CancellationToken.None).SequenceEqual(good) && last == 1);
        var changed = (byte[])good.Clone();
        changed[200] ^= 1;
        Check("a damaged download is refused", download(FakeGitHub.Page(changed)) == "Broken" && download(FakeGitHub.Page(good.Take(good.Length - 1).ToArray())) == "Broken");
        Check("a longer download is refused", download(FakeGitHub.Page(good.Concat(new byte[1]).ToArray())) == "Strange");
        Check("a lost connection is noticed", download(FakeGitHub.Page(good, 1000)) == "Offline" && download(s => { FakeGitHub.Send(s, "HTTP/1.1 200 OK\r\nContent-Length: " + good.Length + "\r\n\r\nMZ"); Thread.Sleep(4000); }) == "Offline");
        using (var stop = new CancellationTokenSource(300))
        {
            github.Pages["download/v3.0/ElectronicTools.exe"] = s => Thread.Sleep(3000);
            clock.Restart();
            Check("can be cancelled", Fails(delegate { up.Download(v3, p => { }, stop.Token); }) == "cancelled" && clock.ElapsedMilliseconds < 1400);
        }

        // Changing keys: 2.6 only trusts the old pair. The bridge is signed with the old recovery key and stays in every later release.
        using (var newKey = new RSACryptoServiceProvider(3072) { PersistKeyInCsp = false })
        {
            github.Pages["latest/download/update.txt"] = FakeGitHub.Page(Sign("3.1", good, recoveryKey));
            github.Pages["download/v3.1/ElectronicTools.exe"] = FakeGitHub.Page(good);
            var bridge = up.Check(CancellationToken.None);
            var first = bridge.Version == "3.1" && up.Download(bridge, p => { }, CancellationToken.None).Length == good.Length;
            string second = Sign("3.5", good, newKey), own = Sign("3.1", good, newKey);
            var newKeys = new[] { newKey.ToXmlString(false) };
            Check("a change of keys leaves nobody behind", first && Updater.Read(second, cfg.Keys) == null && Updater.Read(second, newKeys).Version == "3.5" && Updater.Read(own, newKeys).Version == "3.1");
        }

        // The trial start
        Check("a version that opens passes the trial", Fails(delegate { up.Try(good); }) == "");
        Check("a version that fails doesn't", Fails(delegate { up.Try(bad); }) == "Start");
        clock.Restart();
        Check("a version that hangs doesn't", Fails(delegate { up.Try(hangs); }) == "Start" && clock.ElapsedMilliseconds < 8000);
        Check("a file that isn't a program doesn't", Fails(delegate { up.Try(Encoding.ASCII.GetBytes("hello")); }) == "Start");
        Check("no trial folder stays behind", Directory.GetDirectories(Path.GetDirectoryName(cfg.Program)).Length == 0);

        // Replacing. The program really runs meanwhile, twice.
        Func<string[]> files = () => Directory.GetFiles(Path.GetDirectoryName(cfg.Program)).Select(Path.GetFileName).OrderBy(n => n).ToArray();
        Process one = Process.Start(cfg.Program), two = Process.Start(cfg.Program);
        Thread.Sleep(300);
        Check("the place is fine, and the check leaves nothing", Fails(up.CheckPlace) == "" && files().Length == 1);
        using (File.Open(cfg.Program, FileMode.Open, FileAccess.Read, FileShare.Read))
            Check("a locked exe stays as it is", Fails(delegate { up.Replace(v3, good); }) == "Blocked" && files().SequenceEqual(new[] { "ElectronicTools.exe" }) && Sha(File.ReadAllBytes(cfg.Program)) == Sha(running));
        var look = File.Open(cfg.Program, FileMode.Open, FileAccess.Read, FileShare.Read);   // an antivirus that looks for a moment
        Task.Delay(500).ContinueWith(t => look.Dispose());
        Check("waits for an antivirus", Fails(delegate { up.Replace(v3, good); }) == "" && Sha(File.ReadAllBytes(cfg.Program)) == v3.Sha256);
        Check("the running copies don't notice", !one.HasExited && !two.HasExited);
        Check("a second copy finds the work done", Fails(delegate { up.Replace(v3, good); }) == "" && files().Count(f => f.EndsWith(".old")) == 1);
        File.WriteAllText(cfg.Program + ".config", "someone else's");
        var strange = Directory.CreateDirectory(cfg.Trials + new string('a', 32)).FullName;   // not made by this copy of the app
        File.WriteAllText(Path.Combine(strange, "ElectronicTools.exe"), "x");
        File.WriteAllText(cfg.Program + ".12345678.old.txt", "someone else's");
        Task.Delay(700).ContinueWith(t => { one.Kill(); two.Kill(); });
        up.CleanUp();
        Check("cleans up once the old copies are closed, and only its own files", files().SequenceEqual(new[] { "ElectronicTools.exe", "ElectronicTools.exe.12345678.old.txt", "ElectronicTools.exe.config" }));
        Check("folders it didn't make itself are left alone", File.Exists(Path.Combine(strange, "ElectronicTools.exe")));
        File.SetAttributes(cfg.Program, FileAttributes.ReadOnly);
        Check("a read-only exe is named before the download", Fails(up.CheckPlace) == "Blocked");
        File.SetAttributes(cfg.Program, FileAttributes.Normal);
        var cloud = UpdateSettings("cloud", running, "2.9.0.0");   // a place without hard links
        cloud.Links = false;
        using (var app = Process.Start(cloud.Program))
        {
            Thread.Sleep(300);
            using (File.Open(cloud.Program, FileMode.Open, FileAccess.Read, FileShare.Read))
                Check("without hard links: a locked exe stays as it is", Fails(delegate { new Updater(cloud).Replace(v3, good); }) == "Blocked" && Sha(File.ReadAllBytes(cloud.Program)) == Sha(running) && Directory.GetFiles(Path.GetDirectoryName(cloud.Program)).Length == 1);
            Check("without hard links: a running exe is replaced", Fails(delegate { new Updater(cloud).Replace(v3, good); }) == "" && Sha(File.ReadAllBytes(cloud.Program)) == v3.Sha256 && !app.HasExited);
            app.Kill();
        }
        // The worst case there: something grabs both helper files as soon as they appear, for longer than we wait.
        cloud = UpdateSettings("cloud2", running, "2.9.0.0");
        cloud.Links = false;
        using (var app = Process.Start(cloud.Program))
        {
            var held = new List<FileStream>();
            var over = false;
            var grab = new Thread(delegate ()
            {
                var seen = new HashSet<string>();
                while (!over)
                    foreach (var f in Directory.GetFiles(Path.GetDirectoryName(cloud.Program), "*.exe.*").Where(f => !seen.Contains(f)))
                        try { held.Add(new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.Read)); seen.Add(f); } catch (IOException) { }
            });
            grab.Start();
            var result = Fails(delegate { new Updater(cloud).Replace(v3, good); });
            over = true;
            grab.Join();
            foreach (var h in held) h.Dispose();
            var now = File.Exists(cloud.Program) ? Sha(File.ReadAllBytes(cloud.Program)) : "gone";
            Check("without hard links: there is a complete exe even in the worst case", now == (result == "" ? v3.Sha256 : Sha(running)));
            app.Kill();
        }
        using (var ready = new ManualResetEvent(false))
        using (var done = new ManualResetEvent(false))
        {
            var other = new Thread(delegate () { using (var m = new Mutex(true, @"Local\ElectronicTools-update")) { ready.Set(); done.WaitOne(); m.ReleaseMutex(); } });
            other.Start();
            ready.WaitOne();
            Check("two copies never work on the files at once", Fails(delegate { up.Replace(v3, running); }) == "Blocked" && Fails(delegate { up.Try(good); }) == "Blocked");
            done.Set();
            other.Join();
        }
        var newer = UpdateSettings("newer", File.ReadAllBytes(typeof(Tests).Assembly.Location), "0.1.0.0");   // a real version number on disk
        Check("a newer exe on disk is never replaced", new Updater(newer).Installed() != null && Fails(delegate { new Updater(newer).Replace(v3, good); }) == "" && Sha(File.ReadAllBytes(newer.Program)) != v3.Sha256);

        // Folders that only administrators may open
        var mine = new DirectorySecurity();
        mine.AddAccessRule(new FileSystemAccessRule(new System.Security.Principal.SecurityIdentifier(System.Security.Principal.WellKnownSidType.BuiltinUsersSid, null), FileSystemRights.Write, AccessControlType.Allow));
        Check("a folder that others can open isn't trusted", Engine.OnlyAdmins(Engine.AdminsOnly()) && !Engine.OnlyAdmins(mine));
        Check("the real app uses GitHub, two keys and a locked folder", new UpdateConfig().Releases == "https://github.com/tarasenkofedor/electronictools/releases/" && new UpdateConfig().Keys.Length == 2 && new UpdateConfig().Locked);
    }
}
