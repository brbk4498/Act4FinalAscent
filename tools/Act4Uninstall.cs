using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Act4Placeholder;

internal static class Act4Uninstall
{
 internal sealed record Change(string Path, string Relative, byte[] Original, string? Replacement);
 private static readonly EnumerationOptions Walk = new() { RecurseSubdirectories=true, AttributesToSkip=FileAttributes.ReparsePoint, IgnoreInaccessible=false };
 internal static string RelativeInside(string root, string path)
 {
  string relative=System.IO.Path.GetRelativePath(System.IO.Path.GetFullPath(root),System.IO.Path.GetFullPath(path));
  if(System.IO.Path.IsPathRooted(relative) || relative==".." || relative.StartsWith(".."+System.IO.Path.DirectorySeparatorChar,StringComparison.Ordinal))
   throw new IOException("Refusing a path outside the selected root.");
  return relative;
 }
 internal static List<Change> Plan(string root)
 {
  var result=new List<Change>();
  if(!Directory.Exists(root))throw new DirectoryNotFoundException("Save root not found: "+root);
  foreach(var folder in Directory.EnumerateDirectories(root,"saves",Walk)) {
   string relative=RelativeInside(root,folder);
   var parts=relative.Split(System.IO.Path.DirectorySeparatorChar,System.IO.Path.AltDirectorySeparatorChar);
   if(parts.Any(p=>p.Contains("backup",StringComparison.OrdinalIgnoreCase) || p.Equals("couch-coop",StringComparison.OrdinalIgnoreCase)))continue;
   if(!Regex.IsMatch(Directory.GetParent(folder)!.Name,@"^(profile[1-9][0-9]*|[1-9][0-9]*)$",RegexOptions.IgnoreCase))continue;
   foreach(var file in Directory.EnumerateFiles(folder,"*",Walk)) {
    string name=System.IO.Path.GetFileName(file);
    bool progress=name is "progress.save" or "progress.save.backup";
    bool run=name.StartsWith("current_run",StringComparison.Ordinal) && (name.EndsWith(".save",StringComparison.Ordinal) || name.EndsWith(".save.backup",StringComparison.Ordinal));
    bool history=file.Split(System.IO.Path.DirectorySeparatorChar).Contains("history") && (name.EndsWith(".run",StringComparison.Ordinal) || name.EndsWith(".run.backup",StringComparison.Ordinal));
    if(!progress && !run && !history)continue;
    byte[] original=File.ReadAllBytes(file);
    // Parse everything before touching anything. Malformed recognized files stop preparation.
    string text=Encoding.UTF8.GetString(original).TrimStart('\uFEFF');
    var node=JsonNode.Parse(text,documentOptions:new JsonDocumentOptions {MaxDepth=128}) as JsonObject
     ?? throw new InvalidDataException("Expected a save object: "+file);
    if(progress) {
     int removed=Act4RemovalSafety.ScrubProgress(node);
     if(removed>0)result.Add(new Change(file,RelativeInside(root,file),original,node.ToJsonString(new JsonSerializerOptions {WriteIndented=true,MaxDepth=128})));
    } else if(Act4RemovalSafety.ContainsOwnedContent(node))result.Add(new Change(file,RelativeInside(root,file),original,null));
   }
  }
  return result;
 }
 internal static void Apply(string root, string backup, List<Change> changes, string? modFolder)
 {
  root=System.IO.Path.GetFullPath(root);backup=System.IO.Path.GetFullPath(backup);
  if(System.IO.Path.GetRelativePath(root,backup) is var b && b!=".." && !b.StartsWith(".."+System.IO.Path.DirectorySeparatorChar,StringComparison.Ordinal) && !System.IO.Path.IsPathRooted(b))
   throw new IOException("Backups must be outside the game save root.");
  string? movedMod=null;
  if(modFolder!=null) {
   modFolder=System.IO.Path.GetFullPath(modFolder).TrimEnd(System.IO.Path.DirectorySeparatorChar);
   if(!System.IO.Path.GetFileName(modFolder).Equals("Act4FinalAscent",StringComparison.OrdinalIgnoreCase))throw new IOException("Expected the local Act4FinalAscent mod folder.");
   var manifest=JsonNode.Parse(File.ReadAllText(System.IO.Path.Combine(modFolder,"Act4FinalAscent.json")));
   if(manifest?["id"]?.GetValue<string>()!="Act4FinalAscent")throw new IOException("Mod identity could not be verified.");
   if((File.GetAttributes(modFolder)&FileAttributes.ReparsePoint)!=0)throw new IOException("Refusing a linked mod folder.");
   var rel=System.IO.Path.GetRelativePath(modFolder,backup);
   if(!System.IO.Path.IsPathRooted(rel) && rel!=".." && !rel.StartsWith(".."+System.IO.Path.DirectorySeparatorChar,StringComparison.Ordinal))throw new IOException("Backup must be outside the mod folder.");
  }
  foreach(var change in changes) {
   RelativeInside(root,change.Path);
   if(!File.ReadAllBytes(change.Path).SequenceEqual(change.Original))throw new IOException("A save changed since preview; nothing was applied: "+change.Relative);
  }
  if(Directory.Exists(backup) || File.Exists(backup))throw new IOException("Choose a new backup folder; existing backups are never overwritten.");
  Directory.CreateDirectory(backup);
  // All originals must be copied and hash-verified before the first save mutation.
  foreach(var change in changes) {
   string saved=System.IO.Path.Combine(backup,"original",change.Relative);RelativeInside(backup,saved);
   Directory.CreateDirectory(System.IO.Path.GetDirectoryName(saved)!);File.WriteAllBytes(saved,change.Original);
   if(!SHA256.HashData(File.ReadAllBytes(saved)).SequenceEqual(SHA256.HashData(change.Original)))throw new IOException("Backup verification failed.");
  }
  File.WriteAllText(System.IO.Path.Combine(backup,"RESTORE.txt"),"Close STS2. Reinstall the matching Final Ascent version before resuming archived runs. Copy the files under original/ back to the matching paths under:\n"+root+"\nThe local mod folder, if archived, is under mod/Act4FinalAscent. This backup includes exact original bytes.\n");
  var applied=new List<Change>();
  try {
   foreach(var change in changes) {
    applied.Add(change);
    if(change.Replacement==null) {
     string archived=System.IO.Path.Combine(backup,"archived",change.Relative);RelativeInside(backup,archived);
     Directory.CreateDirectory(System.IO.Path.GetDirectoryName(archived)!);File.Move(change.Path,archived);
    } else {
     string temporary=change.Path+".act4-removal-"+Guid.NewGuid().ToString("N");
     try {File.WriteAllText(temporary,change.Replacement,new UTF8Encoding(false));File.Move(temporary,change.Path,true);}
     finally {if(File.Exists(temporary))File.Delete(temporary);}
    }
   }
   if(modFolder!=null) {
    movedMod=System.IO.Path.Combine(backup,"mod","Act4FinalAscent");RelativeInside(backup,movedMod);
    Directory.CreateDirectory(System.IO.Path.GetDirectoryName(movedMod)!);Directory.Move(modFolder,movedMod);
   }
  } catch {
   foreach(var change in applied)File.WriteAllBytes(change.Path,change.Original);
   if(movedMod!=null && Directory.Exists(movedMod) && modFolder!=null && !Directory.Exists(modFolder))Directory.Move(movedMod,modFolder);
   throw;
  }
 }
 private static string? Option(string[] args,string name)
 {
  int at=Array.IndexOf(args,name);if(at<0)return null;
  if(at+1>=args.Length || args[at+1].StartsWith("--",StringComparison.Ordinal))throw new ArgumentException("Missing value: "+name);
  return args[at+1];
 }
 static int Main(string[] args)
 {
  try {
   if(args.Contains("--self-test")){RemovalSafetyChecks.Run(Option(args,"--fixture-root") ?? throw new ArgumentException("Provide --fixture-root."));return 0;}
   if(args.Contains("--help")){Console.WriteLine("Preview: dotnet Act4Uninstall.dll [--save-root PATH]\nApply: add --apply [--mod-dir LOCAL_ACT4_FOLDER] [--backup-root PATH]\nWithout --apply this tool writes nothing. Close STS2 first. Unsubscribe from the Workshop version separately.");return 0;}
   if(Process.GetProcessesByName("SlayTheSpire2").Length>0)throw new InvalidOperationException("Close STS2 before preparing removal.");
   string root=Option(args,"--save-root") ?? System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"SlayTheSpire2");
   var changes=Plan(root);
   foreach(var c in changes)Console.WriteLine((c.Replacement==null?"Archive affected run/history: ":"Clean mod-only progress entries: ")+c.Relative);
   Console.WriteLine($"{changes.Count} files affected. Other mods and native Architect IDs are preserved.");
   if(!args.Contains("--apply")){Console.WriteLine("PREVIEW ONLY. No files changed. Use --apply to create backups and prepare removal.");return 0;}
   string backup=Option(args,"--backup-root") ?? System.IO.Path.Combine(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(root))!,"SlayTheSpire2-removal-backups","FinalAscent-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N")[..8]);
   Apply(root,backup,changes,Option(args,"--mod-dir"));
   Console.WriteLine("Preparation completed. Recovery backup: "+backup);
   Console.WriteLine("Unsubscribe from Workshop item 3748937859 separately if subscribed. Keep the backup to restore archived runs after reinstalling the mod.");return 0;
  }catch(Exception ex){Console.Error.WriteLine("Removal preparation stopped: "+ex.Message);return 1;}
 }
}
