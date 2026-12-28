using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using Ellipse=System.Windows.Shapes.Ellipse;
using System.Windows.Threading;
using Microsoft.Win32;
[assembly: AssemblyTitle("Age of Empires II DE Save Editor")]
[assembly: AssemblyProduct("AoE II DE Save Editor")]
[assembly: AssemblyVersion("3.1.0.0")]

namespace Stockpile
{
    internal sealed class Editor
    {
        internal readonly Window Window;
        readonly TextBox[] inputs=new TextBox[Values.Count];
        readonly DispatcherTimer timer=new DispatcherTimer {Interval=TimeSpan.FromSeconds(2)};
        internal PlayerHint Current { get; private set; }
        bool busy,writing,closed;
        string backup;
        byte[] beforeDigest;
        long length;
        const string Soft="#BDCEDF", Good="#8EDDB6", Warn="#FFD08D";

        internal Editor()
        {
            using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("Editor.xaml"))
                Window=(Window)XamlReader.Load(s);
            Window.MaxHeight=Math.Max(360,SystemParameters.WorkArea.Height-12);
            Window.MaxWidth=Math.Max(360,SystemParameters.WorkArea.Width-12);
            for(int i=0;i<Values.Count;i++){
                inputs[i]=Get<TextBox>("input"+i);
                inputs[i].GotKeyboardFocus+=(s,e)=>((TextBox)s).SelectAll();
                inputs[i].TextChanged+=delegate{Preview();};
            }
            Get<Button>("Help").Click+=delegate{Help();};
            var pin=Get<CheckBox>("Pin");
            pin.Checked+=delegate{Window.Topmost=true;};
            pin.Unchecked+=delegate{Window.Topmost=false;};
            Get<Button>("OpenSave").Click+=delegate{Choose();};
            Get<Button>("LatestSave").Click+=delegate{Latest();};
            Get<Button>("Overwrite").Click+=delegate{Confirm(false);};
            Get<Button>("Undo").Click+=delegate{Confirm(true);};
            Get<Button>("FillAll").Click+=delegate{AddResources();};
            Get<Button>("PopPreset").Click+=delegate{inputs[4].Text=inputs[5].Text="500";};
            Get<Button>("Clear").Click+=delegate{Clear();Status("Pending entries cleared. Saved totals are unchanged.");};
            timer.Tick+=delegate{CheckForChange();};
            Window.Loaded+=delegate{Latest();timer.Start();};
            Window.Closing+=(s,e)=>{if(writing){e.Cancel=true;Status("Finishing the verified save operation. Please wait.",Warn);}};
            Window.Closed+=delegate{closed=true;timer.Stop();};
            ShowFile(null);
        }

        T Get<T>(string name) where T:class{return (T)Window.FindName(name);}
        void Status(string message,string colour=Soft)
        {
            var text=Get<TextBlock>("Status");
            text.Text=message;
            text.Foreground=Get<Ellipse>("Dot").Fill=(Brush)new BrushConverter().ConvertFromString(colour);
        }
        void Controls()
        {
            bool ready=Current!=null && !busy;
            foreach(var input in inputs)input.IsEnabled=ready;
            foreach(string name in new[]{"OpenSave","LatestSave"})Get<Button>(name).IsEnabled=!busy;
            foreach(string name in new[]{"Clear","FillAll","PopPreset","Overwrite"})Get<Button>(name).IsEnabled=ready;
            Get<Button>("Undo").IsEnabled=ready && backup!=null;
            Get<Button>("Undo").ToolTip=backup==null?"Available after overwriting a save in this session.":backup;
            Get<Button>("Overwrite").Content=writing?"Working...":"Overwrite save";
        }
        void AddResources()
        {
            if(busy || Current==null)return;
            try{
                // Validate the entire increment before changing any of the four fields.
                var next=new string[4];
                for(int i=0;i<next.Length;i++){
                    float amount=Values.Parse(inputs[i].Text,i);
                    if(amount<0)amount=Values.Current(Current,i);
                    if(amount>Values.Max-100000 || amount < -100000){
                        Status("Adding 100,000 would put "+Values.Names[i].ToLowerInvariant()+" outside 0 to 1,000,000. No fields changed.",Warn);
                        return;
                    }
                    next[i]=Values.Display(amount+100000f);
                }
                for(int i=0;i<next.Length;i++)inputs[i].Text=next[i];
                Status("Added 100,000 to each resource in Set to. Select Overwrite save to apply the new totals.",Good);
            }catch(ArgumentException e){Status(e.Message+" No fields changed.",Warn);}
        }
        void Clear(){foreach(var field in inputs)field.Clear();}
        bool HasEdits(){return inputs.Any(b=>!String.IsNullOrWhiteSpace(b.Text));}
        bool Discard()
        {
            return !HasEdits() || MessageBox.Show(Window,"Discard the amounts you entered and open the selected save?",
                "Open save",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;
        }
        void Preview()
        {
            var label=Get<TextBlock>("Preview");
            label.Foreground=(Brush)new BrushConverter().ConvertFromString(Soft);
            if(Current==null){label.Text="Housing and the population limit are shown separately.";return;}
            try{
                float room=Values.Parse(inputs[4].Text,4),limit=Values.Parse(inputs[5].Text,5);
                float homes=room<0?Values.Current(Current,4):room;
                float cap=limit<0?Values.Current(Current,5):limit;
                float used=Current.Human[11],available=Math.Min(homes,cap)-used;
                string detail=available<0?Values.Display(-available)+" over capacity":Values.Display(available)+" free";
                if(available<0)label.Foreground=(Brush)new BrushConverter().ConvertFromString(Warn);
                label.Text="Population     "+Values.Display(used)+" / "+Values.Display(Math.Min(homes,cap))+
                    "     ·     "+detail+(homes>cap?"     ·     Capped by the player limit":homes<cap?"     ·     Limited by housing":"");
            }catch(ArgumentException e){label.Text=e.Message;label.Foreground=(Brush)new BrushConverter().ConvertFromString(Warn);}
        }
        internal void ShowFile(PlayerHint item)
        {
            Current=item;
            var title=Get<TextBlock>("SaveTitle");
            title.Text=item==null?"Choose a single-player save":Path.GetFileNameWithoutExtension(item.Source);
            title.ToolTip=item==null?null:item.Source;
            Get<TextBlock>("SaveTime").Text=item==null?"Age of Empires II DE   /   .aoe2spgame":
                "Player "+item.Slot+"    /    "+item.SavedUtc.ToLocalTime().ToString("dd MMM yyyy, HH:mm:ss",CultureInfo.InvariantCulture);
            for(int i=0;i<Values.Count;i++){
                var saved=Get<TextBlock>("saved"+i);
                saved.Text=item==null?"":Values.Display(Values.Current(item,i));
                saved.ToolTip=item==null?null:Values.Current(item,i).ToString("R",CultureInfo.InvariantCulture);
            }
            Get<TextBlock>("Used").Text=item==null?"":Values.Display(item.Human[11])+" used";
            Clear();Preview();Controls();
            Status(item==null?"Select a single-player game to begin.":"Changes go to this file only. Each overwrite keeps a recovery backup.");
        }
        void Latest()
        {
            if(busy || !Discard())return;
            try {
                var f=PlayerHint.LatestManual(PlayerHint.Folders());
                if(f==null){Status("No single latest manual save found. Choose a save to open it.",Warn);return;}
                Load(f.FullName);
            }catch(Exception e){Status(e.Message,Warn);}
        }
        void Choose()
        {
            if(busy)return;
            try{
                var dialog=new OpenFileDialog{Filter="AoE II DE single-player saves (*.aoe2spgame)|*.aoe2spgame",CheckFileExists=true};
                string folder=Current==null?PlayerHint.Folders().FirstOrDefault():Path.GetDirectoryName(Current.Source);
                if(folder!=null)dialog.InitialDirectory=folder;
                if(dialog.ShowDialog(Window)==true && Discard())Load(dialog.FileName);
            }catch(Exception e){Status(e.Message,Warn);}
        }
        internal async void Load(string path)
        {
            if(busy || closed)return;
            busy=true;Controls();
            Status("Reading "+Path.GetFileName(path)+" and checking the human player.");
            try {
                var item=await Task.Run(()=>PlayerHint.FromFile(path));
                if(closed)return;
                if(item==null)throw new InvalidDataException("Unable to read this save. Choose a completed DE single-player save with one human player.");
                if(Current==null || item.Source!=Current.Source || !item.SourceDigest.SequenceEqual(Current.SourceDigest)){
                    backup=null;beforeDigest=null;
                }
                length=new FileInfo(item.Source).Length;
                ShowFile(item);
            }catch(Exception e){if(!closed){backup=null;beforeDigest=null;ShowFile(null);Status(e.Message,Warn);}}
            finally{busy=false;if(!closed)Controls();}
        }
        void CheckForChange()
        {
            if(closed || busy || Current==null)return;
            try {
                var f=new FileInfo(Current.Source);
                if(f.Exists && f.Length==length && f.LastWriteTimeUtc==Current.SavedUtc)return;
                if(!f.Exists || HasEdits()){
                    Get<Button>("Overwrite").IsEnabled=false;
                    Get<Button>("Undo").IsEnabled=false;
                    Status("The selected file changed or was moved. Reopen it and check the amounts before overwriting.",Warn);
                    return;
                }
                Load(Current.Source);
            }catch(IOException){Status("The selected save is busy. Please wait.",Warn);}
             catch(UnauthorizedAccessException){Status("Cannot access the selected save. Check its location.",Warn);}
        }
        internal float[] ReadTargets()
        {
            return Enumerable.Range(0,Values.Count).Select(i=>Values.Parse(inputs[i].Text,i)).ToArray();
        }
        async void Confirm(bool undo)
        {
            if(busy || Current==null || (undo && backup==null))return;
            busy=true;Controls();
            var file=Current;
            try {
                float[] targets=null;
                string details;
                if(undo){
                    details="Restore the exact file from before the last overwrite? This will also clear any pending entries.";
                }else{
                    targets=ReadTargets();
                    var fields=Values.Changes(file,targets);
                    details=String.Join("\n",fields.Select(i=>Values.Names[i]+"     "+Values.Display(Values.Current(file,i))+"  →  "+Values.Display(targets[i])));
                }
                string action=undo?"Undo overwrite":"Overwrite save";
                string message=Path.GetFileName(file.Source)+"     /     Player "+file.Slot+"\n"+Path.GetDirectoryName(file.Source)+"\n\n"+
                    details+"\n\n"+(undo?"Restore this save now?":"Overwrite this save and keep a backup?")+
                    "\n\nLoad the same save in the game afterwards. Saving the running match over this slot first will replace your edits.";
                if(MessageBox.Show(Window,message,action,MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
                await Commit(undo,targets);
            }catch(Exception e){Status(e.Message,Warn);}
            finally{busy=false;writing=false;Controls();}
        }
        internal async Task Commit(bool undo,float[] targets)
        {
            var file=Current;
            writing=true;busy=true;Controls();
            Status("Checking the entire save and preparing the backup.");
            try{
                SaveResult done=await Task.Run(()=>undo?SaveWriter.Restore(file,backup,beforeDigest):SaveWriter.Write(file,targets));
                backup=undo?null:done.Backup;
                beforeDigest=undo?null:file.SourceDigest;
                length=new FileInfo(file.Source).Length;
                ShowFile(done.Updated);
                Status((undo?"Original restored. ":"Saved and verified. ")+"Use Load Game on this same save before saving again. Your backup is in the Stockpile backups folder.",Good);
            }finally{writing=false;busy=false;Controls();}
        }
        void Help()
        {
            MessageBox.Show(Window,"Choose save opens the exact file to change. Latest opens the newest manual save and skips autosaves and copies made by earlier versions. The file shown stays selected until you change it.\n\n"+
                "Click +100,000 to add that much to each resource. Each click adds to the values in Set to, starting from the saved amount for any blank field. Population stays unchanged.\n\n"+
                "Enter totals up to 1,000,000. Leave blanks unchanged. Zero clears a resource. Population fields take whole numbers and the population limit starts at 1.\n\n"+
                "Overwrite save updates the selected file after confirmation. In AoE II, use Load Game on that same save. A scenario can change resources or limits after loading.\n\n"+
                "Undo overwrite restores the previous version in this session. Older .bak files are in the Stockpile backups folder next to the save. See README.txt for manual recovery.",
                "Save Editor 3.1",MessageBoxButton.OK,MessageBoxImage.Information);
        }
        [STAThread]
        public static void Main(string[] args)
        {
            try{
                var app=new Application();
                var editor=new Editor();
                app.Run(editor.Window);
            }catch(Exception e){MessageBox.Show(e.Message,"Save Editor",MessageBoxButton.OK,MessageBoxImage.Error);}
        }
    }
}
