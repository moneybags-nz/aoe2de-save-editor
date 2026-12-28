using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Linq;
using System.Globalization;
namespace Stockpile
{
    internal sealed class SaveResult
    {
        internal string Backup;
        internal PlayerHint Updated;
    }

    internal static class SaveWriter
    {
        internal const string BackupFolder="Stockpile backups";
        static IOException Changed()
        {
            return new IOException("The selected file changed. Reload it and check the totals before trying again.");
        }
        static byte[] Hash(byte[] b){using(var sha=SHA256.Create())return sha.ComputeHash(b);}
        static void CheckFile(PlayerHint item)
        {
            if(item==null || item.SourceDigest==null || String.IsNullOrWhiteSpace(item.Source))throw Changed();
            var f=new FileInfo(item.Source);
            if(!f.Exists || f.LastWriteTimeUtc!=item.SavedUtc || f.Length<64 || f.Length>64L*1024*1024 ||
                !String.Equals(f.Extension,".aoe2spgame",StringComparison.OrdinalIgnoreCase) ||
                (f.Attributes&(FileAttributes.ReparsePoint|FileAttributes.ReadOnly))!=0)throw Changed();
        }
        static byte[] Read(Stream f)
        {
            if(f.Length<64 || f.Length>64L*1024*1024)throw Changed();
            byte[] b=new byte[(int)f.Length];
            for(int i=0;i<b.Length;){
                int n=f.Read(b,i,b.Length-i);
                if(n==0)throw Changed();
                i+=n;
            }
            return b;
        }
        static byte[] ReadSource(PlayerHint item)
        {
            CheckFile(item);
            using(var f=File.Open(item.Source,FileMode.Open,FileAccess.Read,FileShare.Read)){
                var b=Read(f);
                if(!Hash(b).SequenceEqual(item.SourceDigest))throw Changed();
                return b;
            }
        }
        static void SamePlayer(PlayerHint first, PlayerHint second)
        {
            if(second==null || first.Slot!=second.Slot || first.Offset!=second.Offset ||
                first.Others.Length!=second.Others.Length)throw Changed();
        }
        internal static string Overwrite(PlayerHint item,int[] targets)
        {
            return Write(item,targets==null?null:targets.Select(x=>(float)x).ToArray()).Backup;
        }
        internal static SaveResult Write(PlayerHint item,float[] targets)
        {
            var changes=Values.Changes(item,targets);
            var original=ReadSource(item);
            var expected=PlayerHint.Inflate(original);
            var actual=PlayerHint.FindPlayer(expected);
            SamePlayer(item,actual);
            if(!actual.Human.SequenceEqual(item.Human))throw Changed();
            foreach(int i in changes){
                float value=Values.Stored(actual,i,targets[i]);
                Buffer.BlockCopy(BitConverter.GetBytes(value),0,expected,actual.Offset+4*Values.Id[i],4);
            }
            var edited=PlayerHint.FindPlayer(expected);
            SamePlayer(actual,edited);
            if(edited.Human[11]!=actual.Human[11] || changes.Any(i=>Values.Current(edited,i)!=targets[i]))
                throw new InvalidDataException("These population or resource values cannot be represented exactly.");
            byte[] packed;
            using(var ms=new MemoryStream()){
                using(var z=new DeflateStream(ms,CompressionMode.Compress,true))z.Write(expected,0,expected.Length);
                packed=ms.ToArray();
            }
            return Commit(item,original,packed,expected);
        }
        internal static SaveResult Restore(PlayerHint current,string backup,byte[] expectedDigest)
        {
            var before=ReadSource(current);
            var file=new FileInfo(backup);
            var root=Path.Combine(Path.GetDirectoryName(current.Source),BackupFolder);
            if(!file.Exists || !String.Equals(file.DirectoryName,root,StringComparison.OrdinalIgnoreCase) ||
                !file.Extension.Equals(".bak",StringComparison.OrdinalIgnoreCase) ||
                (file.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException("The backup was moved or is unavailable.");
            byte[] bytes;
            using(var input=file.OpenRead())bytes=Read(input);
            if(expectedDigest==null || !Hash(bytes).SequenceEqual(expectedDigest))throw new IOException("The backup has changed. Undo cancelled.");
            var expected=PlayerHint.Inflate(bytes);
            SamePlayer(current,PlayerHint.FindPlayer(expected));
            return Commit(current,before,bytes,expected);
        }

        static SaveResult Commit(PlayerHint item,byte[] original,byte[] packed,byte[] expected)
        {
            var parent=Path.GetDirectoryName(item.Source);
            string dir=Path.Combine(parent,BackupFolder);
            Directory.CreateDirectory(dir);
            if((File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)
                throw new IOException("The backup directory must be a regular folder.");
            var id=Guid.NewGuid().ToString("N");
            string stem=Path.GetFileNameWithoutExtension(item.Source);
            if(stem.Length>56)stem=stem.Substring(0,56);
            string backup=Path.Combine(dir,stem+" "+DateTime.Now.ToString("yyyy-MM-dd HHmmss",CultureInfo.InvariantCulture)+" "+id.Substring(0,8)+".bak");
            string tmp=Path.Combine(parent,".stockpile-"+id+".tmp");
            bool created=false,committed=false;
            try {
                using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                    created=true;
                    f.Write(packed,0,packed.Length);
                    f.Flush(true);
                }
                using(var check=File.OpenRead(tmp)){
                    var bytes=Read(check);
                    if(!bytes.SequenceEqual(packed) || !PlayerHint.Inflate(bytes).SequenceEqual(expected))
                        throw new IOException("The temporary file failed verification. Your save is unchanged.");
                }
                // Re-check all original bytes with writes excluded up to the file swap.
                // File.Replace keeps the previous file as the recovery backup.
                using(var input=File.Open(item.Source,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete)){
                    CheckFile(item);
                    if(!Read(input).SequenceEqual(original))throw Changed();
                    if(File.Exists(backup))throw new IOException("A backup with that name already exists. Please try again.");
                    File.Replace(tmp,item.Source,backup);
                    committed=true;created=false;
                }
                var updated=PlayerHint.FromFile(item.Source);
                if(updated==null || !updated.SourceDigest.SequenceEqual(Hash(packed)) ||
                   !File.ReadAllBytes(backup).SequenceEqual(original))
                    throw new IOException("The game or another program may have written the save again.");
                return new SaveResult{Backup=backup,Updated=updated};
            } catch(Exception e) {
                if(committed)throw new IOException("The file was replaced but could not be verified. Check it before loading. Recovery file\n"+backup,e);
                if(File.Exists(backup))throw new IOException("Replacement was interrupted. Check the original and the backup before continuing.\n"+backup,e);
                throw;
            } finally {
                if(created && File.Exists(tmp)) File.Delete(tmp);
            }
        }
    }
}
