using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace Stockpile
{
    // Timestamps and the digest bind the preview to one exact source.
    internal sealed class PlayerHint
    {
        internal DateTime SavedUtc;
        internal byte[] SourceDigest;
        internal string Source;
        internal int Offset;

        internal static bool Generated(string name)
        {
            return name.StartsWith("Stockpile copy ",StringComparison.OrdinalIgnoreCase) ||
                Regex.IsMatch(name,@"^Trainer \d{4}-\d{2}-\d{2} \d{6}",RegexOptions.IgnoreCase);
        }
        internal static FileInfo LatestManual(IEnumerable<string> folders)
        {
            FileInfo newest=null;
            bool tied=false;
            foreach(string folder in folders) {
                var dir=new DirectoryInfo(folder);
                if(!dir.Exists || (dir.Attributes & FileAttributes.ReparsePoint)!=0)continue;
                foreach(var file in dir.EnumerateFiles("*"+Extension)) {
                    if(!file.Extension.Equals(Extension,StringComparison.OrdinalIgnoreCase) ||
                       (file.Attributes & FileAttributes.ReparsePoint)!=0 || Generated(file.Name) ||
                       file.Name.Equals("-AUTOSAVE-"+Extension,StringComparison.OrdinalIgnoreCase) ||
                       file.Name.Equals("-LASTAUTOSAVE-"+Extension,StringComparison.OrdinalIgnoreCase))continue;
                    if(newest==null || file.LastWriteTimeUtc>newest.LastWriteTimeUtc){newest=file;tied=false;}
                    else if(file.LastWriteTimeUtc==newest.LastWriteTimeUtc)tied=true;
                }
            }
            return tied ? null : newest;
        }
        internal int Slot;
        internal float[] Human;
        internal float[][] Others;
        const string Extension = ".aoe2spgame";
        const int MaxExpanded = 192 * 1024 * 1024;

        internal static string[] Folders()
        {
            var found=new List<string>();
            string home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Games","Age of Empires 2 DE");
            if(!Directory.Exists(home))return found.ToArray();
            foreach(var profile in new DirectoryInfo(home).EnumerateDirectories()){
                if(!Regex.IsMatch(profile.Name,@"^[1-9][0-9]*$") || (profile.Attributes&FileAttributes.ReparsePoint)!=0)continue;
                var dir=new DirectoryInfo(Path.Combine(profile.FullName,"savegame"));
                if(dir.Exists && (dir.Attributes&FileAttributes.ReparsePoint)==0)found.Add(dir.FullName);
            }
            return found.ToArray();
        }

        internal static PlayerHint FromFile(string filename)
        {
            if (String.IsNullOrWhiteSpace(filename)) return null;
            try {
                var file = new FileInfo(filename);
                if (!file.Exists || !String.Equals(file.Extension, Extension, StringComparison.OrdinalIgnoreCase)
                    || (file.Attributes & FileAttributes.ReparsePoint) != 0) return null;
                DateTime stamp;
                byte[] compressed;
                using (var stream = new FileStream(file.FullName, FileMode.Open, FileAccess.Read, FileShare.Read)) {
                    if (stream.Length < 64 || stream.Length > 64L * 1024 * 1024) return null;
                    stamp = File.GetLastWriteTimeUtc(file.FullName);
                    compressed = new byte[(int)stream.Length];
                    int read = 0;
                    while (read < compressed.Length) {
                        int n = stream.Read(compressed, read, compressed.Length - read);
                        if (n == 0) return null;
                        read += n;
                    }
                }
                var result = FindPlayer(Inflate(compressed));
                if (result == null || File.GetLastWriteTimeUtc(file.FullName) != stamp) return null;
                result.SavedUtc = stamp;
                result.Source=file.FullName;
                using(var sha=System.Security.Cryptography.SHA256.Create())result.SourceDigest=sha.ComputeHash(compressed);
                return result;
            } catch (InvalidDataException) { return null; }
              catch (IOException) { return null; }
              catch (UnauthorizedAccessException) { return null; }
              catch (ArgumentException) { return null; }
              catch (NotSupportedException) { return null; }
              catch (System.Security.SecurityException) { return null; }
        }

        // Reject a short DEFLATE stream even on older framework implementations
        // that otherwise return partial output without signalling a failure.
        sealed class CompleteInput : MemoryStream
        {
            internal CompleteInput(byte[] bytes) : base(bytes, false) { }
            public override int Read(byte[] buffer, int offset, int count)
            {
                long left = Length - Position;
                if (count > 0) count = left > 8192 ? (int)Math.Min(count, left - 8192) : 1;
                int n = base.Read(buffer, offset, count);
                if (n == 0 && count > 0) throw new InvalidDataException();
                return n;
            }
        }

        internal static byte[] Inflate(byte[] compressed)
        {
            using (var s = new CompleteInput(compressed))
            using (var z = new DeflateStream(s, CompressionMode.Decompress))
            using (var dst = new MemoryStream()) {
                var buffer = new byte[65536];
                int n;
                while ((n = z.Read(buffer, 0, buffer.Length)) > 0) {
                    if (dst.Length + n > MaxExpanded) throw new InvalidDataException();
                    dst.Write(buffer, 0, n);
                }
                if (s.Position != s.Length) throw new InvalidDataException();
                return dst.ToArray();
            }
        }

        // Require the DE 9.4 header, 601-attribute
        // records with their own diplomacy entries, Gaia and exactly one human.
        internal static PlayerHint FindPlayer(byte[] d)
        {
            if (d.Length < 5000 || Encoding.ASCII.GetString(d, 0, 8) != "VER 9.4\0"
                || BitConverter.ToSingle(d, 8) != -1) return null;
            var marks = new List<int>();
            for (int m = 64; m <= d.Length - 6 - 601*4; m++) {
                if (d[m] != 0x16 || d[m-1] != 0 || d[m+1] != 0x59 || d[m+2] != 2 ||
                    d[m+3] != 0 || d[m+4] != 0 || d[m+5] != 0x21) continue;
                marks.Add(m);
                if (marks.Count > 9) return null;
            }
            int n = marks.Count, slot = -1;
            if (n < 2) return null;
            for (int p = 0; p < n; ++p) {
                int m = marks[p];
                if (p != 0 && m - marks[p-1] < 601*4 + 6) return null;
                int found = 0, type = 0;
                for (int len = 1; len <= 256; len++) {
                    int l = m-2-len, h = l-7-5*n;
                    if (h < 0 || (len > 1 && d[m-len] == 0)) break;
                    if (BitConverter.ToUInt16(d,l) != len || d[h+1] != 11 || d[h] < 1 || d[h] > 3) continue;
                    if (d[h+2+p] != 0 || BitConverter.ToInt32(d,h+2+n+p*4) != 1) continue;
                    bool ok = true;
                    for (int j = 0; j < n; ++j) {
                        int stance = BitConverter.ToInt32(d, h+2+n+4*j);
                        // Eight-player DE saves can also use byte stance 4.
                        if (d[h+2+j] > 4 || stance < 0 || stance > 4) ok = false;
                    }
                    if (!ok) continue;
                    found++;
                    type = d[h];
                }
                if (found != 1 || ((p == 0) != (type == 2))) return null;
                if (type == 1) {
                    if (slot != -1) return null;
                    slot = p;
                }
            }
            if (slot < 1) return null;
            var hint = new PlayerHint { Slot = slot, Offset=marks[slot]+6, Others = new float[n-1][] };
            for (int p = 0; p < n; p++) {
                var attrs = new float[300];
                Buffer.BlockCopy(d, marks[p] + 6, attrs, 0, attrs.Length * sizeof(float));
                for (int i = 0; i < attrs.Length; i++) {
                    float f = attrs[i];
                    if (float.IsNaN(f) || float.IsInfinity(f) || (i < 4 && Math.Abs(f) > 100000000)) return null;
                }
                if (p == slot) hint.Human = attrs;
                else hint.Others[p < slot ? p : p-1] = attrs;
            }
            return hint;
        }
    }
}
