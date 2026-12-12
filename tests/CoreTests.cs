using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using SpikeGreek;

public static class CoreTests {
    static int checks;
    static void Check(bool value, string name) {
        if (!value) throw new Exception("FAIL: " + name);
        checks++; Console.WriteLine("PASS: " + name);
    }
    static void Reject(Action action, string name) {
        bool rejected = false;
        try { action(); }
        catch (IOException) { rejected = true; }
        catch (InvalidDataException) { rejected = true; }
        Check(rejected, name);
    }
    public static void Main(string[] args) {
        string original = args[0];
        string fixture = Path.GetFullPath(args[1]);
        if (Directory.Exists(fixture)) throw new Exception("Use a new fixture directory.");
        Directory.CreateDirectory(fixture);
        string target = Path.Combine(fixture, PatchCore.DllName);
        string backup = Path.Combine(fixture, PatchCore.BackupName);
        Action<string> log = message => Console.WriteLine(message);
        Reject(() => PatchCore.Run(fixture, false, log), "missing installation rejected");
        File.WriteAllText(target, "unsupported version");
        Reject(() => PatchCore.Run(fixture, false, log), "wrong-size installation rejected");
        Check(File.ReadAllText(target) == "unsupported version", "rejected file unchanged");
        File.Copy(original, target, true);
        using (var file = File.OpenWrite(target)) { file.Position = 0; file.WriteByte(0); }
        Reject(() => PatchCore.Run(fixture, false, log), "same-size modified DLL rejected");
        File.Copy(original, target, true);
        File.WriteAllText(backup, "invalid backup");
        Reject(() => PatchCore.Run(fixture, false, log), "invalid existing backup rejected");
        Check(PatchCore.Hash(target) == PatchCore.OriginalHash, "backup rejection leaves original intact");
        File.Delete(backup);
        PatchCore.Run(fixture, false, log);
        Check(PatchCore.Hash(target) == PatchCore.GreekHash, "installation matches existing Greek DLL byte-for-byte (SHA-256)");
        Check(PatchCore.Hash(backup) == PatchCore.OriginalHash, "backup matches original SHA-256");
        Check(PatchCore.Run(fixture, false, log).Contains("ήδη"), "repeat installation is idempotent");
        File.Move(backup, backup + ".test-saved");
        Reject(() => PatchCore.Run(fixture, true, log), "restore without backup rejected");
        Check(PatchCore.Hash(target) == PatchCore.GreekHash, "missing-backup rejection leaves Greek DLL intact");
        File.Move(backup + ".test-saved", backup);
        PatchCore.Run(fixture, true, log);
        Check(PatchCore.Hash(target) == PatchCore.OriginalHash, "restore matches original SHA-256");
        Check(PatchCore.Run(fixture, true, log).Contains("ήδη"), "repeat restore is idempotent");
        Check(Directory.GetFiles(fixture, "*.tmp").Length == 0, "staging files cleaned up");
        // A sparse file avoids allocating 1.3 GB of RAM for malformed-payload checks.
        string sparse = Path.Combine(fixture, "parser-test.tmp");
        using (var output = new FileStream(sparse, FileMode.CreateNew, FileAccess.ReadWrite)) {
            output.SetLength(PatchCore.DllSize);
            using (var raw = new MemoryStream()) {
                using (var gzip = new GZipStream(raw, CompressionMode.Compress, true))
                using (var writer = new BinaryWriter(gzip, Encoding.UTF8, true)) {
                    writer.Write(Encoding.ASCII.GetBytes("SPKGR001")); writer.Write(PatchCore.DllSize);
                    writer.Write(PatchCore.DllSize); writer.Write(1); writer.Write((byte)0);
                }
                raw.Position = 0;
                Reject(() => PatchCore.ApplyDelta(raw, output), "out-of-bounds delta rejected");
            }
            using (var raw = new MemoryStream(new byte[] { 1, 2, 3, 4 }))
                Reject(() => PatchCore.ApplyDelta(raw, output), "corrupt delta rejected");
        }
        File.Delete(sparse);
        Console.WriteLine("All " + checks + " checks passed. No live SPIKE installation was modified.");
    }
}
