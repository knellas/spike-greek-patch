using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace SpikeGreek {
    public static class PatchCore {
        public const string OriginalHash = "8B9B25B9450238DBC8ADB595657C240FA601085DED9A250C648BFE8F64C26DC5";
        public const string GreekHash = "2CF9FD1CEF36AB41BE5CC1EDADCB189D6D7E7A40D678707C7CB22389A9888458";
        public const string DllName = "LEGO Education SPIKE.dll";
        public const string BackupName = DllName + ".3.6.1.orig";
        public const long DllSize = 1324143104;

        public static string Hash(string path) {
            using (var stream = File.OpenRead(path))
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
        }

        private static void CheckClosed() {
            var processes = Process.GetProcessesByName("SPIKE-win-3.6.1.22676-allcontent");
            bool running = processes.Length > 0;
            foreach (var process in processes) process.Dispose();
            if (running) throw new InvalidOperationException("Κλείστε πρώτα το SPIKE, αφού αποθηκεύσετε τα έργα σας.");
        }

        public static void ApplyDelta(Stream compressed, Stream output) {
            using (var gzip = new GZipStream(compressed, CompressionMode.Decompress, true))
            using (var reader = new BinaryReader(gzip, Encoding.UTF8, true)) {
                if (Encoding.ASCII.GetString(reader.ReadBytes(8)) != "SPKGR001" ||
                    reader.ReadInt64() != DllSize || output.Length != DllSize)
                    throw new InvalidDataException("Μη έγκυρο αρχείο patch.");
                long end = 0;
                while (true) {
                    long offset = reader.ReadInt64();
                    int length = reader.ReadInt32();
                    if (offset == -1 && length == 0) break;
                    if (offset < end || length <= 0 || length > 1024 * 1024 || offset > DllSize - length)
                        throw new InvalidDataException("Μη έγκυρα δεδομένα patch.");
                    byte[] data = reader.ReadBytes(length);
                    if (data.Length != length) throw new EndOfStreamException("Ελλιπές αρχείο patch.");
                    output.Position = offset;
                    output.Write(data, 0, data.Length);
                    end = offset + length;
                }
                if (gzip.ReadByte() != -1) throw new InvalidDataException("Πρόσθετα δεδομένα στο patch.");
            }
        }

        // All changes are staged next to the DLL and checked before atomic replacement.
        public static string Run(string directory, bool restore, Action<string> progress) {
            string dir = Path.GetFullPath(directory);
            string target = Path.Combine(dir, DllName);
            string backup = Path.Combine(dir, BackupName);
            if (!File.Exists(target)) throw new FileNotFoundException("Δεν βρέθηκε το DLL του SPIKE στον επιλεγμένο φάκελο.");
            CheckClosed();
            progress("Έλεγχος έκδοσης και SHA-256…");
            if (new FileInfo(target).Length != DllSize)
                throw new InvalidDataException("Η εγκατάσταση δεν είναι η υποστηριζόμενη έκδοση SPIKE 3.6.1.22676.");
            string current = Hash(target);
            if (current != OriginalHash && current != GreekHash)
                throw new InvalidDataException("Μη συμβατή ή τροποποιημένη εγκατάσταση. Υποστηρίζεται μόνο το συγκεκριμένο SPIKE 3.6.1.22676.");
            string desired = restore ? OriginalHash : GreekHash;
            if (current == desired) return restore ? "Το SPIKE είναι ήδη στην αρχική έκδοση." : "Τα ελληνικά είναι ήδη εγκατεστημένα.";
            if (File.Exists(backup)) {
                if (Hash(backup) != OriginalHash)
                    throw new InvalidDataException("Το υπάρχον αντίγραφο ασφαλείας δεν είναι έγκυρο. Δεν έγινε καμία αλλαγή.");
            } else if (restore) {
                throw new FileNotFoundException("Δεν βρέθηκε το αρχικό αντίγραφο ασφαλείας. Χρειάζεται επανεγκατάσταση του επίσημου SPIKE.");
            }
            string temporary = Path.Combine(dir, ".spike-greek-" + Guid.NewGuid().ToString("N") + ".tmp");
            try {
                progress(restore ? "Προετοιμασία επαναφοράς…" : "Προετοιμασία ελληνικής έκδοσης…");
                using (var source = File.OpenRead(restore ? backup : target))
                using (var staged = new FileStream(temporary, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None)) {
                    source.CopyTo(staged);
                    if (!restore) {
                        using (Stream delta = Assembly.GetExecutingAssembly().GetManifestResourceStream("spike-greek.delta.gz")) {
                            if (delta == null) throw new InvalidDataException("Το ενσωματωμένο patch λείπει.");
                            ApplyDelta(delta, staged);
                        }
                    }
                    staged.Flush(true);
                }
                progress("Επαλήθευση αποτελέσματος…");
                if (Hash(temporary) != desired) throw new InvalidDataException("Αποτυχία επαλήθευσης. Το SPIKE δεν τροποποιήθηκε.");
                CheckClosed();
                if (Hash(target) != current) throw new IOException("Η εγκατάσταση άλλαξε κατά τον έλεγχο. Δοκιμάστε ξανά.");
                if (!restore && !File.Exists(backup)) {
                    progress("Δημιουργία αντιγράφου ασφαλείας…");
                    File.Copy(target, backup, false);
                }
                if (Hash(backup) != OriginalHash) throw new InvalidDataException("Αποτυχία επαλήθευσης αντιγράφου ασφαλείας.");
                progress("Ολοκλήρωση…");
                File.Replace(temporary, target, null);
                if (Hash(target) != desired) throw new IOException("Ο τελικός έλεγχος απέτυχε. Χρησιμοποιήστε την επαναφορά.");
                return restore ? "Η αρχική έκδοση αποκαταστάθηκε. Μπορείτε να ανοίξετε το SPIKE." :
                    "Η εγκατάσταση ολοκληρώθηκε! Ανοίξτε το SPIKE και επιλέξτε Settings → Language → Ελληνικά.";
            } finally {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }
    }
}
