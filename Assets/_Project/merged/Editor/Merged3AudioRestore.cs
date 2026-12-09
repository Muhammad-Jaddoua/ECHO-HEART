using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

namespace Echoheart.Editor
{
    /// <summary>Restore approved missing music payloads without requiring a Git LFS installation.</summary>
    [InitializeOnLoad]
    public static class Merged3AudioRestore
    {
        private const string Root = "";
        private const string Source = "https://media.githubusercontent.com/media/Muhammad-Jaddoua/ECHO-HEART/e641113a6cfb07ab708348aba54e62486e0cbaf0/";
        private const string CancelKey = "Echoheart.Merged3.AudioRestoreCancelled";
        [Serializable] private sealed class Manifest { public Item[] files; }
        [Serializable] private sealed class Item { public string path; public string sha256; public long size; }
        private static readonly Queue<Item> Pending = new Queue<Item>();
        private static UnityWebRequest _request;
        private static Item _current;
        private static string _temporary;
        private static int _total, _done;
        public static bool Restoring => _request != null || Pending.Count > 0;

        static Merged3AudioRestore()
        {
            EditorApplication.delayCall += AutoRestore;
            EditorApplication.playModeStateChanged += GuardPlayMode;
            AssemblyReloadEvents.beforeAssemblyReload += Stop;
            EditorApplication.quitting += Stop;
        }
        private static Item[] ReadManifest()
        {
            string path = "Assets/_Project/merged/Art/Merged3/audio-manifest.json";
            if (!File.Exists(path)) return Array.Empty<Item>();
            return JsonUtility.FromJson<Manifest>(File.ReadAllText(path))?.files ?? Array.Empty<Item>();
        }
        private static string Header(string path)
        {
            if (!File.Exists(path)) return "";
            using (var stream = File.OpenRead(path))
            { var buffer = new byte[160]; int count = stream.Read(buffer,0,buffer.Length); return Encoding.ASCII.GetString(buffer,0,count); }
        }
        private static bool Ready(Item item) => Header(Root + item.path).StartsWith("OggS",StringComparison.Ordinal);
        private static bool AllReady()
        {
            foreach (Item item in ReadManifest()) if (!Ready(item)) return false;
            return true;
        }
        private static void AutoRestore()
        {
            EditorApplication.update -= WaitForModels;
            EditorApplication.update += WaitForModels;
        }
        private static void WaitForModels()
        {
            if (Merged2ModelRestore.Restoring || EditorApplication.isPlayingOrWillChangePlaymode) return;
            EditorApplication.update -= WaitForModels;
            if (!SessionState.GetBool(CancelKey,false)) RestoreNow();
        }
        [MenuItem("Echoheart/Merged/Restore Merged3 music")]
        public static void RestoreNow()
        {
            if (Restoring) return;
            if (Merged2ModelRestore.Restoring) { SessionState.SetBool(CancelKey,false); AutoRestore(); return; }
            SessionState.SetBool(CancelKey,false);
            foreach (Item item in ReadManifest())
            {
                if (Ready(item)) continue;
                string header = Header(Root + item.path);
                if (header.Length > 0 && !header.StartsWith("version https://git-lfs.github.com/",StringComparison.Ordinal))
                { Debug.LogWarning("Keeping an unrecognized music file unchanged: " + Root + item.path); continue; }
                Pending.Enqueue(item);
            }
            _done=0; _total=Pending.Count;
            if (_total==0) return;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            Next();
        }
        private static void Next()
        {
            if (Pending.Count==0) { Stop(); AssetDatabase.Refresh(); Debug.Log("Echoheart: all area and battle music are restored."); return; }
            _current=Pending.Dequeue();
            string cache=Path.Combine(Path.GetTempPath(),"EchoheartMerged3Music");
            Directory.CreateDirectory(cache);
            _temporary=Path.Combine(cache,_current.sha256+".ogg.part");
            _request=UnityWebRequest.Get(Source+_current.path);
            _request.downloadHandler=new DownloadHandlerFile(_temporary,false);
            _request.timeout=180;
            _request.SendWebRequest();
        }
        private static void Tick()
        {
            if (_request==null) return;
            if (EditorUtility.DisplayCancelableProgressBar("Restoring Echoheart music",
                _current.path+" ("+(_done+1)+" / "+_total+")",(_done+Mathf.Clamp01(_request.downloadProgress))/Mathf.Max(1,_total)))
            { SessionState.SetBool(CancelKey,true); Stop(); return; }
            if (!_request.isDone) return;
            if (_request.result!=UnityWebRequest.Result.Success)
            { Fail("Could not restore "+_current.path+": "+_request.error); return; }
            try
            {
                string digest;
                using (var stream=File.OpenRead(_temporary))
                using (var hash=SHA256.Create())
                    digest=BitConverter.ToString(hash.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
                if (new FileInfo(_temporary).Length!=_current.size || digest!=_current.sha256)
                    throw new IOException("Downloaded music checksum differs from the approved original.");
                string target=Root+_current.path;
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Copy(_temporary,target,true);
                _request.Dispose(); _request=null;
                AssetDatabase.ImportAsset(target,ImportAssetOptions.ForceUpdate);
                _done++;
                Next();
            }
            catch (Exception error) { Fail(error.Message); }
        }
        private static void Fail(string message)
        {
            SessionState.SetBool(CancelKey,true);
            Stop();
            Debug.LogError("Echoheart music restore: "+message+" Retry from Echoheart > Merged > Restore Merged3 music.");
        }
        private static void Stop()
        {
            if (_request!=null) { _request.Abort(); _request.Dispose(); _request=null; }
            Pending.Clear();
            EditorApplication.update -= WaitForModels;
            EditorApplication.update-=Tick;
            EditorUtility.ClearProgressBar();
        }
        private static void GuardPlayMode(PlayModeStateChange state)
        {
            if (state!=PlayModeStateChange.ExitingEditMode ||
                SceneManager.GetActiveScene().path != "Assets/_Project/merged/Scenes/Echoheart_Merged3.unity" || AllReady()) return;
            EditorApplication.isPlaying=false;
            RestoreNow();
            Debug.Log("Echoheart music is restoring. Press Play again after the music import finishes.");
        }
    }
}
