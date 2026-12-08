// Looks for a newer version on GitHub, checks it, tries it out and puts it in the place of the running exe. Why it works this way:
// llm-corner/decisions/DEC-006. Frozen for all versions from 2.6 on (contract C11): the address, the file names, the bytes of update.txt, "--check".
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Cache;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace ElectronicTools
{
    /// <summary>Offline: no answer. Trouble: GitHub answered with an error. Missing: the file isn't there. Insecure: no trusted connection. Strange: the answer isn't ours.
    /// Broken: a damaged download. Start: the new version doesn't run on this PC. Blocked: the exe can't be replaced where it is.</summary>
    public enum UpdateProblem { Offline, Trouble, Missing, Insecure, Strange, Broken, Start, Blocked }

    public sealed class UpdateError : Exception
    {
        public readonly UpdateProblem Kind;
        public UpdateError(UpdateProblem kind, Exception inner = null) : base(kind.ToString(), inner) { Kind = kind; }
    }

    /// <summary>A version, as described by the signed update.txt of the newest release.</summary>
    public sealed class Update { public string Version, Sha256; public int Size; }

    /// <summary>What the updater works with. Only the tests change it. The released app takes none of this from arguments, files, the registry or the environment.</summary>
    public sealed class UpdateConfig
    {
        public const string Project = "https://github.com/tarasenkofedor/electronictools";
        public string Releases = Project + "/releases/";
        public string[] Keys = Updater.PublicKeys;
        public string Program = Assembly.GetExecutingAssembly().Location;
        public Version Current = Assembly.GetExecutingAssembly().GetName().Version;
        /// <summary>New folders for the trial start of a new version begin with this. Locked: only administrators and SYSTEM can open them.</summary>
        public string Trials = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "ElectronicTools-");
        public bool Locked = true;
        /// <summary>False is for places that know no hard links, like OneDrive folders and USB sticks with exFAT.</summary>
        public bool Links = true;
        public int Quiet = 15000, Stalled = 30000, CheckLimit = 20000, DownloadLimit = 3600000, TrialLimit = 30000, BusyLimit = 5000;   // milliseconds
    }

    public sealed class Updater
    {
        /// <summary>Starts the app only to see whether its window opens on this PC. It changes nothing. Exit code 0 means yes.</summary>
        public const string TrialArgument = "--check";

        /// <summary>The release key and the recovery key. A signature from either counts. The private halves are never in this repository.</summary>
        public static readonly string[] PublicKeys =
        {
            "<RSAKeyValue><Modulus>m2QRow1pCmmR+nAvd2kJiY0dWAvfJlp82SFAwCn7zO/2rRyP2mVId9zMEPi97kkcjZvJVOpsYUBiJz9eT3n4ds1TSvXEDUVV2b6ojvh9r/qra7gZ5e/SlPcUGZ6XFYlabS6gLHyssVj7zkXCbHbdkXL6+teIJ7fyvmxhCsuxVtQj34R9DwMu1f9SfNCzjwChKJ8WMVsXj/iDmUGl7ScYqsYA4U5MzA+OmN32MwsuiFKIieQMEqtG2nUfk+MobuCjyyD3Gnc1kbtO+/eciossK1tETpEt41DXXw9qL6fK8jn+hFjhqdf0OuG2TEpuEwbcHdaDDD+S9QD+g+aAjA6hrcejnrA+MjaJe5lk0TPG6Hbe2KzsNmAetZstrcsf8qC7hCEj2g+NOo82OsJliObrFBHo35B54+1QrJjgYj1gf7nA1ytKwnj3IVG/6H4nhFpCXseBG18/QmPcf0cmkPr4QjF1nOxBwS9wOPY6G9BFdiuufzeCvCRlEmXAbq5H0mEF</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>",
            "<RSAKeyValue><Modulus>pZNQhdtHtLcHK8cxHgZzXtVIH7ZEbboELe7yu3+j4znXXO1fx7Ueqz5EM4Uw5U/JEPEULm3b/XEgV6A/1OA6U4oGXYRxGJ50hEob0bHYhDdVqY8rYe4jOLHhYq8aPS5xf9XuP4Ugj0+Q49/Vn9BAy47JQpRBWGsY6GUXjYoNar8ANjsL8q3j5feq6HGKk2D4N+PkGliJfUw05d6sb58aS//a/gk8nyNJpYYFt4LIJzQd7hCP8qaDrVO2wQ3Mqdh58/wLIhLMn9H66K0r4Smuzk5QwROBkB81Qgi7LV1BE/PmL7bralwRac23j1y3MPzFWVn6tt22CgB0ZsaOlKlInm1Fdf9gdE3p6sIYVvx2b8ByvIeRj+4yPb9Wj/y8/xEkohRBrAS1lAY+7tZtOpkYl0F6n4QoCcdo3VQJPFQKBph68yifNNUQnnIA/Ic1hXjB19Ob5NYTzrWmEDqDQ++g4RWQezmCgk48nDrHJTO9pJsgucmU4a0Z3Btif9hKstvJ</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>"
        };

        const int MaxSize = 300000000;
        static readonly Regex Format = new Regex(@"\A(ElectronicTools update\nversion ([0-9]{1,4}(?:\.[0-9]{1,4}){1,2})\nsize ([0-9]{1,9})\nsha256 ([0-9A-F]{64})\n)signature ([A-Za-z0-9+/]{512})\n\z", RegexOptions.CultureInvariant);

        readonly UpdateConfig cfg;
        int working;

        public Updater(UpdateConfig c) { cfg = c; }

        // ---------- looking ----------

        /// <summary>The newer version, or null if this one is the newest. Only one request at a time, whatever the window does.</summary>
        public Update Check(CancellationToken stop)
        {
            if (Interlocked.Exchange(ref working, 1) == 1) throw new UpdateError(UpdateProblem.Trouble);
            try
            {
                var found = Read(Encoding.ASCII.GetString(Get("latest/download/update.txt", 4096, cfg.Quiet, cfg.CheckLimit, stop, null)), cfg.Keys);
                if (found == null) throw new UpdateError(UpdateProblem.Strange);
                return Full(new Version(found.Version)) > Full(cfg.Current) ? found : null;
            }
            finally { Interlocked.Exchange(ref working, 0); }
        }

        static Version Full(Version v) { return new Version(v.Major, v.Minor, Math.Max(0, v.Build)); }

        /// <summary>Reads update.txt. Null if a single byte is different from what was signed. release.ps1 uses this too.</summary>
        public static Update Read(string text, string[] keys)
        {
            var m = Format.Match(text);
            if (!m.Success) return null;
            byte[] signed = Encoding.ASCII.GetBytes(m.Groups[1].Value), signature = Convert.FromBase64String(m.Groups[5].Value);
            if (!keys.Any(k => Verify(signed, signature, k))) return null;
            return new Update { Version = m.Groups[2].Value, Size = int.Parse(m.Groups[3].Value), Sha256 = m.Groups[4].Value };
        }

        static bool Verify(byte[] data, byte[] signature, string key)
        {
            using (var rsa = new RSACryptoServiceProvider())
            {
                rsa.PersistKeyInCsp = false;
                rsa.FromXmlString(key);
                return rsa.VerifyData(data, "SHA256", signature);
            }
        }

        /// <summary>The version on disk if it is newer than the running one, because another open copy of the app was updated. Otherwise null.</summary>
        public string Installed()
        {
            try
            {
                var v = FileVersionInfo.GetVersionInfo(cfg.Program);
                var disk = new Version(v.FileMajorPart, v.FileMinorPart, v.FileBuildPart);
                return disk > Full(cfg.Current) ? disk.ToString(disk.Build > 0 ? 3 : 2) : null;
            }
            catch (IOException) { return null; }
        }

        // ---------- downloading ----------

        /// <summary>The new exe. It stays in memory until it has been checked, so a lost connection changes nothing.</summary>
        public byte[] Download(Update u, Action<double> progress, CancellationToken stop)
        {
            if (u.Size < 1 || u.Size > MaxSize) throw new UpdateError(UpdateProblem.Strange);
            var data = Get("download/v" + u.Version + "/ElectronicTools.exe", u.Size, cfg.Stalled, cfg.DownloadLimit, stop, n => progress((double)n / u.Size));
            if (data.Length != u.Size || Hash(new MemoryStream(data)) != u.Sha256) throw new UpdateError(UpdateProblem.Broken);
            return data;
        }

        static string Hash(Stream s) { using (s) using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(s)).Replace("-", ""); }

        const int Tls12 = 3072, Tls13 = 12288;

        byte[] Get(string page, int max, int quiet, int limit, CancellationToken stop, Action<int> progress)
        {
            try { return Get(Tls12, page, max, quiet, limit, stop, progress); }
            catch (UpdateError e)
            {
                // One day GitHub may no longer speak TLS 1.2. Asking for 1.3 right away would fail on Windows 10.
                var web = e.InnerException as WebException;
                if (web == null || web.Status != WebExceptionStatus.SecureChannelFailure) throw;
            }
            return Get(Tls12 | Tls13, page, max, quiet, limit, stop, progress);
        }

        byte[] Get(int tls, string page, int max, int quiet, int limit, CancellationToken stop, Action<int> progress)
        {
            try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)tls; }
            catch (NotSupportedException e) { throw new UpdateError(UpdateProblem.Insecure, e); }
            var request = (HttpWebRequest)WebRequest.Create(cfg.Releases + page);
            request.UserAgent = "ElectronicTools";
            request.Timeout = request.ReadWriteTimeout = quiet;
            request.MaximumAutomaticRedirections = 5;
            request.KeepAlive = false;
            request.CachePolicy = new RequestCachePolicy(RequestCacheLevel.NoCacheNoStore);
            // No Windows sign-in for proxies, on purpose: a hostile Wi-Fi could ask for it.
            using (var end = CancellationTokenSource.CreateLinkedTokenSource(stop))
            using (end.Token.Register(request.Abort))
            {
                end.CancelAfter(limit);   // the request's own limits don't cover an answer that drips in slowly
                try
                {
                    using (var answer = request.GetResponse())
                    using (var from = answer.GetResponseStream())
                    using (var to = new MemoryStream())
                    {
                        if (answer.ResponseUri.Scheme != request.RequestUri.Scheme) throw new UpdateError(UpdateProblem.Strange);
                        var part = new byte[16384];
                        for (int n; (n = from.Read(part, 0, part.Length)) > 0;)
                        {
                            to.Write(part, 0, n);
                            if (to.Length > max) throw new UpdateError(UpdateProblem.Strange);
                            if (progress != null) progress((int)to.Length);
                        }
                        if (to.Length < answer.ContentLength) throw new UpdateError(UpdateProblem.Offline);   // cut off: .NET doesn't notice by itself
                        return to.ToArray();
                    }
                }
                catch (WebException e) { stop.ThrowIfCancellationRequested(); throw new UpdateError(Explain(e), e); }
                catch (IOException e) { stop.ThrowIfCancellationRequested(); throw new UpdateError(UpdateProblem.Offline, e); }
                catch (ObjectDisposedException e) { stop.ThrowIfCancellationRequested(); throw new UpdateError(UpdateProblem.Offline, e); }
            }
        }

        static UpdateProblem Explain(WebException e)
        {
            var answer = e.Response as HttpWebResponse;
            if (answer != null)
                using (answer)
                    return answer.StatusCode == HttpStatusCode.ProxyAuthenticationRequired ? UpdateProblem.Insecure : answer.StatusCode == HttpStatusCode.NotFound ? UpdateProblem.Missing : UpdateProblem.Trouble;
            return e.Status == WebExceptionStatus.TrustFailure || e.Status == WebExceptionStatus.SecureChannelFailure ? UpdateProblem.Insecure : UpdateProblem.Offline;
        }

        // ---------- trying it out ----------

        /// <summary>Lets the new version prove that it opens on this PC, before anything is replaced.</summary>
        public void Try(byte[] data) { if (!Alone(LongWait, delegate { RunTrial(data); })) throw new UpdateError(UpdateProblem.Blocked); }

        void RunTrial(byte[] data)
        {
            var dir = cfg.Trials + Guid.NewGuid().ToString("N");
            var exe = Path.Combine(dir, "ElectronicTools.exe");
            try
            {
                if (Directory.Exists(dir)) throw new IOException(dir);
                // The folder is locked from its first moment, so no other program can swap the file that we start as administrator.
                if (cfg.Locked) Directory.CreateDirectory(dir, Engine.AdminsOnly()); else Directory.CreateDirectory(dir);
                Write(exe, data);
                using (var p = Process.Start(new ProcessStartInfo(exe, TrialArgument) { UseShellExecute = false, WorkingDirectory = dir }))
                {
                    if (!p.WaitForExit(cfg.TrialLimit))
                    {
                        p.Kill();
                        p.WaitForExit(5000);
                        throw new UpdateError(UpdateProblem.Start);
                    }
                    if (p.ExitCode != 0) throw new UpdateError(UpdateProblem.Start);
                }
            }
            catch (Exception e)
            {
                if (e is Win32Exception || e is InvalidOperationException) throw new UpdateError(UpdateProblem.Start, e);
                if (e is IOException || e is UnauthorizedAccessException) throw new UpdateError(UpdateProblem.Blocked, e);   // for example a full disk
                throw;
            }
            finally { for (var i = 0; i < 15 && !RemoveTrial(dir); i++) Thread.Sleep(200); }
        }

        static void Write(string file, byte[] data)
        {
            using (var f = new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                f.Write(data, 0, data.Length);
                f.Flush(true);
            }
        }

        // Only for the folder this copy has just made, and never recursively. Folders that were there before are left alone, whatever their name: every
        // account on the PC can create folders in ProgramData, and deleting in them as administrator could hit something else.
        static bool RemoveTrial(string dir)
        {
            try
            {
                if (!Directory.Exists(dir) || (File.GetAttributes(dir) & FileAttributes.ReparsePoint) != 0) return true;
                File.Delete(Path.Combine(dir, "ElectronicTools.exe"));
                Directory.Delete(dir, false);
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        // ---------- replacing ----------

        /// <summary>Whether the exe can be replaced where it is, before anything is downloaded.</summary>
        public void CheckPlace()
        {
            var file = Helper(".new");
            try
            {
                if ((File.GetAttributes(cfg.Program) & FileAttributes.ReadOnly) != 0) throw new UpdateError(UpdateProblem.Blocked);
                Write(file, new byte[1]);
            }
            catch (IOException e) { throw new UpdateError(UpdateProblem.Blocked, e); }
            catch (UnauthorizedAccessException e) { throw new UpdateError(UpdateProblem.Blocked, e); }
            finally { TryDelete(file); }
        }

        string Helper(string end) { return cfg.Program + "." + Guid.NewGuid().ToString("N").Substring(0, 8) + end; }

        /// <summary>Puts the new exe in the place of the running one in a single step: there is always a complete exe with that name, even if the power fails.
        /// Only where Windows knows no hard links, the old exe steps aside first, normally for a fraction of a second. After an error the old exe is back.</summary>
        public void Replace(Update u, byte[] data)
        {
            if (!Alone(LongWait, delegate
            {
                string fresh = Helper(".new"), old = Helper(".old");
                try
                {
                    // Another open copy of the app may have been faster.
                    if (Installed() != null || Hash(new FileStream(cfg.Program, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) == u.Sha256) return;
                    Write(fresh, data);
                    // Windows only lets go of the name of a running exe if the file has a second name.
                    if (!cfg.Links || !CreateHardLink(old, cfg.Program, IntPtr.Zero)) Move(cfg.Program, old);
                    Move(fresh, cfg.Program);
                }
                catch (Exception e)
                {
                    if (!File.Exists(cfg.Program))
                    {
                        try { Move(old, cfg.Program); }
                        catch (Win32Exception) { File.Copy(old, cfg.Program); }   // something holds the old file, but a copy does it too
                    }
                    TryDelete(fresh);
                    TryDelete(old);
                    if (e is IOException || e is UnauthorizedAccessException || e is Win32Exception) throw new UpdateError(UpdateProblem.Blocked, e);
                    throw;
                }
            })) throw new UpdateError(UpdateProblem.Blocked);
        }

        void Move(string from, string to)
        {
            for (var t = Stopwatch.StartNew(); !MoveFileEx(from, to, ReplaceExisting | WriteThrough); Thread.Sleep(100))
            {
                var error = Marshal.GetLastWin32Error();   // 5 and 32: something like an antivirus is looking at the file
                if ((error != 5 && error != 32) || t.ElapsedMilliseconds > cfg.BusyLimit) throw new Win32Exception(error);
            }
        }

        int LongWait { get { return cfg.TrialLimit + 2 * cfg.BusyLimit; } }   // until another copy is done with its trial and replacement

        // Only one copy of the app may work on the files at a time. False if it isn't our turn within the given milliseconds.
        static bool Alone(int wait, Action work)
        {
            Mutex turn;
            try { turn = new Mutex(false, @"Local\ElectronicTools-update"); }
            catch (UnauthorizedAccessException) { return false; }
            using (turn)
            {
                try { if (!turn.WaitOne(wait)) return false; }
                catch (AbandonedMutexException) { }   // the other copy is gone, so it is our turn
                try { work(); }
                finally { turn.ReleaseMutex(); }
                return true;
            }
        }

        const int ReplaceExisting = 1, WriteThrough = 8;
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool CreateHardLink(string name, string existing, IntPtr security);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool MoveFileEx(string from, string to, int flags);

        // ---------- cleaning up ----------

        /// <summary>Deletes what earlier updates left next to the exe. The old version may still need a moment to close.</summary>
        public void CleanUp()
        {
            for (var i = 0; i < 20; i++)
            {
                var left = 1;
                try { Alone(0, delegate { left = Leftovers().Count(f => !TryDelete(f)); }); }
                catch (IOException) { return; }
                catch (UnauthorizedAccessException) { return; }
                if (left == 0) return;
                Thread.Sleep(500);
            }
        }

        List<string> Leftovers()
        {
            var name = Path.GetFileName(cfg.Program);
            var ours = new Regex(@"\A" + Regex.Escape(name) + @"\.[0-9a-f]{8}\.(old|new)\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            return Directory.GetFiles(Path.GetDirectoryName(cfg.Program), name + ".*").Where(f => ours.IsMatch(Path.GetFileName(f))).ToList();
        }

        static bool TryDelete(string file)
        {
            try { File.Delete(file); return true; }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }
    }
}
